using System.ComponentModel.DataAnnotations;
using BudgetPortal.Web.Data.Entities;
using BudgetPortal.Web.Services;

namespace BudgetPortal.Web.ViewModels;

public class LoginVm
{
    [Required(ErrorMessage = "User ID bharein"), Display(Name = "यूज़र आईडी / User ID")]
    public string UserName { get; set; } = "";

    [Required(ErrorMessage = "Password bharein"), DataType(DataType.Password), Display(Name = "पासवर्ड / Password")]
    public string Password { get; set; } = "";

    public string? ReturnUrl { get; set; }
}

public class ChangePasswordVm
{
    [Required, DataType(DataType.Password), Display(Name = "पुराना पासवर्ड / Current Password")]
    public string CurrentPassword { get; set; } = "";

    [Required, DataType(DataType.Password), MinLength(8), Display(Name = "नया पासवर्ड / New Password")]
    public string NewPassword { get; set; } = "";

    [Required, DataType(DataType.Password), Compare(nameof(NewPassword), ErrorMessage = "Dono password ek jaise nahi hain"),
     Display(Name = "नया पासवर्ड दोबारा / Confirm")]
    public string ConfirmPassword { get; set; } = "";
}

public class SanctionLetterVm
{
    public int Id { get; set; }

    [Required, Display(Name = "वित्तीय वर्ष / Financial Year")]
    public int FinancialYearId { get; set; }

    [Required(ErrorMessage = "Patrank bharein"), MaxLength(100), Display(Name = "आवंटन आदेश / पत्र संख्या")]
    public string LetterNo { get; set; } = "";

    [Required, DataType(DataType.Date), Display(Name = "पत्र दिनांक / Letter Date")]
    public DateOnly LetterDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Required(ErrorMessage = "Kam se kam ek seva chunein"), Display(Name = "सेवा / Services")]
    public List<ServiceType> Services { get; set; } = new();

    [Required, Range(1, 100000000000, ErrorMessage = "Kul dhanrashi bharein"), Display(Name = "कुल आवंटित धनराशि (Rs.)")]
    public decimal TotalAmount { get; set; }

    [MaxLength(1000), Display(Name = "विषय / Subject")] public string? Subject { get; set; }
    [MaxLength(300), Display(Name = "शासनादेश संख्या/दिनांक")] public string? GoReference { get; set; }
    [MaxLength(300), Display(Name = "निदेशालय का पत्र (दावेदार सन्दर्भ)")] public string? DirectorateReference { get; set; }
    [MaxLength(10), Display(Name = "अनुदान संख्या")] public string? GrantNo { get; set; } = "32";
    [MaxLength(50), Display(Name = "लेखाशीर्षक")] public string? HeadOfAccount { get; set; } = "2210-01-200-04";
    [MaxLength(50), Display(Name = "मानक मद")] public string? StandardItem { get; set; } = "42-अन्य व्यय";
    [MaxLength(200), Display(Name = "योजना / Scheme")] public string? Scheme { get; set; } = "राष्ट्रीय स्वास्थ्य मिशन - आई0एम0ई0पी0";
    [MaxLength(200), Display(Name = "हस्ताक्षरकर्ता")] public string? SignedBy { get; set; } = "वित्त नियंत्रक";
    [MaxLength(1000), Display(Name = "टिप्पणी / Remarks")] public string? Remarks { get; set; }

    [Display(Name = "पत्र की PDF / Scan")] public IFormFile? Attachment { get; set; }
    public string? ExistingAttachment { get; set; }
}

public class AllotmentVm
{
    public int Id { get; set; }
    public int SanctionLetterId { get; set; }

    [Required(ErrorMessage = "Chikitsalay chunein"), Display(Name = "चिकित्सालय / कार्यालय")]
    public int? FacilityId { get; set; }

    [Required, Range(1, 100000000000, ErrorMessage = "Dhanrashi bharein"), Display(Name = "धनराशि (Rs.)")]
    public decimal Amount { get; set; }

    [MaxLength(300), Display(Name = "दावेदार का नाम / सन्दर्भ")] public string? ClaimantReference { get; set; }
}

