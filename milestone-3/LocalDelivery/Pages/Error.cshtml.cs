using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LocalDelivery.Pages;

[IgnoreAntiforgeryToken]
public class ErrorModel : PageModel
{
    public bool Db { get; private set; }
    public int Status { get; private set; }

    public void OnGet(int? status) => Load(status);
    public void OnPost(int? status) => Load(status);

    private void Load(int? status)
    {
        Status = status ?? 500;
        Db = HttpContext.Features.Get<IExceptionHandlerPathFeature>()?.Error is DatabaseUnavailableException;
    }
}
