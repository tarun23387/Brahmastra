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

/// <summary>Vendor batata hai: kis chikitsalay ka kis mahine ka kitna bill diya aur kitna mila.</summary>
[Authorize(Roles = Roles.Vendor + "," + Roles.DeptAll)]
public class VendorStatementsController : Controller
{
    private readonly AppDbContext _db;
    private readonly LookupService _lookup;
    private readonly ReportService _reports;

    public VendorStatementsController(AppDbContext db, LookupService lookup, ReportService reports)
    {
        _db = db;
        _lookup = lookup;
        _reports = reports;
    }

    private int? ScopeVendor(int? requested) => User.IsInRole(Roles.Vendor) ? User.VendorId() : requested;

    public async Task<IActionResult> Index(int? fyId, int? vendorId, int? facilityId, ServiceType? service, string? export)
    {
        var fy = await _reports.ResolveFyAsync(fyId);
        vendorId = ScopeVendor(vendorId);
        var q = _db.VendorStatements.AsNoTracking()
            .Include(s => s.VendorContract!).ThenInclude(c => c.Vendor)
            .Include(s => s.VendorContract!).ThenInclude(c => c.Facility!).ThenInclude(f => f.District)
            .AsQueryable();
        if (fy != null) q = q.Where(s => s.FinancialYearId == fy.Id);
        if (vendorId.HasValue) q = q.Where(s => s.VendorContract!.VendorId == vendorId);
        if (facilityId.HasValue) q = q.Where(s => s.VendorContract!.FacilityId == facilityId);
        if (service.HasValue) q = q.Where(s => s.VendorContract!.Service == service);
        var rows = await q.ToListAsync();
        rows = rows.OrderBy(s => s.VendorContract!.Facility!.District!.Code).ThenBy(s => s.VendorContract!.Facility!.DdoCode)
            .ThenBy(s => s.VendorContract!.Service).ThenBy(s => s.BillMonth).ToList();

        if (export == "xlsx")
            return File(ExcelService.Export("VendorStatement", $"Vendor bill / prapti vivaran - {fy?.Name}",
                    new[] { "Vendor", "Janpad", "DDO", "Chikitsalay", "Seva", "Bill Maah", "Bill No", "Bill Rs", "Prapt Rs", "Baaki Rs", "Antim Prapti" },
                    rows.Select(s => new object?[]
                    {
                        s.VendorContract!.Vendor!.Name, s.VendorContract.Facility!.District!.NameHi, s.VendorContract.Facility.DdoCode,
                        s.VendorContract.Facility.NameHi, s.VendorContract.Service.Short(), Fy.MonthLabel(s.BillMonth), s.BillNo,
                        s.BillAmount, s.AmountReceived, s.Pending, s.LastReceivedOn
                    })),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"VendorStatement_{fy?.Name}.xlsx");

        ViewBag.Fys = await _lookup.FinancialYears(fy?.Id);
        ViewBag.Fy = fy;
        if (User.IsDept()) ViewBag.Vendors = await _lookup.Vendors(vendorId);
        ViewBag.Service = service;
        return View(rows);
    }

    [Authorize(Roles = Roles.Vendor)]
    public async Task<IActionResult> Edit(int? id, int? contractId, string? month)
    {
        VendorStatementVm vm;
        if (id == null)
        {
            vm = new VendorStatementVm { FinancialYearId = await _lookup.CurrentFyId() ?? 0, VendorContractId = contractId };
            if (DateOnly.TryParse(month, out var m)) vm.BillMonth = m;
        }
        else
        {
            var s = await LoadOwned(id.Value);
            if (s == null) return NotFound();
            vm = new VendorStatementVm
            {
                Id = s.Id, VendorContractId = s.VendorContractId, FinancialYearId = s.FinancialYearId, BillMonth = s.BillMonth,
                BillNo = s.BillNo, BillSubmittedOn = s.BillSubmittedOn, BillAmount = s.BillAmount, AmountReceived = s.AmountReceived,
                LastReceivedOn = s.LastReceivedOn, Remarks = s.Remarks
            };
        }
        await FillForm(vm);
        return View(vm);
    }

