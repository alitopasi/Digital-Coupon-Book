using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CouponBook.Data;

public class AppDbContext : IdentityUserContext<User, int>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // User DbSet inherited from IdentityUserContext<User, int>
    public DbSet<City> Cities => Set<City>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Provider> Providers => Set<Provider>();
    public DbSet<ProviderUser> ProviderUsers => Set<ProviderUser>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<Voucher> Vouchers => Set<Voucher>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PurchasedBook> PurchasedBooks => Set<PurchasedBook>();
    public DbSet<CustomerVoucher> CustomerVouchers => Set<CustomerVoucher>();
    public DbSet<Redemption> Redemptions => Set<Redemption>();
    public DbSet<Gift> Gifts => Set<Gift>();
    public DbSet<PromoCode> PromoCodes => Set<PromoCode>();
    public DbSet<PromoCodeBook> PromoCodeBooks => Set<PromoCodeBook>();
    public DbSet<OtpCode> OtpCodes => Set<OtpCode>();
    public DbSet<WhatsAppMessage> WhatsAppMessages => Set<WhatsAppMessage>();
    public DbSet<DeviceToken> DeviceTokens => Set<DeviceToken>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
    public DbSet<Admin> Admins => Set<Admin>();

    public DbSet<AdminActivationToken> AdminActivationTokens
    => Set<AdminActivationToken>();

    public DbSet<AdminPasswordResetToken> AdminPasswordResetTokens
    => Set<AdminPasswordResetToken>();
    public DbSet<AppContent> AppContents => Set<AppContent>();

    protected override void OnModelCreating(ModelBuilder m)
    {
        base.OnModelCreating(m);

        m.Entity<User>(entity =>
        {
            entity.ToTable("Users");
            entity.Property(x => x.FullName).HasMaxLength(150);
            entity.Property(x => x.Language).HasMaxLength(5);
            entity.HasIndex(x => x.PhoneNumber).IsUnique();

            entity.Property(x => x.Status).HasConversion<string>();
            entity.Property(x => x.TotalSavings).HasPrecision(10, 3);
        });

        m.Entity<Category>(entity =>
        {
            // Custom Category Image

            entity.Property(x => x.IconImageUrl)
                .HasMaxLength(500)
                .IsRequired(false);
            entity.Property(x => x.NameEn).HasMaxLength(100);
            entity.Property(x => x.IsActive).HasDefaultValue(true);
        });

        m.Entity<Provider>(entity =>
        {
            entity.Property(x => x.Status).HasConversion<string>();

            // Provider Address

            entity.Property(x => x.Address)
                .HasMaxLength(500)
                .IsRequired(false);

            // Provider Map Location

            entity.Property(x => x.MapLink)
                .HasMaxLength(2000)
                .IsRequired(false);

            entity.HasOne(x => x.Category)
                .WithMany()
                .HasForeignKey(x => x.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        m.Entity<Admin>(entity =>
        {
            entity.ToTable("Admins");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(x => x.PhoneNumber)
                .HasMaxLength(30)
                .IsRequired(false);

            entity.HasIndex(x => x.PhoneNumber)
                .IsUnique();

            entity.Property(x => x.Email)
                .HasMaxLength(150)
                .IsRequired(false);

            entity.HasIndex(x => x.Email)
                .IsUnique();

            entity.Property(x => x.PasswordHash)
                .IsRequired(false);

            entity.Property(x => x.PhoneNumberConfirmed)
                .HasDefaultValue(false);

            entity.Property(x => x.IsActivated)
                .HasDefaultValue(false);

            entity.Property(x => x.IsActive)
                .HasDefaultValue(true);

            entity.Property(x => x.TwoFactorEnabled)
                .HasDefaultValue(true);

            entity.Property(x => x.SessionVersion)
    .HasDefaultValue(0)
    .IsRequired();

            entity.Property(x => x.ActivatedAt)
                .IsRequired(false);

            entity.Property(x => x.CreatedAt)
                .IsRequired();
        });

        m.Entity<AdminActivationToken>(entity =>
        {
            entity.ToTable("AdminActivationTokens");

            entity.HasKey(x => x.Id);

            entity.HasIndex(x => x.AdminId)
                .IsUnique();

            entity.Property(x => x.MobileNumber)
                .IsRequired()
                .HasMaxLength(30);

            entity.Property(x => x.OtpAttempts)
                .HasDefaultValue(0);

            entity.Property(x => x.RequestCount)
                .HasDefaultValue(0);

            entity.Property(x => x.IsOtpVerified)
                .HasDefaultValue(false);

            entity.HasOne(x => x.Admin)
                .WithOne()
                .HasForeignKey<AdminActivationToken>(
                    x => x.AdminId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        m.Entity<AdminPasswordResetToken>(entity =>
        {
            entity.ToTable("AdminPasswordResetTokens");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.MobileNumber)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(x => x.ProtectedOtpCode)
                .IsRequired(false);

            entity.Property(x => x.OtpAttempts)
                .HasDefaultValue(0);

            entity.Property(x => x.IsOtpVerified)
                .HasDefaultValue(false);

            entity.Property(x => x.RequestCount)
                .HasDefaultValue(0);

            entity.Property(x => x.ResetTokenHash)
                .IsRequired(false);

            entity.Property(x => x.CreatedAt)
                .IsRequired();

            entity.HasIndex(x => x.AdminId)
                .IsUnique();

            entity.HasOne(x => x.Admin)
                .WithOne()
                .HasForeignKey<AdminPasswordResetToken>(
                    x => x.AdminId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        m.Entity<AppContent>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.ContentType)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.Title)
                .HasMaxLength(250)
                .IsRequired();

            entity.Property(x => x.Body)
                .IsRequired();

            entity.Property(x => x.ImageUrl)
                .HasMaxLength(500);

            entity.Property(x => x.LinkUrl)
                .HasMaxLength(2000);

            entity.HasIndex(x => new
            {
                x.ContentType,
                x.IsActive,
                x.DisplayOrder
            });
        });

        m.Entity<ProviderUser>(entity =>
        {
            entity.Property(x => x.Status).HasConversion<string>();
            // One user can be linked to only one provider

            entity.HasIndex(x => x.UserId)
                .IsUnique();

            // One provider can have only one linked user

            entity.HasIndex(x => x.ProviderId)
                .IsUnique();

            entity.HasOne(x => x.User)
                .WithMany(x => x.ProviderAccounts)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Provider)
                .WithMany()
                .HasForeignKey(x => x.ProviderId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        m.Entity<Book>(entity =>
        {
            entity.Property(x => x.Price).HasPrecision(10, 3);
            entity.Property(x => x.TotalFaceValue).HasPrecision(10, 3);
            entity.Property(x => x.Status).HasConversion<string>();

            entity.HasOne(x => x.City)
                .WithMany()
                .HasForeignKey(x => x.CityId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(table =>
            {
                table.HasCheckConstraint("book_price_nonnegative", "\"Price\" >= 0");
                table.HasCheckConstraint("book_validity_positive", "\"ValidityDays\" > 0");
                table.HasCheckConstraint("book_sale_dates", "\"SaleEndAt\" >= \"SaleStartAt\"");
            });
        });

        m.Entity<Voucher>(entity =>
        {
            entity.Property(x => x.DiscountType).HasConversion<string>();
            entity.Property(x => x.FaceValue).HasPrecision(10, 3);
            entity.Property(x => x.DiscountValue).HasPrecision(10, 3);

            // Voucher Images

            entity.Property(x => x.LogoUrl)
                .HasMaxLength(500)
                .IsRequired(false);

            entity.Property(x => x.BackgroundUrl)
                .HasMaxLength(500)
                .IsRequired(false);

            entity.Property(x => x.OfferImageUrl)
                .HasMaxLength(500)
                .IsRequired(false);

            entity.HasOne(x => x.Book)
                .WithMany(x => x.Vouchers)
                .HasForeignKey(x => x.BookId);

            entity.HasOne(x => x.Provider)
                .WithMany(x => x.Vouchers)
                .HasForeignKey(x => x.ProviderId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(table =>
            {
                table.HasCheckConstraint("voucher_usage_positive", "\"UsageLimit\" >= 1");
                table.HasCheckConstraint("voucher_quota_nonnegative", "\"ProviderQuota\" >= 0");
            });
        });

        m.Entity<Order>(entity =>
        {
            entity.Property(x => x.Status).HasConversion<string>();
            entity.Property(x => x.Subtotal).HasPrecision(10, 3);
            entity.Property(x => x.DiscountAmount).HasPrecision(10, 3);
            entity.Property(x => x.Amount).HasPrecision(10, 3);

            entity.HasOne(x => x.Buyer)
                .WithMany()
                .HasForeignKey(x => x.BuyerUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Book)
                .WithMany()
                .HasForeignKey(x => x.BookId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        m.Entity<Payment>(entity =>
        {
            entity.Property(x => x.Status).HasConversion<string>();
            entity.Property(x => x.Amount).HasPrecision(10, 3);
            entity.HasIndex(x => new { x.Provider, x.GatewayReference }).IsUnique();
            entity.HasIndex(x => x.IdempotencyKey).IsUnique();
        });

        m.Entity<PurchasedBook>(entity =>
        {
            entity.Property(x => x.Status).HasConversion<string>();
            entity.Property(x => x.PriceSnapshot).HasPrecision(10, 3);

            entity.HasOne(x => x.Order)
                .WithOne(x => x.PurchasedBook)
                .HasForeignKey<PurchasedBook>(x => x.OrderId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Owner)
                .WithMany()
                .HasForeignKey(x => x.OwnerUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        m.Entity<CustomerVoucher>(entity =>
        {
            entity.Property(x => x.Status).HasConversion<string>();
            entity.Property(x => x.FaceValueSnapshot).HasPrecision(10, 3);
            entity.Property(x => x.DiscountTypeSnapshot).HasConversion<string>();
            entity.Property(x => x.DiscountValueSnapshot).HasPrecision(10, 3);

            entity.HasIndex(x => x.Code).IsUnique();
            entity.HasIndex(x => new { x.PurchasedBookId, x.VoucherId }).IsUnique();

            entity.ToTable(table => table.HasCheckConstraint(
                "customer_voucher_uses_nonnegative", "\"UsesRemaining\" >= 0"));
        });

        m.Entity<Redemption>(entity =>
        {
            entity.Property(x => x.FaceValueSnapshot).HasPrecision(10, 3);
            entity.Property(x => x.BillAmount).HasPrecision(10, 3);
            entity.Property(x => x.Status).HasConversion<string>();

            // Scanner information snapshot

            entity.Property(x => x.ScannerUserIdSnapshot)
                .IsRequired(false);

            entity.Property(x => x.ScannerNameSnapshot)
                .HasMaxLength(150)
                .IsRequired(false);

            entity.HasOne(x => x.CustomerVoucher)
                .WithMany(x => x.Redemptions)
                .HasForeignKey(x => x.CustomerVoucherId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Provider)
                .WithMany()
                .HasForeignKey(x => x.ProviderId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.ProviderUser)
                .WithMany()
                .HasForeignKey(x => x.ProviderUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        m.Entity<Gift>(entity =>
        {
            entity.Property(x => x.Status).HasConversion<string>();
            entity.HasIndex(x => x.OrderId).IsUnique();

            entity.HasOne(x => x.Order)
                .WithOne(x => x.Gift)
                .HasForeignKey<Gift>(x => x.OrderId);

            entity.HasOne(x => x.Sender)
                .WithMany()
                .HasForeignKey(x => x.SenderUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Recipient)
                .WithMany()
                .HasForeignKey(x => x.RecipientUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        m.Entity<PromoCode>(entity =>
        {
            entity.Property(x => x.DiscountType).HasConversion<string>();
            entity.Property(x => x.DiscountValue).HasPrecision(10, 3);
            entity.HasIndex(x => x.Code).IsUnique();
        });

        m.Entity<PromoCodeBook>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(x => new { x.PromoCodeId, x.BookId }).IsUnique();

            entity.HasOne(x => x.PromoCode)
                .WithMany(x => x.Books)
                .HasForeignKey(x => x.PromoCodeId);

            entity.HasOne(x => x.Book)
                .WithMany()
                .HasForeignKey(x => x.BookId);
        });

        m.Entity<OtpCode>()
            .HasIndex(x => new { x.MobileNumber, x.CreatedAt });

        m.Entity<WhatsAppMessage>(entity =>
        {
            entity.Property(x => x.DeliveryStatus).HasConversion<string>();

            entity.HasOne(x => x.Book)
                .WithMany()
                .HasForeignKey(x => x.BookId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.Voucher)
                .WithMany()
                .HasForeignKey(x => x.VoucherId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        m.Entity<Notification>(entity =>
        {
            entity.Property(x => x.Status).HasConversion<string>();

            entity.HasOne(x => x.User)
                .WithMany()
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.ProviderUser)
                .WithMany()
                .HasForeignKey(x => x.ProviderUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        m.Entity<DeviceToken>()
            .HasIndex(x => x.Token)
            .IsUnique();

        m.Entity<ActivityLog>(entity =>
        {
            entity.Property(x => x.Action).HasMaxLength(60);
            entity.Property(x => x.EntityType).HasMaxLength(60);
            entity.Property(x => x.ActorType).HasConversion<string>();

            entity.HasOne(x => x.Admin)
                  .WithMany()
                  .HasForeignKey(x => x.AdminId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}