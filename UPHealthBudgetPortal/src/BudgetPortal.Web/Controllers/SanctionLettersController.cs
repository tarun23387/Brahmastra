using BudgetPortal.Web.Data;
using BudgetPortal.Web.Data.Entities;
using BudgetPortal.Web.Infrastructure;
using BudgetPortal.Web.Services;
using BudgetPortal.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BudgetPortal.Web.Controllers;

[Authorize(Roles = Roles.DeptAll)]
public class SanctionLettersController : Controller
{
    private readonly AppDbContext _db;
    private readonly LookupService _lookup;
    private readonly ReportService _reports;
    private readonly ExcelService _excel;
    private readonly string _uploadDir;

    public SanctionLettersController(AppDbContext db, LookupService lookup, ReportService reports, ExcelService excel, IWebHostEnvironment env, IConfiguration cfg)
    {
        _db = db;
        _lookup = lookup;
        _reports = reports;
        _excel = excel;
        // wwwroot ke bahar rakha hai taaki bina login koi PDF na khol sake.
        _uploadDir = cfg["UploadPath"] is { Length: > 0 } p ? p : Path.Combine(env.ContentRootPath, "App_Data", "uploads");
        Directory.CreateDirectory(_uploadDir);
    }

    public async Task<IActionResult> Index(int? fyId, ServiceType? service)
    {
        var fy = await _reports.ResolveFyAsync(fyId);
        var rows = await _reports.LetterUtilisationAsync(new ReportFilter { FyId = fy?.Id, Service = service });
        ViewBag.Fys = await _lookup.FinancialYears(fy?.Id);
        ViewBag.Fy = fy;
        ViewBag.Service = service;
        return View(rows);
    }

    public async Task<IActionResult> Details(int id, int? districtId)
    {
        var letter = await _db.SanctionLetters.AsNoTracking().Include(l => l.FinancialYear).Include(l => l.Services)
            .FirstOrDefaultAsync(l => l.Id == id);
        if (letter == null) return NotFound();
        ViewBag.Rows = await _reports.FacilityUtilisationAsync(new ReportFilter { LetterId = id, DistrictId = districtId });
        ViewBag.AllotmentIds = await _db.Allotments.Where(a => a.SanctionLetterId == id).ToDictionaryAsync(a => a.FacilityId, a => a.Id);
        ViewBag.Districts = await _lookup.Districts(districtId);
        ViewBag.DistrictId = districtId;
        return View(letter);
    }

    [Authorize(Roles = Roles.DeptEditors)]
    public async Task<IActionResult> Edit(int? id)
    {
        SanctionLetterVm vm;
        if (id == null) vm = new SanctionLetterVm { FinancialYearId = await _lookup.CurrentFyId() ?? 0 };
        else
        {
            var l = await _db.SanctionLetters.Include(x => x.Services).FirstOrDefaultAsync(x => x.Id == id);
            if (l == null) return NotFound();
            vm = new SanctionLetterVm
            {
                Id = l.Id, FinancialYearId = l.FinancialYearId, LetterNo = l.LetterNo, LetterDate = l.LetterDate,
                Services = l.Services.Select(s => s.Service).ToList(), TotalAmount = l.TotalAmount, Subject = l.Subject,
                GoReference = l.GoReference, DirectorateReference = l.DirectorateReference, GrantNo = l.GrantNo,
                HeadOfAccount = l.HeadOfAccount, StandardItem = l.StandardItem, Scheme = l.Scheme, SignedBy = l.SignedBy,
                Remarks = l.Remarks, ExistingAttachment = l.AttachmentFileName
            };
        }
        ViewBag.Fys = await _lookup.FinancialYears(vm.FinancialYearId);
        return View(vm);
    }

