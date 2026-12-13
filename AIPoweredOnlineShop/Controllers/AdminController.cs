
using AIPoweredOnlineShop.Data;
using AIPoweredOnlineShop.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace AIPoweredOnlineShop.Controllers
{
    [Authorize(Roles = "Administrator")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            return View();
        }

        private IQueryable<AdminCustomerViewModel> CustomerSummaries()
        {
            // Exclude administrators without requiring a Customer role assignment.
            var administratorIds = from membership in _context.UserRoles
                                   join role in _context.Roles on membership.RoleId equals role.Id
                                   where role.NormalizedName == "ADMINISTRATOR"
                                   select membership.UserId;

            return _context.Users.AsNoTracking()
                .Where(user => !administratorIds.Contains(user.Id))
                .Select(user => new AdminCustomerViewModel
                {
                    Id = user.Id,
                    Email = user.Email,
                    UserName = user.UserName,
                    EmailConfirmed = user.EmailConfirmed,
                    OrderCount = _context.Orders.Count(order => order.UserId == user.Id)
                });
        }

        [HttpGet]
        public async Task<IActionResult> Customers()
        {
            var customers = await CustomerSummaries()
                .OrderBy(customer => customer.Email)
                .ThenBy(customer => customer.UserName)
                .ToListAsync();
            return View(customers);
        }

        [HttpGet]
        public async Task<IActionResult> CustomerOrders(string? id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return NotFound();

            var customer = await CustomerSummaries().SingleOrDefaultAsync(c => c.Id == id);
            if (customer == null)
                return NotFound();

            customer.Orders = await _context.Orders.AsNoTracking()
                .Where(order => order.UserId == id)
                .OrderByDescending(order => order.OrderDate)
                .ThenByDescending(order => order.Id)
                .Select(order => new AdminOrderViewModel
                {
                    Id = order.Id,
                    OrderDate = order.OrderDate,
                    TotalAmount = order.TotalAmount,
                    Status = order.Status
                })
                .ToListAsync();
            return View(customer);
        }

        // xmin changes on every PostgreSQL row update, even if the status changes back.
        private IQueryable<AdminOrderViewModel> OrderSummaries() =>
            _context.Database.SqlQueryRaw<AdminOrderViewModel>("""
                SELECT o."Id", o."OrderDate", o."TotalAmount", o."Status",
                       o.xmin::text AS "Version", u."Email", u."UserName"
                FROM "Orders" AS o
                LEFT JOIN "AspNetUsers" AS u ON u."Id" = o."UserId"
                """);

        [HttpGet]
        public async Task<IActionResult> Orders()
        {
            var orders = await OrderSummaries()
                .OrderByDescending(o => o.OrderDate)
                .ThenByDescending(o => o.Id)
                .ToListAsync();
            return View(orders);
        }

        [HttpGet]
        public async Task<IActionResult> OrderDetails(int id)
        {
            var order = await OrderSummaries().SingleOrDefaultAsync(o => o.Id == id);
            if (order == null)
                return NotFound();

            order.Items = await _context.OrderItems.AsNoTracking()
                .Where(i => i.OrderId == id)
                .Include(i => i.Product)
                .OrderBy(i => i.Id)
                .ToListAsync();
            return View(order);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateOrderStatus(int id, string? status, string? version)
        {
            if (!ModelState.IsValid || status == null ||
                !AdminOrderViewModel.Statuses.Contains(status, StringComparer.Ordinal) ||
                !uint.TryParse(version, out _))
                return BadRequest("Invalid order status or version.");

            // Check the version and change only the status in one atomic statement.
            int updated = await _context.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE "Orders" SET "Status" = {status}
                WHERE "Id" = {id} AND xmin::text = {version}
                """);
            if (updated == 0)
            {
                if (!await _context.Orders.AnyAsync(o => o.Id == id))
                    return NotFound();

                TempData["AdminError"] = "This order changed since you opened it. Review the current status before saving again.";
            }
            else
            {
                TempData["AdminSuccess"] = "Order status updated.";
            }

            return RedirectToAction(nameof(OrderDetails), new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Categories()
        {
            var categories = await _context.Categories.AsNoTracking()
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.ProductCounts = await _context.Products
                .GroupBy(p => p.CategoryId)
                .Select(group => new { Id = group.Key, Count = group.Count() })
                .ToDictionaryAsync(row => row.Id, row => row.Count);

            return View(categories);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> CreateCategory(string? name)
            => SaveCategory(null, name);

        [HttpGet]
        public async Task<IActionResult> EditCategory(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null)
                return NotFound();

            return View(category);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> EditCategory(int id, string? name)
            => SaveCategory(id, name);

        private async Task<IActionResult> SaveCategory(int? id, string? name)
        {
            name = name?.Trim();
            if (string.IsNullOrEmpty(name) || name.Contains('\0'))
                return CategoryError(id, "Enter a valid category name.");

            // Serialize category writes so concurrent requests cannot both pass the duplicate check.
            await using var transaction = await _context.Database.BeginTransactionAsync();
            await _context.Database.ExecuteSqlRawAsync(
                "LOCK TABLE \"Categories\" IN SHARE ROW EXCLUSIVE MODE");

            if (await _context.Categories.AnyAsync(c =>
                c.Id != id && c.Name.Trim().ToLower() == name.ToLower()))
                return CategoryError(id, "A category with that name already exists.");

            if (id.HasValue)
            {
                var category = await _context.Categories.FindAsync(id.Value);
                if (category == null)
                    return NotFound();

                category.Name = name;
            }
            else
            {
                _context.Categories.Add(new Category { Name = name });
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["AdminSuccess"] = id.HasValue
                ? "Category updated successfully!"
                : "Category created successfully!";
            return RedirectToAction(nameof(Categories));
        }

        private IActionResult CategoryError(int? id, string message)
        {
            TempData["AdminError"] = message;
            return id.HasValue
                ? RedirectToAction(nameof(EditCategory), new { id })
                : RedirectToAction(nameof(Categories));
        }

        [HttpGet]
        public async Task<IActionResult> Discounts()
        {
            return View(await _context.Products.AsNoTracking().OrderBy(p => p.Name).ToListAsync());
        }

        [HttpGet]
        public async Task<IActionResult> EditDiscount(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();
            return View(new DiscountViewModel
            {
                ProductName = product.Name,
                Percentage = product.DiscountPercentage,
                Start = product.DiscountStartDate,
                End = product.DiscountEndDate
            });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> EditDiscount(int id, DiscountViewModel input)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();
            if (!ModelState.IsValid)
            {
                input.ProductName = product.Name;
                return View(input);
            }

            product.DiscountPercentage = input.Percentage;
            product.DiscountStartDate = input.Start;
            product.DiscountEndDate = input.End;
            await _context.SaveChangesAsync();
            TempData["AdminSuccess"] = "Discount saved.";
            return RedirectToAction(nameof(Discounts));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveDiscount(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null) return NotFound();
            product.DiscountPercentage = null;
            product.DiscountStartDate = null;
            product.DiscountEndDate = null;
            await _context.SaveChangesAsync();
            TempData["AdminSuccess"] = "Discount removed.";
            return RedirectToAction(nameof(Discounts));
        }

        public async Task<IActionResult> Products()
        {
            var products = await _context.Products
                .Include(p => p.Category)
                .OrderBy(p => p.Id)
                .ToListAsync();

            return View(products);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadCategories();
            return View(new Product());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Name,Description,Price,StockQuantity,Specifications,ImageUrl,CategoryId,IsActive")] Product product)
        {
            ModelState.Remove(nameof(Product.Category));

            if (product.Price < 0)
                ModelState.AddModelError(
                    nameof(Product.Price),
                    "Price cannot be negative.");

            if (product.StockQuantity < 0)
                ModelState.AddModelError(
                    nameof(Product.StockQuantity),
                    "Stock cannot be negative.");

            bool categoryExists = await _context.Categories
                .AnyAsync(c => c.Id == product.CategoryId);

            if (!categoryExists)
                ModelState.AddModelError(
                    nameof(Product.CategoryId),
                    "Please select a valid category.");

            if (!ModelState.IsValid)
            {
                await LoadCategories();
                return View(product);
            }

            product.Id = 0;

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            TempData["AdminSuccess"] =
                "Product created successfully!";

            return RedirectToAction(nameof(Products));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _context.Products.FindAsync(id);

            if (product == null)
                return NotFound();

            await LoadCategories();
            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Product input)
        {
            if (id != input.Id)
                return BadRequest();

            ModelState.Remove(nameof(Product.Category));

            if (input.Price < 0)
                ModelState.AddModelError(
                    nameof(Product.Price),
                    "Price cannot be negative.");

            if (input.StockQuantity < 0)
                ModelState.AddModelError(
                    nameof(Product.StockQuantity),
                    "Stock cannot be negative.");

            bool categoryExists = await _context.Categories
                .AnyAsync(c => c.Id == input.CategoryId);

            if (!categoryExists)
                ModelState.AddModelError(
                    nameof(Product.CategoryId),
                    "Please select a valid category.");

            if (!ModelState.IsValid)
            {
                await LoadCategories();
                return View(input);
            }

            var product = await _context.Products.FindAsync(id);

            if (product == null)
                return NotFound();

            product.Name = input.Name;
            product.Description = input.Description;
            product.Price = input.Price;
            product.StockQuantity = input.StockQuantity;
            product.Specifications = input.Specifications;
            product.ImageUrl = input.ImageUrl;
            product.CategoryId = input.CategoryId;

            await _context.SaveChangesAsync();

            TempData["AdminSuccess"] =
                "Product updated successfully!";

            return RedirectToAction(nameof(Products));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Hide(int id)
        {
            var product = await _context.Products.FindAsync(id);

            if (product == null)
                return NotFound();

            product.IsActive = false;

            await _context.SaveChangesAsync();

            TempData["AdminSuccess"] =
                "Product hidden successfully!";

            return RedirectToAction(nameof(Products));
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(int id)
        {
            var product = await _context.Products.FindAsync(id);

            if (product == null)
                return NotFound();

            product.IsActive = true;
            await _context.SaveChangesAsync();

            TempData["AdminSuccess"] = "Product restored successfully!";
            return RedirectToAction(nameof(Products));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restock(int id, int quantity)
        {
            if (quantity <= 0)
            {
                TempData["AdminError"] = "Quantity must be greater than zero.";
                return RedirectToAction(nameof(Products));
            }

            var product = await _context.Products.FindAsync(id);

            if (product == null)
                return NotFound();

            if (quantity > int.MaxValue - product.StockQuantity)
            {
                TempData["AdminError"] = "Stock quantity is too large.";
                return RedirectToAction(nameof(Products));
            }

            product.StockQuantity += quantity;
            await _context.SaveChangesAsync();

            TempData["AdminSuccess"] = "Stock updated successfully!";
            return RedirectToAction(nameof(Products));
        }



        private async Task LoadCategories()
        {
            var categories = await _context.Categories
                .OrderBy(c => c.Name)
                .ToListAsync();

            ViewBag.Categories = new SelectList(
                categories, "Id", "Name");
        }
    }
}
