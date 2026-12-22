using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Pages.Admin;

public class AdminsModel(IDb db) : SuperAdminPage(db)
{
    public List<Row> Items { get; private set; }
    public List<Row> Zones { get; private set; }
    public AdminForm F { get; private set; } = new();
    public string Error { get; private set; }

    public async Task OnGetAsync()
    {
        Items = await Db.Query("SELECT * FROM dbo.h_AdminList ORDER BY role, admin_name");
        Zones = await Db.Zones();
    }

    public async Task<IActionResult> OnPostCreateAsync([FromForm] AdminForm f)
    {
        F = f;
        var zone = f.Role == "Zone Admin" ? f.ZoneId : null;
        if (f.Role == "Zone Admin" && zone is null) ModelState.AddModelError("ZoneId", "Choose a zone.");
        if (!ModelState.IsValid) Error = "Correct the marked fields, choose a zone for a Zone Admin, and type the password again.";
        else
        {
            var args = f.Args().Concat(new (string, object)[] { ("role", f.Role), ("zone_id", zone), ("super_admin_id", Uid) }).ToArray();
            var rc = await Db.Exec("Create_Admin", args);
            if (rc == 0)
            {
                Ok($"{f.FirstName} {f.LastName} was created as {f.Role} and can log in now.");
                return RedirectToPage();
            }
            Error = Messages.For("Create_Admin", rc);
        }
        await OnGetAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAssignAsync(int adminId, int? zoneId)
    {
        var name = (await Db.One("SELECT admin_name FROM dbo.h_AdminList WHERE admin_id = @a", ("a", adminId)))?.S("admin_name");
        var zone = (await Db.Zones()).Find(z => z.I("zone_id") == zoneId)?.S("zone_name");
        Report("Assign_Admin_Zone", await Db.Exec("Assign_Admin_Zone", ("admin_id", adminId), ("zone_id", zoneId), ("super_admin_id", Uid)), $"{name} now works in {zone}.");
        return RedirectToPage();
    }
}
