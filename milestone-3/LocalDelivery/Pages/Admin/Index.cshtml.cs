using LocalDelivery.Infrastructure;

namespace LocalDelivery.Pages.Admin;

public class IndexModel(IDb db) : AdminPage(db)
{
    public Row Health { get; private set; }
    public List<Row> Mismatched { get; private set; }
    public int Pending { get; private set; }

    public bool Healthy => Mismatched.Count == 0 && Health.I("available_riders") > 0 && Health.I("low_ratings_today") == 0;

    public string Verdict
    {
        get
        {
            var problems = new List<string>();
            if (Mismatched.Count > 0) problems.Add(Mismatched.Count == 1 ? "one order has totals that do not match" : $"{Mismatched.Count} orders have totals that do not match");
            if (Health.I("available_riders") == 0) problems.Add("no rider is available, so customers cannot check out");
            if (Health.I("low_ratings_today") > 0) problems.Add($"{Ui.Plural(Health.I("low_ratings_today"), "low rating")} came in today");
            return problems.Count == 0
                ? "Yes. All order totals match, riders are available and no low rating came in today."
                : "It needs attention: " + string.Join("; ", problems) + ".";
        }
    }

    public async Task OnGetAsync()
    {
        Health = await Db.One("SELECT * FROM dbo.Platform_Health_Snapshot()");
        Mismatched = await Db.Query("SELECT * FROM dbo.Reconcile_Order_Totals() ORDER BY order_id");
        Pending = (await Db.Query("SELECT business_id FROM dbo.PendingBusinessApprovals")).Count;
    }
}
