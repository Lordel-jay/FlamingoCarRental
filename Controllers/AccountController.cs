using FlamingoCarRental.Models;
using FlamingoCarRental.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
namespace FlamingoCarRental.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    public AccountController(UserManager<ApplicationUser> u, SignInManager<ApplicationUser> s) { _users = u; _signIn = s; }

    [HttpGet] public IActionResult Login(string? returnUrl = null) => View(new LoginVM { ReturnUrl = returnUrl });

    [HttpPost]
    public async Task<IActionResult> Login(LoginVM m)
    {
        if (!ModelState.IsValid) return View(m);
        var r = await _signIn.PasswordSignInAsync(m.Email, m.Password, m.RememberMe, false);
        if (r.Succeeded) return Url.IsLocalUrl(m.ReturnUrl) ? Redirect(m.ReturnUrl!) : RedirectToAction("Index", "Cars");
        ModelState.AddModelError("", "Invalid email or password.");
        return View(m);
    }

    [HttpGet] public IActionResult Register() => View(new RegisterVM());

    [HttpPost]
    public async Task<IActionResult> Register(RegisterVM m)
    {
        if (!ModelState.IsValid) return View(m);
        var u = new ApplicationUser { UserName = m.Email, Email = m.Email, FullName = m.FullName, DrivingLicenseNo = m.DrivingLicenseNo };
        var res = await _users.CreateAsync(u, m.Password);
        if (!res.Succeeded)
        {
            foreach (var e in res.Errors) ModelState.AddModelError("", e.Description);
            return View(m);
        }
        await _users.AddToRoleAsync(u, "Client");
        await _signIn.SignInAsync(u, false);
        return RedirectToAction("Index", "Cars");
    }

    [HttpPost]
    public async Task<IActionResult> Logout() { await _signIn.SignOutAsync(); return RedirectToAction("Index", "Cars"); }

    public IActionResult AccessDenied() => View();
}
