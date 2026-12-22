using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Pages;

public class RegisterModel(IDb db) : AppPage(db)
{
    [BindProperty(SupportsGet = true)] public string Type { get; set; }
    public RegisterForm F { get; private set; } = new();
    public List<Row> Zones { get; private set; } = [];
    public string Error { get; private set; }

    public async Task OnGetAsync() { if (Type == "Rider") Zones = await Db.Zones(); }

    public async Task<IActionResult> OnPostAsync([FromForm] RegisterForm f)
    {
        F = f;
        if (Type == "Rider")
        {
            Zones = await Db.Zones();
            if (string.IsNullOrWhiteSpace(f.VehicleType)) ModelState.AddModelError("VehicleType", "Choose a vehicle.");
            if (string.IsNullOrWhiteSpace(f.PlateNo)) ModelState.AddModelError("PlateNo", "Enter the plate number.");
            if (string.IsNullOrWhiteSpace(f.LicenseNo)) ModelState.AddModelError("LicenseNo", "Enter the license number.");
            if (f.ZoneId is null) ModelState.AddModelError("ZoneId", "Choose a zone.");
        }
        if (!ModelState.IsValid) { Error = "Correct the marked fields and try again. Type your password again too."; return Page(); }

        var args = f.Args().ToList();
        if (Type == "Rider")
            args.AddRange([("vehicle_type", f.VehicleType), ("plate_no", f.PlateNo), ("license_no", f.LicenseNo), ("zone_id", f.ZoneId)]);
        var procedure = Type + "_Register";
        var rc = await Db.Exec(procedure, args.ToArray());
        if (rc != 0) { Error = Messages.For(procedure, rc); return Page(); }
        Ok($"Welcome, {f.FirstName}. Your account was created: log in to start.");
        return RedirectToPage("/Login", new { type = Type });
    }
}
