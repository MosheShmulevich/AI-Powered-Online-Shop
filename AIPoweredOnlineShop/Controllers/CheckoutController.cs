
using AIPoweredOnlineShop.Data;
using AIPoweredOnlineShop.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using AIPoweredOnlineShop.Services;
using Microsoft.AspNetCore.DataProtection;
using System.Security.Cryptography;
using System.Text.Json;
using System.Security.Claims;

namespace AIPoweredOnlineShop.Controllers
{
    [Authorize(Roles = "Customer")]
    [RequireHttps]
    public class CheckoutController : Controller
    {
        private readonly ApplicationDbContext _context;

        private readonly IDataProtector _quotes;

        public CheckoutController(ApplicationDbContext context, IDataProtectionProvider protection)
        {
            _context = context;
            _quotes = protection.CreateProtector("TechZone.Checkout.v1");
        }

        private static string Quote(Cart cart, string token, DateOnly day, bool direct) =>
            JsonSerializer.Serialize(new
            {
                cart.UserId, cart.Id, token, direct,
                Items = cart.Items.OrderBy(i => i.Id).Select(i => new
                {
                    i.Id, i.ProductId, i.Quantity,
                    Price = DiscountPricing.UnitPrice(i.Product, day)
                })
            });

        private bool MatchesQuote(string? quote, string current)
        {
            if (string.IsNullOrWhiteSpace(quote)) return false;
            try { return _quotes.Unprotect(quote) == current; }
            catch (CryptographicException) { return false; }
        }

        private string? CurrentUserId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        private async Task<Cart?> LoadSelection(string userId, int? buyNow, int quantity)
        {
            if (buyNow is int productId)
            {
                var product = await _context.Products.AsNoTracking()
                    .SingleOrDefaultAsync(p => p.Id == productId && p.IsActive &&
                        p.StockQuantity >= quantity);
                if (product == null) return null;

                // Reuse the checkout summary without attaching or saving a cart.
                return new Cart
                {
                    UserId = userId,
                    Items = [new CartItem { ProductId = productId, Product = product, Quantity = quantity }]
                };
            }

            return await _context.Carts
                .AsNoTracking()
                .Include(c => c.Items)
                .ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(c => c.UserId == userId);
        }

        private IActionResult MissingSelection(bool direct)
        {
            if (direct)
            {
                TempData["BuyNowError"] = "This product is unavailable or there isn't enough stock. No purchase was made.";
                return RedirectToAction("Index", "Products");
            }
            TempData["Error"] = "Your cart is empty.";
            return RedirectToAction("Index", "Cart");
        }

