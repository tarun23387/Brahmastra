using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;

namespace BudgetPortal.Web.Data.Entities;

/// <summary>Har table mein kisne aur kab banaya/badla, yeh audit ke liye.</summary>
public abstract class AuditableEntity
{
    public int Id { get; set; }
    public DateTime CreatedOn { get; set; }
    [MaxLength(100)] public string? CreatedBy { get; set; }
    public DateTime? UpdatedOn { get; set; }
    [MaxLength(100)] public string? UpdatedBy { get; set; }
}

// ───────────────────────────── Login users ─────────────────────────────

public class ApplicationUser : IdentityUser
{
    [MaxLength(150)] public string FullName { get; set; } = "";
    public bool IsActive { get; set; } = true;

    /// <summary>CMS/CMO user ho to uska chikitsalay/karyalay.</summary>
    public int? FacilityId { get; set; }
    public Facility? Facility { get; set; }

    /// <summary>Vendor user ho to uski firm.</summary>
    public int? VendorId { get; set; }
    public Vendor? Vendor { get; set; }
}

// ───────────────────────────── Masters ─────────────────────────────

public class FinancialYear : AuditableEntity
{
    /// <summary>Jaise "2026-27".</summary>
    [Required, MaxLength(9)] public string Name { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    /// <summary>Default chuna hua varsh (dashboard/entry ke liye).</summary>
    public bool IsCurrent { get; set; }
}

/// <summary>Janpad / Koshagar. Code wahi jo letter mein likha hota hai (02-सहारनपुर).</summary>
public class District : AuditableEntity
{
    [Required, MaxLength(5)] public string Code { get; set; } = "";
    [Required, MaxLength(100)] public string NameHi { get; set; } = "";
    [MaxLength(100)] public string? NameEn { get; set; }
    public List<Facility> Facilities { get; set; } = new();
}

/// <summary>Chikitsalay / Karyalay jise budget aavantit hota hai (aaharan-vitaran adhikari = DDO).</summary>
public class Facility : AuditableEntity
{
    public int DistrictId { get; set; }
    public District? District { get; set; }

    /// <summary>DDO code jaise 2662, 2663, 2664, 2676.</summary>
    [Required, MaxLength(10)] public string DdoCode { get; set; } = "";
    public OfficerType OfficerType { get; set; } = OfficerType.Cms;
    /// <summary>Letter mein likha pad, jaise "मुख्य चिकित्सा अधीक्षक".</summary>
    [MaxLength(200)] public string? OfficerDesignation { get; set; }
    [Required, MaxLength(300)] public string NameHi { get; set; } = "";
    [MaxLength(300)] public string? NameEn { get; set; }
    [MaxLength(15)] public string? ContactMobile { get; set; }
    [MaxLength(150)] public string? ContactEmail { get; set; }
    public bool IsActive { get; set; } = true;

    [NotMapped] public string DisplayName => $"{District?.Code}-{District?.NameHi}-{DdoCode} {NameHi}";
}

public class Vendor : AuditableEntity
{
    [Required, MaxLength(200)] public string Name { get; set; } = "";
    [MaxLength(15)] public string? Gstin { get; set; }
    [MaxLength(10)] public string? Pan { get; set; }
    [MaxLength(150)] public string? ContactPerson { get; set; }
    [MaxLength(15)] public string? Mobile { get; set; }
    [MaxLength(150)] public string? Email { get; set; }
    [MaxLength(500)] public string? Address { get; set; }
    public bool IsActive { get; set; } = true;
    public List<VendorContract> Contracts { get; set; } = new();
}

/// <summary>Kaun sa vendor kis chikitsalay mein kis service ka kaam kar raha hai (tender/anubandh).</summary>
public class VendorContract : AuditableEntity
{
    public int VendorId { get; set; }
    public Vendor? Vendor { get; set; }
    public int FacilityId { get; set; }
    public Facility? Facility { get; set; }
    public ServiceType Service { get; set; }
    [MaxLength(100)] public string? ContractNo { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    /// <summary>Anubandh ke hisaab se mahine ka anumaanit bill (optional).</summary>
    [Column(TypeName = "decimal(18,2)")] public decimal? MonthlyValue { get; set; }
    public bool IsActive { get; set; } = true;
}

// ───────────────────────────── Budget (Department) ─────────────────────────────

/// <summary>Mahanideshalay ka aavantan aadesh (jaise 128-17F-नि0व0-2026-27).</summary>
public class SanctionLetter : AuditableEntity
{
    public int FinancialYearId { get; set; }
    public FinancialYear? FinancialYear { get; set; }

