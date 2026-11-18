using System.Net;
using BudgetPortal.Web.Data.Entities;
using Microsoft.AspNetCore.Html;

namespace BudgetPortal.Web.Infrastructure;

/// <summary>Views mein baar-baar lagne wale chhote HTML tukde.</summary>
public static class Ui
{
    /// <summary>Upyog % ki patti (green = 75%+, orange = 25% se kam).</summary>
    public static IHtmlContent Meter(decimal part, decimal total)
    {
        var pct = total <= 0 ? 0 : Math.Min(100, Math.Round(part * 100 / total, 1));
        var cls = pct >= 75 ? "hi" : pct < 25 ? "lo" : "";
        return new HtmlString($"<div class=\"d-flex align-items-center gap-2\"><div class=\"meter {cls} flex-grow-1\"><span style=\"width:{pct}%\"></span></div><span class=\"small text-muted\" style=\"min-width:3.2rem\">{pct:0.0}%</span></div>");
    }

    /// <summary>Rakam - minus ho to laal.</summary>
    public static IHtmlContent Money(decimal v, bool colorNegative = true) =>
        new HtmlString($"<span class=\"{(colorNegative && v < 0 ? "neg" : "")}\">{Fmt.Inr(v)}</span>");

    /// <summary>Antar: 0 ho to "—", warna laal.</summary>
    public static IHtmlContent Diff(decimal v) =>
        Math.Abs(v) < 1 ? new HtmlString("<span class=\"text-muted\">—</span>") : new HtmlString($"<span class=\"neg fw-semibold\">{Fmt.Inr(v)}</span>");

    public static IHtmlContent ServiceBadges(IEnumerable<ServiceType> services) =>
        new HtmlString(string.Join(" ", services.OrderBy(s => s).Select(s => $"<span class=\"badge badge-svc\">{WebUtility.HtmlEncode(s.Short())}</span>")));
}