    [HttpPost, Authorize(Roles = Roles.Vendor)]
    public async Task<IActionResult> Edit(VendorStatementVm vm)
    {
        var vid = User.VendorId();
        var contract = await _db.VendorContracts.FirstOrDefaultAsync(c => c.Id == vm.VendorContractId && c.VendorId == vid);
        var fy = await _db.FinancialYears.FindAsync(vm.FinancialYearId);
        if (contract == null) ModelState.AddModelError(nameof(vm.VendorContractId), "Chikitsalay / seva chunein.");
        if (fy == null) ModelState.AddModelError(nameof(vm.FinancialYearId), "Vittiya varsh chunein.");
        if (fy != null && vm.BillMonth.HasValue && (vm.BillMonth < fy.StartDate || vm.BillMonth > fy.EndDate))
            ModelState.AddModelError(nameof(vm.BillMonth), $"Maah vittiya varsh {fy.Name} ka hona chahiye.");
        if (vm.AmountReceived > vm.BillAmount) ModelState.AddModelError(nameof(vm.AmountReceived), "Prapt dhanrashi bill se zyada nahi ho sakti.");
        if (vm.AmountReceived > 0 && vm.LastReceivedOn == null) ModelState.AddModelError(nameof(vm.LastReceivedOn), "Prapti dinank bharein.");

        VendorStatement? existing = null;
        if (vm.Id != 0)
        {
            existing = await LoadOwned(vm.Id);
            if (existing == null) return NotFound();
        }
        if (contract != null && vm.BillMonth.HasValue)
        {
            var month = Fy.MonthStart(vm.BillMonth.Value);
            if (await _db.VendorStatements.AnyAsync(s => s.VendorContractId == contract.Id && s.BillMonth == month && s.Id != vm.Id))
                ModelState.AddModelError(nameof(vm.BillMonth), "Is chikitsalay/seva ke is mahine ki entry pehle se hai - use edit karein.");
        }
        if (!ModelState.IsValid)
        {
            await FillForm(vm);
            return View(vm);
        }

        var s = existing ?? new VendorStatement();
        s.VendorContractId = contract!.Id;
        s.FinancialYearId = fy!.Id;
        s.BillMonth = Fy.MonthStart(vm.BillMonth!.Value);
        s.BillNo = vm.BillNo;
        s.BillSubmittedOn = vm.BillSubmittedOn;
        s.BillAmount = vm.BillAmount;
        s.AmountReceived = vm.AmountReceived;
        s.LastReceivedOn = vm.LastReceivedOn;
        s.Remarks = vm.Remarks;
        if (existing == null) _db.VendorStatements.Add(s);
        await _db.SaveChangesAsync();
        TempData["ok"] = "Saved.";
        return RedirectToAction(nameof(Index), new { fyId = fy.Id });
    }

    [HttpPost, Authorize(Roles = Roles.Vendor)]
    public async Task<IActionResult> Delete(int id)
    {
        var s = await LoadOwned(id);
        if (s == null) return NotFound();
        _db.VendorStatements.Remove(s);
        await _db.SaveChangesAsync();
        TempData["ok"] = "Entry hata di gayi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<VendorStatement?> LoadOwned(int id)
    {
        var s = await _db.VendorStatements.Include(x => x.VendorContract).FirstOrDefaultAsync(x => x.Id == id);
        if (s == null) return null;
        if (User.IsInRole(Roles.Vendor) && s.VendorContract!.VendorId != User.VendorId()) return null;
        return s;
    }

    private async Task FillForm(VendorStatementVm vm)
    {
        var vid = User.VendorId();
        var contracts = await _db.VendorContracts.Include(c => c.Facility!).ThenInclude(f => f.District)
            .Where(c => c.VendorId == vid && (c.IsActive || c.Id == vm.VendorContractId))
            .OrderBy(c => c.Facility!.District!.Code).ThenBy(c => c.Facility!.DdoCode).ToListAsync();
        ViewBag.Contracts = contracts.Select(c => new SelectListItem(
            $"{c.Facility!.District!.Code}-{c.Facility.District.NameHi}-{c.Facility.DdoCode} {c.Facility.NameHi} — {c.Service.Short()}",
            c.Id.ToString(), c.Id == vm.VendorContractId)).ToList();
        ViewBag.Fys = await _lookup.FinancialYears(vm.FinancialYearId);
        ViewBag.FyStarts = await _db.FinancialYears.ToDictionaryAsync(f => f.Id.ToString(), f => f.StartDate.ToString("yyyy-MM-dd"));
    }
}
