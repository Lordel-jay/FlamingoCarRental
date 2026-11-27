using FlamingoCarRental.Data;
using FlamingoCarRental.Models;
using FlamingoCarRental.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace FlamingoCarRental.Controllers;

[Authorize(Roles = "Client")]
public class RentalsController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    public RentalsController(AppDbContext db, UserManager<ApplicationUser> users) { _db = db; _users = users; }
    private string Uid => _users.GetUserId(User)!;

    [HttpGet]
    public async Task<IActionResult> Create(int carId)
    {
        var car = await _db.Cars.FindAsync(carId);
        if (car == null) return NotFound();
        return View(new RentVM { CarId = carId, Car = car });
    }

    [HttpPost]
    public async Task<IActionResult> Create(RentVM m)
    {
        var car = await _db.Cars.FindAsync(m.CarId);
        if (car == null) return NotFound();
        m.Car = car;
        if (m.StartDate.Date < DateTime.Today) ModelState.AddModelError("", "Pick-up date cannot be in the past.");
        if (m.EndDate.Date <= m.StartDate.Date) ModelState.AddModelError("", "Return date must be after pick-up date.");
        if (!car.IsAvailable) ModelState.AddModelError("", "Sorry, this car is currently rented out.");
        var s = m.StartDate.Date; var e = m.EndDate.Date;
        if (await _db.Rentals.AnyAsync(r => r.CarId == car.Id && (r.Status == RentalStatus.Pending || r.Status == RentalStatus.Active) && r.StartDate < e && s < r.EndDate))
            ModelState.AddModelError("", "The car is already booked for those dates.");
        if (!ModelState.IsValid) return View(m);

        var days = (e - s).Days;
        var rental = new Rental { CarId = car.Id, UserId = Uid, StartDate = s, EndDate = e, TotalPrice = days * car.PricePerDay };
        rental.Payment = new Payment { Amount = rental.TotalPrice };
        _db.Rentals.Add(rental);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Pay), new { id = rental.Id });
    }

    public async Task<IActionResult> History()
    {
        var list = await _db.Rentals.Include(r => r.Car).Include(r => r.Payment).Include(r => r.Rating)
            .Where(r => r.UserId == Uid).OrderByDescending(r => r.Id).ToListAsync();
        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> Pay(int id)
    {
        var r = await _db.Rentals.Include(x => x.Car).FirstOrDefaultAsync(x => x.Id == id && x.UserId == Uid && x.Status == RentalStatus.Pending);
        if (r == null) return NotFound();
        return View(new PayVM { RentalId = id, Amount = r.TotalPrice, CarName = r.Car!.Make + " " + r.Car.Model });
    }

    [HttpPost]
    public async Task<IActionResult> Pay(PayVM m)
    {
        var r = await _db.Rentals.Include(x => x.Car).Include(x => x.Payment).FirstOrDefaultAsync(x => x.Id == m.RentalId && x.UserId == Uid && x.Status == RentalStatus.Pending);
        if (r == null) return NotFound();
        m.Amount = r.TotalPrice; m.CarName = r.Car!.Make + " " + r.Car.Model;
        if (!ModelState.IsValid) return View(m);
        // Simulated payment: card details are NOT stored. Replace with a real gateway (e.g. Stripe) later.
        r.Payment!.Status = PaymentStatus.Paid;
        r.Payment.PaidOn = DateTime.UtcNow;
        r.Payment.Method = "Card ****" + m.CardNumber[^4..];
        r.Status = RentalStatus.Active;
        r.Car.IsAvailable = false;
        await _db.SaveChangesAsync();
        TempData["Msg"] = "Payment successful. Enjoy your ride!";
        return RedirectToAction(nameof(History));
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var r = await _db.Rentals.Include(x => x.Payment).FirstOrDefaultAsync(x => x.Id == id && x.UserId == Uid && x.Status == RentalStatus.Pending);
        if (r == null) return NotFound();
        r.Status = RentalStatus.Cancelled; r.Payment!.Status = PaymentStatus.Failed;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(History));
    }

    [HttpGet]
    public async Task<IActionResult> Rate(int id)
    {
        var r = await _db.Rentals.Include(x => x.Car).Include(x => x.Rating).FirstOrDefaultAsync(x => x.Id == id && x.UserId == Uid && x.Status == RentalStatus.Returned && x.Rating == null);
        if (r == null) return NotFound();
        return View(new RateVM { RentalId = id, CarName = r.Car!.Make + " " + r.Car.Model });
    }

    [HttpPost]
    public async Task<IActionResult> Rate(RateVM m)
    {
        var r = await _db.Rentals.Include(x => x.Rating).FirstOrDefaultAsync(x => x.Id == m.RentalId && x.UserId == Uid && x.Status == RentalStatus.Returned && x.Rating == null);
        if (r == null) return NotFound();
        if (!ModelState.IsValid) return View(m);
        _db.Ratings.Add(new Rating { RentalId = r.Id, CarId = r.CarId, UserId = Uid, Stars = m.Stars, Comment = m.Comment });
        await _db.SaveChangesAsync();
        TempData["Msg"] = "Thanks for your rating!";
        return RedirectToAction(nameof(History));
    }
}
