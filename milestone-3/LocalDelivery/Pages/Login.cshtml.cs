using System.Security.Claims;
using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Pages;

public class LoginModel(IDb db) : AppPage(db)
{
    [BindProperty(SupportsGet = true)] public string Type { get; set; }
    public string Username { get; private set; }
    public string Error { get; private set; }

    private IActionResult HomeIfSignedIn() =>
        User.FindFirstValue(ClaimTypes.Role) is { } role ? RedirectToPage($"/{role}/Index") : null;

    public IActionResult OnGet() => HomeIfSignedIn() ?? Page();

    public async Task<IActionResult> OnPostAsync(string username, string password)
    {
        Username = username?.Trim();
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
        {
            Error = "Enter your username and your password.";
            return Page();
        }

        // Type is one of the four route values, so the function name never comes from free text.
        var function = Type switch
        {
            "Admin" => "AdminLoginValidation",
            "Partner" => "PartnerLoginValidation",
            "Rider" => "RiderLoginValidation",
            _ => "CustomerLoginValidation",
        };
        // A longer value would be cut to 30 characters by the function and could match by accident.
        var ok = username.Length <= 30 && password.Length <= 30 && Convert.ToBoolean(
            await Db.Value($"SELECT dbo.{function}(@u, @p) AS value", ("u", Username), ("p", password)) ?? false);
        if (!ok)
        {
            Error = "Wrong username or password. Check both and try again, and make sure you chose the right user type.";
            return Page();
        }

        var id = Convert.ToInt32(await Db.Value("SELECT dbo.h_GetUserId(@u) AS value", ("u", Username)));
        var name = Type switch
        {
            "Admin" => (await Db.One("SELECT admin_name AS n FROM dbo.h_AdminProfile(@id)", ("id", id)))?.S("n"),
            "Rider" => (await Db.One("SELECT rider_name AS n FROM dbo.h_RiderProfile(@id)", ("id", id)))?.S("n"),
            "Customer" => (await Db.One("SELECT customer_name AS n FROM dbo.h_CustomerProfile(@id)", ("id", id)))?.S("n"),
            _ => Username,
        };
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, id.ToString()), new Claim(ClaimTypes.Name, name ?? Username), new Claim(ClaimTypes.Role, Type),
        ], CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(identity));
        return RedirectToPage($"/{Type}/Index");
    }
}
