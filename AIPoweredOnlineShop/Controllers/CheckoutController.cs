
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
    [Authorize]
    public class CheckoutController : Controller
    {
        private readonly ApplicationDbContext _context;

        private readonly IDataProtector _quotes;

        public CheckoutController(ApplicationDbContext context, IDataProtectionProvider protection)
        {
            _context = context;
            _quotes = protection.CreateProtector("TechZone.Checkout.v1");
        }

        private static string Quote(Cart cart, string token, DateOnly day) =>
            JsonSerializer.Serialize(new
            {
                cart.UserId, cart.Id, token,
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

        public async Task<IActionResult> Index()
        {
            if (CurrentUserId == null)
                return Challenge();

            var cart = await _context.Carts
                .AsNoTracking()
                .Include(c => c.Items)
                .ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(c =>
                    c.UserId == CurrentUserId);

            if (cart == null || !cart.Items.Any())
            {
                TempData["Error"] = "Your cart is empty.";
                return RedirectToAction("Index", "Cart");
            }

            var token = Guid.NewGuid().ToString("N");
            var day = DiscountPricing.Today;
            ViewBag.CheckoutToken = token;
            ViewBag.PricingDay = day;
            ViewBag.Quote = _quotes.Protect(Quote(cart, token, day));

            return View(cart);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProcessPayment(
            bool simulateSuccess,
            string checkoutToken, string? quote)
        {
            if (CurrentUserId == null)
                return Challenge();

            if (string.IsNullOrWhiteSpace(checkoutToken) ||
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

            if (!simulateSuccess)
            {
                TempData["PaymentError"] =
                    "Simulated payment failed. Please try again.";

                return RedirectToAction(nameof(Index));
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                var cart = await _context.Carts
                    .AsNoTracking()
                    .Include(c => c.Items)
                    .ThenInclude(i => i.Product)
                    .FirstOrDefaultAsync(c =>
                        c.UserId == CurrentUserId);

                if (cart == null || !cart.Items.Any())
                {
                    await transaction.RollbackAsync();

                    TempData["Error"] = "Your cart is empty.";
                    return RedirectToAction("Index", "Cart");
                }

                var day = DiscountPricing.Today;
                if (!MatchesQuote(quote, Quote(cart, checkoutToken, day)))
                {
                    await transaction.RollbackAsync();
                    TempData["PaymentError"] = "Please review your current cart and prices and confirm again.";
                    return RedirectToAction(nameof(Index));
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
                        return RedirectToAction(nameof(Index));
                    }

                    int updated = await _context.Products
                        .Where(p =>
                            p.Id == item.ProductId &&
                            p.IsActive &&
                            p.StockQuantity >= item.Quantity)
                        .ExecuteUpdateAsync(setters =>
                            setters.SetProperty(
                                p => p.StockQuantity,
                                p => p.StockQuantity - item.Quantity));

                    if (updated != 1)
                    {
                        await transaction.RollbackAsync();

                        TempData["PaymentError"] =
                            "One or more products are out of stock.";
                        return RedirectToAction(nameof(Index));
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

                int deletedItems = await _context.CartItems
                    .Where(i => i.CartId == cart.Id)
                    .ExecuteDeleteAsync();

                if (deletedItems != cart.Items.Count)
                {
                    await transaction.RollbackAsync();

                    TempData["PaymentError"] =
                        "Your cart changed. Please review it again.";
                    return RedirectToAction("Index", "Cart");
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
