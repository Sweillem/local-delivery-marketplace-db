using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Pages.Customer;

public class CardsModel(IDb db) : CustomerPage(db)
{
    public List<Row> Items { get; private set; }
    public CardForm F { get; private set; } = new();
    public string Error { get; private set; }

    public async Task OnGetAsync() => Items = await Db.Query("SELECT * FROM dbo.h_MyCards(@id) ORDER BY expiration_date DESC", ("id", Uid));

    public async Task<IActionResult> OnPostAsync([FromForm] CardForm f)
    {
        F = f;
        if (!ModelState.IsValid) Error = "Correct the marked fields and type the card number again.";
        else
        {
            var rc = await Db.Exec("Add_Card", ("customer_id", Uid), ("card_no", f.Number), ("card_holder_name", f.Holder), ("expiration_date", f.Expiry));
            if (rc == 0)
            {
                Ok($"The card ending in {f.Number[^4..]} was saved.");
                return RedirectToPage();
            }
            Error = Messages.For("Add_Card", rc);
        }
        await OnGetAsync();
        return Page();
    }
}
