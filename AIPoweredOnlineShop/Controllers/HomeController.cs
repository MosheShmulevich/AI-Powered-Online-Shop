using AIPoweredOnlineShop.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using TechZone.Data;

namespace AIPoweredOnlineShop.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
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