public class PaymentVm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vendor / seva chunein"), Display(Name = "वेंडर - सेवा / Vendor contract")]
    public int? VendorContractId { get; set; }

    [Required(ErrorMessage = "Aavantan chunein"), Display(Name = "किस आवंटन से / From Allotment")]
    public int? AllotmentId { get; set; }

    [Required, Display(Name = "बिल किस माह का / Bill Month")]
    public DateOnly? BillMonth { get; set; }

    [MaxLength(100), Display(Name = "वेंडर बिल संख्या")] public string? VendorBillNo { get; set; }

    [Range(0, 10000000000), Display(Name = "बिल धनराशि (GST सहित) Rs.")] public decimal BillAmount { get; set; }

    [Range(1, 10000000000, ErrorMessage = "Bhugtan dhanrashi bharein"), Display(Name = "भुगतान (TDS सहित) Rs.")]
    public decimal PaidAmount { get; set; }

    [Range(0, 10000000000), Display(Name = "TDS / GST-TDS (भुगतान में शामिल) Rs.")] public decimal TdsAmount { get; set; }
    [Range(0, 10000000000), Display(Name = "पेनाल्टी / कटौती (Rs.)")] public decimal PenaltyAmount { get; set; }

    [Required, DataType(DataType.Date), Display(Name = "भुगतान दिनांक")]
    public DateOnly PaymentDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Display(Name = "भुगतान माध्यम")] public PaymentMode PaymentMode { get; set; } = PaymentMode.Pfms;
    [MaxLength(100), Display(Name = "PFMS / UTR / चेक सं.")] public string? TransactionRef { get; set; }
    [MaxLength(500), Display(Name = "टिप्पणी")] public string? Remarks { get; set; }

    /// <summary>Admin/Department kisi bhi chikitsalay ki entry kar sakta hai.</summary>
    public int? FacilityId { get; set; }
}

public class VendorStatementVm
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Chikitsalay / seva chunein"), Display(Name = "चिकित्सालय - सेवा")]
    public int? VendorContractId { get; set; }

    [Required, Display(Name = "वित्तीय वर्ष")] public int FinancialYearId { get; set; }

    [Required, Display(Name = "बिल किस माह का / Bill Month")] public DateOnly? BillMonth { get; set; }

    [MaxLength(100), Display(Name = "बिल संख्या")] public string? BillNo { get; set; }
    [DataType(DataType.Date), Display(Name = "बिल जमा दिनांक")] public DateOnly? BillSubmittedOn { get; set; }

    [Range(1, 10000000000, ErrorMessage = "Bill dhanrashi bharein"), Display(Name = "बिल धनराशि (GST सहित) Rs.")]
    public decimal BillAmount { get; set; }

    [Range(0, 10000000000), Display(Name = "अब तक प्राप्त (TDS सहित) Rs.")]
    public decimal AmountReceived { get; set; }

    [DataType(DataType.Date), Display(Name = "अंतिम प्राप्ति दिनांक")] public DateOnly? LastReceivedOn { get; set; }
    [MaxLength(500), Display(Name = "टिप्पणी")] public string? Remarks { get; set; }
}

public class UserVm
{
    public string? Id { get; set; }

    [Required, MaxLength(50), RegularExpression(@"^[a-zA-Z0-9_.\-]+$", ErrorMessage = "Sirf English akshar, ank, _ . -"),
     Display(Name = "यूज़र आईडी / User ID")]
    public string UserName { get; set; } = "";

    [Required, MaxLength(150), Display(Name = "नाम / पदनाम")] public string FullName { get; set; } = "";
    [Required, Display(Name = "भूमिका / Role")] public string Role { get; set; } = "";
    [Display(Name = "चिकित्सालय (CMS/CMO के लिए)")] public int? FacilityId { get; set; }
    [Display(Name = "वेंडर (Vendor के लिए)")] public int? VendorId { get; set; }
    [Phone, Display(Name = "मोबाइल")] public string? PhoneNumber { get; set; }
    [EmailAddress, Display(Name = "ईमेल")] public string? Email { get; set; }

    [DataType(DataType.Password), Display(Name = "पासवर्ड (नया user / reset)")]
    public string? Password { get; set; }

    public bool IsActive { get; set; } = true;
}

public class ReportPageVm<T>
{
    public ReportFilter Filter { get; set; } = new();
    public FinancialYear? Fy { get; set; }
    public List<T> Rows { get; set; } = new();
}

public class FacilityHomeVm
{
    public Facility Facility { get; set; } = null!;
    public FinancialYear? Fy { get; set; }
    public List<AllotmentBalance> Allotments { get; set; } = new();
    public List<VendorRow> Vendors { get; set; } = new();
    public List<FacilityPayment> RecentPayments { get; set; } = new();
    public int MismatchCount { get; set; }
}

public record AllotmentBalance(int AllotmentId, string LetterNo, DateOnly LetterDate, string Services, decimal Amount, decimal Paid)
{
    public decimal Balance => Amount - Paid;
}

public class VendorHomeVm
{
    public Vendor Vendor { get; set; } = null!;
    public FinancialYear? Fy { get; set; }
    public List<VendorContract> Contracts { get; set; } = new();
    public decimal Billed { get; set; }
    public decimal Received { get; set; }
    public decimal CmsPaid { get; set; }
    public List<ReconRow> Recon { get; set; } = new();
}
