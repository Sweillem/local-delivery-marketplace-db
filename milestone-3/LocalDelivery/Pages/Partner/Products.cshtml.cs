using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Pages.Partner;

public class ProductsModel(IDb db) : PartnerPage(db)
{
    public Row Business { get; private set; }
    public List<Row> Items { get; private set; } = [];
    public ProductForm F { get; private set; } = new();
    public string Error { get; private set; }

    private Task<List<Row>> MyProducts() => Db.Query("SELECT * FROM dbo.h_MyProducts(@id) ORDER BY category, product_name", ("id", Uid));
    private async Task<Row> Mine(int id) => (await MyProducts()).Find(p => p.I("product_id") == id);

    private async Task Load()
    {
        Business = await MyBusiness();
        if (Business is not null) Items = await MyProducts();
    }

    public async Task OnGetAsync(int? edit)
    {
        await Load();
        if (edit is { } id && Items.Find(p => p.I("product_id") == id) is { } p)
            F = new ProductForm { Id = id, Name = p.S("product_name"), Description = p.S("description"), Category = p.S("category"), Price = p.D("price"), Available = p.B("is_available") };
    }

    public async Task<IActionResult> OnPostSaveAsync([FromForm] ProductForm f, [FromForm] string available)
    {
        F = f;
        f.Available = available == "true"; // an unticked checkbox is not posted at all
        await Load();
        if (Business is null) { Fail("Register your business first."); return RedirectToPage("Index"); }
        if (!ModelState.IsValid) Error = "Correct the marked fields and try again.";
        else
        {
            var rc = await Db.Exec("Upsert_Product", ("business_id", Business.I("business_id")), ("product_id", f.Id), ("name", f.Name), ("description", f.Description),
                ("category", f.Category), ("price", f.Price), ("is_available", f.Available));
            if (rc == 0)
            {
                Ok(f.Id is null ? $"{f.Name} was added." : $"{f.Name} was saved.");
                return RedirectToPage(new { edit = (int?)null });
            }
            Error = Messages.For("Upsert_Product", rc);
        }
        return Page();
    }

    public async Task<IActionResult> OnPostToggleAsync(int id, bool on)
    {
        if (await Mine(id) is not { } p) Fail(Messages.For("Upsert_Product", -3));
        else Report("Toggle_Product_Status", await Db.Exec("Toggle_Product_Status", ("product_id", id), ("is_available", on)),
            on ? $"{p.S("product_name")} is available again." : $"{p.S("product_name")} is hidden from customers.");
        return RedirectToPage(new { edit = (int?)null });
    }

    public async Task<IActionResult> OnPostDiscountAsync(int id, decimal? amount)
    {
        if (!FormValid()) return RedirectToPage();
        if (await Mine(id) is not { } p) Fail(Messages.For("Upsert_Product", -3));
        else Report("Set_Product_Promotion", await Db.Exec("Set_Product_Promotion", ("product_id", id), ("discount_amount", amount)),
            amount > 0 ? $"{p.S("product_name")} now costs {Ui.Money(p.D("price") - amount.Value)}." : $"The discount of {p.S("product_name")} was removed.");
        return RedirectToPage(new { edit = (int?)null });
    }
}
