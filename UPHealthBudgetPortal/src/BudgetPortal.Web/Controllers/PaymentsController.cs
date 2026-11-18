using BudgetPortal.Web.Data;
using BudgetPortal.Web.Data.Entities;
using BudgetPortal.Web.Infrastructure;
using BudgetPortal.Web.Services;
using BudgetPortal.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BudgetPortal.Web.Controllers;

/// <summary>CMS/CMO dwara vendor ko kiya gaya bhugtan.</summary>
[Authorize(Roles = Roles.Facility + "," + Roles.DeptAll)]
public class PaymentsController : Controller
{
    private const string Editors = Roles.Facility + "," + Roles.Admin + "," + Roles.Department;

    private readonly AppDbContext _db;
    private readonly LookupService _lookup;
    private readonly ReportService _reports;
    private readonly MonthlyReturnService _returns;
    private const string LockedMsg = "Is mahine ka masik vivaran jama (lock) ho chuka hai. Badlav ke liye vibhag se unlock karwayein.";

    public PaymentsController(AppDbContext db, LookupService lookup, ReportService reports, MonthlyReturnService returns)
    {
        _returns = returns;
        _db = db;
        _lookup = lookup;
        _reports = reports;
    }

    /// <summary>CMS ko sirf apna chikitsalay; department kisi ka bhi.</summary>
    private int? ScopeFacility(int? requested) => User.IsInRole(Roles.Facility) ? User.FacilityId() : requested;

