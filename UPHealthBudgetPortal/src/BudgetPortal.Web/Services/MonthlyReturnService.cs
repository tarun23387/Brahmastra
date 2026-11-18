using BudgetPortal.Web.Data;
using BudgetPortal.Web.Data.Entities;
using BudgetPortal.Web.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace BudgetPortal.Web.Services;

public enum MonthStatus
{
    /// <summary>Mahina abhi chal raha hai.</summary>
    NotDue,
    /// <summary>Mahina khatm, 10 tarikh abhi nahi aayi.</summary>
    Due,
    /// <summary>10 tarikh nikal gayi, jama nahi hua.</summary>
    Overdue,
    Submitted,
    SubmittedLate
}

public record ReturnMonthRow(DateOnly Month, DateOnly DueDate, MonthStatus Status, int PaymentCount, decimal Paid, MonthlyReturn? Return)
{
    public bool CanSubmit => Status is MonthStatus.Due or MonthStatus.Overdue;
    public bool IsLocked => Return?.IsLocked == true;
    public bool WasUnlocked => Return is { IsLocked: false, UnlockCount: > 0 };
}

public record ComplianceCell(MonthStatus Status, int? ReturnId, DateTime? SubmittedOn, bool WasUnlocked);

public record ComplianceRow(int FacilityId, string DistrictCode, string District, string DdoCode, string Facility,
    Dictionary<DateOnly, ComplianceCell> Cells)
{
    public int Overdue => Cells.Values.Count(c => c.Status == MonthStatus.Overdue);
}

public class ComplianceData
{
    public FinancialYear? Fy { get; set; }
    public List<DateOnly> Months { get; set; } = new();
    public List<ComplianceRow> Rows { get; set; } = new();
    public int Count(MonthStatus s) => Rows.Sum(r => r.Cells.Values.Count(c => c.Status == s));
}

public class SubmitResult
{
    public bool Ok { get; init; }
    public string Message { get; init; } = "";
}

/// <summary>
/// Masik vyay vivaran (Monthly return) + lock.
/// Niyam: kisi chikitsalay ke liye vivaran us mahine se zaroori hai jab use is FY ka pehla aavantan aadesh mila;
/// mahina khatm hone ke baad hi jama ho sakta hai; agle mahine ki 10 tarikh tak jama karna hai.
/// </summary>
public class MonthlyReturnService
{
    private readonly AppDbContext _db;
    public MonthlyReturnService(AppDbContext db) => _db = db;

    /// <summary>Test/demo ke liye badla ja sakta hai; normal use mein aaj ki tarikh.</summary>
    public Func<DateOnly> Today { get; set; } = () => DateOnly.FromDateTime(DateTime.Today);

    public static MonthStatus StatusOf(DateOnly month, MonthlyReturn? ret, DateOnly today)
    {
        if (ret?.IsLocked == true) return ret.WasLate ? MonthStatus.SubmittedLate : MonthStatus.Submitted;
        if (today <= month.AddMonths(1).AddDays(-1)) return MonthStatus.NotDue;
        return today <= MonthlyReturnRules.DueDate(month) ? MonthStatus.Due : MonthStatus.Overdue;
    }

    public static string Label(MonthStatus s) => s switch
    {
        MonthStatus.NotDue => "माह चालू",
        MonthStatus.Due => "जमा करें (10 तारीख तक)",
        MonthStatus.Overdue => "विलंबित / Overdue",
        MonthStatus.Submitted => "जमा ✓ (Locked)",
        MonthStatus.SubmittedLate => "देर से जमा ✓",
        _ => s.ToString()
    };

    public static string Css(MonthStatus s) => s switch
    {
        MonthStatus.Submitted => "ms-ok",
        MonthStatus.SubmittedLate => "ms-late",
        MonthStatus.Due => "ms-due",
        MonthStatus.Overdue => "ms-over",
        _ => "ms-na"
    };

