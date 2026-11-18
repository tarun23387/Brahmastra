using System.ComponentModel.DataAnnotations;

namespace BudgetPortal.Web.Data.Entities;

/// <summary>Teeno services jinke liye vendor kaam karte hain (cleaning &amp; gardening mechanised/manual dono).</summary>
public enum ServiceType
{
    [Display(Name = "बायोमेडिकल वेस्ट मैनेजमेंट / Biomedical Waste")]
    BiomedicalWaste = 1,

    [Display(Name = "मैकेनाइज्ड लाण्ड्री / Mechanised Laundry")]
    MechanisedLaundry = 2,

    [Display(Name = "क्लीनिंग व गार्डनिंग / Cleaning & Gardening")]
    CleaningGardening = 3,

    [Display(Name = "मैनुअल लाण्ड्री / Manual Laundry")]
    ManualLaundry = 4
}

public enum OfficerType
{
    [Display(Name = "मुख्य चिकित्सा अधीक्षक (CMS)")]
    Cms = 1,

    [Display(Name = "मुख्य चिकित्सा अधीक्षिका (CMS-F)")]
    CmsFemale = 2,

    [Display(Name = "मुख्य चिकित्साधिकारी (CMO)")]
    Cmo = 3,

    [Display(Name = "निदेशक / Director")]
    Director = 4,

    [Display(Name = "अन्य / Other")]
    Other = 9
}

public enum PaymentMode
{
    [Display(Name = "PFMS")]
    Pfms = 1,

    [Display(Name = "कोषागार / Treasury (e-Kosh)")]
    Treasury = 2,

    [Display(Name = "RTGS / NEFT")]
    Rtgs = 3,

    [Display(Name = "चेक / Cheque")]
    Cheque = 4,

    [Display(Name = "अन्य / Other")]
    Other = 9
}
