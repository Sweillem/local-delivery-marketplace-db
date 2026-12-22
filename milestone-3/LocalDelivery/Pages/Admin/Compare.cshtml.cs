using LocalDelivery.Infrastructure;

namespace LocalDelivery.Pages.Admin;

public class CompareModel(IDb db) : AdminPage(db)
{
    public DateTime From { get; private set; }
    public DateTime To { get; private set; }
    public List<Row> Items { get; private set; } = [];

    public string Verdict
    {
        get
        {
            var best = Items.FirstOrDefault();
            if (best is null || best.I("number_of_orders") == 0) return "No zone has orders in this period. Choose a longer period to compare them.";
            var text = $"{best.S("zone_name")} is the strongest: {Ui.Plural(best.I("number_of_orders"), "order")} and {Ui.Money(best.D("platform_commission"))} commission.";
            var help = Items.Where(z => z != best && (z.I("number_of_orders") == 0 || z.I("business_count") == 0)).ToList();
            if (help.Count > 0)
                return text + " Needs help: " + string.Join("; ", help.Select(z => z.S("zone_name") + " ("
                    + string.Join(", ", new[] { z.I("business_count") == 0 ? "no active business" : null, z.I("number_of_orders") == 0 ? "no orders" : null }.Where(x => x != null)) + ")")) + ".";
            if (Items.Count < 2) return text;
            var weakest = Items[^1];
            return text + $" {weakest.S("zone_name")} needs help most: it brings the least commission, {Ui.Money(weakest.D("platform_commission"))}.";
        }
    }

    public async Task OnGetAsync(DateTime? from, DateTime? to)
    {
        (From, To) = Period.Of(from, to);
        Items = await Db.Query(
            """
            SELECT z.zone_id, z.zone_name, r.number_of_orders, r.avg_order_total, r.platform_commission,
                   b.business_count, p.delivery_count, p.avg_tracking_time
            FROM dbo.h_ZoneList z
            CROSS APPLY dbo.ZoneOrderReport(z.zone_id, @from, @to) r
            JOIN dbo.BusinessesPerZone b ON b.zone_id = z.zone_id
            JOIN dbo.ZoneDeliveryPerformance p ON p.zone_id = z.zone_id
            ORDER BY r.platform_commission DESC, r.number_of_orders DESC, z.zone_name
            """, ("from", From), ("to", To));
    }
}