    public async Task<IActionResult> Index(int? fyId, int? facilityId, int? districtId, int? vendorId, ServiceType? service, string? export)
    {
        var fy = await _reports.ResolveFyAsync(fyId);
        facilityId = ScopeFacility(facilityId);

        var q = _db.FacilityPayments.AsNoTracking()
            .Include(p => p.Allotment!).ThenInclude(a => a.SanctionLetter)
            .Include(p => p.Allotment!).ThenInclude(a => a.Facility!).ThenInclude(f => f.District)
            .Include(p => p.VendorContract!).ThenInclude(c => c.Vendor)
            .AsQueryable();
        if (fy != null) q = q.Where(p => p.Allotment!.SanctionLetter!.FinancialYearId == fy.Id);
        if (facilityId.HasValue) q = q.Where(p => p.Allotment!.FacilityId == facilityId);
        if (districtId.HasValue) q = q.Where(p => p.Allotment!.Facility!.DistrictId == districtId);
        if (vendorId.HasValue) q = q.Where(p => p.VendorContract!.VendorId == vendorId);
        if (service.HasValue) q = q.Where(p => p.VendorContract!.Service == service);
        var rows = await q.OrderByDescending(p => p.PaymentDate).ThenByDescending(p => p.Id).ToListAsync();

        if (export == "xlsx")
            return File(ExcelService.Export("Payments", $"Bhugtan vivaran - {fy?.Name}",
                    new[] { "Janpad", "DDO", "Chikitsalay", "Vendor", "Seva", "Aavantan Aadesh", "Bill Maah", "Bill No", "Bill Rs", "Bhugtan Rs", "TDS Rs", "Penalty Rs", "Bhugtan Dinank", "Madhyam", "Ref" },
                    rows.Select(p => new object?[]
                    {
                        p.Allotment!.Facility!.District!.NameHi, p.Allotment.Facility.DdoCode, p.Allotment.Facility.NameHi,
                        p.VendorContract!.Vendor!.Name, p.VendorContract.Service.Short(), p.Allotment.SanctionLetter!.LetterNo,
                        Fy.MonthLabel(p.BillMonth), p.VendorBillNo, p.BillAmount, p.PaidAmount, p.TdsAmount, p.PenaltyAmount,
                        p.PaymentDate, p.PaymentMode.Label(), p.TransactionRef
                    })),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Payments_{fy?.Name}.xlsx");

        ViewBag.Fys = await _lookup.FinancialYears(fy?.Id);
        ViewBag.Fy = fy;
        if (User.IsDept())
        {
            ViewBag.Districts = await _lookup.Districts(districtId);
            ViewBag.Facilities = await _lookup.Facilities(facilityId, districtId);
        }
        ViewBag.Vendors = await _lookup.Vendors(vendorId);
        ViewBag.Service = service;
        var facIds = rows.Select(r => r.Allotment!.FacilityId).Distinct().ToList();
        ViewBag.Locked = (await _db.MonthlyReturns.Where(r => r.IsLocked && facIds.Contains(r.FacilityId))
            .Select(r => new { r.FacilityId, r.Month }).ToListAsync())
            .Select(x => (x.FacilityId, x.Month)).ToHashSet();
        return View(rows);
    }

    [Authorize(Roles = Editors)]
    public async Task<IActionResult> Edit(int? id, int? facilityId, int? contractId)
    {
        PaymentVm vm;
        if (id == null)
        {
            vm = new PaymentVm { FacilityId = ScopeFacility(facilityId), VendorContractId = contractId };
            if (vm.FacilityId == null) return RedirectToAction(nameof(PickFacility));
        }
        else
        {
            var p = await LoadOwned(id.Value);
            if (p == null) return NotFound();
            if (await _returns.IsLockedAsync(p.Allotment!.FacilityId, p.PaymentDate))
            {
                TempData["err"] = LockedMsg;
                return RedirectToAction(nameof(Index));
            }
            vm = new PaymentVm
            {
                Id = p.Id, FacilityId = p.Allotment!.FacilityId, VendorContractId = p.VendorContractId, AllotmentId = p.AllotmentId,
                BillMonth = p.BillMonth, VendorBillNo = p.VendorBillNo, BillAmount = p.BillAmount, PaidAmount = p.PaidAmount,
                TdsAmount = p.TdsAmount, PenaltyAmount = p.PenaltyAmount, PaymentDate = p.PaymentDate, PaymentMode = p.PaymentMode,
                TransactionRef = p.TransactionRef, Remarks = p.Remarks
            };
        }
        if (!await FillForm(vm)) return NotFound();
        return View(vm);
    }

    [HttpPost, Authorize(Roles = Editors)]
    public async Task<IActionResult> Edit(PaymentVm vm)
    {
        vm.FacilityId = ScopeFacility(vm.FacilityId);
        if (vm.FacilityId == null) return Forbid();

        FacilityPayment? existing = null;
        if (vm.Id != 0)
        {
            existing = await LoadOwned(vm.Id);
            if (existing == null) return NotFound();
            if (await _returns.IsLockedAsync(existing.Allotment!.FacilityId, existing.PaymentDate))
            {
                TempData["err"] = LockedMsg;
                return RedirectToAction(nameof(Index));
            }
        }

        var contract = await _db.VendorContracts.FirstOrDefaultAsync(c => c.Id == vm.VendorContractId && c.FacilityId == vm.FacilityId);
        var allot = await _db.Allotments.Include(a => a.SanctionLetter!).ThenInclude(l => l.Services).Include(a => a.SanctionLetter!.FinancialYear)
            .FirstOrDefaultAsync(a => a.Id == vm.AllotmentId && a.FacilityId == vm.FacilityId);

        if (contract == null) ModelState.AddModelError(nameof(vm.VendorContractId), "Vendor anubandh is chikitsalay ka nahi hai.");
        if (allot == null) ModelState.AddModelError(nameof(vm.AllotmentId), "Aavantan is chikitsalay ka nahi hai.");
        if (contract != null && allot != null)
        {
            var fy = allot.SanctionLetter!.FinancialYear!;
            if (!allot.SanctionLetter.Services.Any(s => s.Service == contract.Service))
                ModelState.AddModelError(nameof(vm.AllotmentId), $"Yeh aavantan '{contract.Service.Short()}' seva ke liye nahi hai.");
            // Letter ki shart 8: aavantit dhanrashi se sirf usi vittiya varsh ki dey ka bhugtan.
            if (vm.BillMonth.HasValue && (vm.BillMonth < fy.StartDate || vm.BillMonth > fy.EndDate))
                ModelState.AddModelError(nameof(vm.BillMonth), $"Is aavantan se sirf vittiya varsh {fy.Name} ki dey ka bhugtan ho sakta hai (vigat varsh ki lambit dey nahi).");
            if (vm.PaymentDate < allot.SanctionLetter.LetterDate)
                ModelState.AddModelError(nameof(vm.PaymentDate), $"Bhugtan dinank aavantan aadesh ({Fmt.Date(allot.SanctionLetter.LetterDate)}) se pehle nahi ho sakta.");

            var balance = await _reports.AllotmentBalanceAsync(allot.Id, vm.Id == 0 ? null : vm.Id);
            if (vm.PaidAmount > balance)
                ModelState.AddModelError(nameof(vm.PaidAmount), $"Is aavantan mein sirf Rs. {Fmt.Inr(balance)} shesh hai.");
        }
        if (await _returns.IsLockedAsync(vm.FacilityId.Value, vm.PaymentDate))
            ModelState.AddModelError(nameof(vm.PaymentDate), $"{Fy.MonthLabel(Fy.MonthStart(vm.PaymentDate))} ka masik vivaran lock hai - is mahine ki tithi mein bhugtan nahi jod sakte. Vibhag se unlock karwayein.");
        if (vm.PaymentDate > DateOnly.FromDateTime(DateTime.Today))
            ModelState.AddModelError(nameof(vm.PaymentDate), "Bhavishya ki tithi nahi ho sakti.");
        if (vm.BillAmount > 0 && vm.PaidAmount + vm.PenaltyAmount > vm.BillAmount * 1.0001m)
            ModelState.AddModelError(nameof(vm.PaidAmount), "Bhugtan + penalty, bill se zyada hai.");
        if (vm.TdsAmount > vm.PaidAmount) ModelState.AddModelError(nameof(vm.TdsAmount), "TDS bhugtan se zyada nahi ho sakta.");

        if (!ModelState.IsValid)
        {
            await FillForm(vm);
            return View(vm);
        }

        var p = existing ?? new FacilityPayment();
        p.AllotmentId = allot!.Id;
        p.VendorContractId = contract!.Id;
        p.BillMonth = Fy.MonthStart(vm.BillMonth!.Value);
        p.VendorBillNo = vm.VendorBillNo;
        p.BillAmount = vm.BillAmount == 0 ? vm.PaidAmount + vm.PenaltyAmount : vm.BillAmount;
        p.PaidAmount = vm.PaidAmount;
        p.TdsAmount = vm.TdsAmount;
        p.PenaltyAmount = vm.PenaltyAmount;
        p.PaymentDate = vm.PaymentDate;
        p.PaymentMode = vm.PaymentMode;
        p.TransactionRef = vm.TransactionRef;
        p.Remarks = vm.Remarks;
        if (existing == null) _db.FacilityPayments.Add(p);
        await _db.SaveChangesAsync();

        TempData["ok"] = $"Bhugtan Rs. {Fmt.Inr(p.PaidAmount)} darj ho gaya.";
        return RedirectToAction(nameof(Index), new { facilityId = User.IsDept() ? vm.FacilityId : null });
    }

    [HttpPost, Authorize(Roles = Editors)]
    public async Task<IActionResult> Delete(int id)
    {
        var p = await LoadOwned(id);
        if (p == null) return NotFound();
        if (await _returns.IsLockedAsync(p.Allotment!.FacilityId, p.PaymentDate))
        {
            TempData["err"] = LockedMsg;
            return RedirectToAction(nameof(Index));
        }
        _db.FacilityPayments.Remove(p);
        await _db.SaveChangesAsync();
        TempData["ok"] = "Bhugtan entry hata di gayi.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Department user ke liye: kis chikitsalay ki entry karni hai.</summary>
    [Authorize(Roles = Roles.Admin + "," + Roles.Department)]
    public async Task<IActionResult> PickFacility(int? districtId)
    {
        ViewBag.Districts = await _lookup.Districts(districtId);
        ViewBag.Facilities = await _lookup.Facilities(null, districtId);
        return View();
    }

    private async Task<FacilityPayment?> LoadOwned(int id)
    {
        var p = await _db.FacilityPayments.Include(x => x.Allotment).FirstOrDefaultAsync(x => x.Id == id);
        if (p == null) return null;
        if (User.IsInRole(Roles.Facility) && p.Allotment!.FacilityId != User.FacilityId()) return null;
        return p;
    }

    private async Task<bool> FillForm(PaymentVm vm)
    {
        var fac = await _db.Facilities.Include(f => f.District).FirstOrDefaultAsync(f => f.Id == vm.FacilityId);
        if (fac == null) return false;
        ViewBag.Facility = fac;

        var contracts = await _db.VendorContracts.Include(c => c.Vendor)
            .Where(c => c.FacilityId == fac.Id && (c.IsActive || c.Id == vm.VendorContractId)).ToListAsync();
        ViewBag.Contracts = contracts.Select(c => new SelectListItem($"{c.Vendor!.Name} — {c.Service.Short()}", c.Id.ToString(), c.Id == vm.VendorContractId)).ToList();
        ViewBag.ContractService = contracts.ToDictionary(c => c.Id, c => (int)c.Service);

        var allots = await _db.Allotments.AsNoTracking().Where(a => a.FacilityId == fac.Id)
            .Select(a => new
            {
                a.Id, a.SanctionLetter!.LetterNo, a.SanctionLetter.LetterDate, Fy = a.SanctionLetter.FinancialYear!.Name,
                FyStart = a.SanctionLetter.FinancialYear.StartDate, a.Amount,
                Services = a.SanctionLetter.Services.Select(s => (int)s.Service).ToList(),
                Paid = a.Payments.Where(p => p.Id != vm.Id).Select(p => p.PaidAmount).ToList()
            })
            .ToListAsync();
        ViewBag.Allotments = allots.OrderByDescending(a => a.LetterDate).Select(a => new
        {
            a.Id, Text = $"{a.LetterNo} ({a.Fy}) — शेष Rs. {Fmt.Inr(a.Amount - a.Paid.Sum())}",
            a.Services, Balance = a.Amount - a.Paid.Sum(), FyStart = a.FyStart.ToString("yyyy-MM-dd")
        }).ToList();

        var fyId = await _lookup.CurrentFyId();
        var curFy = fyId == null ? null : await _db.FinancialYears.FindAsync(fyId);
        ViewBag.CurrentFyStart = curFy?.StartDate.ToString("yyyy-MM-dd") ?? "";
        return true;
    }
}
