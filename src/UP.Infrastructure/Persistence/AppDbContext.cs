using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

using UP.Domain.Currencies;
using UP.Domain.Customers;
using UP.Domain.HistoryRecords;
using UP.Domain.Images;
using UP.Domain.Languages;
using UP.Domain.Orders;
using UP.Domain.Products;
using UP.Domain.Settings;
using UP.Infrastructure.Auth;
using UP.Infrastructure.Identity;
using UP.Infrastructure.Products;

namespace UP.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<Product> Products => Set<Product>();

    public DbSet<HistoryRecord> HistoryRecords => Set<HistoryRecord>();

    public DbSet<Customer> Customers => Set<Customer>();

    public DbSet<Currency> Currencies => Set<Currency>();

    public DbSet<Language> Languages => Set<Language>();

    public DbSet<UserSettings> UserSettings => Set<UserSettings>();

    public DbSet<Order> Orders => Set<Order>();

    public DbSet<Image> Images => Set<Image>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.HasPostgresExtension("hstore");
        ProductTextFunctions.Register(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
