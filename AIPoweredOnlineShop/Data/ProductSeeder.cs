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
                },
                    new Product
                    {
                        Name = "Apple iPhone 16",
                        Description = "Apple smartphone with advanced camera",
                        Price = 3499.90m,
                        StockQuantity = 15,
                        Specifications = "128GB, 6.1-inch OLED, A18 chip",
                        ImageUrl = "/images/iphone-16.jpg",
                        CategoryId = 2
                    },
                    new Product
                    {
                        Name = "Samsung Galaxy S25",
                        Description = "Flagship Samsung smartphone",
                        Price = 3299.90m,
                        StockQuantity = 12,
                        Specifications = "256GB, 12GB RAM, AMOLED 120Hz",
                        ImageUrl = "/images/galaxy-s25.jpg",
                        CategoryId = 2
                    },
                    new Product
                    {
                        Name = "Google Pixel 9",
                        Description = "Google smartphone with AI camera features",
                        Price = 2899.90m,
                        StockQuantity = 10,
                        Specifications = "128GB, 12GB RAM, Tensor G4",
                        ImageUrl = "/images/pixel-9.jpg",
                        CategoryId = 2
                    },
                    new Product
                    {
                        Name = "Samsung Galaxy A56",
                        Description = "Affordable Samsung mid-range smartphone",
                        Price = 1699.90m,
                        StockQuantity = 20,
                        Specifications = "256GB, 8GB RAM, 6.7-inch AMOLED",
                        ImageUrl = "/images/galaxy-a56.jpg",
                        CategoryId = 2
                    },
                    new Product
                    {
                        Name = "Xiaomi 15",
                        Description = "High-performance Xiaomi flagship smartphone",
                        Price = 2999.90m,
                        StockQuantity = 11,
                        Specifications = "256GB, 12GB RAM, Snapdragon 8 Elite",
                        ImageUrl = "/images/xiaomi-15.jpg",
                        CategoryId = 2
                    },
                    new Product
                    {
                        Name = "OnePlus 13",
                        Description = "Premium flagship smartphone",
                        Price = 3499.90m,
                        StockQuantity = 10,
                        Specifications = "256GB, 12GB RAM, Snapdragon 8 Elite",
                        ImageUrl = "/images/oneplus-13.jpg",
                        CategoryId = 2
                    },
                    new Product
                    {
                        Name = "Sony WH-1000XM5",
                        Description = "Premium wireless noise-cancelling headphones",
                        Price = 1299.90m,
                        StockQuantity = 15,
                        Specifications = "Wireless, ANC, 30-hour battery life",
                        ImageUrl = "/images/sony-wh1000xm5.jpg",
                        CategoryId = 3
                    },
                    new Product
                    {
                        Name = "Apple AirPods Pro 2",
                        Description = "Premium wireless earbuds with active noise cancellation",
                        Price = 899.90m,
                        StockQuantity = 20,
                        Specifications = "ANC, USB-C charging, MagSafe case",
                        ImageUrl = "/images/airpods-pro-2.jpg",
                        CategoryId = 3
                    },
                    new Product
                    {
                        Name = "Bose QuietComfort Ultra",
                        Description = "Premium over-ear wireless headphones",
                        Price = 1499.90m,
                        StockQuantity = 10,
                        Specifications = "ANC, Bluetooth, Immersive Audio",
                        ImageUrl = "/images/bose-qc-ultra.jpg",
                        CategoryId = 3
                    },
                    new Product
                    {
                        Name = "Samsung Galaxy Buds3 Pro",
                        Description = "Samsung wireless earbuds with premium sound",
                        Price = 699.90m,
                        StockQuantity = 18,
                        Specifications = "ANC, Bluetooth, 24-bit Hi-Fi audio",
                        ImageUrl = "/images/galaxy-buds3-pro.jpg",
                        CategoryId = 3
                    },
                    new Product
                    {
                        Name = "Sennheiser Momentum 4",
                        Description = "Premium wireless headphones with long battery life",
                        Price = 1199.90m,
                        StockQuantity = 12,
                        Specifications = "ANC, Bluetooth, 60-hour battery life",
                        ImageUrl = "/images/sennheiser-momentum4.jpg",
                        CategoryId = 3
                    },
                    new Product
                    {
                        Name = "JBL Tune 770NC",
                        Description = "Affordable wireless noise-cancelling headphones",
                        Price = 399.90m,
                        StockQuantity = 25,
                        Specifications = "ANC, Bluetooth 5.3, 70-hour battery life",
                        ImageUrl = "/images/jbl-tune770nc.jpg",
                        CategoryId = 3
                    },
                    new Product
                    {
                        Name = "Dell UltraSharp U2723QE",
                        Description = "Premium 27-inch 4K professional monitor",
                        Price = 2499.90m,
                        StockQuantity = 10,
                        Specifications = "27-inch, 4K UHD, IPS Black, USB-C Hub",
                        ImageUrl = "/images/dell-u2723qe.jpg",
                        CategoryId = 4
                    },
                    new Product
                    {
                        Name = "LG UltraGear 27GR95QE",
                        Description = "High-performance OLED gaming monitor",
                        Price = 2999.90m,
                        StockQuantity = 8,
                        Specifications = "27-inch, QHD OLED, 240Hz, 0.03ms",
                        ImageUrl = "/images/lg-27gr95qe.jpg",
                        CategoryId = 4
                    },
                    new Product
                    {
                        Name = "Samsung Odyssey G7",
                        Description = "Curved gaming monitor",
                        Price = 2199.90m,
                        StockQuantity = 12,
                        Specifications = "32-inch, QHD, 240Hz, 1000R Curved",
                        ImageUrl = "/images/samsung-odyssey-g7.jpg",
                        CategoryId = 4
                    },
                    new Product
                    {
                        Name = "ASUS ProArt PA279CRV",
                        Description = "Professional monitor for creators",
                        Price = 2399.90m,
                        StockQuantity = 9,
                        Specifications = "27-inch, 4K UHD, IPS, 99% DCI-P3",
                        ImageUrl = "/images/asus-proart-pa279crv.jpg",
                        CategoryId = 4
                    },
                    new Product
                    {
                        Name = "BenQ MOBIUZ EX2710Q",
                        Description = "Gaming monitor with immersive visuals",
                        Price = 1399.90m,
                        StockQuantity = 14,
                        Specifications = "27-inch, QHD, 165Hz, IPS, HDRi",
                        ImageUrl = "/images/benq-ex2710q.jpg",
                        CategoryId = 4
                    },
                    new Product
                    {
                        Name = "AOC 24G2SP",
                        Description = "Affordable high-refresh-rate gaming monitor",
                        Price = 799.90m,
                        StockQuantity = 20,
                        Specifications = "24-inch, Full HD, 165Hz, IPS",
                        ImageUrl = "/images/aoc-24g2sp.jpg",
                        CategoryId = 4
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
