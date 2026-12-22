using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Pages;

public class LogoutModel(IDb db) : AppPage(db)
{
    public IActionResult OnGet() => RedirectToPage("/Index");
    public async Task<IActionResult> OnPostAsync()
    {
        await HttpContext.SignOutAsync();
        Ok("You are logged out.");
        return RedirectToPage("/Index");
    }
}
