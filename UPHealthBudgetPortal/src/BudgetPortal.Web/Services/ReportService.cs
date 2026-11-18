using BudgetPortal.Web.Data;
using BudgetPortal.Web.Data.Entities;
using BudgetPortal.Web.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace BudgetPortal.Web.Services;

public class ReportFilter
{
    public int? FyId { get; set; }
    public int? DistrictId { get; set; }
    public int? FacilityId { get; set; }
    public int? VendorId { get; set; }
    public int? LetterId { get; set; }
    public ServiceType? Service { get; set; }
    public int? Quarter { get; set; }
}

public record FacilityUtilRow(int FacilityId, int DistrictId, string DistrictCode, string District, string DdoCode, string Facility,
    string? Officer, decimal Allotted, decimal Paid, DateOnly? LastPayment)
{
    public decimal Balance => Allotted - Paid;
}

public record LetterUtilRow(int LetterId, string LetterNo, DateOnly LetterDate, int Quarter, string Services,
    decimal LetterTotal, decimal Allotted, decimal Paid, int FacilityCount)
{
    public decimal Balance => Allotted - Paid;
    public decimal Unallotted => LetterTotal - Allotted;
}

public record DistrictRow(int DistrictId, string Code, string District, decimal Allotted, decimal Paid)
{
    public decimal Balance => Allotted - Paid;
}

public record VendorRow(int VendorId, string Vendor, string Services, int Facilities,
    decimal VendorBilled, decimal CmsPaid, decimal VendorReceived)
{
    public decimal VendorPending => VendorBilled - VendorReceived;
    /// <summary>CMS kehta hai itna diya, vendor kehta hai itna mila - antar.</summary>
    public decimal Difference => CmsPaid - VendorReceived;
}

public record ServiceRow(ServiceType Service, decimal CmsPaid, decimal VendorBilled, decimal VendorReceived)
{
    public decimal VendorPending => VendorBilled - VendorReceived;
}

public record QuarterRow(int Quarter, decimal Sanctioned, decimal Paid);
public record MonthRow(DateOnly Month, decimal Paid, decimal VendorBilled);

public enum ReconStatus
{
    Matched,
    /// <summary>Bill aaya hai, abhi bhugtan nahi hua - dono taraf 0 (antar nahi, sirf bakaya).</summary>
    PendingPayment,
    Mismatch,
    NotReportedByVendor,
    NotReportedByFacility
}

public record ReconRow(int ContractId, string District, string Facility, string Vendor, ServiceType Service, DateOnly Month,
    decimal CmsBill, decimal CmsPaid, decimal VendorBill, decimal VendorReceived, bool HasCms, bool HasVendor)
{
    public decimal PaidDiff => CmsPaid - VendorReceived;
    public decimal BillDiff => CmsBill - VendorBill;
    public decimal VendorPending => VendorBill - VendorReceived;

    /// <summary>Kya ispar dhyan dena zaroori hai (milan / bakaya nahi).</summary>
    public bool IsIssue => Status is ReconStatus.Mismatch or ReconStatus.NotReportedByVendor or ReconStatus.NotReportedByFacility;

    public ReconStatus Status =>
        !HasVendor ? ReconStatus.NotReportedByVendor :
        !HasCms && VendorReceived == 0 ? ReconStatus.PendingPayment :
        !HasCms ? ReconStatus.NotReportedByFacility :
        Math.Abs(PaidDiff) < 1 ? ReconStatus.Matched : ReconStatus.Mismatch;
}

public class DashboardData
{
    public FinancialYear? Fy { get; set; }
    public decimal Sanctioned { get; set; }
    public decimal Allotted { get; set; }
    public decimal Paid { get; set; }
    public decimal VendorBilled { get; set; }
    public decimal VendorReceived { get; set; }
    public decimal Balance => Allotted - Paid;
    public decimal VendorPending => VendorBilled - VendorReceived;
    public int LetterCount { get; set; }
    public int FacilityCount { get; set; }
    public int VendorCount { get; set; }
    public int MismatchCount { get; set; }
    public List<LetterUtilRow> Letters { get; set; } = new();
    public List<ServiceRow> Services { get; set; } = new();
    public List<QuarterRow> Quarters { get; set; } = new();
    public List<MonthRow> Months { get; set; } = new();
    public List<DistrictRow> Districts { get; set; } = new();
    public List<FacilityUtilRow> LowUtilisation { get; set; } = new();
}

