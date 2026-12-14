
using AIPoweredOnlineShop.Data;
using AIPoweredOnlineShop.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AIPoweredOnlineShop.Controllers
{
    [Authorize(Roles = "Customer")]
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CartController(ApplicationDbContext context)
        {
            _context = context;
        }

        private string? CurrentUserId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        public async Task<IActionResult> Index()
        {
            if (CurrentUserId == null)
                return Challenge();

            var cart = await _context.Carts
                .Include(c => c.Items)
                .ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(c => c.UserId == CurrentUserId);

            return View(cart);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(
            int productId, int quantity = 1, bool returnToCart = false)
        {
            if (CurrentUserId == null)
                return Challenge();

            IActionResult ReturnToPage() =>
                returnToCart
                    ? RedirectToAction(nameof(Index))
                    : RedirectToAction("Details", "Products",
                        new { id = productId });

            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == productId);

            if (product == null)
                return NotFound();

            // Prevent adding hidden products.
            if (!product.IsActive)
            {
                TempData["Error"] =
                    "This product is no longer available.";

                return RedirectToAction(nameof(Index));
            }

            if (quantity <= 0)
            {
                TempData["Error"] = "Invalid quantity.";
                return ReturnToPage();
            }

            var cart = await _context.Carts
                .Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.UserId == CurrentUserId);

            var cartItem = cart?.Items
                .FirstOrDefault(i => i.ProductId == productId);

            int existingQuantity = cartItem?.Quantity ?? 0;

            if (quantity > product.StockQuantity - existingQuantity)
            {
                TempData["Error"] =
                    "Not enough stock available.";

                return ReturnToPage();
            }

            if (cart == null)
            {
                cart = new Cart
                {
                    UserId = CurrentUserId
                };

                _context.Carts.Add(cart);
            }

            if (cartItem == null)
            {
                cart.Items.Add(new CartItem
                {
                    ProductId = productId,
                    Quantity = quantity
                });
            }
            else
            {
                cartItem.Quantity += quantity;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Product added to cart!";

            return ReturnToPage();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Decrease(int cartItemId)
        {
            if (CurrentUserId == null)
                return Challenge();

            var item = await _context.CartItems
                .Include(i => i.Cart)
                .FirstOrDefaultAsync(i =>
                    i.Id == cartItemId &&
                    i.Cart.UserId == CurrentUserId);

            if (item == null)
                return NotFound();

            if (item.Quantity > 1)
                item.Quantity--;
            else
                _context.CartItems.Remove(item);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int cartItemId)
        {
            if (CurrentUserId == null)
                return Challenge();

            var item = await _context.CartItems
                .Include(i => i.Cart)
                .FirstOrDefaultAsync(i =>
                    i.Id == cartItemId &&
                    i.Cart.UserId == CurrentUserId);

            if (item == null)
                return NotFound();

            _context.CartItems.Remove(item);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}
