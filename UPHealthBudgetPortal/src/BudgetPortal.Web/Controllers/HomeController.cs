using System.Diagnostics;
using BudgetPortal.Web.Data;
using BudgetPortal.Web.Data.Entities;
using BudgetPortal.Web.Infrastructure;
using BudgetPortal.Web.Services;
using BudgetPortal.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BudgetPortal.Web.Controllers;

public class HomeController : Controller
{
    private readonly AppDbContext _db;
    private readonly ReportService _reports;
    private readonly LookupService _lookup;
    private readonly MonthlyReturnService _returns;

    public HomeController(AppDbContext db, ReportService reports, LookupService lookup, MonthlyReturnService returns)
    {
        _returns = returns;
        _db = db;
        _reports = reports;
        _lookup = lookup;
    }

    /// <summary>Login ke baad har role ko uska apna page.</summary>
    public IActionResult Index()
    {
        if (User.IsDept()) return RedirectToAction(nameof(Dashboard));
        if (User.IsInRole(Roles.Facility)) return RedirectToAction(nameof(Facility));
        if (User.IsInRole(Roles.Vendor)) return RedirectToAction(nameof(Vendor));
        return RedirectToAction("AccessDenied", "Account");
    }

    [Authorize(Roles = Roles.DeptAll)]
    public async Task<IActionResult> Dashboard(int? fyId, ServiceType? service, int? districtId)
    {
        var data = await _reports.DashboardAsync(new ReportFilter { FyId = fyId, Service = service, DistrictId = districtId });
        ViewBag.Fys = await _lookup.FinancialYears(data.Fy?.Id);
        ViewBag.Districts = await _lookup.Districts(districtId);
        ViewBag.Service = service;
        ViewBag.DistrictId = districtId;
        ViewBag.OverdueReturns = data.Fy == null ? 0 : await _returns.OverdueCountAsync(data.Fy, districtId);
        return View(data);
    }

    [Authorize(Roles = Roles.Facility)]
    public async Task<IActionResult> Facility(int? fyId)
    {
        var facId = User.FacilityId();
        if (facId == null) return RedirectToAction("AccessDenied", "Account");
        var fac = await _db.Facilities.Include(f => f.District).FirstAsync(f => f.Id == facId);
        var fy = await _reports.ResolveFyAsync(fyId);

        var vm = new FacilityHomeVm { Facility = fac, Fy = fy };
        if (fy != null)
        {
            var allot = await _db.Allotments.AsNoTracking()
                .Where(a => a.FacilityId == facId && a.SanctionLetter!.FinancialYearId == fy.Id)
                .Select(a => new
                {
                    a.Id, a.SanctionLetter!.LetterNo, a.SanctionLetter.LetterDate, a.Amount,
                    Services = a.SanctionLetter.Services.Select(s => s.Service).ToList(),
                    Paid = a.Payments.Select(p => p.PaidAmount).ToList()
                }).ToListAsync();
            vm.Allotments = allot.Select(a => new AllotmentBalance(a.Id, a.LetterNo, a.LetterDate,
                string.Join(", ", a.Services.OrderBy(s => s).Select(s => s.Short())), a.Amount, a.Paid.Sum())).ToList();

            var filter = new ReportFilter { FyId = fy.Id, FacilityId = facId };
            vm.Vendors = await _reports.VendorWiseAsync(filter);
            vm.MismatchCount = (await _reports.ReconciliationAsync(filter, fy)).Count(r => r.IsIssue);
            vm.RecentPayments = await _db.FacilityPayments.AsNoTracking()
                .Include(p => p.VendorContract!).ThenInclude(c => c.Vendor)
                .Where(p => p.Allotment!.FacilityId == facId && p.Allotment.SanctionLetter!.FinancialYearId == fy.Id)
                .OrderByDescending(p => p.PaymentDate).ThenByDescending(p => p.Id).Take(10).ToListAsync();
        }
        ViewBag.Fys = await _lookup.FinancialYears(fy?.Id);
        ViewBag.PendingReturns = fy == null ? new List<ReturnMonthRow>()
            : (await _returns.FacilityMonthsAsync(facId.Value, fy)).Where(r => r.CanSubmit).ToList();
        return View(vm);
    }

    [Authorize(Roles = Roles.Vendor)]
    public async Task<IActionResult> Vendor(int? fyId)
    {
        var vid = User.VendorId();
        if (vid == null) return RedirectToAction("AccessDenied", "Account");
        var fy = await _reports.ResolveFyAsync(fyId);
        var vm = new VendorHomeVm
        {
            Vendor = await _db.Vendors.FirstAsync(v => v.Id == vid),
            Fy = fy,
            Contracts = await _db.VendorContracts.AsNoTracking().Include(c => c.Facility!).ThenInclude(f => f.District)
                .Where(c => c.VendorId == vid).OrderBy(c => c.Facility!.District!.Code).ThenBy(c => c.Facility!.DdoCode).ToListAsync()
        };
        if (fy != null)
        {
            var filter = new ReportFilter { FyId = fy.Id, VendorId = vid };
            var row = (await _reports.VendorWiseAsync(filter)).FirstOrDefault();
            vm.Billed = row?.VendorBilled ?? 0;
            vm.Received = row?.VendorReceived ?? 0;
            vm.CmsPaid = row?.CmsPaid ?? 0;
            vm.Recon = (await _reports.ReconciliationAsync(filter, fy)).Where(r => r.IsIssue).ToList();
        }
        ViewBag.Fys = await _lookup.FinancialYears(fy?.Id);
        return View(vm);
    }

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(model: Activity.Current?.Id ?? HttpContext.TraceIdentifier);
}