/// <summary>
/// Saari ginti (aavantit, bhugtan, shesh, vendor baaki, antar) yahin hoti hai.
/// Data ki matra kam hai (~100 chikitsalay x kuch letters), isliye filter karke memory mein jod lagate hain -
/// isse SQL Server aur SQLite dono par ek jaisa chalta hai.
/// </summary>
public class ReportService
{
    private readonly AppDbContext _db;
    public ReportService(AppDbContext db) => _db = db;

    public async Task<FinancialYear?> ResolveFyAsync(int? fyId)
    {
        if (fyId.HasValue) return await _db.FinancialYears.FindAsync(fyId.Value);
        return await _db.FinancialYears.OrderByDescending(f => f.IsCurrent).ThenByDescending(f => f.StartDate).FirstOrDefaultAsync();
    }

    private IQueryable<Allotment> AllotmentQuery(ReportFilter f)
    {
        var q = _db.Allotments.AsNoTracking().AsQueryable();
        if (f.FyId.HasValue) q = q.Where(a => a.SanctionLetter!.FinancialYearId == f.FyId);
        if (f.LetterId.HasValue) q = q.Where(a => a.SanctionLetterId == f.LetterId);
        if (f.DistrictId.HasValue) q = q.Where(a => a.Facility!.DistrictId == f.DistrictId);
        if (f.FacilityId.HasValue) q = q.Where(a => a.FacilityId == f.FacilityId);
        if (f.Service.HasValue) q = q.Where(a => a.SanctionLetter!.Services.Any(s => s.Service == f.Service));
        if (f.Quarter.HasValue) q = q.Where(a => a.SanctionLetter!.Quarter == f.Quarter);
        return q;
    }

    private IQueryable<FacilityPayment> PaymentQuery(ReportFilter f, bool byPaymentService = true)
    {
        var q = _db.FacilityPayments.AsNoTracking().AsQueryable();
        if (f.FyId.HasValue) q = q.Where(p => p.Allotment!.SanctionLetter!.FinancialYearId == f.FyId);
        if (f.LetterId.HasValue) q = q.Where(p => p.Allotment!.SanctionLetterId == f.LetterId);
        if (f.DistrictId.HasValue) q = q.Where(p => p.Allotment!.Facility!.DistrictId == f.DistrictId);
        if (f.FacilityId.HasValue) q = q.Where(p => p.Allotment!.FacilityId == f.FacilityId);
        if (f.VendorId.HasValue) q = q.Where(p => p.VendorContract!.VendorId == f.VendorId);
        if (f.Service.HasValue)
            q = byPaymentService
                ? q.Where(p => p.VendorContract!.Service == f.Service)
                : q.Where(p => p.Allotment!.SanctionLetter!.Services.Any(s => s.Service == f.Service));
        return q;
    }

    private IQueryable<VendorStatement> StatementQuery(ReportFilter f)
    {
        var q = _db.VendorStatements.AsNoTracking().AsQueryable();
        if (f.FyId.HasValue) q = q.Where(s => s.FinancialYearId == f.FyId);
        if (f.DistrictId.HasValue) q = q.Where(s => s.VendorContract!.Facility!.DistrictId == f.DistrictId);
        if (f.FacilityId.HasValue) q = q.Where(s => s.VendorContract!.FacilityId == f.FacilityId);
        if (f.VendorId.HasValue) q = q.Where(s => s.VendorContract!.VendorId == f.VendorId);
        if (f.Service.HasValue) q = q.Where(s => s.VendorContract!.Service == f.Service);
        return q;
    }

