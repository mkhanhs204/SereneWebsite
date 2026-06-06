using Microsoft.EntityFrameworkCore;
using BusinessObjects.Models;
using BusinessObjects.Enums;
using System.Threading;

namespace DataAccessObjects
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // ==========================================
        // EXISTING DbSets
        // ==========================================
        public DbSet<User> Users { get; set; }
        public DbSet<Address> Addresses { get; set; }
        public DbSet<UserBodyMeasurement> UserBodyMeasurements { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<ProductImage> ProductImages { get; set; }
        public DbSet<ProductVariant> ProductVariants { get; set; }
        public DbSet<Cart> Carts { get; set; }
        public DbSet<CartItem> CartItems { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderDetail> OrderDetails { get; set; }
        public DbSet<OrderStatusHistory> OrderStatusHistories { get; set; }
        public DbSet<InventoryLog> InventoryLogs { get; set; }
        public DbSet<PaymentTransaction> PaymentTransactions { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<TryOnResult> TryOnResults { get; set; }
        public DbSet<ProductFitProfile> ProductFitProfiles { get; set; }
        public DbSet<ProductSizeMeasurement> ProductSizeMeasurements { get; set; }
        public DbSet<UserFitPreference> UserFitPreferences { get; set; }
        public DbSet<FitRecommendationResult> FitRecommendationResults { get; set; }
        public DbSet<FittingRoomSession> FittingRoomSessions { get; set; }
        public DbSet<FitFeedback> FitFeedbacks { get; set; }
        public DbSet<AiAdvisorConversation> AiAdvisorConversations { get; set; }
        public DbSet<AiAdvisorMessage> AiAdvisorMessages { get; set; }
        public DbSet<Product3DAsset> Product3DAssets { get; set; }
        public DbSet<TryOn3DAsset> TryOn3DAssets { get; set; }
        public DbSet<Coupon> Coupons { get; set; }
        public DbSet<CouponUsage> CouponUsages { get; set; }
        public DbSet<RefreshToken> RefreshTokens { get; set; }
        public DbSet<EmailVerificationToken> EmailVerificationTokens { get; set; }
        public DbSet<PasswordResetToken> PasswordResetTokens { get; set; }
        // ==========================================
        // (Unused entities removed for simplicity)
        // ==========================================

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ==========================================
            // USER CONFIGURATION
            // ==========================================
            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("Users");
                entity.HasKey(u => u.UserId);

                entity.HasIndex(u => u.Email).IsUnique();
                entity.HasIndex(u => u.Phone).IsUnique().HasFilter("[Phone] IS NOT NULL");
                entity.HasIndex(u => u.GoogleId).IsUnique().HasFilter("[GoogleId] IS NOT NULL");
                entity.HasIndex(u => new { u.Role, u.CreatedAt });

                entity.Property(u => u.Email).IsRequired().HasMaxLength(100);
                entity.Property(u => u.Password).IsRequired().HasMaxLength(255);
                entity.Property(u => u.FullName).IsRequired().HasMaxLength(100);
                entity.Property(u => u.Phone).HasMaxLength(15);
                entity.Property(u => u.AvatarUrl).HasMaxLength(500);
                entity.Property(u => u.GoogleId).HasMaxLength(200);
                entity.Property(u => u.IsEmailVerified).HasDefaultValue(false);
                entity.Property(u => u.SecurityStamp)
                      .IsRequired()
                      .HasMaxLength(64)
                      .HasDefaultValueSql("REPLACE(CONVERT(nvarchar(36), NEWID()), '-', '')");
                entity.Property(u => u.Role).HasConversion<int>().HasDefaultValue(UserRole.Customer).HasSentinel((UserRole)0);
                entity.Property(u => u.Gender).HasConversion<int?>();
                entity.Property(u => u.IsActive).HasDefaultValue(true);
                entity.Property(u => u.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                // Global query filter for soft delete
                entity.HasQueryFilter(u => !u.IsDeleted);
            });

            // ==========================================
            // ADDRESS CONFIGURATION
            // ==========================================
            modelBuilder.Entity<Address>(entity =>
            {
                entity.ToTable("Addresses");
                entity.HasKey(a => a.AddressId);

                entity.Property(a => a.ReceiverName).IsRequired().HasMaxLength(100);
                entity.Property(a => a.Phone).IsRequired().HasMaxLength(15);
                entity.Property(a => a.Province).IsRequired().HasMaxLength(100);
                entity.Property(a => a.District).IsRequired().HasMaxLength(100);
                entity.Property(a => a.Ward).IsRequired().HasMaxLength(100);
                entity.Property(a => a.DetailAddress).IsRequired().HasMaxLength(500);
                entity.Property(a => a.IsDefault).HasDefaultValue(false);
                entity.Property(a => a.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(a => a.User)
                      .WithMany(u => u.Addresses)
                      .HasForeignKey(a => a.UserId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasQueryFilter(a => !a.IsDeleted);
            });

            // ==========================================
            // USER BODY MEASUREMENT CONFIGURATION
            // ==========================================
            modelBuilder.Entity<UserBodyMeasurement>(entity =>
            {
                entity.ToTable("UserBodyMeasurements");
                entity.HasKey(m => m.MeasurementId);

                entity.Property(m => m.Height).HasColumnType("decimal(5,1)");
                entity.Property(m => m.Weight).HasColumnType("decimal(5,1)");
                entity.Property(m => m.Chest).HasColumnType("decimal(5,1)");
                entity.Property(m => m.Waist).HasColumnType("decimal(5,1)");
                entity.Property(m => m.Hip).HasColumnType("decimal(5,1)");
                entity.Property(m => m.SuggestedSize).HasMaxLength(10);
                entity.Property(m => m.Gender).HasConversion<int>();
                entity.Property(m => m.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");

                // One-to-one relationship with User
                entity.HasOne(m => m.User)
                      .WithOne(u => u.BodyMeasurement)
                      .HasForeignKey<UserBodyMeasurement>(m => m.UserId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(m => m.UserId).IsUnique();

                entity.HasQueryFilter(m => !m.User.IsDeleted);
            });

            // ==========================================
            // CATEGORY CONFIGURATION
            // ==========================================
            modelBuilder.Entity<Category>(entity =>
            {
                entity.ToTable("Categories");
                entity.HasKey(c => c.CategoryId);

                entity.Property(c => c.CategoryName).IsRequired().HasMaxLength(100);
                entity.Property(c => c.Description).HasMaxLength(500);
                entity.Property(c => c.ImageUrl).HasMaxLength(500);
                entity.Property(c => c.IsActive).HasDefaultValue(true);
                entity.Property(c => c.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                // Self-referencing for hierarchical categories
                entity.HasOne(c => c.ParentCategory)
                      .WithMany(c => c.SubCategories)
                      .HasForeignKey(c => c.ParentCategoryId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .IsRequired(false);

                entity.HasQueryFilter(c => !c.IsDeleted);
            });


            // ==========================================
            // PRODUCT CONFIGURATION
            // ==========================================
            modelBuilder.Entity<Product>(entity =>
            {
                entity.ToTable("Products");
                entity.HasKey(p => p.ProductId);

                entity.Property(p => p.Name).IsRequired().HasMaxLength(200);
                entity.Property(p => p.Description).HasMaxLength(2000);
                entity.Property(p => p.Price).HasColumnType("decimal(18,2)");
                entity.Property(p => p.ThumbnailUrl).HasMaxLength(500);
                entity.Property(p => p.Brand).HasMaxLength(200);
                entity.Property(p => p.Slug).HasMaxLength(300);
                entity.Property(p => p.CareInstructions).HasMaxLength(1000);
                entity.Property(p => p.Style).HasMaxLength(100);
                entity.Property(p => p.Pattern).HasMaxLength(100);
                entity.Property(p => p.Season).HasConversion<int>();
                entity.Property(p => p.TryOnImageUrl).HasMaxLength(500);
                entity.Property(p => p.TryOnSegmentationType).HasConversion<int>().HasDefaultValue(TryOnSegmentationType.Auto);
                entity.Property(p => p.Status).HasConversion<int>().HasDefaultValue(ProductStatus.Active).HasSentinel((ProductStatus)0);
                entity.Property(p => p.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(p => p.Category)
                      .WithMany(c => c.Products)
                      .HasForeignKey(p => p.CategoryId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.Property(p => p.MaterialName).HasMaxLength(100);

                entity.HasOne(p => p.Category)
                      .WithMany(c => c.Products)
                      .HasForeignKey(p => p.CategoryId)
                      .OnDelete(DeleteBehavior.Restrict);

                // Indexes for search/filter performance
                entity.HasIndex(p => p.CategoryId);
                entity.HasIndex(p => p.Name);
                entity.HasIndex(p => p.Status);
                entity.HasIndex(p => p.CreatedAt);
                entity.HasIndex(p => new { p.Status, p.CategoryId, p.CreatedAt });
                entity.HasIndex(p => p.Price);
                entity.HasIndex(p => p.Slug).IsUnique().HasFilter("[Slug] IS NOT NULL");

                entity.HasQueryFilter(p => !p.IsDeleted);
            });

            // ==========================================
            // PRODUCT IMAGE CONFIGURATION
            // ==========================================
            modelBuilder.Entity<ProductImage>(entity =>
            {
                entity.ToTable("ProductImages");
                entity.HasKey(pi => pi.ProductImageId);

                entity.Property(pi => pi.ImageUrl).IsRequired().HasMaxLength(500);
                entity.Property(pi => pi.AltText).HasMaxLength(200);
                entity.Property(pi => pi.DisplayOrder).HasDefaultValue(0);
                entity.Property(pi => pi.IsPrimary).HasDefaultValue(false);

                entity.HasOne(pi => pi.Product)
                      .WithMany(p => p.Images)
                      .HasForeignKey(pi => pi.ProductId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasQueryFilter(pi => !pi.Product.IsDeleted);
            });

            // ==========================================
            // PRODUCT VARIANT CONFIGURATION
            // ==========================================
            modelBuilder.Entity<ProductVariant>(entity =>
            {
                entity.ToTable("ProductVariants");
                entity.HasKey(v => v.VariantId);

                entity.Property(v => v.Size).IsRequired().HasMaxLength(10);
                entity.Property(v => v.Color).IsRequired().HasMaxLength(50);
                entity.Property(v => v.StockQuantity).IsRequired();
                entity.Property(v => v.PriceOverride).HasColumnType("decimal(18,2)");
                entity.Property(v => v.ImageUrl).HasMaxLength(500);
                entity.Property(v => v.SKU).HasMaxLength(50);
                entity.Property(v => v.IsActive).HasDefaultValue(true);
                entity.Property(v => v.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(v => v.Product)
                      .WithMany(p => p.Variants)
                      .HasForeignKey(v => v.ProductId)
                      .OnDelete(DeleteBehavior.Cascade);

                // Unique constraint: one variant per product/size/color combo
                entity.HasIndex(v => new { v.ProductId, v.Size, v.Color }).IsUnique();
                entity.HasIndex(v => v.SKU).IsUnique().HasFilter("[SKU] IS NOT NULL");

                entity.HasQueryFilter(v => !v.IsDeleted);
            });

            // ==========================================
            // INVENTORY LOG CONFIGURATION
            // ==========================================
            modelBuilder.Entity<InventoryLog>(entity =>
            {
                entity.ToTable("InventoryLogs");
                entity.HasKey(il => il.InventoryLogId);

                entity.Property(il => il.Action).HasConversion<int>();
                entity.Property(il => il.Reason).HasMaxLength(500);
                entity.Property(il => il.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(il => il.Variant)
                      .WithMany(v => v.InventoryLogs)
                      .HasForeignKey(il => il.VariantId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(il => il.CreatedByUser)
                      .WithMany()
                      .HasForeignKey(il => il.CreatedByUserId)
                      .OnDelete(DeleteBehavior.SetNull)
                      .IsRequired(false);

                entity.HasIndex(il => il.VariantId);
                entity.HasIndex(il => il.CreatedByUserId);
                entity.HasIndex(il => il.CreatedAt);

                entity.HasQueryFilter(il => !il.IsDeleted && !il.Variant.IsDeleted && !il.Variant.Product.IsDeleted);
            });



            // ==========================================
            // CART CONFIGURATION
            // ==========================================
            modelBuilder.Entity<Cart>(entity =>
            {
                entity.ToTable("Carts");
                entity.HasKey(c => c.CartId);

                entity.Property(c => c.SessionId).HasMaxLength(100);
                entity.Property(c => c.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(c => c.User)
                      .WithMany(u => u.Carts)
                      .HasForeignKey(c => c.UserId)
                      .OnDelete(DeleteBehavior.Cascade)
                      .IsRequired(false);

                entity.HasIndex(c => c.UserId);
                entity.HasIndex(c => c.SessionId);
            });

            // ==========================================
            // CART ITEM CONFIGURATION
            // ==========================================
            modelBuilder.Entity<CartItem>(entity =>
            {
                entity.ToTable("CartItems");
                entity.HasKey(ci => ci.CartItemId);

                entity.Property(ci => ci.Quantity).IsRequired();
                entity.Property(ci => ci.UnitPrice).HasColumnType("decimal(18,2)").IsRequired();
                entity.Property(ci => ci.AddedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(ci => ci.Cart)
                      .WithMany(c => c.CartItems)
                      .HasForeignKey(ci => ci.CartId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(ci => ci.Variant)
                      .WithMany(v => v.CartItems)
                      .HasForeignKey(ci => ci.VariantId)
                      .OnDelete(DeleteBehavior.Restrict);

                // Unique: one cart item per variant in a cart
                entity.HasIndex(ci => new { ci.CartId, ci.VariantId }).IsUnique();

                entity.HasQueryFilter(ci => !ci.Variant.IsDeleted);
            });

            // ==========================================
            // ORDER CONFIGURATION
            // ==========================================
            modelBuilder.Entity<Order>(entity =>
            {
                entity.ToTable("Orders");
                entity.HasKey(o => o.OrderId);

                entity.Property(o => o.SubTotal).HasColumnType("decimal(18,2)").IsRequired();
                entity.Property(o => o.ShippingFee).HasColumnType("decimal(18,2)").HasDefaultValue(0m);
                entity.Property(o => o.DiscountAmount).HasColumnType("decimal(18,2)").HasDefaultValue(0m);
                entity.Property(o => o.TotalPrice).HasColumnType("decimal(18,2)").IsRequired();
                entity.Property(o => o.Status).HasConversion<int>().HasDefaultValue(OrderStatus.Pending).HasSentinel((OrderStatus)0);
                entity.Property(o => o.PaymentMethod).HasConversion<int>();
                entity.Property(o => o.ReceiverName).IsRequired().HasMaxLength(100);
                entity.Property(o => o.ReceiverPhone).IsRequired().HasMaxLength(15);
                entity.Property(o => o.ShippingAddress).IsRequired().HasMaxLength(500);
                entity.Property(o => o.Note).HasMaxLength(1000);
                entity.Property(o => o.TrackingNumber).HasMaxLength(100);
                entity.Property(o => o.CancelReason).HasMaxLength(500);
                entity.Property(o => o.IsGift).HasDefaultValue(false);
                entity.Property(o => o.OrderDate).HasDefaultValueSql("GETUTCDATE()");
                entity.Property(o => o.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(o => o.User)
                      .WithMany(u => u.Orders)
                      .HasForeignKey(o => o.UserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(o => o.Coupon)
                      .WithMany(c => c.Orders)
                      .HasForeignKey(o => o.CouponId)
                      .OnDelete(DeleteBehavior.SetNull)
                      .IsRequired(false);



                // Indexes
                entity.HasIndex(o => o.UserId);
                entity.HasIndex(o => o.Status);
                entity.HasIndex(o => o.OrderDate);
                entity.HasIndex(o => new { o.Status, o.OrderDate });

                entity.HasQueryFilter(o => !o.IsDeleted);
            });

            // ==========================================
            // ORDER DETAIL CONFIGURATION
            // ==========================================
            modelBuilder.Entity<OrderDetail>(entity =>
            {
                entity.ToTable("OrderDetails");
                entity.HasKey(od => od.OrderDetailId);

                entity.Property(od => od.Quantity).IsRequired();
                entity.Property(od => od.UnitPrice).HasColumnType("decimal(18,2)").IsRequired();
                entity.Property(od => od.TotalPrice).HasColumnType("decimal(18,2)").IsRequired();
                entity.Property(od => od.ProductName).IsRequired().HasMaxLength(200);
                entity.Property(od => od.Size).HasMaxLength(10);
                entity.Property(od => od.Color).HasMaxLength(50);

                entity.HasOne(od => od.Order)
                      .WithMany(o => o.OrderDetails)
                      .HasForeignKey(od => od.OrderId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(od => od.Variant)
                      .WithMany(v => v.OrderDetails)
                      .HasForeignKey(od => od.VariantId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasQueryFilter(od => !od.Order.IsDeleted);
            });

            // ==========================================
            // ORDER STATUS HISTORY CONFIGURATION
            // ==========================================
            modelBuilder.Entity<OrderStatusHistory>(entity =>
            {
                entity.ToTable("OrderStatusHistories");
                entity.HasKey(osh => osh.OrderStatusHistoryId);

                entity.Property(osh => osh.OldStatus).HasConversion<int?>();
                entity.Property(osh => osh.NewStatus).HasConversion<int>();
                entity.Property(osh => osh.Note).HasMaxLength(500);
                entity.Property(osh => osh.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(osh => osh.Order)
                      .WithMany(o => o.StatusHistories)
                      .HasForeignKey(osh => osh.OrderId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(osh => osh.ChangedByUser)
                      .WithMany()
                      .HasForeignKey(osh => osh.ChangedByUserId)
                      .OnDelete(DeleteBehavior.SetNull)
                      .IsRequired(false);

                entity.HasIndex(osh => osh.OrderId);
                entity.HasIndex(osh => osh.ChangedByUserId);
                entity.HasIndex(osh => osh.CreatedAt);

                entity.HasQueryFilter(osh => !osh.IsDeleted && !osh.Order.IsDeleted);
            });

            // ==========================================
            // PAYMENT TRANSACTION CONFIGURATION
            // ==========================================
            modelBuilder.Entity<PaymentTransaction>(entity =>
            {
                entity.ToTable("PaymentTransactions");
                entity.HasKey(pt => pt.PaymentTransactionId);

                entity.Property(pt => pt.GatewayTransactionId).HasMaxLength(200);
                entity.Property(pt => pt.PaymentMethod).HasConversion<int>();
                entity.Property(pt => pt.Amount).HasColumnType("decimal(18,2)").IsRequired();
                entity.Property(pt => pt.Status).HasConversion<int>().HasDefaultValue(PaymentStatus.Pending).HasSentinel((PaymentStatus)0);
                entity.Property(pt => pt.ResponseCode).HasMaxLength(50);
                entity.Property(pt => pt.ResponseMessage).HasMaxLength(500);
                entity.Property(pt => pt.PaymentUrl).HasMaxLength(1000);
                entity.Property(pt => pt.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                // One-to-one with Order
                entity.HasOne(pt => pt.Order)
                      .WithOne(o => o.PaymentTransaction)
                      .HasForeignKey<PaymentTransaction>(pt => pt.OrderId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(pt => pt.GatewayTransactionId);
                entity.HasIndex(pt => pt.OrderId).IsUnique();

                entity.HasQueryFilter(pt => !pt.Order.IsDeleted);
            });

            // ==========================================
            // REVIEW CONFIGURATION
            // ==========================================
            modelBuilder.Entity<Review>(entity =>
            {
                entity.ToTable("Reviews");
                entity.HasKey(r => r.ReviewId);

                entity.Property(r => r.Rating).IsRequired();
                entity.Property(r => r.Comment).HasMaxLength(1000);
                entity.Property(r => r.ImageUrl).HasMaxLength(500);
                entity.Property(r => r.Status).HasConversion<int>().HasDefaultValue(ReviewStatus.Pending).HasSentinel((ReviewStatus)0);
                entity.Property(r => r.AdminReply).HasMaxLength(1000);
                entity.Property(r => r.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(r => r.Product)
                      .WithMany(p => p.Reviews)
                      .HasForeignKey(r => r.ProductId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(r => r.User)
                      .WithMany(u => u.Reviews)
                      .HasForeignKey(r => r.UserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(r => r.Order)
                      .WithMany()
                      .HasForeignKey(r => r.OrderId)
                      .OnDelete(DeleteBehavior.SetNull)
                      .IsRequired(false);

                // One review per user per product
                entity.HasIndex(r => new { r.UserId, r.ProductId }).IsUnique();

                entity.HasQueryFilter(r => !r.IsDeleted);
            });

            // ==========================================
            // TRYON RESULT CONFIGURATION
            // ==========================================
            modelBuilder.Entity<TryOnResult>(entity =>
            {
                entity.ToTable("TryOnResults");
                entity.HasKey(t => t.TryOnResultId);

                entity.Property(t => t.UserImageUrl).IsRequired().HasMaxLength(500);
                entity.Property(t => t.ResultImageUrl).HasMaxLength(500);
                entity.Property(t => t.ExternalTaskId).HasMaxLength(100);
                entity.Property(t => t.Provider).IsRequired().HasMaxLength(50);
                entity.Property(t => t.InputProductImageUrl).HasMaxLength(500);
                entity.Property(t => t.SegmentationType).HasMaxLength(50);
                entity.Property(t => t.ProviderRawResponse).HasColumnType("nvarchar(max)");
                entity.Property(t => t.RecommendedSize).HasMaxLength(10);
                entity.Property(t => t.ErrorMessage).HasMaxLength(500);
                entity.Property(t => t.Status).HasConversion<int>().HasDefaultValue(TryOnStatus.Processing).HasSentinel((TryOnStatus)0);
                entity.Property(t => t.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(t => t.User)
                      .WithMany(u => u.TryOnResults)
                      .HasForeignKey(t => t.UserId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(t => t.Product)
                      .WithMany(p => p.TryOnResults)
                      .HasForeignKey(t => t.ProductId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(t => t.UserId);
                entity.HasIndex(t => t.Status);
                entity.HasIndex(t => t.ExternalTaskId);

                entity.HasQueryFilter(t => !t.IsDeleted);
            });

            // ==========================================
            // PRODUCT FIT PROFILE CONFIGURATION
            // ==========================================
            modelBuilder.Entity<ProductFitProfile>(entity =>
            {
                entity.ToTable("ProductFitProfiles");
                entity.HasKey(pfp => pfp.ProductFitProfileId);

                entity.Property(pfp => pfp.GarmentType).HasConversion<int>();
                entity.Property(pfp => pfp.FitType).HasConversion<int>();
                entity.Property(pfp => pfp.FabricStretch).HasConversion<int>();
                entity.Property(pfp => pfp.FabricThickness).HasConversion<int>();
                entity.Property(pfp => pfp.FabricDrape).HasConversion<int>();
                entity.Property(pfp => pfp.Notes).HasMaxLength(500);
                entity.Property(pfp => pfp.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(pfp => pfp.Product)
                      .WithOne(p => p.FitProfile)
                      .HasForeignKey<ProductFitProfile>(pfp => pfp.ProductId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(pfp => pfp.ProductId).IsUnique();
                entity.HasQueryFilter(pfp => !pfp.IsDeleted && !pfp.Product.IsDeleted);
            });

            // ==========================================
            // PRODUCT SIZE MEASUREMENT CONFIGURATION
            // ==========================================
            modelBuilder.Entity<ProductSizeMeasurement>(entity =>
            {
                entity.ToTable("ProductSizeMeasurements");
                entity.HasKey(psm => psm.ProductSizeMeasurementId);

                entity.Property(psm => psm.Size).IsRequired().HasMaxLength(10);
                entity.Property(psm => psm.Chest).HasColumnType("decimal(5,1)");
                entity.Property(psm => psm.Shoulder).HasColumnType("decimal(5,1)");
                entity.Property(psm => psm.SleeveLength).HasColumnType("decimal(5,1)");
                entity.Property(psm => psm.TopLength).HasColumnType("decimal(5,1)");
                entity.Property(psm => psm.WaistRelaxed).HasColumnType("decimal(5,1)");
                entity.Property(psm => psm.WaistStretched).HasColumnType("decimal(5,1)");
                entity.Property(psm => psm.Hip).HasColumnType("decimal(5,1)");
                entity.Property(psm => psm.Thigh).HasColumnType("decimal(5,1)");
                entity.Property(psm => psm.PantsLength).HasColumnType("decimal(5,1)");
                entity.Property(psm => psm.Inseam).HasColumnType("decimal(5,1)");
                entity.Property(psm => psm.MeasurementNote).HasMaxLength(500);
                entity.Property(psm => psm.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(psm => psm.Product)
                      .WithMany(p => p.SizeMeasurements)
                      .HasForeignKey(psm => psm.ProductId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(psm => psm.Variant)
                      .WithMany(v => v.SizeMeasurements)
                      .HasForeignKey(psm => psm.VariantId)
                      .OnDelete(DeleteBehavior.SetNull)
                      .IsRequired(false);

                entity.HasIndex(psm => new { psm.ProductId, psm.Size });
                entity.HasIndex(psm => psm.VariantId);
                entity.HasQueryFilter(psm => !psm.IsDeleted && !psm.Product.IsDeleted);
            });

            // ==========================================
            // USER FIT PREFERENCE CONFIGURATION
            // ==========================================
            modelBuilder.Entity<UserFitPreference>(entity =>
            {
                entity.ToTable("UserFitPreferences");
                entity.HasKey(ufp => ufp.UserFitPreferenceId);

                entity.Property(ufp => ufp.PreferredFit).HasConversion<int>();
                entity.Property(ufp => ufp.PreferredMaterials).HasMaxLength(300);
                entity.Property(ufp => ufp.DislikedMaterials).HasMaxLength(300);
                entity.Property(ufp => ufp.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(ufp => ufp.User)
                      .WithOne(u => u.FitPreference)
                      .HasForeignKey<UserFitPreference>(ufp => ufp.UserId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(ufp => ufp.UserId).IsUnique();
                entity.HasQueryFilter(ufp => !ufp.IsDeleted && !ufp.User.IsDeleted);
            });

            // ==========================================
            // FIT RECOMMENDATION RESULT CONFIGURATION
            // ==========================================
            modelBuilder.Entity<FitRecommendationResult>(entity =>
            {
                entity.ToTable("FitRecommendationResults");
                entity.HasKey(frr => frr.FitRecommendationResultId);

                entity.Property(frr => frr.RecommendedSize).IsRequired().HasMaxLength(10);
                entity.Property(frr => frr.AlternativeSize).HasMaxLength(10);
                entity.Property(frr => frr.FitType).HasMaxLength(50);
                entity.Property(frr => frr.ZoneAnalysisJson).HasColumnType("nvarchar(max)");
                entity.Property(frr => frr.SizeComparisonJson).HasColumnType("nvarchar(max)");
                entity.Property(frr => frr.Explanation).HasMaxLength(1000);
                entity.Property(frr => frr.WarningMessage).HasMaxLength(500);
                entity.Property(frr => frr.InputSnapshotJson).HasColumnType("nvarchar(max)");
                entity.Property(frr => frr.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(frr => frr.User)
                      .WithMany(u => u.FitRecommendationResults)
                      .HasForeignKey(frr => frr.UserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(frr => frr.Product)
                      .WithMany(p => p.FitRecommendationResults)
                      .HasForeignKey(frr => frr.ProductId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(frr => frr.TryOnResult)
                      .WithMany(t => t.FitRecommendationResults)
                      .HasForeignKey(frr => frr.TryOnResultId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .IsRequired(false);

                entity.HasOne(frr => frr.RecommendedVariant)
                      .WithMany(v => v.FitRecommendationResults)
                      .HasForeignKey(frr => frr.RecommendedVariantId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .IsRequired(false);

                entity.HasIndex(frr => new { frr.UserId, frr.CreatedAt });
                entity.HasIndex(frr => new { frr.ProductId, frr.CreatedAt });
                entity.HasIndex(frr => frr.TryOnResultId);
                entity.HasIndex(frr => frr.RecommendedVariantId);
                entity.HasQueryFilter(frr => !frr.IsDeleted && !frr.User.IsDeleted && !frr.Product.IsDeleted);
            });

            // ==========================================
            // FITTING ROOM SESSION CONFIGURATION
            // ==========================================
            modelBuilder.Entity<FittingRoomSession>(entity =>
            {
                entity.ToTable("FittingRoomSessions");
                entity.HasKey(frs => frs.FittingRoomSessionId);

                entity.Property(frs => frs.SelectedSize).HasMaxLength(10);
                entity.Property(frs => frs.Status)
                      .HasConversion<int>()
                      .HasDefaultValue(FittingRoomSessionStatus.Started)
                      .HasSentinel((FittingRoomSessionStatus)0);
                entity.Property(frs => frs.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(frs => frs.User)
                      .WithMany(u => u.FittingRoomSessions)
                      .HasForeignKey(frs => frs.UserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(frs => frs.Product)
                      .WithMany(p => p.FittingRoomSessions)
                      .HasForeignKey(frs => frs.ProductId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(frs => frs.FitRecommendationResult)
                      .WithMany(frr => frr.FittingRoomSessions)
                      .HasForeignKey(frs => frs.FitRecommendationResultId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .IsRequired(false);

                entity.HasOne(frs => frs.TryOnResult)
                      .WithMany(t => t.FittingRoomSessions)
                      .HasForeignKey(frs => frs.TryOnResultId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .IsRequired(false);

                entity.HasOne(frs => frs.SelectedVariant)
                      .WithMany(v => v.FittingRoomSessions)
                      .HasForeignKey(frs => frs.SelectedVariantId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .IsRequired(false);

                entity.HasIndex(frs => new { frs.UserId, frs.CreatedAt });
                entity.HasIndex(frs => new { frs.ProductId, frs.CreatedAt });
                entity.HasIndex(frs => frs.FitRecommendationResultId);
                entity.HasIndex(frs => frs.TryOnResultId);
                entity.HasIndex(frs => frs.SelectedVariantId);
                entity.HasIndex(frs => frs.Status);
                entity.HasQueryFilter(frs => !frs.IsDeleted && !frs.User.IsDeleted && !frs.Product.IsDeleted);
            });

            // ==========================================
            // FIT FEEDBACK CONFIGURATION
            // ==========================================
            modelBuilder.Entity<FitFeedback>(entity =>
            {
                entity.ToTable("FitFeedbacks");
                entity.HasKey(ff => ff.FitFeedbackId);

                entity.Property(ff => ff.SelectedSize).HasMaxLength(10);
                entity.Property(ff => ff.OverallFeedback).HasConversion<int>();
                entity.Property(ff => ff.ChestFeedback).HasConversion<int?>();
                entity.Property(ff => ff.WaistFeedback).HasConversion<int?>();
                entity.Property(ff => ff.HipFeedback).HasConversion<int?>();
                entity.Property(ff => ff.Comment).HasMaxLength(1000);
                entity.Property(ff => ff.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(ff => ff.User)
                      .WithMany(u => u.FitFeedbacks)
                      .HasForeignKey(ff => ff.UserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(ff => ff.Product)
                      .WithMany(p => p.FitFeedbacks)
                      .HasForeignKey(ff => ff.ProductId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(ff => ff.Order)
                      .WithMany(o => o.FitFeedbacks)
                      .HasForeignKey(ff => ff.OrderId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .IsRequired(false);

                entity.HasOne(ff => ff.Variant)
                      .WithMany(v => v.FitFeedbacks)
                      .HasForeignKey(ff => ff.VariantId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .IsRequired(false);

                entity.HasOne(ff => ff.FittingRoomSession)
                      .WithMany(s => s.FitFeedbacks)
                      .HasForeignKey(ff => ff.FittingRoomSessionId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .IsRequired(false);

                entity.HasOne(ff => ff.FitRecommendationResult)
                      .WithMany(r => r.FitFeedbacks)
                      .HasForeignKey(ff => ff.FitRecommendationResultId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .IsRequired(false);

                entity.HasIndex(ff => new { ff.UserId, ff.CreatedAt });
                entity.HasIndex(ff => new { ff.ProductId, ff.CreatedAt });
                entity.HasIndex(ff => new { ff.OrderId, ff.VariantId });
                entity.HasIndex(ff => ff.FittingRoomSessionId);
                entity.HasIndex(ff => ff.FitRecommendationResultId);
                entity.HasQueryFilter(ff => !ff.IsDeleted && !ff.User.IsDeleted && !ff.Product.IsDeleted);
            });

            // ==========================================
            // AI ADVISOR CONFIGURATION
            // ==========================================
            modelBuilder.Entity<AiAdvisorConversation>(entity =>
            {
                entity.ToTable("AiAdvisorConversations");
                entity.HasKey(c => c.AiAdvisorConversationId);

                entity.Property(c => c.Title).IsRequired().HasMaxLength(200);
                entity.Property(c => c.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(c => c.User)
                      .WithMany(u => u.AiAdvisorConversations)
                      .HasForeignKey(c => c.UserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(c => c.Product)
                      .WithMany(p => p.AiAdvisorConversations)
                      .HasForeignKey(c => c.ProductId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .IsRequired(false);

                entity.HasOne(c => c.FittingRoomSession)
                      .WithMany(s => s.AiAdvisorConversations)
                      .HasForeignKey(c => c.FittingRoomSessionId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .IsRequired(false);

                entity.HasOne(c => c.Order)
                      .WithMany(o => o.AiAdvisorConversations)
                      .HasForeignKey(c => c.OrderId)
                      .OnDelete(DeleteBehavior.Restrict)
                      .IsRequired(false);

                entity.HasIndex(c => new { c.UserId, c.UpdatedAt });
                entity.HasIndex(c => c.ProductId);
                entity.HasIndex(c => c.FittingRoomSessionId);
                entity.HasIndex(c => c.OrderId);
                entity.HasQueryFilter(c => !c.IsDeleted && !c.User.IsDeleted);
            });

            modelBuilder.Entity<AiAdvisorMessage>(entity =>
            {
                entity.ToTable("AiAdvisorMessages");
                entity.HasKey(m => m.AiAdvisorMessageId);

                entity.Property(m => m.Role).HasConversion<int>();
                entity.Property(m => m.Content).IsRequired().HasColumnType("nvarchar(max)");
                entity.Property(m => m.MetadataJson).HasColumnType("nvarchar(max)");
                entity.Property(m => m.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(m => m.Conversation)
                      .WithMany(c => c.Messages)
                      .HasForeignKey(m => m.AiAdvisorConversationId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(m => new { m.AiAdvisorConversationId, m.CreatedAt });
                entity.HasQueryFilter(m => !m.IsDeleted && !m.Conversation.IsDeleted);
            });

            // ==========================================
            // 3D ASSET CONFIGURATION
            // ==========================================
            modelBuilder.Entity<Product3DAsset>(entity =>
            {
                entity.ToTable("Product3DAssets");
                entity.HasKey(a => a.Product3DAssetId);

                entity.Property(a => a.Provider).IsRequired().HasMaxLength(50);
                entity.Property(a => a.ExternalTaskId).HasMaxLength(150);
                entity.Property(a => a.SourceImageUrl).IsRequired().HasColumnType("nvarchar(max)");
                entity.Property(a => a.ModelUrl).HasColumnType("nvarchar(max)");
                entity.Property(a => a.PreviewImageUrl).HasColumnType("nvarchar(max)");
                entity.Property(a => a.Format).IsRequired().HasMaxLength(20).HasDefaultValue("GLB");
                entity.Property(a => a.Status)
                      .HasConversion<int>()
                      .HasDefaultValue(ThreeDAssetStatus.Pending)
                      .HasSentinel((ThreeDAssetStatus)0);
                entity.Property(a => a.ErrorMessage).HasMaxLength(500);
                entity.Property(a => a.ProviderRawResponse).HasColumnType("nvarchar(max)");
                entity.Property(a => a.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(a => a.Product)
                      .WithMany(p => p.Product3DAssets)
                      .HasForeignKey(a => a.ProductId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(a => new { a.ProductId, a.Status });
                entity.HasIndex(a => a.ExternalTaskId);
                entity.HasQueryFilter(a => !a.IsDeleted && !a.Product.IsDeleted);
            });

            modelBuilder.Entity<TryOn3DAsset>(entity =>
            {
                entity.ToTable("TryOn3DAssets");
                entity.HasKey(a => a.TryOn3DAssetId);

                entity.Property(a => a.Provider).IsRequired().HasMaxLength(50);
                entity.Property(a => a.ExternalTaskId).HasMaxLength(150);
                entity.Property(a => a.SourceTryOnImageUrl).IsRequired().HasColumnType("nvarchar(max)");
                entity.Property(a => a.ModelUrl).HasColumnType("nvarchar(max)");
                entity.Property(a => a.PreviewImageUrl).HasColumnType("nvarchar(max)");
                entity.Property(a => a.Format).IsRequired().HasMaxLength(20).HasDefaultValue("GLB");
                entity.Property(a => a.Status)
                      .HasConversion<int>()
                      .HasDefaultValue(ThreeDAssetStatus.Pending)
                      .HasSentinel((ThreeDAssetStatus)0);
                entity.Property(a => a.ErrorMessage).HasMaxLength(500);
                entity.Property(a => a.ProviderRawResponse).HasColumnType("nvarchar(max)");
                entity.Property(a => a.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(a => a.TryOnResult)
                      .WithMany(t => t.TryOn3DAssets)
                      .HasForeignKey(a => a.TryOnResultId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.User)
                      .WithMany(u => u.TryOn3DAssets)
                      .HasForeignKey(a => a.UserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.Product)
                      .WithMany(p => p.TryOn3DAssets)
                      .HasForeignKey(a => a.ProductId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(a => new { a.UserId, a.CreatedAt });
                entity.HasIndex(a => new { a.TryOnResultId, a.Status });
                entity.HasIndex(a => a.ExternalTaskId);
                entity.HasQueryFilter(a => !a.IsDeleted && !a.User.IsDeleted && !a.Product.IsDeleted && !a.TryOnResult.IsDeleted);
            });

            // ==========================================
            // COUPON CONFIGURATION
            // ==========================================
            modelBuilder.Entity<Coupon>(entity =>
            {
                entity.ToTable("Coupons");
                entity.HasKey(c => c.CouponId);

                entity.Property(c => c.Code).IsRequired().HasMaxLength(50);
                entity.Property(c => c.Description).HasMaxLength(200);
                entity.Property(c => c.Type).HasConversion<int>();
                entity.Property(c => c.DiscountValue).HasColumnType("decimal(18,2)").IsRequired();
                entity.Property(c => c.MaxDiscountAmount).HasColumnType("decimal(18,2)");
                entity.Property(c => c.MinOrderValue).HasColumnType("decimal(18,2)");
                entity.Property(c => c.CurrentUsageCount).HasDefaultValue(0);
                entity.Property(c => c.MaxUsagePerUser).HasDefaultValue(1);
                entity.Property(c => c.IsActive).HasDefaultValue(true);
                entity.Property(c => c.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasIndex(c => c.Code).IsUnique();
                entity.HasIndex(c => new { c.StartDate, c.EndDate });

                entity.HasQueryFilter(c => !c.IsDeleted);
            });

            // ==========================================
            // COUPON USAGE CONFIGURATION
            // ==========================================
            modelBuilder.Entity<CouponUsage>(entity =>
            {
                entity.ToTable("CouponUsages");
                entity.HasKey(cu => cu.CouponUsageId);

                entity.Property(cu => cu.DiscountAmount).HasColumnType("decimal(18,2)");
                entity.Property(cu => cu.UsedAt).HasDefaultValueSql("GETUTCDATE()");
                entity.Property(cu => cu.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(cu => cu.Coupon)
                      .WithMany(c => c.CouponUsages)
                      .HasForeignKey(cu => cu.CouponId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(cu => cu.User)
                      .WithMany(u => u.CouponUsages)
                      .HasForeignKey(cu => cu.UserId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(cu => cu.Order)
                      .WithOne(o => o.CouponUsage)
                      .HasForeignKey<CouponUsage>(cu => cu.OrderId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(cu => cu.OrderId).IsUnique();
                entity.HasIndex(cu => new { cu.CouponId, cu.UserId });
                entity.HasIndex(cu => new { cu.CouponId, cu.OrderId }).IsUnique();

                entity.HasQueryFilter(cu => !cu.IsDeleted && !cu.Order.IsDeleted && !cu.User.IsDeleted && !cu.Coupon.IsDeleted);
            });

            // ==========================================
            // REFRESH TOKEN CONFIGURATION
            // ==========================================
            modelBuilder.Entity<RefreshToken>(entity =>
            {
                entity.ToTable("RefreshTokens");
                entity.HasKey(rt => rt.RefreshTokenId);

                entity.Property(rt => rt.TokenHash).IsRequired().HasMaxLength(128);
                entity.Property(rt => rt.ReplacedByTokenHash).HasMaxLength(128);
                entity.Property(rt => rt.CreatedByIp).HasMaxLength(45);
                entity.Property(rt => rt.RevokedByIp).HasMaxLength(45);
                entity.Property(rt => rt.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(rt => rt.User)
                      .WithMany(u => u.RefreshTokens)
                      .HasForeignKey(rt => rt.UserId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(rt => rt.TokenHash).IsUnique();
                entity.HasIndex(rt => new { rt.UserId, rt.ExpiresAt });
                entity.HasQueryFilter(rt => !rt.IsDeleted);
            });

            // ==========================================
            // EMAIL VERIFICATION TOKEN CONFIGURATION
            // ==========================================
            modelBuilder.Entity<EmailVerificationToken>(entity =>
            {
                entity.ToTable("EmailVerificationTokens");
                entity.HasKey(evt => evt.EmailVerificationTokenId);

                entity.Property(evt => evt.TokenHash).IsRequired().HasMaxLength(128);
                entity.Property(evt => evt.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(evt => evt.User)
                      .WithMany(u => u.EmailVerificationTokens)
                      .HasForeignKey(evt => evt.UserId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(evt => evt.TokenHash).IsUnique();
                entity.HasIndex(evt => new { evt.UserId, evt.ExpiresAt });
                entity.HasQueryFilter(evt => !evt.IsDeleted);
            });

            // ==========================================
            // PASSWORD RESET TOKEN CONFIGURATION
            // ==========================================
            modelBuilder.Entity<PasswordResetToken>(entity =>
            {
                entity.ToTable("PasswordResetTokens");
                entity.HasKey(prt => prt.PasswordResetTokenId);

                entity.Property(prt => prt.TokenHash).IsRequired().HasMaxLength(128);
                entity.Property(prt => prt.CreatedAt).HasDefaultValueSql("GETUTCDATE()");

                entity.HasOne(prt => prt.User)
                      .WithMany(u => u.PasswordResetTokens)
                      .HasForeignKey(prt => prt.UserId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(prt => prt.TokenHash).IsUnique();
                entity.HasIndex(prt => new { prt.UserId, prt.ExpiresAt });
                entity.HasQueryFilter(prt => !prt.IsDeleted);
            });

        }

        // Override SaveChanges to auto-set audit fields
        public override int SaveChanges()
        {
            SetAuditFields();
            return base.SaveChanges();
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SetAuditFields();
            return base.SaveChangesAsync(cancellationToken);
        }

        private void SetAuditFields()
        {
            var entries = ChangeTracker.Entries<BaseEntity>();

            foreach (var entry in entries)
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        entry.Entity.CreatedAt = DateTime.UtcNow;
                        entry.Entity.IsDeleted = false;
                        break;
                    case EntityState.Modified:
                        entry.Entity.UpdatedAt = DateTime.UtcNow;
                        // Prevent overriding CreatedAt on update
                        entry.Property(nameof(BaseEntity.CreatedAt)).IsModified = false;
                        break;
                }
            }
        }
    }
}
