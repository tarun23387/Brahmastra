using BudgetPortal.Web.Data;
using BudgetPortal.Web.Data.Entities;
using BudgetPortal.Web.Infrastructure;
using BudgetPortal.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BudgetPortal.Web.Controllers;

/// <summary>Masik vyay vivaran: CMS jama/lock karta hai, vibhag dekhta hai aur zarurat par unlock karta hai.</summary>
[Authorize(Roles = Roles.Facility + "," + Roles.DeptAll)]
public class MonthlyReturnsController : Controller
{
    private readonly AppDbContext _db;
    private readonly MonthlyReturnService _returns;
    private readonly ReportService _reports;
    private readonly LookupService _lookup;

    public MonthlyReturnsController(AppDbContext db, MonthlyReturnService returns, ReportService reports, LookupService lookup)
    {
        _db = db;
        _returns = returns;
        _reports = reports;
        _lookup = lookup;
    }

    /// <summary>CMS: apne sabhi mahine aur unki sthiti.</summary>
    [Authorize(Roles = Roles.Facility)]
    public async Task<IActionResult> Index(int? fyId)
    {
        var facId = User.FacilityId();
        if (facId == null) return Forbid();
        var fy = await _reports.ResolveFyAsync(fyId);
        ViewBag.Fys = await _lookup.FinancialYears(fy?.Id);
        ViewBag.Fy = fy;
        return View(fy == null ? new List<ReturnMonthRow>() : await _returns.FacilityMonthsAsync(facId.Value, fy));
    }

    [Authorize(Roles = Roles.Facility)]
    public async Task<IActionResult> Submit(int fyId, DateOnly month)
    {
        var facId = User.FacilityId()!.Value;
        var fy = await _db.FinancialYears.FindAsync(fyId);
        if (fy == null) return NotFound();
        var row = (await _returns.FacilityMonthsAsync(facId, fy)).FirstOrDefault(r => r.Month == Fy.MonthStart(month));
        if (row == null || !row.CanSubmit)
        {
            TempData["err"] = row?.IsLocked == true ? "Yeh mahina pehle se jama hai." : "Is mahine ka vivaran abhi jama nahi ho sakta.";
            return RedirectToAction(nameof(Index), new { fyId });
        }
        ViewBag.Fy = fy;
        ViewBag.Payments = await PaymentsInMonth(facId, fy.Id, row.Month);
        return View(row);
    }

    [HttpPost, Authorize(Roles = Roles.Facility)]
    public async Task<IActionResult> Submit(int fyId, DateOnly month, string? remarks, bool confirm)
    {
        var facId = User.FacilityId()!.Value;
        var fy = await _db.FinancialYears.FindAsync(fyId);
        if (fy == null) return NotFound();
        if (!confirm)
        {
            TempData["err"] = "Jama karne se pehle pushti (checkbox) karein.";
            return RedirectToAction(nameof(Submit), new { fyId, month = month.ToString("yyyy-MM-dd") });
        }
        var res = await _returns.SubmitAsync(facId, fy, month, remarks, User.Identity!.Name!);
        TempData[res.Ok ? "ok" : "err"] = res.Message;
        return RedirectToAction(nameof(Index), new { fyId });
    }

    /// <summary>Jama kiye gaye vivaran ka byora. CMS sirf apna; vibhag sabka (aur yahin se unlock).</summary>
    public async Task<IActionResult> Details(int id)
    {
        var ret = await _db.MonthlyReturns.AsNoTracking().Include(r => r.Facility!).ThenInclude(f => f.District).Include(r => r.FinancialYear)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (ret == null) return NotFound();
        if (User.IsInRole(Roles.Facility) && ret.FacilityId != User.FacilityId()) return NotFound();
        ViewBag.Payments = await PaymentsInMonth(ret.FacilityId, ret.FinancialYearId, ret.Month);
        return View(ret);
    }

    [HttpPost, Authorize(Roles = Roles.DeptEditors)]
    public async Task<IActionResult> Unlock(int id, string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            TempData["err"] = "Unlock karne ka kaaran likhna zaroori hai.";
            return RedirectToAction(nameof(Details), new { id });
        }
        var res = await _returns.UnlockAsync(id, reason.Trim(), User.Identity!.Name!);
        TempData[res.Ok ? "ok" : "err"] = res.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    /// <summary>Vibhag: kis chikitsalay ne kis mahine ka vivaran jama kiya (matrix).</summary>
    [Authorize(Roles = Roles.DeptAll)]
    public async Task<IActionResult> Compliance(int? fyId, int? districtId, bool onlyOverdue = false, string? export = null)
    {
        var fy = await _reports.ResolveFyAsync(fyId);
        var data = fy == null ? new ComplianceData() : await _returns.ComplianceAsync(fy, districtId);
        if (onlyOverdue) data.Rows = data.Rows.Where(r => r.Overdue > 0).ToList();

        if (export == "xlsx")
        {
            var headers = new List<string> { "Janpad", "DDO", "Chikitsalay" };
            headers.AddRange(data.Months.Select(Fy.MonthLabel));
            headers.Add("Overdue");
            return File(ExcelService.Export("MonthlyReturns", $"Masik vyay vivaran - sthiti - {fy?.Name}", headers,
                    data.Rows.Select(r =>
                    {
                        var row = new List<object?> { $"{r.DistrictCode}-{r.District}", r.DdoCode, r.Facility };
                        row.AddRange(data.Months.Select(m => r.Cells.TryGetValue(m, out var c) ? (object)MonthlyReturnService.Label(c.Status) : "-"));
                        row.Add(r.Overdue);
                        return row.ToArray();
                    })),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"MonthlyReturns_{fy?.Name}.xlsx");
        }

        ViewBag.Fys = await _lookup.FinancialYears(fy?.Id);
        ViewBag.Districts = await _lookup.Districts(districtId);
        ViewBag.OnlyOverdue = onlyOverdue;
        return View(data);
    }

    private Task<List<FacilityPayment>> PaymentsInMonth(int facilityId, int fyId, DateOnly month)
    {
        var end = month.AddMonths(1);
        return _db.FacilityPayments.AsNoTracking()
            .Include(p => p.VendorContract!).ThenInclude(c => c.Vendor)
            .Include(p => p.Allotment!).ThenInclude(a => a.SanctionLetter)
            .Where(p => p.Allotment!.FacilityId == facilityId && p.Allotment.SanctionLetter!.FinancialYearId == fyId
                        && p.PaymentDate >= month && p.PaymentDate < end)
            .OrderBy(p => p.PaymentDate).ToListAsync();
    }
}
