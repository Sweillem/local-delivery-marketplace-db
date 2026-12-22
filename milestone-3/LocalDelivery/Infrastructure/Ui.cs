using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace LocalDelivery.Infrastructure;

/// <summary>Formatting used by the pages.</summary>
public static class Ui
{
    public static string Money(decimal v) => "EGP " + v.ToString("#,##0.00", CultureInfo.InvariantCulture);
    public static string Date(DateTime d) => d == default ? "—" : d.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
    public static string Stamp(DateTime d) => d == default ? "—" : d.ToString("d MMM, HH:mm", CultureInfo.InvariantCulture);
    public static string Iso(DateTime? d) => d?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public static string Hour(TimeSpan t) => t.ToString(@"hh\:mm");
    public static string Hours(Row r) => r.T("opening_hour") == r.T("closing_hour") ? "Open 24 hours" : $"{Hour(r.T("opening_hour"))} – {Hour(r.T("closing_hour"))}";
    public static string Num(decimal v) => v.ToString("0.##", CultureInfo.InvariantCulture);
    public static string Pct(decimal v, decimal max) => (max <= 0 ? 0 : Math.Max(0, Math.Min(100, v / max * 100))).ToString("0.#", CultureInfo.InvariantCulture) + "%";
    public static string Plural(int n, string word) => n == 1 ? $"1 {word}" : $"{n} {word}s";

    public static string Duration(int minutes)
    {
        minutes = Math.Abs(minutes);
        if (minutes < 60) return $"{minutes} min";
        if (minutes < 1440) return $"{minutes / 60} h {minutes % 60} min";
        return Plural(minutes / 1440, "day");
    }

    public static IHtmlContent Pic(params string[] words) => Icons.For(words);

    public static IHtmlContent Icon(string name) => Icons.Get(name);

    private static string E(string s) => WebUtility.HtmlEncode(s);

    public static IHtmlContent Badge(string status)
    {
        var (kind, icon) = status switch
        {
            "Active" or "Delivered" or "Available" or "Open now" => ("good", "check"),
            "Pending" or "Placed" or "Assigned" => ("wait", "clock"),
            "In Progress" or "Picked Up" => ("move", "arrow"),
            "Suspended" or "Blacklisted" or "Cancelled" or "Rejected" => ("stop", "x"),
            _ => ("off", "minus"),
        };
        return new HtmlString($"<span class=\"badge {kind}\">{Icons.Get(icon)}{E(status)}</span>");
    }

    public static IHtmlContent Stars(Row r, string avg, string count = null)
    {
        if (r.Null(avg)) return new HtmlString("<span class=\"muted\">No ratings yet</span>");
        var n = count is null ? "" : $" <span class=\"muted\">({r.I(count)})</span>";
        return new HtmlString($"<span class=\"stars\" title=\"{Num(r.D(avg))} out of 5\">{Icons.Get("star")} {r.D(avg).ToString("0.0", CultureInfo.InvariantCulture)}{n}</span>");
    }

    /// <summary>One horizontal bar with its value as text; the bar is decoration for the number.</summary>
    public static IHtmlContent Bar(decimal value, decimal max, string text, string cls = "") =>
        new HtmlString($"<span class=\"barrow\" title=\"{E(text)}\"><span class=\"track\"><span class=\"bar {cls}\" style=\"width:{Pct(value, max)}\"></span></span><span class=\"barval\">{E(text)}</span></span>");

    /// <summary>The journey of one part of an order, drawn as a line with stops.</summary>
    public static IHtmlContent Journey(Row s)
    {
        var status = s.S("status");
        if (status == "Cancelled") return new HtmlString("<ol class=\"journey dead\"><li class=\"done\"><b>Placed</b></li><li class=\"end\"><b>Cancelled</b></li></ol>");
        var reached = status switch { "Delivered" => 3, "Picked Up" => 2, "Assigned" => 1, _ => 0 };
        string[] names = ["Placed", "Rider assigned", "Picked up", "Delivered"];
        string[] cols = [null, "assigned_at", "picked_up_at", "delivered_at"];
        var html = "<ol class=\"journey\">";
        for (var i = 0; i < 4; i++)
        {
            var time = cols[i] is null || s.Null(cols[i]) ? "" : $"<small>{Stamp(s.Dt(cols[i]))}</small>";
            var cls = i < reached || reached == 3 ? "done" : i == reached ? "now" : "";
            html += $"<li class=\"{cls}\"{(cls == "now" ? " aria-current=\"step\"" : "")}><b>{names[i]}</b>{time}</li>";
        }
        return new HtmlString(html + "</ol>");
    }

    /// <summary>1 to 5 star breakdown (five_star ... one_star columns).</summary>
    public static IHtmlContent StarBreakdown(Row r)
    {
        (string, string)[] rows = [("5 stars", "five_star"), ("4 stars", "four_star"), ("3 stars", "three_star"), ("2 stars", "two_star"), ("1 star", "one_star")];
        var max = rows.Max(x => r.I(x.Item2));
        var html = "<div class=\"bars\">";
        foreach (var (label, col) in rows)
        {
            var n = r.I(col);
            html += $"<div class=\"barline\"><span class=\"barname\">{label}</span><span class=\"barrow\" title=\"{label}: {n}\"><span class=\"track\"><span class=\"bar\" style=\"width:{Pct(n, max)}\"></span></span><span class=\"barval\">{n}</span></span></div>";
        }
        return new HtmlString(html + "</div>");
    }
}

/// <summary>&lt;field label name type value ...&gt;: a label with its input and its error text.</summary>
[HtmlTargetElement("field", TagStructure = TagStructure.WithoutEndTag)]
public class FieldTagHelper : TagHelper
{
    [Microsoft.AspNetCore.Mvc.ViewFeatures.ViewContext, HtmlAttributeNotBound]
    public Microsoft.AspNetCore.Mvc.Rendering.ViewContext View { get; set; }

    public string Label { get; set; }
    public string Name { get; set; }
    public string Type { get; set; } = "text";
    public string Value { get; set; }
    public string Hint { get; set; }
    public bool Required { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        static string e(string s) => WebUtility.HtmlEncode(s);
        var extra = string.Concat(output.Attributes.Where(a => a.Name != "class").Select(a => $" {a.Name}=\"{e(a.Value?.ToString())}\""));
        var error = View.ViewData.ModelState.TryGetValue(Name, out var st) && st.Errors.Count > 0 ? st.Errors[0].ErrorMessage : null;
        output.Attributes.Clear();
        output.TagName = "label";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "field");
        output.Content.SetHtmlContent(
            $"<span class=\"lbl\">{e(Label)}{(Required ? "" : " <em>optional</em>")}</span>" +
            $"<input name=\"{e(Name)}\" type=\"{Type}\"{(Type == "password" ? "" : $" value=\"{e(Value)}\"")}{(Required ? " required" : "")}{(error != null ? " aria-invalid=\"true\"" : "")}{extra}>" +
            (error != null ? $"<span class=\"err\">{e(error)}</span>" : Hint != null ? $"<span class=\"hint\">{e(Hint)}</span>" : ""));
    }
}
