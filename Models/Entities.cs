using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
namespace FlamingoCarRental.Models;

public class ApplicationUser : IdentityUser
{
    [Required] public string FullName { get; set; } = "";
    public string? DrivingLicenseNo { get; set; }
    public List<Rental> Rentals { get; set; } = new();
}

public class Car
{
    public int Id { get; set; }
    [Required] public string Make { get; set; } = "";
    [Required] public string Model { get; set; } = "";
    public int Year { get; set; }
    [Required] public string PlateNumber { get; set; } = "";
    public string? ImageUrl { get; set; }
    public decimal PricePerDay { get; set; }
    public int Seats { get; set; }
    public string Transmission { get; set; } = "Automatic";
    public bool IsAvailable { get; set; } = true;
    public List<Rental> Rentals { get; set; } = new();
    public List<Rating> Ratings { get; set; } = new();
}

public enum RentalStatus { Pending, Active, Returned, Cancelled }

public class Rental
{
    public int Id { get; set; }
    public int CarId { get; set; }
    public Car? Car { get; set; }
    public string UserId { get; set; } = "";
    public ApplicationUser? User { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public decimal TotalPrice { get; set; }
    public RentalStatus Status { get; set; } = RentalStatus.Pending;
    public Payment? Payment { get; set; }
    public Rating? Rating { get; set; }
}

public enum PaymentStatus { Pending, Paid, Failed, Refunded }

public class Payment
{
    public int Id { get; set; }
    public int RentalId { get; set; }
    public Rental? Rental { get; set; }
    public decimal Amount { get; set; }
    public string Method { get; set; } = "Card";
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public DateTime? PaidOn { get; set; }
}

public class Rating
{
    public int Id { get; set; }
    public int RentalId { get; set; }
    public Rental? Rental { get; set; }
    public int CarId { get; set; }
    public Car? Car { get; set; }
    public string UserId { get; set; } = "";
    [Range(1, 5)] public int Stars { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
}
