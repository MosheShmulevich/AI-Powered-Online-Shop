using AIPoweredOnlineShop.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using AIPoweredOnlineShop.Models;

namespace AIPoweredOnlineShop.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext(options)
    {
        public DbSet<Product> Products { get; set; }
        public DbSet<Category> Categories { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Laptops" },
                new Category { Id = 2, Name = "Smartphones" },
                new Category { Id = 3, Name = "Headphones" },
                new Category { Id = 4, Name = "Monitors" }
            );
        }
    }


}
