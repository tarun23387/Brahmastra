using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Security.Claims;
using BudgetPortal.Web.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace BudgetPortal.Web.Infrastructure;

public static class Roles
{
    /// <summary>System admin: users, masters sab kuch.</summary>
    public const string Admin = "Admin";
    /// <summary>Mahanideshalay ka vitt anubhag: sanction letter, allotment, reports.</summary>
    public const string Department = "Department";
    /// <summary>Sirf dekh sakta hai (adhikari / audit).</summary>
    public const string Viewer = "Viewer";
    /// <summary>CMS / CMO - apne chikitsalay ka bhugtan bharta hai.</summary>
    public const string Facility = "Facility";
    /// <summary>Vendor - bill aur mili dhanrashi batata hai.</summary>
    public const string Vendor = "Vendor";

    public const string DeptAll = Admin + "," + Department + "," + Viewer;
    public const string DeptEditors = Admin + "," + Department;

    public static readonly string[] All = { Admin, Department, Viewer, Facility, Vendor };

    public static string Label(string role) => role switch
    {
        Admin => "एडमिन / Admin",
        Department => "विभाग (वित्त) / Department",
        Viewer => "केवल देखें / Viewer",
        Facility => "CMS / CMO",
        Vendor => "वेंडर / Vendor",
        _ => role
    };
}

public static class ClaimNames
{
    public const string FacilityId = "facility_id";
    public const string VendorId = "vendor_id";
    public const string FullName = "full_name";
}

public static class UserExtensions
{
    public static int? FacilityId(this ClaimsPrincipal u) =>
        int.TryParse(u.FindFirstValue(ClaimNames.FacilityId), out var id) ? id : null;

    public static int? VendorId(this ClaimsPrincipal u) =>
        int.TryParse(u.FindFirstValue(ClaimNames.VendorId), out var id) ? id : null;

    public static string FullName(this ClaimsPrincipal u) =>
        u.FindFirstValue(ClaimNames.FullName) ?? u.Identity?.Name ?? "";

    public static bool IsDept(this ClaimsPrincipal u) =>
        u.IsInRole(Roles.Admin) || u.IsInRole(Roles.Department) || u.IsInRole(Roles.Viewer);

    public static bool CanEditBudget(this ClaimsPrincipal u) =>
        u.IsInRole(Roles.Admin) || u.IsInRole(Roles.Department);
}

/// <summary>Login ke samay user ke FacilityId/VendorId ko cookie claims mein daal deta hai.</summary>
public class AppClaimsFactory : UserClaimsPrincipalFactory<ApplicationUser, IdentityRole>
{
    public AppClaimsFactory(UserManager<ApplicationUser> um, RoleManager<IdentityRole> rm, IOptions<IdentityOptions> o)
        : base(um, rm, o) { }

    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(ApplicationUser user)
    {
        var id = await base.GenerateClaimsAsync(user);
        id.AddClaim(new Claim(ClaimNames.FullName, user.FullName ?? user.UserName ?? ""));
        if (user.FacilityId.HasValue) id.AddClaim(new Claim(ClaimNames.FacilityId, user.FacilityId.Value.ToString()));
        if (user.VendorId.HasValue) id.AddClaim(new Claim(ClaimNames.VendorId, user.VendorId.Value.ToString()));
        return id;
    }
}

public static class Fy
{
    /// <summary>Vittiya varsh ki timahi: Apr-Jun=1, Jul-Sep=2, Oct-Dec=3, Jan-Mar=4.</summary>
    public static int QuarterOf(DateOnly d) => d.Month switch
    {
        >= 4 and <= 6 => 1,
        >= 7 and <= 9 => 2,
        >= 10 and <= 12 => 3,
        _ => 4
    };

    public static string QuarterLabel(int q) => q switch
    {
        1 => "Q1 (अप्रैल-जून)",
        2 => "Q2 (जुलाई-सितम्बर)",
        3 => "Q3 (अक्टूबर-दिसम्बर)",
        4 => "Q4 (जनवरी-मार्च)",
        _ => "-"
    };

    public static DateOnly MonthStart(DateOnly d) => new(d.Year, d.Month, 1);

    /// <summary>FY ke 12 mahine (Apr se Mar).</summary>
    public static IEnumerable<DateOnly> Months(FinancialYear fy)
    {
        for (var m = MonthStart(fy.StartDate); m <= fy.EndDate; m = m.AddMonths(1)) yield return m;
    }

    public static string MonthLabel(DateOnly d) => d.ToString("MMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
}

public static class Fmt
{
    /// <summary>Bhartiya shaili mein rakam: 13,36,06,617.00</summary>
    public static string Inr(decimal v, bool decimals = true)
    {
        var neg = v < 0;
        v = Math.Abs(Math.Round(v, 2));
        var whole = Math.Truncate(v);
        var s = whole.ToString("0");
        string grouped;
        if (s.Length <= 3) grouped = s;
        else
        {
            var last3 = s[^3..];
            var rest = s[..^3];
            var parts = new List<string>();
            while (rest.Length > 2) { parts.Insert(0, rest[^2..]); rest = rest[..^2]; }
            if (rest.Length > 0) parts.Insert(0, rest);
            grouped = string.Join(",", parts) + "," + last3;
        }
        var frac = decimals ? "." + ((int)Math.Round((v - whole) * 100)).ToString("00") : "";
        return (neg ? "-" : "") + grouped + frac;
    }

    public static string Inr(decimal? v) => v.HasValue ? Inr(v.Value) : "-";

    public static string Pct(decimal part, decimal total) =>
        total == 0 ? "-" : (part * 100 / total).ToString("0.0") + "%";

    public static string Date(DateOnly? d) => d?.ToString("dd-MM-yyyy") ?? "-";
}

public static class EnumExt
{
    public static string Label(this Enum value)
    {
        var m = value.GetType().GetMember(value.ToString()).FirstOrDefault();
        return m?.GetCustomAttribute<DisplayAttribute>()?.GetName() ?? value.ToString();
    }

    /// <summary>Chhota naam (badge/table header ke liye) - "/" ke baad ka English hissa.</summary>
    public static string Short(this ServiceType s) => s switch
    {
        ServiceType.BiomedicalWaste => "BMW",
        ServiceType.MechanisedLaundry => "Mech. Laundry",
        ServiceType.CleaningGardening => "Cleaning & Gardening",
        ServiceType.ManualLaundry => "Manual Laundry",
        _ => s.ToString()
    };
}
