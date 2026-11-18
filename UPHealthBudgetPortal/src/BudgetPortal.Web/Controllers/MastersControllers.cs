using BudgetPortal.Web.Data;
using BudgetPortal.Web.Data.Entities;
using BudgetPortal.Web.Infrastructure;
using BudgetPortal.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BudgetPortal.Web.Controllers;

/// <summary>Sab masters ke liye common: delete karte waqt FK error ko seedhi bhasha mein dikhana.</summary>
public abstract class MasterControllerBase : Controller
{
    protected readonly AppDbContext Db;
    protected MasterControllerBase(AppDbContext db) => Db = db;

    protected async Task<IActionResult> TryDelete<T>(T entity, string redirect) where T : class
    {
        Db.Remove(entity);
        try
        {
            await Db.SaveChangesAsync();
            TempData["ok"] = "Hata diya gaya.";
        }
        catch (DbUpdateException)
        {
            TempData["err"] = "Yeh record kahin aur istemal ho raha hai (aavantan/bhugtan), isliye hataya nahi ja sakta. Iski jagah 'Inactive' kar dein.";
        }
        return RedirectToAction(redirect);
    }
}

[Authorize(Roles = Roles.Admin)]
public class FinancialYearsController : MasterControllerBase
{
    public FinancialYearsController(AppDbContext db) : base(db) { }

    public async Task<IActionResult> Index() => View(await Db.FinancialYears.OrderByDescending(f => f.StartDate).ToListAsync());

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null)
        {
            var last = await Db.FinancialYears.OrderByDescending(f => f.StartDate).FirstOrDefaultAsync();
            var start = last?.EndDate.AddDays(1) ?? new DateOnly(DateTime.Today.Month >= 4 ? DateTime.Today.Year : DateTime.Today.Year - 1, 4, 1);
            return View(new FinancialYear { StartDate = start, EndDate = start.AddYears(1).AddDays(-1), Name = $"{start.Year}-{(start.Year + 1) % 100:00}" });
        }
        var fy = await Db.FinancialYears.FindAsync(id);
        return fy == null ? NotFound() : View(fy);
    }

    [HttpPost]
    public async Task<IActionResult> Edit([Bind("Id,Name,StartDate,EndDate,IsCurrent")] FinancialYear vm)
    {
        if (vm.EndDate <= vm.StartDate) ModelState.AddModelError(nameof(vm.EndDate), "Ant tithi, aarambh ke baad honi chahiye.");
        if (await Db.FinancialYears.AnyAsync(f => f.Name == vm.Name && f.Id != vm.Id)) ModelState.AddModelError(nameof(vm.Name), "Yeh varsh pehle se hai.");
        if (!ModelState.IsValid) return View(vm);

        if (vm.IsCurrent)
            await Db.FinancialYears.Where(f => f.Id != vm.Id && f.IsCurrent).ForEachAsync(f => f.IsCurrent = false);

        if (vm.Id == 0) Db.FinancialYears.Add(vm);
        else
        {
            var e = await Db.FinancialYears.FindAsync(vm.Id);
            if (e == null) return NotFound();
            e.Name = vm.Name; e.StartDate = vm.StartDate; e.EndDate = vm.EndDate; e.IsCurrent = vm.IsCurrent;
        }
        await Db.SaveChangesAsync();
        TempData["ok"] = "Saved.";
        return RedirectToAction(nameof(Index));
    }
}

[Authorize(Roles = Roles.DeptEditors)]
public class DistrictsController : MasterControllerBase
{
    public DistrictsController(AppDbContext db) : base(db) { }

    public async Task<IActionResult> Index() =>
        View(await Db.Districts.Include(d => d.Facilities).OrderBy(d => d.Code).ToListAsync());

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return View(new District());
        var d = await Db.Districts.FindAsync(id);
        return d == null ? NotFound() : View(d);
    }

    [HttpPost]
    public async Task<IActionResult> Edit([Bind("Id,Code,NameHi,NameEn")] District vm)
    {
        vm.Code = vm.Code?.Trim().PadLeft(2, '0') ?? "";
        if (await Db.Districts.AnyAsync(d => d.Code == vm.Code && d.Id != vm.Id)) ModelState.AddModelError(nameof(vm.Code), "Yeh code pehle se hai.");
        if (!ModelState.IsValid) return View(vm);
        if (vm.Id == 0) Db.Districts.Add(vm);
        else
        {
            var e = await Db.Districts.FindAsync(vm.Id);
            if (e == null) return NotFound();
            e.Code = vm.Code; e.NameHi = vm.NameHi; e.NameEn = vm.NameEn;
        }
        await Db.SaveChangesAsync();
        TempData["ok"] = "Saved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var d = await Db.Districts.FindAsync(id);
        return d == null ? NotFound() : await TryDelete(d, nameof(Index));
    }
}

