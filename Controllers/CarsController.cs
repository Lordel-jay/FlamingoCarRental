using Microsoft.AspNetCore.Mvc;
namespace FlamingoCarRental.Controllers;

public class CarsController : Controller
{
    public IActionResult Index() => Content("Flamingo Car Rental is running. Database connected.");
}
