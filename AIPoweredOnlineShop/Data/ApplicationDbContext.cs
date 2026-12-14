using AIPoweredOnlineShop.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;


namespace AIPoweredOnlineShop.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
    {
        public DbSet<Product> Products { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Cart> Carts { get; set; }
        public DbSet<CartItem> CartItems { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Product>().Property(p => p.IsRemoved)
                .HasDefaultValue(false).IsConcurrencyToken();
            modelBuilder.Entity<Product>().ToTable("Products", table =>
                table.HasCheckConstraint("CK_Products_RemovedInactive", "NOT (\"IsRemoved\" AND \"IsActive\")"));

            modelBuilder.Entity<Product>().Property(p => p.DiscountPercentage).HasPrecision(5, 2);
            modelBuilder.Entity<Product>().ToTable("Products", table =>
                table.HasCheckConstraint("CK_Products_Discount", """
                    ("DiscountPercentage" IS NULL AND "DiscountStartDate" IS NULL AND "DiscountEndDate" IS NULL)
                    OR ("DiscountPercentage" IS NOT NULL AND "DiscountPercentage" BETWEEN 1 AND 99
                        AND "DiscountStartDate" IS NOT NULL AND "DiscountEndDate" IS NOT NULL
                        AND ("DiscountEndDate" - "DiscountStartDate") BETWEEN 0 AND 6)
                    """));

            modelBuilder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Laptops" },
                new Category { Id = 2, Name = "Smartphones" },
                new Category { Id = 3, Name = "Headphones" },
                new Category { Id = 4, Name = "Monitors" }
            );
        }
    }


}
