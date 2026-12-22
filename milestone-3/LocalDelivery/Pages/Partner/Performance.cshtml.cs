using LocalDelivery.Infrastructure;

namespace LocalDelivery.Pages.Partner;

public class PerformanceModel(IDb db) : PartnerPage(db)
{
    public Row Business { get; private set; }
    public DateTime From { get; private set; }
    public DateTime To { get; private set; }
    public List<Row> Sales { get; private set; } = [];
    public Row Feedback { get; private set; } = new();
    public List<Row> Comments { get; private set; } = [];
    public decimal Total => Sales.Sum(s => s.D("revenue_per_product"));

    public string Verdict =>
        (Sales.Count == 0 ? "Nothing was sold in this period."
            : $"{Sales[0].S("product_name")} brings the most: {Ui.Money(Sales[0].D("revenue_per_product"))} of {Ui.Money(Total)} ({Ui.Pct(Sales[0].D("revenue_per_product"), Total)}).")
        + (Feedback.I("number_of_feedbacks") == 0 ? " Customers have not rated you yet." : $" Customers rate you {Feedback.D("avg_rating"):0.0} out of 5.");

    public async Task OnGetAsync(DateTime? from, DateTime? to)
    {
        (From, To) = Period.Of(from, to);
        Business = await MyBusiness();
        if (Business is null) return;
        var id = Business.I("business_id");
        Sales = await Db.Query("SELECT * FROM dbo.BusinessSalesReport(@b, @from, @to) ORDER BY revenue_per_product DESC, product_name", ("b", id), ("from", From), ("to", To));
        Feedback = await Db.One("SELECT * FROM dbo.BusinessFeedbackOverview(@b)", ("b", id)) ?? new Row();
        Comments = await Db.Query("SELECT * FROM dbo.t65_BusinessFeedback(@b) ORDER BY feedback_date DESC", ("b", id));
    }
}