        // Identity can resume this read-only URL after login. Only the POST places an order.
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Index(int? buyNow = null, int quantity = 1)
        {
            if (CurrentUserId == null) return Challenge();
            if (!ModelState.IsValid || buyNow <= 0 || quantity <= 0 ||
                (Request.Query.ContainsKey("buyNow") && buyNow == null))
                return BadRequest("Invalid product or quantity.");

            var cart = await LoadSelection(CurrentUserId, buyNow, quantity);
            if (cart == null || !cart.Items.Any())
                return MissingSelection(buyNow.HasValue);

            if (cart.Items.Any(item => item.Product.IsRemoved))
            {
                TempData["Error"] = "Remove unavailable products from your cart before checking out.";
                return RedirectToAction("Index", "Cart");
            }

            var token = Guid.NewGuid().ToString("N");
            var day = DiscountPricing.Today;
            ViewBag.CheckoutToken = token;
            ViewBag.PricingDay = day;
            ViewBag.BuyNow = buyNow;
            ViewBag.Quote = _quotes.Protect(Quote(cart, token, day, buyNow.HasValue));

            return View(cart);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessPayment(
            bool simulateSuccess,
            string checkoutToken, string? quote, int? buyNow = null, int quantity = 1)
        {
            if (CurrentUserId == null)
                return Challenge();

            if (!ModelState.IsValid || buyNow <= 0 || quantity <= 0 ||
                string.IsNullOrWhiteSpace(checkoutToken) ||
                !Guid.TryParseExact(checkoutToken, "N", out _))
            {
                return BadRequest("Invalid checkout request.");
            }

            var previousOrder = await _context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(o =>
                    o.CheckoutToken == checkoutToken &&
                    o.UserId == CurrentUserId);

            if (previousOrder != null)
                return RedirectToAction(
                    nameof(Success),
                    new { id = previousOrder.Id });

            IActionResult Review() => buyNow.HasValue
                ? RedirectToAction(nameof(Index), new { buyNow, quantity })
                : RedirectToAction(nameof(Index));

            if (!simulateSuccess)
            {
                TempData["PaymentError"] =
                    "Simulated payment failed. Please try again.";

                return Review();
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var cart = await LoadSelection(CurrentUserId, buyNow, quantity);

                if (cart == null || !cart.Items.Any())
                {
                    await transaction.RollbackAsync();

                    return MissingSelection(buyNow.HasValue);
                }

                var day = DiscountPricing.Today;
                if (!MatchesQuote(quote, Quote(cart, checkoutToken, day, buyNow.HasValue)))
                {
                    await transaction.RollbackAsync();
                    TempData["PaymentError"] = "Your selection or price changed. Review the current total and confirm again.";
                    return Review();
                }

                var order = new Order
                {
                    UserId = CurrentUserId,
                    CheckoutToken = checkoutToken,
                    OrderDate = DateTime.UtcNow,
                    Status = "Processing"
                };

                decimal total = 0;

                foreach (var item in cart.Items)
                {
                    if (item.Quantity <= 0)
                    {
                        await transaction.RollbackAsync();

                        TempData["PaymentError"] =
                            "Invalid product quantity.";
                        return Review();
                    }

                    int updated = await _context.Products
                        .Where(p =>
                            p.Id == item.ProductId &&
                            p.IsActive &&
                            p.Price == item.Product.Price &&
                            p.DiscountPercentage == item.Product.DiscountPercentage &&
                            p.DiscountStartDate == item.Product.DiscountStartDate &&
                            p.DiscountEndDate == item.Product.DiscountEndDate &&
                            p.StockQuantity >= item.Quantity)
                        .ExecuteUpdateAsync(setters =>
                            setters.SetProperty(
                                p => p.StockQuantity,
                                p => p.StockQuantity - item.Quantity));

                    if (updated != 1)
                    {
                        await transaction.RollbackAsync();

                        TempData["PaymentError"] =
                            "Price or availability changed. Please review your purchase again.";
                        return Review();
                    }

                    var unitPrice = DiscountPricing.UnitPrice(item.Product, day);
                    order.Items.Add(new OrderItem
                    {
                        ProductId = item.ProductId,
                        Quantity = item.Quantity,
                        UnitPrice = unitPrice
                    });

                    total += unitPrice * item.Quantity;
                }

                order.TotalAmount = total;

                _context.Orders.Add(order);

                await _context.SaveChangesAsync();

                if (!buyNow.HasValue)
                {
                    int deletedItems = await _context.CartItems
                        .Where(i => i.CartId == cart.Id)
                        .ExecuteDeleteAsync();

                    if (deletedItems != cart.Items.Count)
                    {
                        await transaction.RollbackAsync();
                        TempData["Error"] = "Your cart changed. Please review it again.";
                        return RedirectToAction("Index", "Cart");
                    }
                }

                await transaction.CommitAsync();

                return RedirectToAction(
                    nameof(Success),
                    new { id = order.Id });
            }
            catch (DbUpdateException ex)
                when (ex.InnerException is PostgresException pg &&
                      pg.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                await transaction.RollbackAsync();

                var existingOrder = await _context.Orders
                    .AsNoTracking()
                    .FirstOrDefaultAsync(o =>
                        o.CheckoutToken == checkoutToken &&
                        o.UserId == CurrentUserId);

                if (existingOrder != null)
                {
                    return RedirectToAction(
                        nameof(Success),
                        new { id = existingOrder.Id });
                }

                throw;
            }
        }

        public async Task<IActionResult> Success(int id)
        {
            if (CurrentUserId == null)
                return Challenge();

            var order = await _context.Orders
                .AsNoTracking()
                .FirstOrDefaultAsync(o =>
                    o.Id == id &&
                    o.UserId == CurrentUserId);

            if (order == null)
                return NotFound();

            return Content(
                $"Order #{order.Id} placed successfully! " +
                $"Total: {order.TotalAmount:N2} ILS");
        }
    }
}