    /// <summary>Chikitsalay-war: aavantit / bhugtan / shesh.</summary>
    public async Task<List<FacilityUtilRow>> FacilityUtilisationAsync(ReportFilter f)
    {
        var allot = await AllotmentQuery(f)
            .Select(a => new
            {
                a.FacilityId, a.Amount, a.Facility!.DistrictId, DCode = a.Facility.District!.Code, DName = a.Facility.District.NameHi,
                a.Facility.DdoCode, a.Facility.NameHi, a.Facility.OfficerDesignation
            }).ToListAsync();

        var pays = await PaymentQuery(f, byPaymentService: false)
            .Select(p => new { p.Allotment!.FacilityId, p.PaidAmount, p.PaymentDate }).ToListAsync();
        var payByFac = pays.GroupBy(p => p.FacilityId)
            .ToDictionary(g => g.Key, g => (Sum: g.Sum(x => x.PaidAmount), Last: g.Max(x => x.PaymentDate)));

        return allot.GroupBy(a => a.FacilityId)
            .Select(g =>
            {
                var a = g.First();
                payByFac.TryGetValue(g.Key, out var p);
                return new FacilityUtilRow(g.Key, a.DistrictId, a.DCode, a.DName, a.DdoCode, a.NameHi, a.OfficerDesignation,
                    g.Sum(x => x.Amount), p.Sum, p.Sum > 0 ? p.Last : null);
            })
            .OrderBy(r => r.DistrictCode).ThenBy(r => r.DdoCode)
            .ToList();
    }

    public async Task<List<LetterUtilRow>> LetterUtilisationAsync(ReportFilter f)
    {
        var lq = _db.SanctionLetters.AsNoTracking().AsQueryable();
        if (f.FyId.HasValue) lq = lq.Where(l => l.FinancialYearId == f.FyId);
        if (f.Service.HasValue) lq = lq.Where(l => l.Services.Any(s => s.Service == f.Service));
        if (f.LetterId.HasValue) lq = lq.Where(l => l.Id == f.LetterId);
        var letters = await lq.Include(l => l.Services).OrderBy(l => l.LetterDate).ToListAsync();

        var ids = letters.Select(l => l.Id).ToList();
        var allot = await _db.Allotments.AsNoTracking().Where(a => ids.Contains(a.SanctionLetterId))
            .Where(a => !f.DistrictId.HasValue || a.Facility!.DistrictId == f.DistrictId)
            .Select(a => new { a.SanctionLetterId, a.Amount }).ToListAsync();
        var pays = await _db.FacilityPayments.AsNoTracking().Where(p => ids.Contains(p.Allotment!.SanctionLetterId))
            .Where(p => !f.DistrictId.HasValue || p.Allotment!.Facility!.DistrictId == f.DistrictId)
            .Select(p => new { p.Allotment!.SanctionLetterId, p.PaidAmount }).ToListAsync();

        return letters.Select(l => new LetterUtilRow(l.Id, l.LetterNo, l.LetterDate, l.Quarter,
                string.Join(", ", l.Services.OrderBy(s => s.Service).Select(s => s.Service.Short())),
                l.TotalAmount,
                allot.Where(a => a.SanctionLetterId == l.Id).Sum(a => a.Amount),
                pays.Where(p => p.SanctionLetterId == l.Id).Sum(p => p.PaidAmount),
                allot.Count(a => a.SanctionLetterId == l.Id)))
            .ToList();
    }

    public async Task<List<DistrictRow>> DistrictWiseAsync(ReportFilter f)
    {
        var rows = await FacilityUtilisationAsync(f);
        return rows.GroupBy(r => (r.DistrictId, r.DistrictCode, r.District))
            .Select(g => new DistrictRow(g.Key.DistrictId, g.Key.DistrictCode, g.Key.District, g.Sum(x => x.Allotted), g.Sum(x => x.Paid)))
            .OrderBy(r => r.Code).ToList();
    }

