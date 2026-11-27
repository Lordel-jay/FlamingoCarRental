using FlamingoCarRental.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace FlamingoCarRental.Controllers;

public class CarsController : Controller
{
    private readonly AppDbContext _db;
    public CarsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? q)
    {
        var cars = _db.Cars.Include(c => c.Ratings).AsQueryable();
        if (!string.IsNullOrWhiteSpace(q)) cars = cars.Where(c => c.Make.Contains(q) || c.Model.Contains(q));
        ViewBag.Q = q;
        return View(await cars.OrderBy(c => c.Make).ToListAsync());
    }
}
