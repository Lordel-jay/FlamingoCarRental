using System.ComponentModel.DataAnnotations;
using FlamingoCarRental.Models;
namespace FlamingoCarRental.ViewModels;

public class LoginVM
{
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}
public class RegisterVM
{
    [Required, Display(Name = "Full name")] public string FullName { get; set; } = "";
    [Required, EmailAddress] public string Email { get; set; } = "";
    [Display(Name = "Driving license no.")] public string? DrivingLicenseNo { get; set; }
    [Required, DataType(DataType.Password)] public string Password { get; set; } = "";
    [Required, DataType(DataType.Password), Compare("Password"), Display(Name = "Confirm password")] public string ConfirmPassword { get; set; } = "";
}
public class RentVM
{
    public int CarId { get; set; }
    public Car? Car { get; set; }
    [DataType(DataType.Date), Display(Name = "Pick-up date")] public DateTime StartDate { get; set; } = DateTime.Today;
    [DataType(DataType.Date), Display(Name = "Return date")] public DateTime EndDate { get; set; } = DateTime.Today.AddDays(1);
}
public class PayVM
{
    public int RentalId { get; set; }
    public decimal Amount { get; set; }
    public string CarName { get; set; } = "";
    [Required, Display(Name = "Card holder")] public string CardHolder { get; set; } = "";
    [Required, StringLength(19, MinimumLength = 12), Display(Name = "Card number")] public string CardNumber { get; set; } = "";
    [Required, Display(Name = "Expiry (MM/YY)")] public string Expiry { get; set; } = "";
    [Required, StringLength(4, MinimumLength = 3)] public string CVV { get; set; } = "";
}
public class RateVM
{
    public int RentalId { get; set; }
    public string CarName { get; set; } = "";
    [Range(1, 5, ErrorMessage = "Choose 1 to 5 stars")] public int Stars { get; set; } = 5;
    [StringLength(500)] public string? Comment { get; set; }
}
public record TopCar(string Name, double Avg, int Count);
public class DashboardVM
{
    public int TotalCars, AvailableCars, ActiveRentals, TotalClients, PendingPayments;
    public decimal Revenue;
    public List<Rental> Recent { get; set; } = new();
    public List<TopCar> TopCars { get; set; } = new();
}