    /// <summary>Vendor-war: vendor ka bill, CMS ka bhugtan, vendor ko mila, baaki, antar.</summary>
    public async Task<List<VendorRow>> VendorWiseAsync(ReportFilter f)
    {
        var contractsQ = _db.VendorContracts.AsNoTracking().AsQueryable();
        if (f.VendorId.HasValue) contractsQ = contractsQ.Where(c => c.VendorId == f.VendorId);
        if (f.FacilityId.HasValue) contractsQ = contractsQ.Where(c => c.FacilityId == f.FacilityId);
        if (f.DistrictId.HasValue) contractsQ = contractsQ.Where(c => c.Facility!.DistrictId == f.DistrictId);
        if (f.Service.HasValue) contractsQ = contractsQ.Where(c => c.Service == f.Service);
        var contracts = await contractsQ.Select(c => new { c.Id, c.VendorId, VName = c.Vendor!.Name, c.Service, c.FacilityId }).ToListAsync();

        var pays = await PaymentQuery(f).Select(p => new { p.VendorContract!.VendorId, p.PaidAmount }).ToListAsync();
        var stm = await StatementQuery(f).Select(s => new { s.VendorContract!.VendorId, s.BillAmount, s.AmountReceived }).ToListAsync();

        return contracts.GroupBy(c => (c.VendorId, c.VName))
            .Select(g => new VendorRow(g.Key.VendorId, g.Key.VName,
                string.Join(", ", g.Select(x => x.Service).Distinct().OrderBy(s => s).Select(s => s.Short())),
                g.Select(x => x.FacilityId).Distinct().Count(),
                stm.Where(s => s.VendorId == g.Key.VendorId).Sum(s => s.BillAmount),
                pays.Where(p => p.VendorId == g.Key.VendorId).Sum(p => p.PaidAmount),
                stm.Where(s => s.VendorId == g.Key.VendorId).Sum(s => s.AmountReceived)))
            .OrderBy(r => r.Vendor).ToList();
    }

    /// <summary>
    /// Milan (Reconciliation): har anubandh + mahine ke liye CMS ka bhugtan vs vendor ka "mila".
    /// </summary>
    public async Task<List<ReconRow>> ReconciliationAsync(ReportFilter f, FinancialYear fy)
    {
        var pays = await PaymentQuery(f)
            .Where(p => p.BillMonth >= fy.StartDate && p.BillMonth <= fy.EndDate)
            .Select(p => new { p.VendorContractId, p.BillMonth, p.BillAmount, p.PaidAmount }).ToListAsync();
        var stm = await StatementQuery(f)
            .Select(s => new { s.VendorContractId, s.BillMonth, s.BillAmount, s.AmountReceived }).ToListAsync();

        var keys = pays.Select(p => (p.VendorContractId, p.BillMonth))
            .Union(stm.Select(s => (s.VendorContractId, s.BillMonth))).Distinct().ToList();
        var contractIds = keys.Select(k => k.VendorContractId).Distinct().ToList();
        var contracts = await _db.VendorContracts.AsNoTracking().Where(c => contractIds.Contains(c.Id))
            .Select(c => new { c.Id, c.Service, Vendor = c.Vendor!.Name, Facility = c.Facility!.NameHi, District = c.Facility.District!.NameHi })
            .ToDictionaryAsync(c => c.Id);

        return keys.Select(k =>
            {
                var c = contracts[k.VendorContractId];
                var p = pays.Where(x => x.VendorContractId == k.VendorContractId && x.BillMonth == k.BillMonth).ToList();
                var s = stm.Where(x => x.VendorContractId == k.VendorContractId && x.BillMonth == k.BillMonth).ToList();
                // Ek bill ke kai part-payment ho sakte hain; bill amount ek hi baar gino.
                var cmsBill = p.GroupBy(x => x.BillAmount).Sum(g => g.Key);
                return new ReconRow(k.VendorContractId, c.District, c.Facility, c.Vendor, c.Service, k.BillMonth,
                    cmsBill, p.Sum(x => x.PaidAmount), s.Sum(x => x.BillAmount), s.Sum(x => x.AmountReceived),
                    p.Count > 0, s.Count > 0);
            })
            .OrderBy(r => r.District).ThenBy(r => r.Facility).ThenBy(r => r.Vendor).ThenBy(r => r.Month)
            .ToList();
    }

