using Microsoft.EntityFrameworkCore;
using Waffar.Models;

namespace Waffar.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Offer> Offers => Set<Offer>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<CartItem> CartItems => Set<CartItem>(); 

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<User>().HasIndex(u => u.Phone).IsUnique();
        b.Entity<Favorite>().HasKey(f => new { f.CustomerId, f.RestaurantId });
        b.Entity<CartItem>().HasIndex(c => new { c.CustomerId, c.OfferId }).IsUnique(); // ← السطر الجديد الثاني

        // SQL Server يرفض تعدد مسارات الحذف المتسلسل
        foreach (var fk in b.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            fk.DeleteBehavior = DeleteBehavior.Restrict;
    }
}