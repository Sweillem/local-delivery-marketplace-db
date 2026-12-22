using LocalDelivery.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace LocalDelivery.Pages.Admin;

public class ApprovalsModel(IDb db) : AdminPage(db)
{
    public List<Row> Items { get; private set; }

    private Task<List<Row>> Load() => Db.Query(
        "SELECT p.*, dbo.h_AdminCanManageBusiness(@id, p.business_id) AS can_manage FROM dbo.PendingBusinessApprovals p ORDER BY p.business_id", ("id", Uid));

    public async Task OnGetAsync() => Items = await Load();

    public Task<IActionResult> OnPostApproveAsync(int id) => Decide("Approve_Business", id, "was approved and is now Active.");
    public async Task<IActionResult> OnPostRejectAsync(int id) =>
        Confirmed() ? await Decide("Reject_Business", id, "was rejected. Its partner can register it again.") : RedirectToPage();

    private async Task<IActionResult> Decide(string procedure, int id, string done)
    {
        var name = (await Db.One("SELECT business_name FROM dbo.allBusinessProfiles WHERE business_id = @b", ("b", id)))?.S("business_name") ?? "The business";
        Report(procedure, await Db.Exec(procedure, ("business_id", id), ("admin_id", Uid)), $"{name} {done}");
        return RedirectToPage();
    }
}