    /// <summary>Kya is tarikh ke bhugtan wala mahina lock hai?</summary>
    public Task<bool> IsLockedAsync(int facilityId, DateOnly paymentDate)
    {
        var m = Fy.MonthStart(paymentDate);
        return _db.MonthlyReturns.AnyAsync(r => r.FacilityId == facilityId && r.Month == m && r.IsLocked);
    }

    /// <summary>Is FY mein chikitsalay ka pehla aavantan kis mahine aaya (vivaran wahin se zaroori).</summary>
    private async Task<Dictionary<int, DateOnly>> StartMonthsAsync(int fyId, int? facilityId = null, int? districtId = null)
    {
        var q = _db.Allotments.AsNoTracking().Where(a => a.SanctionLetter!.FinancialYearId == fyId);
        if (facilityId.HasValue) q = q.Where(a => a.FacilityId == facilityId);
        if (districtId.HasValue) q = q.Where(a => a.Facility!.DistrictId == districtId);
        var list = await q.Select(a => new { a.FacilityId, a.SanctionLetter!.LetterDate }).ToListAsync();
        return list.GroupBy(x => x.FacilityId).ToDictionary(g => g.Key, g => Fy.MonthStart(g.Min(x => x.LetterDate)));
    }

    private DateOnly LastMonth(FinancialYear fy)
    {
        var cur = Fy.MonthStart(Today());
        var end = Fy.MonthStart(fy.EndDate);
        return cur < end ? cur : end;
    }

    /// <summary>Ek chikitsalay ke is FY ke sabhi mahine aur unki sthiti.</summary>
    public async Task<List<ReturnMonthRow>> FacilityMonthsAsync(int facilityId, FinancialYear fy)
    {
        var starts = await StartMonthsAsync(fy.Id, facilityId);
        if (!starts.TryGetValue(facilityId, out var start)) return new();
        if (start < fy.StartDate) start = Fy.MonthStart(fy.StartDate);

        var pays = await _db.FacilityPayments.AsNoTracking()
            .Where(p => p.Allotment!.FacilityId == facilityId && p.Allotment.SanctionLetter!.FinancialYearId == fy.Id)
            .Select(p => new { p.PaymentDate, p.PaidAmount }).ToListAsync();
        var rets = await _db.MonthlyReturns.AsNoTracking().Where(r => r.FacilityId == facilityId && r.FinancialYearId == fy.Id)
            .ToDictionaryAsync(r => r.Month);
        var today = Today();

        var rows = new List<ReturnMonthRow>();
        for (var m = start; m <= LastMonth(fy); m = m.AddMonths(1))
        {
            rets.TryGetValue(m, out var ret);
            var inMonth = pays.Where(p => Fy.MonthStart(p.PaymentDate) == m).ToList();
            rows.Add(new ReturnMonthRow(m, MonthlyReturnRules.DueDate(m), StatusOf(m, ret, today), inMonth.Count, inMonth.Sum(p => p.PaidAmount), ret));
        }
        return rows;
    }

