using Microsoft.EntityFrameworkCore;
using ECommerceAnon.Models;

namespace ECommerceAnon.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Category> Categories { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Cart> Carts { get; set; }
        public DbSet<CartItem> CartItems { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Category>(entity =>
            {
                entity.HasKey(e => e.CategoryId);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Description).HasMaxLength(500);
            });

            modelBuilder.Entity<Product>(entity =>
            {
                entity.HasKey(e => e.ProductId);
                entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Description).HasMaxLength(1000);
                entity.Property(e => e.Price).HasColumnType("decimal(18,2)");
                entity.Property(e => e.OriginalPrice).HasColumnType("decimal(18,2)");
                entity.Property(e => e.Rating).HasColumnType("decimal(3,2)");

                entity.HasOne(e => e.Category)
                    .WithMany(c => c.Products)
                    .HasForeignKey(e => e.CategoryId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<Cart>(entity =>
            {
                entity.HasKey(e => e.CartId);
                entity.Property(e => e.SessionId).IsRequired().HasMaxLength(100);
                entity.HasIndex(e => e.SessionId);
            });

            modelBuilder.Entity<CartItem>(entity =>
            {
                entity.HasKey(e => e.CartItemId);
                entity.Property(e => e.Price).HasColumnType("decimal(18,2)");

                entity.HasOne(e => e.Cart)
                    .WithMany(c => c.CartItems)
                    .HasForeignKey(e => e.CartId)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Product)
                    .WithMany(p => p.CartItems)
                    .HasForeignKey(e => e.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            SeedData(modelBuilder);
        }

        private void SeedData(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Category>().HasData(
                new Category { CategoryId = 1, Name = "Electronics", Description = "Electronic devices", ImageUrl = "/images/electronics.jpg" },
                new Category { CategoryId = 2, Name = "Men's Fashion", Description = "Men's clothing", ImageUrl = "/images/mens.jpg" },
                new Category { CategoryId = 3, Name = "Women's Fashion", Description = "Women's clothing", ImageUrl = "/images/womens.jpg" },
                new Category { CategoryId = 4, Name = "Perfume", Description = "Fragrances", ImageUrl = "/images/perfume.jpg" },
                new Category { CategoryId = 5, Name = "Cosmetics", Description = "Beauty products", ImageUrl = "/images/cosmetics.jpg" },
                new Category { CategoryId = 6, Name = "Clothes", Description = "General clothing", ImageUrl = "/images/clothes.jpg" },
                new Category { CategoryId = 7, Name = "Bags", Description = "Bags and accessories", ImageUrl = "/images/bags.jpg" },
                new Category { CategoryId = 8, Name = "Shoes", Description = "Footwear", ImageUrl = "/images/shoes.jpg" },
                new Category { CategoryId = 9, Name = "Watches", Description = "Timepieces", ImageUrl = "/images/watches.jpg" },
                new Category { CategoryId = 10, Name = "Jewellery", Description = "Jewelry", ImageUrl = "/images/jewellery.jpg" }
            );

            modelBuilder.Entity<Product>().HasData(
                new Product { ProductId = 1, Name = "Wireless Headphones", Description = "Premium noise-canceling wireless headphones", Price = 299.00m, OriginalPrice = 399.00m, Stock = 50, CategoryId = 1, IsFeatured = true, Rating = 4.5m, ReviewCount = 128, ImageUrl = "/images/products/headphones.jpg" },
                new Product { ProductId = 2, Name = "Smart Watch Pro", Description = "Advanced fitness tracking smartwatch", Price = 349.00m, Stock = 35, CategoryId = 9, IsBestSeller = true, Rating = 4.7m, ReviewCount = 256, ImageUrl = "/images/products/smartwatch.jpg" },
                new Product { ProductId = 3, Name = "Bluetooth Speaker", Description = "Portable waterproof speaker", Price = 89.00m, OriginalPrice = 129.00m, Stock = 75, CategoryId = 1, IsNewArrival = true, Rating = 4.3m, ReviewCount = 89, ImageUrl = "/images/products/speaker.jpg" },
                new Product { ProductId = 4, Name = "Formal Shirt", Description = "Premium cotton formal shirt", Price = 45.00m, Stock = 100, CategoryId = 2, Rating = 4.2m, ReviewCount = 45, ImageUrl = "/images/products/shirt.jpg" },
                new Product { ProductId = 5, Name = "Casual Jacket", Description = "Stylish casual jacket", Price = 120.00m, OriginalPrice = 180.00m, Stock = 40, CategoryId = 2, IsFeatured = true, Rating = 4.6m, ReviewCount = 78, ImageUrl = "/images/products/jacket.jpg" },
                new Product { ProductId = 6, Name = "Sports Shoes", Description = "Comfortable running shoes", Price = 85.00m, Stock = 60, CategoryId = 8, IsBestSeller = true, Rating = 4.8m, ReviewCount = 345, ImageUrl = "/images/products/sports-shoes.jpg" },
                new Product { ProductId = 7, Name = "Summer Dress", Description = "Light elegant dress", Price = 65.00m, OriginalPrice = 95.00m, Stock = 55, CategoryId = 3, IsNewArrival = true, Rating = 4.4m, ReviewCount = 67, ImageUrl = "/images/products/dress.jpg" },
                new Product { ProductId = 8, Name = "Designer Handbag", Description = "Premium leather handbag", Price = 199.00m, Stock = 25, CategoryId = 7, IsFeatured = true, Rating = 4.9m, ReviewCount = 145, ImageUrl = "/images/products/handbag.jpg" },
                new Product { ProductId = 9, Name = "High Heels", Description = "Elegant high heel shoes", Price = 110.00m, Stock = 45, CategoryId = 8, Rating = 4.5m, ReviewCount = 92, ImageUrl = "/images/products/heels.jpg" },
                new Product { ProductId = 10, Name = "Eau De Parfum", Description = "Luxury French perfume", Price = 145.00m, OriginalPrice = 195.00m, Stock = 30, CategoryId = 4, IsBestSeller = true, Rating = 4.8m, ReviewCount = 234, ImageUrl = "/images/products/perfume.jpg" },
                new Product { ProductId = 11, Name = "Lipstick Set", Description = "Premium lipstick collection", Price = 35.00m, Stock = 80, CategoryId = 5, IsNewArrival = true, Rating = 4.6m, ReviewCount = 156, ImageUrl = "/images/products/lipstick.jpg" },
                new Product { ProductId = 12, Name = "Face Cream", Description = "Anti-aging face cream", Price = 55.00m, Stock = 65, CategoryId = 5, Rating = 4.7m, ReviewCount = 187, ImageUrl = "/images/products/facecream.jpg" },
                new Product { ProductId = 13, Name = "Gold Necklace", Description = "18K gold plated necklace", Price = 230.00m, Stock = 15, CategoryId = 10, IsFeatured = true, Rating = 4.9m, ReviewCount = 98, ImageUrl = "/images/products/necklace.jpg" },
                new Product { ProductId = 14, Name = "Diamond Ring", Description = "Elegant diamond ring", Price = 499.00m, Stock = 10, CategoryId = 10, Rating = 5.0m, ReviewCount = 67, ImageUrl = "/images/products/ring.jpg" },
                new Product { ProductId = 15, Name = "Silver Bracelet", Description = "Sterling silver bracelet", Price = 75.00m, OriginalPrice = 99.00m, Stock = 40, CategoryId = 10, IsNewArrival = true, Rating = 4.6m, ReviewCount = 123, ImageUrl = "/images/products/bracelet.jpg" },
                new Product { ProductId = 16, Name = "Leather Wallet", Description = "Genuine leather wallet", Price = 45.00m, Stock = 90, CategoryId = 2, Rating = 4.4m, ReviewCount = 156, ImageUrl = "/images/products/wallet.jpg" },
                new Product { ProductId = 17, Name = "Sunglasses", Description = "UV protection sunglasses", Price = 95.00m, OriginalPrice = 135.00m, Stock = 55, CategoryId = 2, IsBestSeller = true, Rating = 4.7m, ReviewCount = 234, ImageUrl = "/images/products/sunglasses.jpg" },
                new Product { ProductId = 18, Name = "Backpack", Description = "Durable travel backpack", Price = 65.00m, Stock = 70, CategoryId = 7, Rating = 4.5m, ReviewCount = 189, ImageUrl = "/images/products/backpack.jpg" },
                new Product { ProductId = 19, Name = "Classic Watch", Description = "Luxury automatic watch", Price = 399.00m, Stock = 20, CategoryId = 9, IsFeatured = true, Rating = 4.8m, ReviewCount = 145, ImageUrl = "/images/products/watch.jpg" },
                new Product { ProductId = 20, Name = "Running Shorts", Description = "Breathable athletic shorts", Price = 35.00m, Stock = 85, CategoryId = 6, IsNewArrival = true, Rating = 4.3m, ReviewCount = 78, ImageUrl = "/images/products/shorts.jpg" }
            );
        }
    }
}
