using FlamingoCarRental.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
namespace FlamingoCarRental.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }
    public DbSet<Car> Cars => Set<Car>();
    public DbSet<Rental> Rentals => Set<Rental>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Rating> Ratings => Set<Rating>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);
        b.Entity<Car>().HasIndex(c => c.PlateNumber).IsUnique();
        b.Entity<Car>().Property(c => c.PricePerDay).HasPrecision(10, 2);
        b.Entity<Rental>().Property(r => r.TotalPrice).HasPrecision(10, 2);
        b.Entity<Payment>().Property(p => p.Amount).HasPrecision(10, 2);
        b.Entity<Rental>().HasOne(r => r.Payment).WithOne(p => p.Rental).HasForeignKey<Payment>(p => p.RentalId);
        b.Entity<Rental>().HasOne(r => r.Rating).WithOne(x => x.Rental).HasForeignKey<Rating>(x => x.RentalId).OnDelete(DeleteBehavior.NoAction);
        b.Entity<Rating>().HasOne(x => x.Car).WithMany(c => c.Ratings).HasForeignKey(x => x.CarId).OnDelete(DeleteBehavior.NoAction);
    }
}
