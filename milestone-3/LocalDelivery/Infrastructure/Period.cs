namespace LocalDelivery.Infrastructure;

/// <summary>The date range of a report; the last 90 days when none was chosen.</summary>
public static class Period
{
    private static readonly DateTime Min = new(1900, 1, 1);
    public static (DateTime From, DateTime To) Of(DateTime? from, DateTime? to)
    {
        var t = to is { } x && x >= Min ? x.Date : DateTime.Today;
        return (from is { } y && y >= Min ? y.Date : t.AddDays(-90), t);
    }
}
