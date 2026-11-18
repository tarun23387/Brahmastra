using BudgetPortal.Web.Data.Entities;
using BudgetPortal.Web.Infrastructure;
using BudgetPortal.Web.Services;
using BudgetPortal.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BudgetPortal.Web.Controllers;

/// <summary>
/// Saari reports. Department sab dekh sakta hai; CMS ko sirf apna chikitsalay, vendor ko sirf apna data
/// (filter yahin zabardasti lagaya jaata hai, URL badalne se nahi badlega).
/// </summary>
public class ReportsController : Controller
{
    private const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    private readonly ReportService _reports;
    private readonly LookupService _lookup;

    public ReportsController(ReportService reports, LookupService lookup)
    {
        _reports = reports;
        _lookup = lookup;
    }

    private async Task<FinancialYear?> Prepare(ReportFilter f)
    {
        if (User.IsInRole(Roles.Facility)) f.FacilityId = User.FacilityId();
        if (User.IsInRole(Roles.Vendor)) f.VendorId = User.VendorId();
        var fy = await _reports.ResolveFyAsync(f.FyId);
        f.FyId = fy?.Id;
        ViewBag.Fys = await _lookup.FinancialYears(fy?.Id);
        ViewBag.Districts = await _lookup.Districts(f.DistrictId);
        ViewBag.Vendors = await _lookup.Vendors(f.VendorId);
        ViewBag.Letters = await _lookup.Letters(fy?.Id, f.LetterId);
        return fy;
    }

    /// <summary>Chikitsalay-war aavantan / bhugtan / shesh.</summary>
    [Authorize(Roles = Roles.DeptAll)]
    public async Task<IActionResult> Facilities(ReportFilter f, string? export)
    {
        var fy = await Prepare(f);
        var rows = await _reports.FacilityUtilisationAsync(f);
        if (export == "xlsx")
            return File(ExcelService.Export("Facilities", $"Chikitsalay-war aavantan evam bhugtan - {fy?.Name}",
                new[] { "Janpad Code", "Janpad", "DDO", "Adhikari", "Chikitsalay", "Aavantit Rs", "Bhugtan Rs", "Shesh Rs", "Upyog %", "Antim Bhugtan" },
                rows.Select(r => new object?[] { r.DistrictCode, r.District, r.DdoCode, r.Officer, r.Facility, r.Allotted, r.Paid, r.Balance, Fmt.Pct(r.Paid, r.Allotted), r.LastPayment })),
                Xlsx, $"Facility_Utilisation_{fy?.Name}.xlsx");
        return View(new ReportPageVm<FacilityUtilRow> { Filter = f, Fy = fy, Rows = rows });
    }

    [Authorize(Roles = Roles.DeptAll)]
    public async Task<IActionResult> Districts(ReportFilter f, string? export)
    {
        var fy = await Prepare(f);
        var rows = await _reports.DistrictWiseAsync(f);
        if (export == "xlsx")
            return File(ExcelService.Export("Districts", $"Janpad-war aavantan evam bhugtan - {fy?.Name}",
                new[] { "Code", "Janpad", "Aavantit Rs", "Bhugtan Rs", "Shesh Rs", "Upyog %" },
                rows.Select(r => new object?[] { r.Code, r.District, r.Allotted, r.Paid, r.Balance, Fmt.Pct(r.Paid, r.Allotted) })),
                Xlsx, $"District_Utilisation_{fy?.Name}.xlsx");
        return View(new ReportPageVm<DistrictRow> { Filter = f, Fy = fy, Rows = rows });
    }

    /// <summary>Vendor-war: bill, CMS bhugtan, vendor ko prapt, baaki, antar.</summary>
    [Authorize(Roles = Roles.DeptAll + "," + Roles.Facility)]
    public async Task<IActionResult> Vendors(ReportFilter f, string? export)
    {
        var fy = await Prepare(f);
        var rows = await _reports.VendorWiseAsync(f);
        if (export == "xlsx")
            return File(ExcelService.Export("Vendors", $"Vendor-war bhugtan - {fy?.Name}",
                new[] { "Vendor", "Sevayen", "Chikitsalay", "Vendor Bill Rs", "CMS Bhugtan Rs", "Vendor ko Prapt Rs", "Vendor Baaki Rs", "Antar (CMS - Vendor) Rs" },
                rows.Select(r => new object?[] { r.Vendor, r.Services, r.Facilities, r.VendorBilled, r.CmsPaid, r.VendorReceived, r.VendorPending, r.Difference })),
                Xlsx, $"Vendor_Summary_{fy?.Name}.xlsx");
        return View(new ReportPageVm<VendorRow> { Filter = f, Fy = fy, Rows = rows });
    }

    /// <summary>Milan: CMS ka bhugtan vs vendor ki prapti, mahine-war.</summary>
    public async Task<IActionResult> Reconciliation(ReportFilter f, bool onlyIssues = true, string? export = null)
    {
        var fy = await Prepare(f);
        var rows = fy == null ? new List<ReconRow>() : await _reports.ReconciliationAsync(f, fy);
        if (onlyIssues) rows = rows.Where(r => r.IsIssue).ToList();
        if (export == "xlsx")
            return File(ExcelService.Export("Reconciliation", $"Milan (CMS vs Vendor) - {fy?.Name}",
                new[] { "Janpad", "Chikitsalay", "Vendor", "Seva", "Maah", "CMS Bill Rs", "CMS Bhugtan Rs", "Vendor Bill Rs", "Vendor Prapt Rs", "Antar Rs", "Sthiti" },
                rows.Select(r => new object?[] { r.District, r.Facility, r.Vendor, r.Service.Short(), Fy.MonthLabel(r.Month), r.CmsBill, r.CmsPaid, r.VendorBill, r.VendorReceived, r.PaidDiff, StatusText(r.Status) })),
                Xlsx, $"Reconciliation_{fy?.Name}.xlsx");
        ViewBag.OnlyIssues = onlyIssues;
        return View(new ReportPageVm<ReconRow> { Filter = f, Fy = fy, Rows = rows });
    }

    public static string StatusText(ReconStatus s) => s switch
    {
        ReconStatus.Matched => "मिलान / Matched",
        ReconStatus.PendingPayment => "भुगतान लंबित (बकाया)",
        ReconStatus.Mismatch => "अंतर / Mismatch",
        ReconStatus.NotReportedByVendor => "वेंडर ने नहीं भरा",
        ReconStatus.NotReportedByFacility => "CMS ने भुगतान नहीं भरा",
        _ => s.ToString()
    };
}
