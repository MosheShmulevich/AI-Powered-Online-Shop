
using AIPoweredOnlineShop.Data;
using AIPoweredOnlineShop.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace AIPoweredOnlineShop.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CartController(ApplicationDbContext context)
        {
            _context = context;
        }

        private string? CurrentUserId =>
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int productId, int quantity = 1)
        {
            if (CurrentUserId == null)
                return Challenge();

            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == productId);

            if (product == null)
                return NotFound();

            if (quantity <= 0)
            {
                TempData["Error"] = "Invalid quantity.";
                return RedirectToAction("Details", "Products", new { id = productId });
            }

            var cart = await _context.Carts
                .Include(c => c.Items)
                .FirstOrDefaultAsync(c => c.UserId == CurrentUserId);

            if (cart == null)
            {
                cart = new Cart { UserId = CurrentUserId };
                _context.Carts.Add(cart);
            }

            var cartItem = cart.Items
                .FirstOrDefault(i => i.ProductId == productId);

            int existingQuantity = cartItem?.Quantity ?? 0;

            if (quantity > product.StockQuantity - existingQuantity)
            {
                TempData["Error"] = "Not enough stock available.";
                return RedirectToAction("Details", "Products", new { id = productId });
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

            return RedirectToAction("Details", "Products", new { id = productId });
        }
    }
}
