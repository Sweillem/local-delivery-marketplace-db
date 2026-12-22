using LocalDelivery.Infrastructure;

namespace LocalDelivery.Pages.Admin;

public class RidersModel(IDb db) : AdminPage(db)
{
    public DateTime From { get; private set; }
    public DateTime To { get; private set; }
    public List<Row> Top { get; private set; } = [];
    public List<Row> All { get; private set; } = [];

    /// <summary>Why a rider is marked as falling behind, or null.</summary>
    public string Behind(Row r) =>
        r.I("completed_deliveries") == 0 ? "No completed deliveries"
        : !r.Null("avg_rating") && r.D("avg_rating") < 3.5m ? "Low rating" : null;

    public string Verdict
    {
        get
        {
            var behind = All.Where(r => Behind(r) != null).Select(r => r.S("rider_name")).ToList();
            var first = Top.Count == 0 ? "No rider completed a delivery in this period."
                : Top[0].I("completed_delivery_count") is var n && Top.Count(t => t.I("completed_delivery_count") == n) is > 1 and var ties
                    ? $"{string.Join(" and ", Top.Take(ties).Select(t => t.S("rider_name")))} share the lead with {n} completed."
                    : $"{Top[0].S("rider_name")} leads with {n} completed.";
            return first + (behind.Count == 0 ? " Nobody is falling behind." : $" Falling behind over all time: {string.Join(", ", behind)}.");
        }
    }

    public async Task OnGetAsync(DateTime? from, DateTime? to)
    {
        (From, To) = Period.Of(from, to);
        Top = await Db.Query("SELECT * FROM dbo.TopRiders(@from, @to) ORDER BY rider_rank", ("from", From), ("to", To));
        All = await Db.Query("SELECT * FROM dbo.RiderPerformanceSummary ORDER BY completed_deliveries DESC, avg_rating DESC, rider_name");
    }
}