    [Required, MaxLength(100)] public string LetterNo { get; set; } = "";
    public DateOnly LetterDate { get; set; }
    /// <summary>Vittiya varsh ki timahi (1 = Apr-Jun ... 4 = Jan-Mar), letter date se nikali jaati hai.</summary>
    public int Quarter { get; set; }
    [MaxLength(1000)] public string? Subject { get; set; }
    /// <summary>Shasanadesh sankhya/dinank.</summary>
    [MaxLength(300)] public string? GoReference { get; set; }
    /// <summary>Nideshak (chikitsa upchar) ka patra jiske kram mein aavantan hua.</summary>
    [MaxLength(300)] public string? DirectorateReference { get; set; }
    [MaxLength(10)] public string? GrantNo { get; set; } = "32";
    [MaxLength(50)] public string? HeadOfAccount { get; set; } = "2210-01-200-04";
    [MaxLength(50)] public string? StandardItem { get; set; } = "42-अन्य व्यय";
    [MaxLength(200)] public string? Scheme { get; set; } = "राष्ट्रीय स्वास्थ्य मिशन - आई0एम0ई0पी0";
    /// <summary>Letter mein likhi kul dhanrashi (allotments ka jod isse milna chahiye).</summary>
    [Column(TypeName = "decimal(18,2)")] public decimal TotalAmount { get; set; }
    [MaxLength(200)] public string? SignedBy { get; set; }
    [MaxLength(300)] public string? AttachmentFileName { get; set; }
    [MaxLength(300)] public string? AttachmentStoredName { get; set; }
    [MaxLength(1000)] public string? Remarks { get; set; }

    public List<SanctionLetterService> Services { get; set; } = new();
    public List<Allotment> Allotments { get; set; } = new();
}

/// <summary>Ek letter ek se zyada service ke liye ho sakta hai (letter 129 = laundry + cleaning).</summary>
public class SanctionLetterService
{
    public int SanctionLetterId { get; set; }
    public SanctionLetter? SanctionLetter { get; set; }
    public ServiceType Service { get; set; }
}

/// <summary>Letter ki table ki ek line: kis chikitsalay ko kitna aavantit.</summary>
public class Allotment : AuditableEntity
{
    public int SanctionLetterId { get; set; }
    public SanctionLetter? SanctionLetter { get; set; }
    public int FacilityId { get; set; }
    public Facility? Facility { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal Amount { get; set; }
    /// <summary>Daavedar ka naam / sandarbh column.</summary>
    [MaxLength(300)] public string? ClaimantReference { get; set; }
    public List<FacilityPayment> Payments { get; set; } = new();
}

// ───────────────────────────── CMS/CMO aur Vendor entries ─────────────────────────────

/// <summary>CMS/CMO dwara vendor ko kiya gaya bhugtan (aavantit dhanrashi mein se).</summary>
public class FacilityPayment : AuditableEntity
{
    public int AllotmentId { get; set; }
    public Allotment? Allotment { get; set; }
    public int VendorContractId { get; set; }
    public VendorContract? VendorContract { get; set; }

