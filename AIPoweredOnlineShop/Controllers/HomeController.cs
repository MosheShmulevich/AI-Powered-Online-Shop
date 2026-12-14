using AIPoweredOnlineShop.Models;
using AIPoweredOnlineShop.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using TechZone.Data;

namespace AIPoweredOnlineShop.Controllers
{
    public class HomeController : Controller
    {
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Index([FromServices] ApplicationDbContext db, CancellationToken cancellationToken)
        {
            var activeProductCount = await db.Products.CountAsync(p => p.IsActive, cancellationToken);
            return View(activeProductCount);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        [HttpGet]
        public IActionResult TestDatabase([FromServices] DatabaseConnection db)
        {
            using var connection = db.GetConnection();
            connection.Open();

            return Content("PostgreSQL connection successful!");
        }
    }
}
