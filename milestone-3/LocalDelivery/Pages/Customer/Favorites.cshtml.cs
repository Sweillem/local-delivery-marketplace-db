using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Pages.Customer;

public class FavoritesModel(IDb db) : CustomerPage(db)
{
    public List<Row> Products { get; private set; }
    public List<Row> Businesses { get; private set; }
    public List<Row> Recommended { get; private set; }
    public int? CartId { get; private set; }

    public async Task OnGetAsync()
    {
        Products = await Db.Query("SELECT f.*, pb.business_id, pb.zone_name FROM dbo.My_Favorites(@id) f JOIN dbo.t65_ProductBusiness pb ON pb.product_id = f.product_id ORDER BY f.product_name", ("id", Uid));
        Businesses = await Db.Query("SELECT * FROM dbo.t65_MyFavoriteBusinesses(@id) ORDER BY business_name", ("id", Uid));
        Recommended = await Db.Query("SELECT r.*, pb.business_id FROM dbo.Recommended_Products(@id) r JOIN dbo.t65_ProductBusiness pb ON pb.product_id = r.product_id", ("id", Uid));
        CartId = await MyCart();
    }

    public async Task<IActionResult> OnPostCreateCartAsync() { await CreateCart(); return RedirectToPage(); }
    public async Task<IActionResult> OnPostAddAsync(int productId, int quantity, string notes)
    {
        if (FormValid()) await AddToCart(productId, quantity, notes);
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostFavoriteAsync(int itemId, string type)
    {
        await ToggleFavorite(itemId, type, true);
        return RedirectToPage();
    }
}
