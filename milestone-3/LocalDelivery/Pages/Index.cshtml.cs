using System.Security.Claims;
using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Pages;

public class IndexModel(IDb db) : AppPage(db)
{
    public bool Signin { get; private set; }

    public IActionResult OnGet(string signin)
    {
        Signin = signin == "1";
        var role = User.FindFirstValue(ClaimTypes.Role);
        if (role is null) return Page();
        TempData.Keep();
        return RedirectToPage($"/{role}/Index");
    }
}
