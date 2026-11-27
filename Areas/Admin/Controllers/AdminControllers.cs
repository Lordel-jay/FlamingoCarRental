using FlamingoCarRental.Data;
using FlamingoCarRental.Models;
using FlamingoCarRental.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace FlamingoCarRental.Areas.Admin.Controllers;

[Area("Admin"), AllowAnonymous]
public class AuthController : Controller
{
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly UserManager<ApplicationUser> _users;
    public AuthController(SignInManager<ApplicationUser> s, UserManager<ApplicationUser> u) { _signIn = s; _users = u; }

    [HttpGet] public IActionResult Login(string? returnUrl = null) => View(new LoginVM { ReturnUrl = returnUrl });

    [HttpPost]
    public async Task<IActionResult> Login(LoginVM m)
    {
        if (!ModelState.IsValid) return View(m);
        var user = await _users.FindByEmailAsync(m.Email);
        if (user == null || !await _users.IsInRoleAsync(user, "Admin")
            || !(await _signIn.PasswordSignInAsync(user, m.Password, m.RememberMe, false)).Succeeded)
        {
            ModelState.AddModelError("", "Invalid admin credentials.");
            return View(m);
        }
        return Url.IsLocalUrl(m.ReturnUrl) ? Redirect(m.ReturnUrl!) : RedirectToAction("Index", "Dashboard");
    }

    [HttpPost]
    public async Task<IActionResult> Logout() { await _signIn.SignOutAsync(); return RedirectToAction("Login"); }
}

[Area("Admin"), Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _users;
    public DashboardController(AppDbContext db, UserManager<ApplicationUser> u) { _db = db; _users = u; }

    public async Task<IActionResult> Index()
    {
        // decimals are summed in memory because SQLite cannot aggregate decimals
        var paid = await _db.Payments.Where(p => p.Status == PaymentStatus.Paid).Select(p => p.Amount).ToListAsync();
        var cars = await _db.Cars.Include(c => c.Ratings).ToListAsync();
        var vm = new DashboardVM
        {
            TotalCars = cars.Count,
            AvailableCars = cars.Count(c => c.IsAvailable),
            ActiveRentals = await _db.Rentals.CountAsync(r => r.Status == RentalStatus.Active),
            TotalClients = (await _users.GetUsersInRoleAsync("Client")).Count,
            PendingPayments = await _db.Payments.CountAsync(p => p.Status == PaymentStatus.Pending),
            Revenue = paid.Sum(),
            Recent = await _db.Rentals.Include(r => r.Car).Include(r => r.User).OrderByDescending(r => r.Id).Take(8).ToListAsync(),
            TopCars = cars.Where(c => c.Ratings.Any())
                .Select(c => new TopCar(c.Make + " " + c.Model, c.Ratings.Average(x => x.Stars), c.Ratings.Count))
                .OrderByDescending(t => t.Avg).Take(5).ToList()
        };
        return View(vm);
    }
}

[Area("Admin"), Authorize(Roles = "Admin")]
public class CarsController : Controller
{
    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;
    public CarsController(AppDbContext db, IWebHostEnvironment env) { _db = db; _env = env; }

    public async Task<IActionResult> Available() => View(await _db.Cars.Where(c => c.IsAvailable).OrderBy(c => c.Make).ToListAsync());

    [HttpGet] public IActionResult Create() => View(new Car { Year = DateTime.Today.Year, Seats = 5 });

    [HttpPost]
    public async Task<IActionResult> Create([Bind("Make,Model,Year,PlateNumber,ImageUrl,PricePerDay,Seats,Transmission")] Car car, IFormFile? imageFile)
    {
        if (car.PricePerDay <= 0) ModelState.AddModelError("PricePerDay", "Price must be greater than 0.");
        if (await _db.Cars.AnyAsync(c => c.PlateNumber == car.PlateNumber)) ModelState.AddModelError("PlateNumber", "Plate number already exists.");

        var hasFile = imageFile != null && imageFile.Length > 0;
        var allowed = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif" };
        var ext = hasFile ? Path.GetExtension(imageFile!.FileName).ToLowerInvariant() : "";
        if (hasFile && !allowed.Contains(ext)) ModelState.AddModelError("ImageUrl", "Please upload a JPG, PNG, WEBP or GIF image.");
        else if (hasFile && imageFile!.Length > 5 * 1024 * 1024) ModelState.AddModelError("ImageUrl", "Image must be 5 MB or smaller.");

        if (!ModelState.IsValid) return View(car);

        if (hasFile)
        {
            var folder = Path.GetFullPath(Path.Combine(_env.ContentRootPath, "..", "FlamingoUploads", "carimages"));
            Directory.CreateDirectory(folder);

            var fileName = $"{Guid.NewGuid():N}{ext}";
            using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
            {
                await imageFile!.CopyToAsync(stream);
            }
            car.ImageUrl = "/carimages/" + fileName;
        }

        car.IsAvailable = true;
        _db.Cars.Add(car);
        await _db.SaveChangesAsync();
        TempData["Msg"] = "Car added.";
        return RedirectToAction(nameof(Available));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var car = await _db.Cars.Include(c => c.Rentals).FirstOrDefaultAsync(c => c.Id == id);
        if (car == null) return NotFound();
        if (car.Rentals.Any()) TempData["Msg"] = "Cannot delete a car that has rental history.";
        else { _db.Cars.Remove(car); await _db.SaveChangesAsync(); TempData["Msg"] = "Car deleted."; }
        return RedirectToAction(nameof(Available));
    }
}
[Area("Admin"), Authorize(Roles = "Admin")]
public class RentalsController : Controller
{
    private readonly AppDbContext _db;
    public RentalsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Rented() =>
        View(await _db.Rentals.Include(r => r.Car).Include(r => r.User).Where(r => r.Status == RentalStatus.Active).OrderBy(r => r.EndDate).ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Return(int id)
    {
        var r = await _db.Rentals.Include(x => x.Car).FirstOrDefaultAsync(x => x.Id == id && x.Status == RentalStatus.Active);
        if (r == null) return NotFound();
        r.Status = RentalStatus.Returned;
        r.Car!.IsAvailable = true;
        await _db.SaveChangesAsync();
        TempData["Msg"] = "Car marked as returned. The client can now rate it.";
        return RedirectToAction(nameof(Rented));
    }
}

[Area("Admin"), Authorize(Roles = "Admin")]
public class PaymentsController : Controller
{
    private readonly AppDbContext _db;
    public PaymentsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(PaymentStatus? status)
    {
        var q = _db.Payments.Include(p => p.Rental).ThenInclude(r => r!.Car).Include(p => p.Rental).ThenInclude(r => r!.User).AsQueryable();
        if (status != null) q = q.Where(p => p.Status == status);
        ViewBag.Status = status;
        return View(await q.OrderByDescending(p => p.Id).ToListAsync());
    }
}