[Authorize(Roles = Roles.DeptAll)]
public class FacilitiesController : MasterControllerBase
{
    private readonly LookupService _lookup;
    public FacilitiesController(AppDbContext db, LookupService lookup) : base(db) => _lookup = lookup;

    public async Task<IActionResult> Index(int? districtId, string? q)
    {
        var query = Db.Facilities.Include(f => f.District).AsQueryable();
        if (districtId.HasValue) query = query.Where(f => f.DistrictId == districtId);
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(f => f.NameHi.Contains(q) || (f.NameEn != null && f.NameEn.Contains(q)) || f.DdoCode.Contains(q));
        ViewBag.Districts = await _lookup.Districts(districtId);
        ViewBag.Q = q;
        return View(await query.OrderBy(f => f.District!.Code).ThenBy(f => f.DdoCode).ToListAsync());
    }

    [Authorize(Roles = Roles.DeptEditors)]
    public async Task<IActionResult> Edit(int? id)
    {
        var f = id == null ? new Facility() : await Db.Facilities.FindAsync(id);
        if (f == null) return NotFound();
        ViewBag.Districts = await _lookup.Districts(f.DistrictId);
        return View(f);
    }

    [Authorize(Roles = Roles.DeptEditors)]
    [HttpPost]
    public async Task<IActionResult> Edit([Bind("Id,DistrictId,DdoCode,OfficerType,OfficerDesignation,NameHi,NameEn,ContactMobile,ContactEmail,IsActive")] Facility vm)
    {
        if (await Db.Facilities.AnyAsync(f => f.DistrictId == vm.DistrictId && f.DdoCode == vm.DdoCode && f.Id != vm.Id))
            ModelState.AddModelError(nameof(vm.DdoCode), "Is janpad mein yeh DDO code pehle se hai.");
        if (!ModelState.IsValid)
        {
            ViewBag.Districts = await _lookup.Districts(vm.DistrictId);
            return View(vm);
        }
        if (vm.Id == 0) Db.Facilities.Add(vm);
        else
        {
            var e = await Db.Facilities.FindAsync(vm.Id);
            if (e == null) return NotFound();
            e.DistrictId = vm.DistrictId; e.DdoCode = vm.DdoCode; e.OfficerType = vm.OfficerType;
            e.OfficerDesignation = vm.OfficerDesignation; e.NameHi = vm.NameHi; e.NameEn = vm.NameEn;
            e.ContactMobile = vm.ContactMobile; e.ContactEmail = vm.ContactEmail; e.IsActive = vm.IsActive;
        }
        await Db.SaveChangesAsync();
        TempData["ok"] = "Saved.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.DeptEditors)]
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var f = await Db.Facilities.FindAsync(id);
        return f == null ? NotFound() : await TryDelete(f, nameof(Index));
    }
}

[Authorize(Roles = Roles.DeptAll)]
public class VendorsController : MasterControllerBase
{
    public VendorsController(AppDbContext db) : base(db) { }

    public async Task<IActionResult> Index() =>
        View(await Db.Vendors.Include(v => v.Contracts).OrderBy(v => v.Name).ToListAsync());

    [Authorize(Roles = Roles.DeptEditors)]
    public async Task<IActionResult> Edit(int? id)
    {
        var v = id == null ? new Vendor() : await Db.Vendors.FindAsync(id);
        return v == null ? NotFound() : View(v);
    }