    [Authorize(Roles = Roles.DeptEditors)]
    [HttpPost]
    public async Task<IActionResult> Edit(SanctionLetterVm vm)
    {
        if (vm.Services.Count == 0) ModelState.AddModelError(nameof(vm.Services), "Kam se kam ek seva chunein.");
        var fy = await _db.FinancialYears.FindAsync(vm.FinancialYearId);
        if (fy == null) ModelState.AddModelError(nameof(vm.FinancialYearId), "Vittiya varsh chunein.");
        else if (vm.LetterDate < fy.StartDate.AddMonths(-3) || vm.LetterDate > fy.EndDate.AddMonths(3))
            ModelState.AddModelError(nameof(vm.LetterDate), $"Patra dinank vittiya varsh {fy.Name} ke aas-paas hona chahiye.");
        vm.LetterNo = (vm.LetterNo ?? "").Trim();
        if (vm.LetterNo.Length > 0 && await _db.SanctionLetters.AnyAsync(l => l.LetterNo == vm.LetterNo && l.FinancialYearId == vm.FinancialYearId && l.Id != vm.Id))
            ModelState.AddModelError(nameof(vm.LetterNo), "Yeh patrank is varsh mein pehle se darj hai.");
        if (vm.Attachment != null)
        {
            var ext = Path.GetExtension(vm.Attachment.FileName).ToLowerInvariant();
            if (ext is not (".pdf" or ".jpg" or ".jpeg" or ".png"))
                ModelState.AddModelError(nameof(vm.Attachment), "Sirf PDF / JPG / PNG file.");
        }
        if (!ModelState.IsValid)
        {
            ViewBag.Fys = await _lookup.FinancialYears(vm.FinancialYearId);
            return View(vm);
        }

        SanctionLetter l;
        if (vm.Id == 0)
        {
            l = new SanctionLetter();
            _db.SanctionLetters.Add(l);
        }
        else
        {
            l = await _db.SanctionLetters.Include(x => x.Services).FirstOrDefaultAsync(x => x.Id == vm.Id) ?? throw new InvalidOperationException();
            l.Services.Clear();
        }

        l.FinancialYearId = vm.FinancialYearId;
        l.LetterNo = vm.LetterNo;
        l.LetterDate = vm.LetterDate;
        l.Quarter = Fy.QuarterOf(vm.LetterDate);
        l.TotalAmount = vm.TotalAmount;
        l.Subject = vm.Subject; l.GoReference = vm.GoReference; l.DirectorateReference = vm.DirectorateReference;
        l.GrantNo = vm.GrantNo; l.HeadOfAccount = vm.HeadOfAccount; l.StandardItem = vm.StandardItem;
        l.Scheme = vm.Scheme; l.SignedBy = vm.SignedBy; l.Remarks = vm.Remarks;
        foreach (var s in vm.Services.Distinct()) l.Services.Add(new SanctionLetterService { Service = s });

        if (vm.Attachment is { Length: > 0 })
        {
            var stored = $"{Guid.NewGuid():N}{Path.GetExtension(vm.Attachment.FileName).ToLowerInvariant()}";
            await using (var fs = System.IO.File.Create(Path.Combine(_uploadDir, stored)))
                await vm.Attachment.CopyToAsync(fs);
            if (l.AttachmentStoredName != null) System.IO.File.Delete(Path.Combine(_uploadDir, l.AttachmentStoredName));
            l.AttachmentStoredName = stored;
            l.AttachmentFileName = Path.GetFileName(vm.Attachment.FileName);
        }

        await _db.SaveChangesAsync();
        TempData["ok"] = vm.Id == 0 ? "Aavantan aadesh darj ho gaya. Ab chikitsalay-war aavantan daalein (Excel ya manual)." : "Saved.";
        return RedirectToAction(nameof(Details), new { id = l.Id });
    }

