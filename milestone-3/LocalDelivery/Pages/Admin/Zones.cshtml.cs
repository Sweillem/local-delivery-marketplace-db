using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Pages.Admin;

public class ZonesModel(IDb db) : AdminPage(db)
{
    public List<Row> Zones { get; private set; }
    public async Task OnGetAsync() => Zones = await Db.Zones();

    public async Task<IActionResult> OnPostCreateAsync(string name, decimal? fee)
    {
        if (!FormValid()) return RedirectToPage();
        if (TextFits("zone name", name, 50))
            Report("Create_Zone", await Db.Exec("Create_Zone", ("zone_name", name), ("delivery_fee", fee), ("super_admin_id", Uid)), $"The zone {name} was created.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostFeeAsync(int zoneId, decimal? fee)
    {
        if (!FormValid()) return RedirectToPage();
        var name = (await Db.Zones()).Find(z => z.I("zone_id") == zoneId)?.S("zone_name");
        Report("Update_Zone_Fee", await Db.Exec("Update_Zone_Fee", ("zone_id", zoneId), ("new_fee", fee), ("super_admin_id", Uid)), $"The delivery fee of {name} is now {Ui.Money(fee ?? 0)}.");
        return RedirectToPage();
    }
}
