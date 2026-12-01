using DapperVsEf.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DapperVsEf.Data;

/// <summary>Maps the schema created by the SQL scripts; EF never creates or migrates it.</summary>
public sealed class BenchDbContext(DbContextOptions<BenchDbContext> options) : DbContext(options)
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    /// <summary>Options shared by every EF variant: same connection string, no retries, no logging.</summary>
    public static DbContextOptions<BenchDbContext> CreateOptions(string connectionString) =>
        new DbContextOptionsBuilder<BenchDbContext>()
            .UseSqlServer(connectionString, sql => sql.UseCompatibilityLevel(160))
            .Options;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.ToTable("Customers", "dbo");
            entity.Property(c => c.Name).HasMaxLength(ColumnSizes.CustomerName).IsUnicode();
            entity.Property(c => c.Email).HasMaxLength(ColumnSizes.CustomerEmail).IsUnicode(false);
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products", "dbo");
            entity.Property(p => p.Name).HasMaxLength(ColumnSizes.ProductName).IsUnicode();
            entity.Property(p => p.Price).HasPrecision(ColumnSizes.MoneyPrecision, ColumnSizes.MoneyScale);
        });

        modelBuilder.Entity<Order>(entity =>
        {
            entity.ToTable("Orders", "dbo");
            entity.Property(o => o.CreatedAt).HasColumnType("datetime2(7)");
            entity.Property(o => o.Status).HasMaxLength(ColumnSizes.OrderStatus).IsUnicode(false);
            entity.HasOne<Customer>().WithMany().HasForeignKey(o => o.CustomerId);
            entity.HasMany(o => o.Items).WithOne().HasForeignKey(i => i.OrderId);
        });

        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.ToTable("OrderItems", "dbo");
            entity.Property(i => i.UnitPrice).HasPrecision(ColumnSizes.MoneyPrecision, ColumnSizes.MoneyScale);
            entity.HasOne<Product>().WithMany().HasForeignKey(i => i.ProductId);
        });
    }
}
