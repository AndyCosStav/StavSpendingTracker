using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using StavSpendingTracker.Domain.Entities;

namespace StavSpendingTracker.DAL;

public class SpendingDbContext(DbContextOptions<SpendingDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<PayPeriod> PayPeriods => Set<PayPeriod>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<UserSettings> UserSettings => Set<UserSettings>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<PayPeriod>(e =>
        {
            e.ToTable("pay_periods");
            e.HasKey(p => p.Id);
            e.Property(p => p.Salary).HasPrecision(12, 2);
            e.Property(p => p.Notes).HasMaxLength(500);
            e.HasIndex(p => new { p.UserId, p.StartDate }).IsUnique();
            e.HasOne<AppUser>().WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Expense>(e =>
        {
            e.ToTable("expenses");
            e.HasKey(x => x.Id);
            e.Property(x => x.Title).HasMaxLength(100).IsRequired();
            e.Property(x => x.Amount).HasPrecision(12, 2);
            e.Property(x => x.Notes).HasMaxLength(500);
            e.HasIndex(x => new { x.UserId, x.Date });
            e.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Category>(e =>
        {
            e.ToTable("categories");
            e.HasKey(c => c.Id);
            e.Property(c => c.Name).HasMaxLength(50).IsRequired();
            e.Property(c => c.Color).HasMaxLength(7).IsRequired();
            e.HasIndex(c => new { c.UserId, c.Name }).IsUnique();
            e.HasOne<AppUser>().WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<UserSettings>(e =>
        {
            e.ToTable("user_settings");
            e.HasKey(s => s.UserId);
            e.Property(s => s.CurrencySymbol).HasMaxLength(5).IsRequired();
            e.HasOne<AppUser>().WithOne().HasForeignKey<UserSettings>(s => s.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