    /// <summary>Kis mahine ki seva ka bill (hamesha mahine ki 1 tarikh).</summary>
    public DateOnly BillMonth { get; set; }
    [MaxLength(100)] public string? VendorBillNo { get; set; }
    /// <summary>Vendor ne jitne ka bill diya (GST sahit).</summary>
    [Column(TypeName = "decimal(18,2)")] public decimal BillAmount { get; set; }
    /// <summary>Kul bhugtan (TDS sahit) - yahi aavantan se ghatta hai.</summary>
    [Column(TypeName = "decimal(18,2)")] public decimal PaidAmount { get; set; }
    /// <summary>Kati hui TDS / GST-TDS (jaankari ke liye).</summary>
    [Column(TypeName = "decimal(18,2)")] public decimal TdsAmount { get; set; }
    /// <summary>Penalty/katauti jo vendor ko nahi di jayegi.</summary>
    [Column(TypeName = "decimal(18,2)")] public decimal PenaltyAmount { get; set; }
    public DateOnly PaymentDate { get; set; }
    public PaymentMode PaymentMode { get; set; } = PaymentMode.Pfms;
    [MaxLength(100)] public string? TransactionRef { get; set; }
    [MaxLength(500)] public string? Remarks { get; set; }
}

/// <summary>Vendor dwara bataya gaya: kis mahine ka kitna bill diya, kitna mila.</summary>
public class VendorStatement : AuditableEntity
{
    public int VendorContractId { get; set; }
    public VendorContract? VendorContract { get; set; }
    public int FinancialYearId { get; set; }
    public FinancialYear? FinancialYear { get; set; }
    public DateOnly BillMonth { get; set; }
    [MaxLength(100)] public string? BillNo { get; set; }
    public DateOnly? BillSubmittedOn { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal BillAmount { get; set; }
    /// <summary>Vendor ko ab tak mila (TDS sahit).</summary>
    [Column(TypeName = "decimal(18,2)")] public decimal AmountReceived { get; set; }
    public DateOnly? LastReceivedOn { get; set; }
    [MaxLength(500)] public string? Remarks { get; set; }

    [NotMapped] public decimal Pending => BillAmount - AmountReceived;
}

/// <summary>
/// CMS/CMO ka masik vyay vivaran: kisi mahine ke bhugtan (bhugtan dinank ke hisaab se) jama karke lock karna.
/// Lock ke baad us mahine ki bhugtan entry badli nahi ja sakti; vibhag kaaran likh kar unlock kar sakta hai.
/// Agle mahine ki 10 tarikh tak jama karna hota hai (aavantan aadesh ki shart).
/// </summary>
public class MonthlyReturn : AuditableEntity
{
    public int FacilityId { get; set; }
    public Facility? Facility { get; set; }
    public int FinancialYearId { get; set; }
    public FinancialYear? FinancialYear { get; set; }
    /// <summary>Kis mahine ka vivaran (hamesha mahine ki 1 tarikh).</summary>
    public DateOnly Month { get; set; }

    public bool IsLocked { get; set; }
    public DateTime? SubmittedOn { get; set; }
    [MaxLength(100)] public string? SubmittedBy { get; set; }

    // Jama karte samay ki sthiti (snapshot) - baad mein report ke liye.
    public int PaymentCount { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal MonthPaid { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal CumulativePaid { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal AllottedAsOn { get; set; }
    [MaxLength(500)] public string? Remarks { get; set; }

    public DateTime? UnlockedOn { get; set; }
    [MaxLength(100)] public string? UnlockedBy { get; set; }
    [MaxLength(500)] public string? UnlockReason { get; set; }
    /// <summary>Kitni baar unlock hua (audit).</summary>
    public int UnlockCount { get; set; }

    [NotMapped] public DateOnly DueDate => MonthlyReturnRules.DueDate(Month);
    [NotMapped] public bool WasLate => SubmittedOn.HasValue && DateOnly.FromDateTime(SubmittedOn.Value) > DueDate;
}

public static class MonthlyReturnRules
{
    /// <summary>Agle mahine ki 10 tarikh.</summary>
    public static DateOnly DueDate(DateOnly month) => new DateOnly(month.Year, month.Month, 1).AddMonths(1).AddDays(9);
}
