using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Pages.Customer;

public class CartModel(IDb db) : CustomerPage(db)
{
    public int? CartId { get; private set; }
    public List<Row> Items { get; private set; } = [];

    public async Task OnGetAsync()
    {
        CartId = await MyCart();
        if (CartId is not null) Items = await Db.Query("SELECT * FROM dbo.h_CartItems(@c) ORDER BY business_name, product_name", ("c", CartId));
    }

    public async Task<IActionResult> OnPostCreateAsync() { await CreateCart(); return RedirectToPage(); }

    public async Task<IActionResult> OnPostRemoveAsync(int productId)
    {
        if (await MyCart() is not { } cart) Fail("You have no cart for your active address. Create one first.");
        else Report("Remove_From_Cart", await Db.Exec("Remove_From_Cart", ("cart_id", cart), ("product_id", productId)), "The product was removed from your cart.");
        return RedirectToPage();
    }
}