    [Authorize(Roles = Roles.DeptEditors)]
    [HttpPost]
    public async Task<IActionResult> Edit([Bind("Id,Name,Gstin,Pan,ContactPerson,Mobile,Email,Address,IsActive")] Vendor vm)
    {
        vm.Gstin = vm.Gstin?.Trim().ToUpperInvariant();
        vm.Pan = vm.Pan?.Trim().ToUpperInvariant();
        if (!string.IsNullOrEmpty(vm.Gstin) && await Db.Vendors.AnyAsync(v => v.Gstin == vm.Gstin && v.Id != vm.Id))
            ModelState.AddModelError(nameof(vm.Gstin), "Is GSTIN ka vendor pehle se hai.");
        if (!ModelState.IsValid) return View(vm);
        if (vm.Id == 0) Db.Vendors.Add(vm);
        else
        {
            var e = await Db.Vendors.FindAsync(vm.Id);
            if (e == null) return NotFound();
            e.Name = vm.Name; e.Gstin = vm.Gstin; e.Pan = vm.Pan; e.ContactPerson = vm.ContactPerson;
            e.Mobile = vm.Mobile; e.Email = vm.Email; e.Address = vm.Address; e.IsActive = vm.IsActive;
        }
        await Db.SaveChangesAsync();
        TempData["ok"] = "Saved.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.DeptEditors)]
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var v = await Db.Vendors.FindAsync(id);
        return v == null ? NotFound() : await TryDelete(v, nameof(Index));
    }
}

/// <summary>Vendor ↔ Chikitsalay ↔ Seva (kaun kahan kaam kar raha hai).</summary>
[Authorize(Roles = Roles.DeptAll)]
public class ContractsController : MasterControllerBase
{
    private readonly LookupService _lookup;
    public ContractsController(AppDbContext db, LookupService lookup) : base(db) => _lookup = lookup;

    public async Task<IActionResult> Index(int? vendorId, int? districtId, ServiceType? service)
    {
        var q = Db.VendorContracts.Include(c => c.Vendor).Include(c => c.Facility!).ThenInclude(f => f.District).AsQueryable();
        if (vendorId.HasValue) q = q.Where(c => c.VendorId == vendorId);
        if (districtId.HasValue) q = q.Where(c => c.Facility!.DistrictId == districtId);
        if (service.HasValue) q = q.Where(c => c.Service == service);
        ViewBag.Vendors = await _lookup.Vendors(vendorId);
        ViewBag.Districts = await _lookup.Districts(districtId);
        ViewBag.Service = service;
        return View(await q.OrderBy(c => c.Facility!.District!.Code).ThenBy(c => c.Facility!.DdoCode).ThenBy(c => c.Service).ToListAsync());
    }

    [Authorize(Roles = Roles.DeptEditors)]
    public async Task<IActionResult> Edit(int? id, int? vendorId)
    {
        var c = id == null ? new VendorContract { VendorId = vendorId ?? 0, StartDate = new DateOnly(DateTime.Today.Year, 4, 1) } : await Db.VendorContracts.FindAsync(id);
        if (c == null) return NotFound();
        await Fill(c);
        return View(c);
    }

    [Authorize(Roles = Roles.DeptEditors)]
    [HttpPost]
    public async Task<IActionResult> Edit([Bind("Id,VendorId,FacilityId,Service,ContractNo,StartDate,EndDate,MonthlyValue,IsActive")] VendorContract vm)
    {
        if (vm.EndDate.HasValue && vm.EndDate < vm.StartDate) ModelState.AddModelError(nameof(vm.EndDate), "Ant tithi aarambh se pehle nahi ho sakti.");
        if (await Db.VendorContracts.AnyAsync(c => c.Id != vm.Id && c.IsActive && vm.IsActive && c.FacilityId == vm.FacilityId && c.Service == vm.Service && c.VendorId == vm.VendorId))
            ModelState.AddModelError("", "Is vendor ka is chikitsalay mein is seva ka active anubandh pehle se hai.");
        if (!ModelState.IsValid) { await Fill(vm); return View(vm); }

        if (vm.Id == 0) Db.VendorContracts.Add(vm);
        else
        {
            var e = await Db.VendorContracts.FindAsync(vm.Id);
            if (e == null) return NotFound();
            e.VendorId = vm.VendorId; e.FacilityId = vm.FacilityId; e.Service = vm.Service; e.ContractNo = vm.ContractNo;
            e.StartDate = vm.StartDate; e.EndDate = vm.EndDate; e.MonthlyValue = vm.MonthlyValue; e.IsActive = vm.IsActive;
        }
        await Db.SaveChangesAsync();
        TempData["ok"] = "Saved.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roles.DeptEditors)]
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var c = await Db.VendorContracts.FindAsync(id);
        return c == null ? NotFound() : await TryDelete(c, nameof(Index));
    }

    private async Task Fill(VendorContract c)
    {
        ViewBag.Vendors = await _lookup.Vendors(c.VendorId);
        ViewBag.Facilities = await _lookup.Facilities(c.FacilityId);
    }
}
