# Flamingo Car Rental - ASP.NET Core 8 MVC + EF Core + SQLite

## Run
1. Install the .NET 8 SDK.
2. Visual Studio: open FlamingoCarRental.csproj and press F5.  Or: `dotnet run` then open http://localhost:5080
3. flamingo.db is created automatically with sample cars. If you ever hit a schema error, delete flamingo.db and run again.

## Logins
- Admin:  http://localhost:5080/Admin/Auth/Login  ->  admin@flamingo.com / Admin@12345
- Client: sign up from the home page (password needs upper, lower, digit, symbol).

## Test flow
Client: sign up > pick car > book > pay > My Rentals.
Admin: Rented Cars > Mark returned.  Client: My Rentals > Rate car.  Admin: Dashboard / Payments.
