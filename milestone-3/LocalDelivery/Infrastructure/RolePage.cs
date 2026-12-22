using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace LocalDelivery.Infrastructure;

public abstract class AppPage(IDb db) : PageModel
{
    protected IDb Db { get; } = db;

    protected void Ok(string text) { TempData["flash"] = text; TempData["flashKind"] = "ok"; }
    protected void Fail(string text) { TempData["flash"] = text; TempData["flashKind"] = "bad"; }

    /// <summary>Shows the outcome of a procedure; true when it succeeded.</summary>
    protected bool Report(string action, int code, string success)
    {
        if (code == 0) Ok(success); else Fail(Messages.For(action, code));
        return code == 0;
    }

    /// <summary>Text of a small form: false (and a message) when it is too long or cannot be stored.</summary>
    protected bool TextFits(string what, string text, int max)
    {
        if (text?.Length > max) Fail($"The {what} is too long. Use at most {max} characters.");
        else if (text?.All(LatinAttribute.Storable) == false) Fail($"The {what} can contain English letters, digits and common symbols only. Change it and try again.");
        else return true;
        return false;
    }

    /// <summary>Actions that cannot be undone run only after the confirmation window was accepted (3.1.f).</summary>
    protected bool Confirmed()
    {
        if (Request.Form["confirmed"] == "1") return true;
        Fail("Nothing was changed. This action cannot be undone, so confirm it in the window that opens when you press the button.");
        return false;
    }

    /// <summary>False (and an error message) when the posted form did not pass its checks.</summary>
    protected bool FormValid()
    {
        if (ModelState.IsValid) return true;
        var errors = ModelState.Values.SelectMany(v => v.Errors)
            .Select(e => string.IsNullOrEmpty(e.ErrorMessage) ? "A value is not valid." : e.ErrorMessage).Distinct();
        Fail(string.Join(" ", errors));
        return false;
    }
}

/// <summary>A page for a signed-in user. Loads the profile of that user on every request, so the
/// page always works with the id of the session and never with an id from the form (3.1.d).</summary>
public abstract class RolePage(IDb db, string role) : AppPage(db)
{
    public int Uid { get; private set; }
    public Row Me { get; private set; }
    public string RoleName => role;

    private string ProfileSql => role switch
    {
        "Admin" => "SELECT * FROM dbo.h_AdminProfile(@id)",
        "Partner" => "SELECT @id AS partner_id",
        "Rider" => "SELECT * FROM dbo.h_RiderProfile(@id)",
        _ => "SELECT * FROM dbo.h_CustomerProfile(@id)",
    };

    protected virtual bool Allowed => true;

    public override async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        Uid = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "0");
        Me = await Db.One(ProfileSql, ("id", Uid));
        if (Me is null)
        {
            await HttpContext.SignOutAsync();
            Fail("Your session has ended. Log in again to continue.");
            context.Result = RedirectToPage("/Index");
            return;
        }
        if (!Allowed) { context.Result = RedirectToPage("/Denied"); return; }
        ViewData["Me"] = Me;
        if (role == "Customer" && context.HandlerMethod?.HttpMethod == "Get")
            ViewData["CartCount"] = Convert.ToInt32(await Db.Value(
                "SELECT ISNULL(SUM(quantity), 0) AS value FROM dbo.h_CartItems(dbo.h_MyActiveCart(@id))", ("id", Uid)) ?? 0);
        await next();
    }
}

public abstract class AdminPage(IDb db) : RolePage(db, "Admin")
{
    public bool IsSuper => Me?.S("role") == "Super Admin";
}
public abstract class SuperAdminPage(IDb db) : AdminPage(db)
{
    protected override bool Allowed => IsSuper;
}
public abstract class PartnerPage(IDb db) : RolePage(db, "Partner")
{
    protected Task<Row> MyBusiness() => Db.One("SELECT * FROM dbo.h_MyBusiness(@id)", ("id", Uid));
}
public abstract class RiderPage(IDb db) : RolePage(db, "Rider");
public abstract class CustomerPage(IDb db) : RolePage(db, "Customer")
{
    public bool HasAddress => !Me.Null("active_address_id");

    public async Task<int?> MyCart()
    {
        var id = await Db.Value("SELECT dbo.h_MyActiveCart(@id) AS value", ("id", Uid));
        return id is null ? null : Convert.ToInt32(id);
    }

    protected async Task<bool> OwnsOrder(int orderId) =>
        await Db.One("SELECT order_id FROM dbo.My_Order_History(@id) WHERE order_id = @o", ("id", Uid), ("o", orderId)) != null;

    /// <summary>Add a product to the cart of the active address (used on the business and favorites pages).</summary>
    protected async Task AddToCart(int productId, int quantity, string notes)
    {
        var cart = await MyCart();
        if (cart is null) { Fail("You have no cart for your active address yet. Create a cart first, then add products."); return; }
        if (!TextFits("note", notes, 255)) return;
        var rc = await Db.Exec("Add_To_Cart", ("cart_id", cart), ("product_id", productId), ("quantity", quantity), ("notes", notes));
        Report("Add_To_Cart", rc, "Added to your cart.");
    }

    protected async Task CreateCart() =>
        Report("Create_Cart", await Db.Exec("Create_Cart", ("customer_id", Uid)), $"A new cart was created for {Me.S("active_address")}.");

    protected async Task ToggleFavorite(int id, string type, bool isFavorite)
    {
        var rc = await Db.Exec("Toggle_Favorite", ("customer_id", Uid), ("item_id", id), ("item_type", type));
        Report("Toggle_Favorite", rc, isFavorite ? "Removed from your favorites." : "Added to your favorites.");
    }
}