    public async Task<DashboardData> DashboardAsync(ReportFilter f)
    {
        var fy = await ResolveFyAsync(f.FyId);
        var d = new DashboardData { Fy = fy };
        if (fy == null) return d;
        f.FyId = fy.Id;

        d.Letters = await LetterUtilisationAsync(f);
        d.Sanctioned = d.Letters.Sum(l => l.LetterTotal);
        d.LetterCount = d.Letters.Count;

        var fac = await FacilityUtilisationAsync(f);
        d.Allotted = fac.Sum(x => x.Allotted);
        d.Paid = fac.Sum(x => x.Paid);
        d.FacilityCount = fac.Count;
        d.LowUtilisation = fac.Where(x => x.Allotted > 0).OrderBy(x => x.Paid / x.Allotted).Take(10).ToList();
        d.Districts = fac.GroupBy(r => (r.DistrictId, r.DistrictCode, r.District))
            .Select(g => new DistrictRow(g.Key.DistrictId, g.Key.DistrictCode, g.Key.District, g.Sum(x => x.Allotted), g.Sum(x => x.Paid)))
            .OrderBy(r => r.Code).ToList();

        var pays = await PaymentQuery(f).Select(p => new { p.VendorContract!.Service, p.PaidAmount, p.PaymentDate, p.BillMonth }).ToListAsync();
        var stm = await StatementQuery(f).Select(s => new { s.VendorContract!.Service, s.VendorContract.VendorId, s.BillAmount, s.AmountReceived, s.BillMonth }).ToListAsync();
        d.VendorBilled = stm.Sum(s => s.BillAmount);
        d.VendorReceived = stm.Sum(s => s.AmountReceived);
        d.VendorCount = await _db.VendorContracts.Where(c => c.IsActive).Select(c => c.VendorId).Distinct().CountAsync();

        d.Services = Enum.GetValues<ServiceType>()
            .Where(s => !f.Service.HasValue || s == f.Service)
            .Select(s => new ServiceRow(s,
                pays.Where(p => p.Service == s).Sum(p => p.PaidAmount),
                stm.Where(x => x.Service == s).Sum(x => x.BillAmount),
                stm.Where(x => x.Service == s).Sum(x => x.AmountReceived)))
            .ToList();

        d.Quarters = Enumerable.Range(1, 4).Select(q => new QuarterRow(q,
            d.Letters.Where(l => l.Quarter == q).Sum(l => l.LetterTotal),
            pays.Where(p => Fy.QuarterOf(p.PaymentDate) == q).Sum(p => p.PaidAmount))).ToList();

        d.Months = Fy.Months(fy).Select(m => new MonthRow(m,
            pays.Where(p => Fy.MonthStart(p.PaymentDate) == m).Sum(p => p.PaidAmount),
            stm.Where(s => s.BillMonth == m).Sum(s => s.BillAmount))).ToList();

        var recon = await ReconciliationAsync(f, fy);
        d.MismatchCount = recon.Count(r => r.IsIssue);
        return d;
    }

    /// <summary>Kisi ek allotment mein ab kitna bacha hai (bhugtan entry ke samay validation ke liye).</summary>
    public async Task<decimal> AllotmentBalanceAsync(int allotmentId, int? excludePaymentId = null)
    {
        var amount = await _db.Allotments.Where(a => a.Id == allotmentId).Select(a => a.Amount).FirstOrDefaultAsync();
        var paid = (await _db.FacilityPayments.Where(p => p.AllotmentId == allotmentId && p.Id != (excludePaymentId ?? 0))
            .Select(p => p.PaidAmount).ToListAsync()).Sum();
        return amount - paid;
    }
}
