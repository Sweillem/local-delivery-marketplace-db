using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Pages.Admin;

public class VouchersModel(IDb db) : AdminPage(db)
{
    public List<Row> Items { get; private set; }
    public List<Row> Customers { get; private set; }
    public VoucherForm F { get; private set; } = new();
    public string Error { get; private set; }

    public async Task OnGetAsync()
    {
        Items = await Db.Query("SELECT v.*, c.customer_name FROM dbo.ActiveVouchers v JOIN dbo.h_CustomerList c ON c.customer_id = v.customer_id ORDER BY v.expiry_date, v.promo_code");
        Customers = await Db.Query("SELECT DISTINCT customer_id, customer_name, username, account_status FROM dbo.h_CustomerList ORDER BY customer_name");
    }

    public async Task<IActionResult> OnPostAsync([FromForm] VoucherForm f)
    {
        F = f;
        if (f.IsPercentage && f.Amount is (< 1 or > 100)) ModelState.AddModelError("Amount", "A percentage must be between 1 and 100.");
        if (!ModelState.IsValid) Error = "Correct the marked fields and try again.";
        else
        {
            var rc = await Db.Exec("Issue_Voucher", ("customer_id", f.CustomerId), ("promo_code", f.PromoCode), ("is_percentage", f.IsPercentage),
                ("amount", f.Amount), ("expiry_date", f.Expiry), ("admin_id", Uid));
            if (rc == 0)
            {
                var name = (await Db.One("SELECT customer_name FROM dbo.h_CustomerList WHERE customer_id = @c", ("c", f.CustomerId)))?.S("customer_name");
                Ok($"The voucher {f.PromoCode} was issued to {name}.");
                return RedirectToPage();
            }
            Error = Messages.For("Issue_Voucher", rc);
        }
        await OnGetAsync();
        return Page();
    }
}
