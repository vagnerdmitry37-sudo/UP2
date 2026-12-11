using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

using UP.Domain.ContentLanguages;
using UP.Domain.Currencies;
using UP.Domain.Customers;
using UP.Domain.HistoryRecords;
using UP.Domain.Images;
using UP.Domain.MeetingPoints;
using UP.Domain.Orders;
using UP.Domain.Products;
using UP.Domain.Schedules;
using UP.Domain.Settings;
using UP.Domain.Vehicles;
using UP.Infrastructure.Auth;
using UP.Infrastructure.Identity;
using UP.Infrastructure.Products;
using UP.Infrastructure.Translations;

namespace UP.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<HistoryRecord> HistoryRecords => Set<HistoryRecord>();

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Currency> Currencies => Set<Currency>();

    public DbSet<ContentLanguage> ContentLanguages => Set<ContentLanguage>();

    public DbSet<UserSettings> UserSettings => Set<UserSettings>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<Image> Images => Set<Image>();

    public DbSet<MeetingPoint> MeetingPoints => Set<MeetingPoint>();

    public DbSet<Vehicle> Vehicles => Set<Vehicle>();

    public DbSet<Schedule> Schedules => Set<Schedule>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.HasPostgresExtension("hstore");
        TranslatedTextFunctions.Register(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
