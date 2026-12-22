using LocalDelivery.Infrastructure;

namespace LocalDelivery.Pages.Admin;

public class MarketModel(IDb db) : AdminPage(db)
{
    public List<Row> Products { get; private set; }
    public List<Row> Ratings { get; private set; }

    public string Verdict
    {
        get
        {
            if (Products.Count == 0) return "Nothing was sold yet.";
            var text = $"{Products[0].S("product_name")} from {Products[0].S("business_name")} sells most, with {Ui.Plural(Products[0].I("units_sold"), "unit")}.";
            var rated = Ratings.Where(r => !r.Null("avg_rating")).ToList();
            if (rated.Count == 0) return text + " No business is rated yet.";
            text += $" Customers love {rated[0].S("business_name")} most ({rated[0].D("avg_rating"):0.0} out of 5).";
            var low = rated[^1];
            return low.D("avg_rating") < 3 ? text + $" They avoid {low.S("business_name")} ({low.D("avg_rating"):0.0} out of 5)."
                : rated.Count > 1 ? text + $" The lowest rated is {low.S("business_name")} ({low.D("avg_rating"):0.0} out of 5), so no business is below 3 stars." : text;
        }
    }

    public async Task OnGetAsync()
    {
        Products = await Db.Query("SELECT * FROM dbo.TopSellingProducts ORDER BY units_sold DESC, product_id");
        Ratings = await Db.Query("SELECT * FROM dbo.BusinessRatingsSummary ORDER BY CASE WHEN avg_rating IS NULL THEN 1 ELSE 0 END, avg_rating DESC, ratings_count DESC");
    }
}
