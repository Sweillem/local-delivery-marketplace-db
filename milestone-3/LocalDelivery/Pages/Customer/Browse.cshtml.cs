using LocalDelivery.Infrastructure;

namespace LocalDelivery.Pages.Customer;

public class BrowseModel(IDb db) : CustomerPage(db)
{
    public string Q { get; private set; }
    public string Category { get; private set; }
    public List<Row> Categories { get; private set; } = [];
    public List<Row> Items { get; private set; }

    private const string Details = "d.description, d.zone_name, d.opening_hour, d.closing_hour, d.is_open_now, d.expected_delivery_time, r.avg_rating, r.ratings_count, t.business_type, t.tag, t.cuisine_type, t.delivery_fee";

    public const string SearchSql = $"""
        SELECT s.business_id, s.business_name, {Details}
        FROM dbo.Search_Platform(@id, @q) s
        CROSS APPLY dbo.h_BusinessDetails(s.business_id) d
        JOIN dbo.BusinessRatingsSummary r ON r.business_id = s.business_id
        JOIN dbo.t65_BusinessTags t ON t.business_id = s.business_id
        ORDER BY s.priority, s.business_id
        """;

    public async Task OnGetAsync(string q, string category)
    {
        (Q, Category) = (q?.Trim(), category);
        if (!HasAddress) return;
        Categories = await Db.Query("SELECT category FROM dbo.t65_ProductCategories ORDER BY category");
        if (!string.IsNullOrWhiteSpace(Category))
            Items = await Db.Query($"""
                SELECT n.business_id, n.business_name, n.same_zone, {Details}
                FROM dbo.Nearby_Businesses_By_Category(@address, @category) n
                CROSS APPLY dbo.h_BusinessDetails(n.business_id) d
                JOIN dbo.BusinessRatingsSummary r ON r.business_id = n.business_id
                JOIN dbo.t65_BusinessTags t ON t.business_id = n.business_id
                ORDER BY n.same_zone DESC, n.zone_avg_delivery_time, n.business_id
                """, ("address", Me.I("active_address_id")), ("category", Category));
        else if (!string.IsNullOrWhiteSpace(Q))
            Items = await Db.Query(SearchSql, ("id", Uid), ("q", Q));
    }
}
