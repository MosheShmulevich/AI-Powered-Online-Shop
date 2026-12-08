
using AIPoweredOnlineShop.Data;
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
                .Include(p => p.Category)
                .AsQueryable();

            // Search by product name
            if (!string.IsNullOrWhiteSpace(search))
            {
                products = products.Where(p =>
                    EF.Functions.ILike(p.Name, $"%{search}%"));
            }

            // Filter by category
            if (categoryId.HasValue)
            {
                products = products.Where(p =>
                    p.CategoryId == categoryId.Value);
            }

            // Filter by stock availability
            if (inStockOnly)
            {
                products = products.Where(p => p.StockQuantity > 0);
            }

            // Filter by minimum price
            if (minPrice.HasValue && minPrice.Value >= 0)
            {
                products = products.Where(p => p.Price >= minPrice.Value);
            }

            // Filter by maximum price
            if (maxPrice.HasValue && maxPrice.Value >= 0)
            {
                products = products.Where(p => p.Price <= maxPrice.Value);
            }

            // Sort products
            products = sortOrder switch
            {
                "price_asc" => products.OrderBy(p => p.Price),
                "price_desc" => products.OrderByDescending(p => p.Price),
                _ => products.OrderBy(p => p.Id)
            };

            ViewBag.Categories = await _context.Categories.ToListAsync();

            return View(await products.ToListAsync());
        }

        public async Task<IActionResult> Details(int id)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }
    }
}
