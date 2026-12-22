using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Pages.Admin;

public class BusinessesModel(IDb db) : AdminPage(db)
{
    public string[] Statuses { get; } = ["Pending", "Active", "Suspended", "Rejected"];
    public string[] Types { get; } = ["Restaurant", "Pharmacy"];
    public string Status { get; private set; }
    public string Type { get; private set; }
    public List<Row> Items { get; private set; }

    public async Task OnGetAsync(string status, string type)
    {
        (Status, Type) = (status, type);
        Items = await Db.Query(
            """
            SELECT p.*, s.suspension_reason, dbo.h_AdminCanManageBusiness(@id, p.business_id) AS can_manage
            FROM dbo.allBusinessProfiles p
            LEFT JOIN dbo.h_SuspendedBusinesses s ON s.business_id = p.business_id
            WHERE (@status IS NULL OR p.status = @status) AND (@type IS NULL OR p.business_type = @type)
            ORDER BY p.business_name
            """, ("id", Uid), ("status", status), ("type", type));
    }

    private async Task<string> Name(int id) =>
        (await Db.One("SELECT business_name FROM dbo.allBusinessProfiles WHERE business_id = @b", ("b", id)))?.S("business_name") ?? "The business";

    // The filters stay as they were after an action.
    private IActionResult Back(string status, string type) => RedirectToPage(new { status, type });

    public async Task<IActionResult> OnPostSuspendAsync(int id, string reason, string status, string type)
    {
        if (Confirmed() && TextFits("reason", reason, 255))
            Report("Suspend_Business", await Db.Exec("Suspend_Business", ("business_id", id), ("admin_id", Uid), ("reason", reason)), $"{await Name(id)} was suspended. Orders that were not picked up were cancelled and refunded.");
        return Back(status, type);
    }

    public async Task<IActionResult> OnPostReinstateAsync(int id, string status, string type)
    {
        Report("Reinstate_Business", await Db.Exec("Reinstate_Business", ("business_id", id), ("super_admin_id", Uid)), $"{await Name(id)} is Active again. The partner can now reactivate its products.");
        return Back(status, type);
    }
}
