
using AIPoweredOnlineShop.Data;
using AIPoweredOnlineShop.Models;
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
                products = products.Where(p =>
                    EF.Functions.ILike(p.Name, $"%{search}%"));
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

            if (minPrice.HasValue && minPrice.Value >= 0)
            {
                products = products.Where(p =>
                    p.Price >= minPrice.Value);
            }

            if (maxPrice.HasValue && maxPrice.Value >= 0)
            {
                products = products.Where(p =>
                    p.Price <= maxPrice.Value);
            }

            products = sortOrder switch
            {
                "price_asc" => products.OrderBy(p => p.Price),
                "price_desc" => products.OrderByDescending(p => p.Price),
                _ => products.OrderBy(p => p.Id)
            };

            ViewBag.Categories = await _context.Categories
                .AsNoTracking()
                .ToListAsync();

            return View(await products.ToListAsync());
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
