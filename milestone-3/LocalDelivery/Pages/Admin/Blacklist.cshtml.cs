using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Pages.Admin;

public class BlacklistModel(IDb db) : AdminPage(db)
{
    public List<Row> Items { get; private set; }
    public List<Row> Customers { get; private set; }

    public async Task OnGetAsync()
    {
        Items = await Db.Query("SELECT * FROM dbo.h_BlacklistedCustomers ORDER BY customer_name");
        Customers = await Db.Query(
            "SELECT DISTINCT customer_id, customer_name, username FROM dbo.h_CustomerList WHERE account_status <> 'Blacklisted' AND dbo.h_AdminCanManageCustomer(@id, customer_id) = 1 ORDER BY customer_name", ("id", Uid));
    }

    private async Task<string> Name(int id) =>
        (await Db.One("SELECT customer_name FROM dbo.h_CustomerList WHERE customer_id = @c", ("c", id)))?.S("customer_name") ?? "The customer";

    public async Task<IActionResult> OnPostAddAsync(int? customerId, string reason)
    {
        if (Confirmed() && TextFits("reason", reason, 255))
            Report("Blacklist_Customer", await Db.Exec("Blacklist_Customer", ("customer_id", customerId), ("admin_id", Uid), ("reason", reason)),
            $"{await Name(customerId ?? 0)} was blacklisted. Orders that were not picked up were cancelled and refunded.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostLiftAsync(int customerId)
    {
        Report("Lift_Customer_Blacklist", await Db.Exec("Lift_Customer_Blacklist", ("customer_id", customerId), ("admin_id", Uid)), $"{await Name(customerId)} is no longer blacklisted and can log in again.");
        return RedirectToPage();
    }
}
