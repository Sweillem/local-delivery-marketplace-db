using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Pages.Customer;

public class AddressesModel(IDb db) : CustomerPage(db)
{
    public List<Row> Items { get; private set; }
    public List<Row> Zones { get; private set; }

    public async Task OnGetAsync()
    {
        Items = await Db.Query("SELECT * FROM dbo.h_MyAddresses(@id) ORDER BY is_active DESC, address_id", ("id", Uid));
        Zones = await Db.Zones();
    }

    private bool Fits(string description)
    {
        return FormValid() && TextFits("address", description, 150);
    }

    public async Task<IActionResult> OnPostAddAsync(string description, int? zoneId)
    {
        if (Fits(description))
            Report("Add_Customer_Address", await Db.Exec("Add_Customer_Address", ("customer_id", Uid), ("description", description), ("zone_id", zoneId)), $"{description} was added and is now your active address.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostEditAsync(int id, string description, int? zoneId)
    {
        if (Fits(description)) await Change(id, "Update", description, zoneId, "The address was saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        if (Confirmed()) await Change(id, "Delete", null, null, "The address was deleted.");
        return RedirectToPage();
    }

    private async Task Change(int id, string action, string description, int? zoneId, string done) =>
        Report("Update_Delete_Customer_Address:" + action, await Db.Exec("Update_Delete_Customer_Address",
            ("customer_id", Uid), ("address_id", id), ("description", description), ("zone_id", zoneId), ("action", action)), done);

    public async Task<IActionResult> OnPostActivateAsync(int id)
    {
        var rc = await Db.Exec("Change_Active_Address", ("customer_id", Uid), ("new_address_id", id));
        Report("Change_Active_Address", rc, "Your active address was changed. Your cart is now the one of this address.");
        return RedirectToPage();
    }
}
