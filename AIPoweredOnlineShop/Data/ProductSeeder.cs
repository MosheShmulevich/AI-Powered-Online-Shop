using AIPoweredOnlineShop.Models;
using Microsoft.EntityFrameworkCore;
namespace AIPoweredOnlineShop.Data
{
    public class ProductSeeder
    {
        public static async Task SeedAsync(ApplicationDbContext context)
        {
           
            context.Products.AddRange(new Product
            {
                Name = "Dell XPS 13",
                Description = "Premium lightweight laptop",
                Price = 4999.90m,
                StockQuantity = 10,
                Specifications = "Intel Core Ultra 7, 16GB RAM, 512GB SSD",
                ImageUrl = "/images/dell-xps-13.jpg",
                CategoryId = 1
                },
                new Product
                {
                    Name = "Apple MacBook Air 13 M4",
                    Description = "Lightweight Apple laptop",
                    Price = 4499.90m,
                    StockQuantity = 12,
                    Specifications = "Apple M4, 16GB RAM, 256GB SSD",
                    ImageUrl = "/images/macbook-air-m4.jpg",
                    CategoryId = 1
                                },
                new Product
                {
                    Name = "ASUS ROG Zephyrus G14",
                    Description = "High-performance gaming laptop",
                    Price = 7999.90m,
                    StockQuantity = 6,
                    Specifications = "AMD Ryzen 9, 32GB RAM, 1TB SSD, RTX 4070",
                    ImageUrl = "/images/asus-rog-g14.jpg",
                    CategoryId = 1
                },
                new Product
                {
                    Name = "HP Pavilion 15",
                    Description = "Everyday laptop for work and study",
                    Price = 2999.90m,
                    StockQuantity = 15,
                    Specifications = "Intel Core i5, 16GB RAM, 512GB SSD",
                    ImageUrl = "/images/hp-pavilion-15.jpg",
                    CategoryId = 1
                },
                new Product
                {
                    Name = "Lenovo IdeaPad Slim 5",
                    Description = "Affordable laptop for students",
                    Price = 3299.90m,
                    StockQuantity = 14,
                    Specifications = "AMD Ryzen 7, 16GB RAM, 512GB SSD",
                    ImageUrl = "/images/lenovo-ideapad-slim5.jpg",
                    CategoryId = 1
                },
                new Product
                {
                    Name = "Acer Swift Go 14",
                    Description = "Lightweight laptop for everyday productivity",
                    Price = 3799.90m,
                    StockQuantity = 9,
                    Specifications = "Intel Core Ultra 5, 16GB RAM, 512GB SSD",
                    ImageUrl = "/images/acer-swift-go14.jpg",
                    CategoryId = 1
                },
                new Product
                {
                    Name = "Lenovo ThinkPad X1 Carbon",
                    Description = "Premium business laptop",
                    Price = 6499.90m,
                    StockQuantity = 8,
                    Specifications = "Intel Core Ultra 7, 32GB RAM, 1TB SSD",
                    ImageUrl = "/images/thinkpad-x1.jpg",
                    CategoryId = 1
                });

                    foreach (var entry in context.ChangeTracker.Entries<Product>()
                        .Where(e => e.State == EntityState.Added).ToList())
                    {
                        if (await context.Products.AnyAsync(p => p.Name == entry.Entity.Name))
                        {
                            entry.State = EntityState.Detached;
                        }
                    }
            await context.SaveChangesAsync();
        }
    }
}