    public async Task<SubmitResult> SubmitAsync(int facilityId, FinancialYear fy, DateOnly month, string? remarks, string user)
    {
        month = Fy.MonthStart(month);
        var row = (await FacilityMonthsAsync(facilityId, fy)).FirstOrDefault(r => r.Month == month);
        if (row == null) return new SubmitResult { Message = "Is mahine ka vivaran is chikitsalay ke liye laagu nahi hai." };
        if (row.IsLocked) return new SubmitResult { Message = "Yeh mahina pehle se jama/lock hai." };
        if (!row.CanSubmit) return new SubmitResult { Message = "Mahina khatm hone ke baad hi vivaran jama hoga." };

        var monthEnd = month.AddMonths(1).AddDays(-1);
        var cumulative = (await _db.FacilityPayments
            .Where(p => p.Allotment!.FacilityId == facilityId && p.Allotment.SanctionLetter!.FinancialYearId == fy.Id && p.PaymentDate <= monthEnd)
            .Select(p => p.PaidAmount).ToListAsync()).Sum();
        var allotted = (await _db.Allotments
            .Where(a => a.FacilityId == facilityId && a.SanctionLetter!.FinancialYearId == fy.Id && a.SanctionLetter.LetterDate <= monthEnd)
            .Select(a => a.Amount).ToListAsync()).Sum();

        var ret = await _db.MonthlyReturns.FirstOrDefaultAsync(r => r.FacilityId == facilityId && r.Month == month);
        if (ret == null)
        {
            ret = new MonthlyReturn { FacilityId = facilityId, FinancialYearId = fy.Id, Month = month };
            _db.MonthlyReturns.Add(ret);
        }
        ret.IsLocked = true;
        ret.SubmittedOn = DateTime.Now;
        ret.SubmittedBy = user;
        ret.PaymentCount = row.PaymentCount;
        ret.MonthPaid = row.Paid;
        ret.CumulativePaid = cumulative;
        ret.AllottedAsOn = allotted;
        ret.Remarks = remarks;
        await _db.SaveChangesAsync();
        return new SubmitResult { Ok = true, Message = $"{Fy.MonthLabel(month)} ka vivaran jama ho gaya aur lock kar diya gaya." };
    }

    public async Task<SubmitResult> UnlockAsync(int returnId, string reason, string user)
    {
        var ret = await _db.MonthlyReturns.FindAsync(returnId);
        if (ret == null || !ret.IsLocked) return new SubmitResult { Message = "Yeh vivaran lock nahi hai." };
        ret.IsLocked = false;
        ret.UnlockedOn = DateTime.Now;
        ret.UnlockedBy = user;
        ret.UnlockReason = reason;
        ret.UnlockCount++;
        await _db.SaveChangesAsync();
        return new SubmitResult { Ok = true, Message = $"{Fy.MonthLabel(ret.Month)} unlock ho gaya. CMS sudhar karke dobara jama karein." };
    }

    /// <summary>Vibhag ke liye: sabhi chikitsalay x mahine ki sthiti.</summary>
    public async Task<ComplianceData> ComplianceAsync(FinancialYear fy, int? districtId = null)
    {
        var data = new ComplianceData { Fy = fy };
        var starts = await StartMonthsAsync(fy.Id, districtId: districtId);
        if (starts.Count == 0) return data;

        var ids = starts.Keys.ToList();
        var facs = await _db.Facilities.AsNoTracking().Where(f => ids.Contains(f.Id))
            .Select(f => new { f.Id, DCode = f.District!.Code, DName = f.District.NameHi, f.DdoCode, f.NameHi }).ToListAsync();
        var rets = await _db.MonthlyReturns.AsNoTracking().Where(r => r.FinancialYearId == fy.Id && ids.Contains(r.FacilityId)).ToListAsync();
        var today = Today();
        var last = LastMonth(fy);
        var first = starts.Values.Min();
        if (first < fy.StartDate) first = Fy.MonthStart(fy.StartDate);
        for (var m = first; m <= last; m = m.AddMonths(1)) data.Months.Add(m);

        foreach (var f in facs.OrderBy(f => f.DCode).ThenBy(f => f.DdoCode))
        {
            var cells = new Dictionary<DateOnly, ComplianceCell>();
            foreach (var m in data.Months.Where(m => m >= starts[f.Id]))
            {
                var ret = rets.FirstOrDefault(r => r.FacilityId == f.Id && r.Month == m);
                cells[m] = new ComplianceCell(StatusOf(m, ret, today), ret?.Id, ret?.SubmittedOn, ret is { IsLocked: false, UnlockCount: > 0 });
            }
            data.Rows.Add(new ComplianceRow(f.Id, f.DCode, f.DName, f.DdoCode, f.NameHi, cells));
        }
        return data;
    }

    /// <summary>Kitne vivaran 10 tarikh ke baad bhi jama nahi hue (dashboard ke liye).</summary>
    public async Task<int> OverdueCountAsync(FinancialYear fy, int? districtId = null) =>
        (await ComplianceAsync(fy, districtId)).Count(MonthStatus.Overdue);
}
