using LocalDelivery.Infrastructure;

namespace LocalDelivery.Pages.Rider;

public class PerformanceModel(IDb db) : RiderPage(db)
{
    public DateTime From { get; private set; }
    public DateTime To { get; private set; }
    public Row Earnings { get; private set; } = new();
    public Row Rating { get; private set; } = new();
    public List<Row> History { get; private set; } = [];
    public List<Row> Timed => History.Where(h => !h.Null("tracking_time")).ToList();
    public decimal? Avg => Timed.Count == 0 ? null : Math.Round((decimal)Timed.Average(h => h.I("tracking_time")), 1);

    public async Task OnGetAsync(DateTime? from, DateTime? to)
    {
        (From, To) = Period.Of(from, to);
        Earnings = await Db.One("SELECT * FROM dbo.My_Earnings(@id, @from, @to)", ("id", Uid), ("from", From), ("to", To)) ?? new Row();
        Rating = await Db.One("SELECT * FROM dbo.My_Rating_Summary(@id)", ("id", Uid)) ?? new Row();
        History = await Db.Query("SELECT * FROM dbo.My_Delivery_History(@id, @from, @to) ORDER BY assigned_at DESC", ("id", Uid), ("from", From), ("to", To));
    }
}
