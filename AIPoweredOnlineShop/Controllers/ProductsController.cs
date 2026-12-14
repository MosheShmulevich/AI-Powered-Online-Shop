
using AIPoweredOnlineShop.Data;
using AIPoweredOnlineShop.Models;
using AIPoweredOnlineShop.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AIPoweredOnlineShop.Controllers
{
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProductsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(
            string? search,
            int? categoryId,
            string? sortOrder,
            bool inStockOnly = false,
            bool onSaleOnly = false,
            decimal? minPrice = null,
            decimal? maxPrice = null)
        {
            var products = _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Where(p => p.IsActive)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var pattern = $"%{search}%";
                products = products.Where(p =>
                    EF.Functions.ILike(p.Name, pattern) ||
                    EF.Functions.ILike(p.Description, pattern) ||
                    EF.Functions.ILike(p.Specifications, pattern) ||
                    EF.Functions.ILike(p.Category.Name, pattern));
            }

            if (categoryId.HasValue)
            {
                products = products.Where(p =>
                    p.CategoryId == categoryId.Value);
            }

            if (inStockOnly)
            {
                products = products.Where(p =>
                    p.StockQuantity > 0);
            }

            var day = DiscountPricing.Today;
            ViewBag.PricingDay = day;
            ViewBag.OnSaleOnly = onSaleOnly;
            if (onSaleOnly)
                products = products.Where(p => p.DiscountPercentage != null &&
                    p.DiscountStartDate <= day && p.DiscountEndDate >= day);

            var priced = DiscountPricing.WithPrices(products, day);
            if (minPrice.HasValue && minPrice.Value >= 0)
            {
                priced = priced.Where(p =>
                    p.Price >= minPrice.Value);
            }

            if (maxPrice.HasValue && maxPrice.Value >= 0)
            {
                priced = priced.Where(p =>
                    p.Price <= maxPrice.Value);
            }

            priced = sortOrder switch
            {
                // Checkout persists orders only on successful payment. Status tracks fulfillment.
                "popular" => priced.OrderByDescending(p => _context.OrderItems
                    .Where(i => i.ProductId == p.Product.Id && !string.IsNullOrWhiteSpace(i.Order.CheckoutToken))
                    .Sum(i => (long?)i.Quantity) ?? 0L)
                    .ThenBy(p => p.Product.Id),
                "price_asc" => priced.OrderBy(p => p.Price),
                "price_desc" => priced.OrderByDescending(p => p.Price),
                _ => priced.OrderBy(p => p.Product.Id)
            };

            ViewBag.Categories = await _context.Categories
                .AsNoTracking()
                .ToListAsync();

            return View(await priced.Select(p => p.Product).ToListAsync());
        }

        public async Task<IActionResult> Details(int id)
        {
            var product = await _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p =>
                    p.Id == id && p.IsActive);

            if (product == null)
                return NotFound();

            return View(product);
        }
    }
}
