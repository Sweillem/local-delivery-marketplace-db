using LocalDelivery.Infrastructure;

namespace LocalDelivery.Pages.Admin;

public class RevenueModel(IDb db) : AdminPage(db)
{
    public DateTime Day { get; private set; }
    public List<Row> Items { get; private set; }
    public List<Row> Days { get; private set; }
    public string Top => $"{Items[0].S("business_type").ToLowerInvariant().Replace("pharmacy", "pharmacie")}s in {Items[0].S("zone_name")} ({Ui.Money(Items[0].D("gross_sales"))})";

    public async Task OnGetAsync(DateTime? day)
    {
        Days = await Db.Query("SELECT TOP 6 order_day, number_of_orders FROM dbo.t65_OrderDays ORDER BY order_day DESC");
        Day = day is { Year: >= 1900 } d ? d.Date : Days.Count > 0 ? Days[0].Dt("order_day").Date : DateTime.Today;
        Items = await Db.Query("SELECT * FROM dbo.Daily_Revenue_Report(@day) ORDER BY gross_sales DESC, zone_name", ("day", Day));
    }
}
