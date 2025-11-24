using Microsoft.EntityFrameworkCore;

namespace DataAnalyticsPlatform.Data;

public class AnalyticsDbContext : DbContext
{
    public AnalyticsDbContext(DbContextOptions<AnalyticsDbContext> options) : base(options)
    {
    }

    // Database Tables
    public DbSet<Sale> Sales { get; set; }
    public DbSet<Customer> Customers { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<ProductCategory> ProductCategories { get; set; }
    public DbSet<AppUser> Users { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure relationships
        modelBuilder.Entity<Sale>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Amount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.SaleDate).HasDefaultValueSql("GETDATE()");

            entity.HasOne(d => d.Customer)
                  .WithMany(p => p.Sales)
                  .HasForeignKey(d => d.CustomerId);

            entity.HasOne(d => d.Product)
                  .WithMany(p => p.Sales)
                  .HasForeignKey(d => d.ProductId);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Price).HasColumnType("decimal(18,2)");

            entity.HasOne(d => d.Category)
                  .WithMany(p => p.Products)
                  .HasForeignKey(d => d.CategoryId);
        });

        // Seed sample data
        modelBuilder.Entity<ProductCategory>().HasData(
            new ProductCategory { Id = 1, CategoryName = "Electronics", Description = "Electronic devices and gadgets" },
            new ProductCategory { Id = 2, CategoryName = "Clothing", Description = "Apparel and fashion items" },
            new ProductCategory { Id = 3, CategoryName = "Books", Description = "Books and educational materials" },
            new ProductCategory { Id = 4, CategoryName = "Home & Garden", Description = "Home improvement and garden items" }
        );

        modelBuilder.Entity<Product>().HasData(
            new Product { Id = 1, ProductName = "Laptop", Price = 1200.00m, CategoryId = 1 },
            new Product { Id = 2, ProductName = "Smartphone", Price = 800.00m, CategoryId = 1 },
            new Product { Id = 3, ProductName = "T-Shirt", Price = 25.00m, CategoryId = 2 },
            new Product { Id = 4, ProductName = "Programming Book", Price = 45.00m, CategoryId = 3 },
            new Product { Id = 5, ProductName = "Garden Tools", Price = 150.00m, CategoryId = 4 }
        );

        modelBuilder.Entity<Customer>().HasData(
            new Customer { Id = 1, CustomerName = "John Doe", Email = "john@example.com", City = "New York" },
            new Customer { Id = 2, CustomerName = "Jane Smith", Email = "jane@example.com", City = "Los Angeles" },
            new Customer { Id = 3, CustomerName = "Bob Johnson", Email = "bob@example.com", City = "Chicago" },
            new Customer { Id = 4, CustomerName = "Alice Brown", Email = "alice@example.com", City = "Houston" }
        );
    }
}

// Entity Models
public class Sale
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public int ProductId { get; set; }
    public decimal Amount { get; set; }
    public int Quantity { get; set; } = 1;
    public DateTime SaleDate { get; set; } = DateTime.Now;

    // Navigation properties
    public virtual Customer Customer { get; set; } = null!;
    public virtual Product Product { get; set; } = null!;
}

public class Customer
{
    public int Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    // Navigation properties
    public virtual ICollection<Sale> Sales { get; set; } = new List<Sale>();
}

public class Product
{
    public int Id { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int CategoryId { get; set; }

    // Navigation properties
    public virtual ProductCategory Category { get; set; } = null!;
    public virtual ICollection<Sale> Sales { get; set; } = new List<Sale>();
}

public class ProductCategory
{
    public int Id { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }

    // Navigation properties
    public virtual ICollection<Product> Products { get; set; } = new List<Product>();
}