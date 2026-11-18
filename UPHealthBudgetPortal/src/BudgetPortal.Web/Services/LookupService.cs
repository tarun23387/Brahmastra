using BudgetPortal.Web.Data;
using BudgetPortal.Web.Data.Entities;
using BudgetPortal.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace BudgetPortal.Web.Services;

/// <summary>Dropdown lists ek jagah se.</summary>
public class LookupService
{
    private readonly AppDbContext _db;
    public LookupService(AppDbContext db) => _db = db;

    public async Task<SelectList> FinancialYears(int? selected = null) =>
        new(await _db.FinancialYears.OrderByDescending(f => f.StartDate).ToListAsync(), "Id", "Name", selected);

    public async Task<SelectList> Districts(int? selected = null) =>
        new(await _db.Districts.OrderBy(d => d.Code)
            .Select(d => new { d.Id, Text = d.Code + " - " + d.NameHi }).ToListAsync(), "Id", "Text", selected);

    public async Task<SelectList> Facilities(int? selected = null, int? districtId = null)
    {
        var q = _db.Facilities.Where(f => f.IsActive);
        if (districtId.HasValue) q = q.Where(f => f.DistrictId == districtId);
        var list = await q.OrderBy(f => f.District!.Code).ThenBy(f => f.DdoCode)
            .Select(f => new { f.Id, Text = f.District!.Code + "-" + f.District.NameHi + "-" + f.DdoCode + " " + f.NameHi })
            .ToListAsync();
        return new SelectList(list, "Id", "Text", selected);
    }

    public async Task<SelectList> Vendors(int? selected = null) =>
        new(await _db.Vendors.Where(v => v.IsActive).OrderBy(v => v.Name).ToListAsync(), "Id", "Name", selected);

    public async Task<SelectList> Letters(int? fyId, int? selected = null)
    {
        var q = _db.SanctionLetters.AsQueryable();
        if (fyId.HasValue) q = q.Where(l => l.FinancialYearId == fyId);
        var list = await q.OrderByDescending(l => l.LetterDate).Select(l => new { l.Id, l.LetterNo }).ToListAsync();
        return new SelectList(list, "Id", "LetterNo", selected);
    }

    public static IEnumerable<SelectListItem> Services(ServiceType? selected = null) =>
        Enum.GetValues<ServiceType>().Select(s => new SelectListItem(s.Label(), ((int)s).ToString(), s == selected));

    public static IEnumerable<SelectListItem> EnumItems<T>(T? selected = null) where T : struct, Enum =>
        Enum.GetValues<T>().Select(s => new SelectListItem(s.Label(), Convert.ToInt32(s).ToString(), selected.HasValue && s.Equals(selected.Value)));

    public static IEnumerable<SelectListItem> Quarters(int? selected = null) =>
        Enumerable.Range(1, 4).Select(q => new SelectListItem(Fy.QuarterLabel(q), q.ToString(), q == selected));

    public static IEnumerable<SelectListItem> Months(FinancialYear fy, DateOnly? selected = null) =>
        Fy.Months(fy).Select(m => new SelectListItem(Fy.MonthLabel(m), m.ToString("yyyy-MM-dd"), m == selected));

    public async Task<int?> CurrentFyId() =>
        await _db.FinancialYears.OrderByDescending(f => f.IsCurrent).ThenByDescending(f => f.StartDate)
            .Select(f => (int?)f.Id).FirstOrDefaultAsync();
}
