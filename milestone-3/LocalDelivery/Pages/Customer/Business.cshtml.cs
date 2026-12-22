using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Pages.Customer;

public class BusinessModel(IDb db) : CustomerPage(db)
{
    [BindProperty(SupportsGet = true)] public int Id { get; set; }
    public Row B { get; private set; }
    public List<Row> Products { get; private set; }
    public List<Row> Phones { get; private set; }
    public HashSet<int> Favorites { get; private set; }
    public bool IsFavorite { get; private set; }
    public int? CartId { get; private set; }
    public List<Row> CartItems { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync()
    {
        B = await Db.One("SELECT d.*, r.ratings_count, t.business_type, t.tag, t.cuisine_type, t.delivery_fee FROM dbo.h_BusinessDetails(@b) d JOIN dbo.BusinessRatingsSummary r ON r.business_id = d.business_id JOIN dbo.t65_BusinessTags t ON t.business_id = d.business_id WHERE d.status IN ('Active', 'Suspended')", ("b", Id));
        if (B is null)
        {
            Fail("This business is not on the platform. Search for another one.");
            return RedirectToPage("Browse");
        }
        Products = await Db.Query("SELECT * FROM dbo.h_BusinessProducts(@b) ORDER BY category, product_name", ("b", Id));
        Phones = await Db.Query("SELECT phone FROM dbo.h_BusinessPhones(@b)", ("b", Id));
        Favorites = (await Db.Query("SELECT product_id FROM dbo.My_Favorites(@id)", ("id", Uid))).Select(r => r.I("product_id")).ToHashSet();
        IsFavorite = await Db.One("SELECT business_id FROM dbo.t65_MyFavoriteBusinesses(@id) WHERE business_id = @b", ("id", Uid), ("b", Id)) is not null;
        CartId = await MyCart();
        if (CartId is not null) CartItems = await Db.Query("SELECT * FROM dbo.h_CartItems(@c) ORDER BY business_name, product_name", ("c", CartId));
        return Page();
    }

    public async Task<IActionResult> OnPostCreateCartAsync() { await CreateCart(); return RedirectToPage(new { id = Id }); }
    public async Task<IActionResult> OnPostAddAsync(int productId, int quantity, string notes)
    {
        if (FormValid()) await AddToCart(productId, quantity, notes);
        return RedirectToPage(new { id = Id });
    }
    public async Task<IActionResult> OnPostFavoriteAsync(int itemId, string type, bool isFavorite)
    {
        await ToggleFavorite(itemId, type, isFavorite);
        return RedirectToPage(new { id = Id });
    }
}
