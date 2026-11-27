using FlamingoCarRental.Data;
using FlamingoCarRental.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
{
    connectionString = "Data Source=flamingo.db";
}

builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(connectionString));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(o =>
{
    o.Password.RequiredLength = 8;
    o.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.AccessDeniedPath = "/Account/AccessDenied";
    o.Events.OnRedirectToLogin = ctx =>
    {
        var login = ctx.Request.Path.StartsWithSegments("/Admin") ? "/Admin/Auth/Login" : "/Account/Login";
        ctx.Response.Redirect(login + "?returnUrl=" + Uri.EscapeDataString(ctx.Request.Path + ctx.Request.QueryString));
        return Task.CompletedTask;
    };
});

builder.Services.AddControllersWithViews();

var app = builder.Build();

var inCulture = new CultureInfo("en-IN");
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(inCulture),
    SupportedCultures = new List<CultureInfo> { inCulture },
    SupportedUICultures = new List<CultureInfo> { inCulture }
});

app.UseStaticFiles();

// Serve admin-uploaded car pictures from a folder outside the project
var uploadFolder = Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "FlamingoUploads", "carimages"));
Directory.CreateDirectory(uploadFolder);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadFolder),
    RequestPath = "/carimages"
});

app.UseRouting();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllerRoute("areas", "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllerRoute("default", "{controller=Cars}/{action=Index}/{id?}");

using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;
    var db = sp.GetRequiredService<AppDbContext>();
    await db.Database.EnsureCreatedAsync();

    var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var r in new[] { "Admin", "Client" })
    {
        if (!await roles.RoleExistsAsync(r))
        {
            await roles.CreateAsync(new IdentityRole(r));
        }
    }

    var users = sp.GetRequiredService<UserManager<ApplicationUser>>();

    // Collect every admin to seed: the original single AdminSeed + the AdminAccounts list.
    var adminsToSeed = new List<(string Email, string Password, string FullName)>();

    var legacy = app.Configuration.GetSection("AdminSeed");
    if (!string.IsNullOrWhiteSpace(legacy["Email"]) && !string.IsNullOrWhiteSpace(legacy["Password"]))
    {
        adminsToSeed.Add((legacy["Email"]!, legacy["Password"]!, "Flamingo Admin"));
    }

    foreach (var a in app.Configuration.GetSection("AdminAccounts").GetChildren())
    {
        var aEmail = a["Email"];
        var aPassword = a["Password"];
        if (string.IsNullOrWhiteSpace(aEmail) || string.IsNullOrWhiteSpace(aPassword)) continue;
        adminsToSeed.Add((aEmail, aPassword, string.IsNullOrWhiteSpace(a["FullName"]) ? aEmail : a["FullName"]!));
    }

    foreach (var (email, password, fullName) in adminsToSeed)
    {
        var existing = await users.FindByEmailAsync(email);
        if (existing is null)
        {
            var admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FullName = fullName,
                EmailConfirmed = true
            };

            var created = await users.CreateAsync(admin, password);
            if (created.Succeeded)
            {
                await users.AddToRoleAsync(admin, "Admin");
            }
            else
            {
                Console.WriteLine($"[AdminSeed] Could not create {email}: {string.Join("; ", created.Errors.Select(e => e.Description))}");
            }
        }
        else if (!await users.IsInRoleAsync(existing, "Admin"))
        {
            // Account already exists (e.g. registered as a client) - promote it.
            await users.AddToRoleAsync(existing, "Admin");
        }
    }


    var seedCars = new List<Car>
{
    new Car
    {
        Make = "Toyota", Model = "Corolla", Year = 2022, PlateNumber = "GJ12K3320", PricePerDay = 2000, Seats = 5, ImageUrl = "/carimages/ToyotaCorolla.webp"},
    new Car
    {
        Make = "Honda", Model = "Civic", Year = 2021, PlateNumber = "GJ22L1122", PricePerDay = 2000, Seats = 5, ImageUrl = "/carimages/ihonda-civic.webp"},
    new Car
    {
        Make = "Suzuki", Model = "Swift", Year = 2023, PlateNumber = "GJ68X5245", PricePerDay = 2100, Seats = 4, Transmission = "Manual", ImageUrl = "/carimages/ssuzuki-swift.webp"},
    new Car
    {
        Make = "Toyota", Model = "Land Cruiser", Year = 2020, PlateNumber = "GJ00R8888", PricePerDay = 3000, Seats = 7, ImageUrl = "/carimages/toyota-land-cruiser.webp"},
    new Car
    {
        Make = "Bentley", Model = "Continental", Year = 2025, PlateNumber = "GJ00T0001", PricePerDay = 5000, Seats = 4, Transmission = "Automatic", ImageUrl = "/carimages/bentleyContinentalgt.webp"},
    new Car
    {
        Make = "G Wagon", Model = "Brabus", Year = 2026, PlateNumber = "GJ10A1010", PricePerDay = 5500, Seats = 5, Transmission = "Manual", ImageUrl = "/carimages/brabusgwagon.webp"},
    new Car
    {
        Make = "Bugatti", Model = "Chiron", Year = 2006, PlateNumber = "GJ20B2020", PricePerDay = 4500, Seats = 4, Transmission = "Automatic", ImageUrl = "/carimages/chiron.webp"},
    new Car
    {
        Make = "Dodge", Model = "Hellcat", Year = 2023, PlateNumber = "GJ30C3030", PricePerDay = 4100, Seats = 4, Transmission = "Manual", ImageUrl = "/carimages/Dodgehellcat.webp"},
    new Car
    {
        Make = "Ferrari", Model = "SF90 Spider", Year = 2026, PlateNumber = "GJ40D4040", PricePerDay = 21000, Seats = 2, Transmission = "Automatic", ImageUrl = "/carimages/spidersf90.jpg"},
    new Car
    {
        Make = "Lamborghini", Model = "Aventador", Year = 2020, PlateNumber = "GJ50E5050", PricePerDay = 3000, Seats = 2, Transmission = "Automatic", ImageUrl = "/carimages/avantador1.webp"},
    new Car
    {
        Make = "Range Rover", Model = "Sport SV", Year = 2026, PlateNumber = "GJ60F6060", PricePerDay = 10000, Seats = 5, Transmission = "Automatic", ImageUrl = "/carimages/Range-Rover-Sport-SV-4.webp"},
    new Car
    {
        Make = "Rolls Royce", Model = "Mansory", Year = 2025, PlateNumber = "GJ70G7070", PricePerDay = 22000, Seats = 4, Transmission = "Automatic", ImageUrl = "/carimages/rollsroyce.webp"},
    new Car
     {
        Make = "Lamborghini", Model = "Urus", Year = 2024, PlateNumber = "GJ60H8080", PricePerDay = 17000, Seats = 5, Transmission = "Automatic", ImageUrl = "/carimages/uruswebp.webp"}

};

    // Insert new cars or correct existing seeded records.
    foreach (var sc in seedCars)
    {
        var existing = await db.Cars.FirstOrDefaultAsync(
            c => c.PlateNumber == sc.PlateNumber);
        if (existing == null)
        {
            db.Cars.Add(sc);
        }
        else
        {
            // Always correct the image path, including old database records.
            existing.ImageUrl = sc.ImageUrl;
        }
    }

    // Correct image paths for ALL existing cars, including BMW M16.
    foreach (var car in db.Cars)
    {
        string make = car.Make.Trim().ToLowerInvariant();
        string model = car.Model.Trim().ToLowerInvariant();

        string? correctImage = (make, model) switch
        {
            ("bmw", _) => "/carimages/BMW.webp",
            ("toyota", "corolla") => "/carimages/ToyotaCorolla.webp",
            ("bentley", _) => "/carimages/bentleyContinentalgt.webp",
            ("bugatti", _) => "/carimages/chiron.webp",
            ("dodge", _) => "/carimages/dodgehellcat.webp",
            ("ferrari", _) => "/carimages/spidersf90.webp",
            ("lamborghini", "urus") => "/carimages/uruswebp.webp",
            ("lamborghini", _) => "/carimages/aventador1.webp",
            ("range rover", _) => "/carimages/Range-Rover-Sport-SV-4.webp",
            ("rolls royce", _) => "/carimages/rollsroyce.webp",
            ("g wagon", _) => "/carimages/brabusgwagon.webp",
            _ => null
        };
        

        if (correctImage != null)
        {
            car.ImageUrl = correctImage;
        }
    }
    await db.SaveChangesAsync();
}
app.Run();