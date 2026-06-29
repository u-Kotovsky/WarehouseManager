using Microsoft.EntityFrameworkCore;
using Warehouse.Domain.Entities;

namespace Warehouse.Data
{
    public class AppDbContext : DbContext
    {
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<WarehouseCell> Cells => Set<WarehouseCell>();
        public DbSet<Supply> Supplies => Set<Supply>();
        public DbSet<Sale> Sales => Set<Sale>();
        public DbSet<ProductMovement> Movements => Set<ProductMovement>();
        public DbSet<ReorderPoint> ReorderPoints => Set<ReorderPoint>();
        public DbSet<AutoOrder> AutoOrders => Set<AutoOrder>();

        public AppDbContext()
        {
        }

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
#if DEBUG
                // Debug: Use InMemory database for testing
                optionsBuilder.UseInMemoryDatabase("WarehouseDB_Debug");
#else
                // Release: Use SQL Server
                optionsBuilder.UseSqlServer(
                    @"Server=GK220-7;Database=warehouse2026;User Id=GK220-7\Студент;Trusted_Connection=true;TrustServerCertificate=True;",
                    sqlOptions =>
                    {
                        sqlOptions.EnableRetryOnFailure(
                            maxRetryCount: 3,
                            maxRetryDelay: TimeSpan.FromSeconds(10),
                            errorNumbersToAdd: null);
                    });
#endif
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            ConfigureUniqueIndexes(modelBuilder);
            ConfigureDecimalPrecision(modelBuilder);
            ConfigureRelationships(modelBuilder);
            ConfigurePerformanceIndexes(modelBuilder);
            ConfigureDefaultValues(modelBuilder);
            ConfigureReorderPoint(modelBuilder);
            ConfigureAutoOrder(modelBuilder);
        }

        private static void ConfigureUniqueIndexes(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Category>()
                .HasIndex(c => c.Name)
                .IsUnique();

            modelBuilder.Entity<Product>()
                .HasIndex(p => p.Article)
                .IsUnique();

            modelBuilder.Entity<Supply>()
                .HasIndex(s => s.SupplyNumber)
                .IsUnique();

            modelBuilder.Entity<Sale>()
                .HasIndex(s => s.SaleNumber)
                .IsUnique();

            modelBuilder.Entity<WarehouseCell>()
                .HasIndex(c => c.Code)
                .IsUnique();
        }

        private static void ConfigureDecimalPrecision(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ProductMovement>()
                .Property(m => m.UnitCost)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Supply>()
                .Property(s => s.TotalAmount)
                .HasColumnType("decimal(18,2)");

            modelBuilder.Entity<Sale>()
                .Property(s => s.TotalAmount)
                .HasColumnType("decimal(18,2)");
        }

        private static void ConfigureRelationships(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Product>()
                .HasOne(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();

            modelBuilder.Entity<ProductMovement>()
                .HasOne(m => m.Product)
                .WithMany(p => p.Movements)
                .HasForeignKey(m => m.ProductId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();

            modelBuilder.Entity<ProductMovement>()
                .HasOne(m => m.Cell)
                .WithMany(c => c.Movements)
                .HasForeignKey(m => m.CellId)
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();

            modelBuilder.Entity<ProductMovement>()
                .HasOne(m => m.Supply)
                .WithMany(s => s.Movements)
                .HasForeignKey(m => m.SupplyId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            modelBuilder.Entity<ProductMovement>()
                .HasOne(m => m.Sale)
                .WithMany(s => s.Movements)
                .HasForeignKey(m => m.SaleId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);
        }

        private static void ConfigurePerformanceIndexes(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ProductMovement>()
                .HasIndex(m => new { m.ProductId, m.CellId })
                .HasDatabaseName("IX_ProductMovements_ProductId_CellId");

            modelBuilder.Entity<ProductMovement>()
                .HasIndex(m => m.MovementDate)
                .HasDatabaseName("IX_ProductMovements_MovementDate");

            modelBuilder.Entity<ProductMovement>()
                .HasIndex(m => m.MovementType)
                .HasDatabaseName("IX_ProductMovements_MovementType");
        }

        private static void ConfigureDefaultValues(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Product>()
                .Property(p => p.UnitOfMeasure)
                .HasDefaultValue("шт");

            modelBuilder.Entity<Product>()
                .Property(p => p.ReorderLevel)
                .HasDefaultValue(10);

            modelBuilder.Entity<Supply>()
                .Property(s => s.Status)
                .HasDefaultValue("Created");

            modelBuilder.Entity<Sale>()
                .Property(s => s.Status)
                .HasDefaultValue("Created");
        }

        private static void ConfigureReorderPoint(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ReorderPoint>()
                .HasOne(r => r.Product)
                .WithMany()
                .HasForeignKey(r => r.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ReorderPoint>()
                .HasIndex(r => new { r.ProductId, r.IsActive })
                .HasDatabaseName("IX_ReorderPoints_ProductId_IsActive");

            modelBuilder.Entity<ReorderPoint>()
                .Property(r => r.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            modelBuilder.Entity<ReorderPoint>()
                .ToTable(t => t.HasCheckConstraint(
                    "CK_ReorderPoints_ThresholdQuantity",
                    "[ThresholdQuantity] >= 0"));

            modelBuilder.Entity<ReorderPoint>()
                .ToTable(t => t.HasCheckConstraint(
                    "CK_ReorderPoints_OrderQuantity",
                    "[OrderQuantity] > 0"));
        }

        private static void ConfigureAutoOrder(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AutoOrder>()
                .HasOne(a => a.Product)
                .WithMany()
                .HasForeignKey(a => a.ProductId)
                .OnDelete(DeleteBehavior.NoAction);

            modelBuilder.Entity<AutoOrder>()
                .HasOne(a => a.ReorderPoint)
                .WithMany()
                .HasForeignKey(a => a.ReorderPointId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<AutoOrder>()
                .HasOne(a => a.Supply)
                .WithMany()
                .HasForeignKey(a => a.SupplyId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<AutoOrder>()
                .Property(a => a.Status)
                .HasMaxLength(50);

            modelBuilder.Entity<AutoOrder>()
                .Property(a => a.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");

            modelBuilder.Entity<AutoOrder>()
                .ToTable(t => t.HasCheckConstraint(
                    "CK_AutoOrders_Status",
                    "[Status] IN ('Pending', 'Created', 'Failed', 'Cancelled')"));

            modelBuilder.Entity<AutoOrder>()
                .HasIndex(a => a.CreatedAt)
                .HasDatabaseName("IX_AutoOrders_CreatedAt");
        }

        public override void Dispose()
        {
            base.Dispose();
        }

        public override async ValueTask DisposeAsync()
        {
            await base.DisposeAsync();
        }
    }
}