    [Authorize(Roles = Roles.DeptEditors)]
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var l = await _db.SanctionLetters.FindAsync(id);
        if (l == null) return NotFound();
        if (await _db.FacilityPayments.AnyAsync(p => p.Allotment!.SanctionLetterId == id))
        {
            TempData["err"] = "Is aadesh se bhugtan ho chuka hai, isliye ise hataya nahi ja sakta.";
            return RedirectToAction(nameof(Details), new { id });
        }
        _db.SanctionLetters.Remove(l);
        await _db.SaveChangesAsync();
        if (l.AttachmentStoredName != null) System.IO.File.Delete(Path.Combine(_uploadDir, l.AttachmentStoredName));
        TempData["ok"] = "Aavantan aadesh hata diya gaya.";
        return RedirectToAction(nameof(Index));
    }

    /// <summary>Patra ki PDF - department ke sabhi users aur jin chikitsalayon ko aavantan hua, unke CMS dekh sakte hain.</summary>
    [AllowAnonymous] // class ka DeptAll role yahan nahi lagna chahiye; neeche khud jaanch hoti hai
    public async Task<IActionResult> Attachment(int id)
    {
        if (User.Identity?.IsAuthenticated != true) return Challenge();
        var l = await _db.SanctionLetters.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (l?.AttachmentStoredName == null) return NotFound();
        if (!User.IsDept())
        {
            var fac = User.FacilityId();
            if (fac == null || !await _db.Allotments.AnyAsync(a => a.SanctionLetterId == id && a.FacilityId == fac)) return Forbid();
        }
        var path = Path.Combine(_uploadDir, l.AttachmentStoredName);
        if (!System.IO.File.Exists(path)) return NotFound();
        var type = Path.GetExtension(path) switch { ".pdf" => "application/pdf", ".png" => "image/png", _ => "image/jpeg" };
        return PhysicalFile(path, type, l.AttachmentFileName, enableRangeProcessing: true);
    }

    // ───────────── Chikitsalay-war aavantan ─────────────

    [Authorize(Roles = Roles.DeptEditors)]
    public async Task<IActionResult> Allotment(int letterId, int? id)
    {
        var letter = await _db.SanctionLetters.FindAsync(letterId);
        if (letter == null) return NotFound();
        var vm = new AllotmentVm { SanctionLetterId = letterId };
        if (id.HasValue)
        {
            var a = await _db.Allotments.FirstOrDefaultAsync(x => x.Id == id && x.SanctionLetterId == letterId);
            if (a == null) return NotFound();
            vm = new AllotmentVm { Id = a.Id, SanctionLetterId = letterId, FacilityId = a.FacilityId, Amount = a.Amount, ClaimantReference = a.ClaimantReference };
        }
        ViewBag.Letter = letter;
        ViewBag.Facilities = await _lookup.Facilities(vm.FacilityId);
        return View(vm);
    }

    [Authorize(Roles = Roles.DeptEditors)]
    [HttpPost]
    public async Task<IActionResult> Allotment(AllotmentVm vm)
    {
        var letter = await _db.SanctionLetters.FindAsync(vm.SanctionLetterId);
        if (letter == null) return NotFound();
        if (await _db.Allotments.AnyAsync(a => a.SanctionLetterId == vm.SanctionLetterId && a.FacilityId == vm.FacilityId && a.Id != vm.Id))
            ModelState.AddModelError(nameof(vm.FacilityId), "Is chikitsalay ka aavantan is aadesh mein pehle se hai - use edit karein.");
        if (vm.Id != 0)
        {
            var paid = (await _db.FacilityPayments.Where(p => p.AllotmentId == vm.Id).Select(p => p.PaidAmount).ToListAsync()).Sum();
            if (vm.Amount < paid) ModelState.AddModelError(nameof(vm.Amount), $"Is aavantan se Rs. {Fmt.Inr(paid)} ka bhugtan ho chuka hai - isse kam nahi kar sakte.");
        }
        if (!ModelState.IsValid)
        {
            ViewBag.Letter = letter;
            ViewBag.Facilities = await _lookup.Facilities(vm.FacilityId);
            return View(vm);
        }

        if (vm.Id == 0)
            _db.Allotments.Add(new Allotment { SanctionLetterId = vm.SanctionLetterId, FacilityId = vm.FacilityId!.Value, Amount = vm.Amount, ClaimantReference = vm.ClaimantReference });
        else
        {
            var a = await _db.Allotments.FindAsync(vm.Id);
            if (a == null) return NotFound();
            if (a.FacilityId != vm.FacilityId && await _db.FacilityPayments.AnyAsync(p => p.AllotmentId == a.Id))
            {
                TempData["err"] = "Bhugtan ho chuka hai, chikitsalay badla nahi ja sakta.";
                return RedirectToAction(nameof(Details), new { id = vm.SanctionLetterId });
            }
            a.FacilityId = vm.FacilityId!.Value; a.Amount = vm.Amount; a.ClaimantReference = vm.ClaimantReference;
        }
        await _db.SaveChangesAsync();
        TempData["ok"] = "Aavantan saved.";
        return RedirectToAction(nameof(Details), new { id = vm.SanctionLetterId });
    }

    [Authorize(Roles = Roles.DeptEditors)]
    [HttpPost]
    public async Task<IActionResult> DeleteAllotment(int id)
    {
        var a = await _db.Allotments.FindAsync(id);
        if (a == null) return NotFound();
        if (await _db.FacilityPayments.AnyAsync(p => p.AllotmentId == id))
            TempData["err"] = "Is aavantan se bhugtan ho chuka hai, hataya nahi ja sakta.";
        else
        {
            _db.Allotments.Remove(a);
            await _db.SaveChangesAsync();
            TempData["ok"] = "Aavantan hata diya.";
        }
        return RedirectToAction(nameof(Details), new { id = a.SanctionLetterId });
    }

    [Authorize(Roles = Roles.DeptEditors)]
    public async Task<IActionResult> Import(int id)
    {
        var l = await _db.SanctionLetters.FindAsync(id);
        return l == null ? NotFound() : View(l);
    }

    [Authorize(Roles = Roles.DeptEditors)]
    [HttpPost]
    public async Task<IActionResult> Import(int id, IFormFile? file)
    {
        var l = await _db.SanctionLetters.FindAsync(id);
        if (l == null) return NotFound();
        if (file == null || file.Length == 0 || !file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
        {
            ViewBag.Error = "Kripya .xlsx file chunein.";
            return View(l);
        }
        await using var s = file.OpenReadStream();
        var res = await _excel.ImportAllotmentsAsync(id, s);
        if (!res.Ok)
        {
            ViewBag.Result = res;
            return View(l);
        }
        TempData["ok"] = $"Import safal: {res.Added} naye, {res.Updated} update. Naye chikitsalay: {res.NewFacilities}, naye janpad: {res.NewDistricts}. File ka jod: Rs. {Fmt.Inr(res.Total)}";
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Roles = Roles.DeptEditors)]
    public IActionResult Template() =>
        File(_excel.AllotmentTemplate(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "Allotment_Template.xlsx");
}
