using BudgetPortal.Web.Data.Entities;
using BudgetPortal.Web.Infrastructure;
using BudgetPortal.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BudgetPortal.Web.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider sp, IConfiguration cfg, ILogger logger)
    {
        var db = sp.GetRequiredService<AppDbContext>();
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var r in Roles.All)
            if (!await roles.RoleExistsAsync(r))
                await roles.CreateAsync(new IdentityRole(r));

        if (!await db.FinancialYears.AnyAsync())
        {
            db.FinancialYears.AddRange(
                new FinancialYear { Name = "2025-26", StartDate = new(2025, 4, 1), EndDate = new(2026, 3, 31) },
                new FinancialYear { Name = "2026-27", StartDate = new(2026, 4, 1), EndDate = new(2027, 3, 31), IsCurrent = true });
            await db.SaveChangesAsync();
        }

        var adminUser = cfg["Seed:AdminUser"] ?? "admin";
        var adminPass = cfg["Seed:AdminPassword"] ?? "Admin@123";
        if (await users.FindByNameAsync(adminUser) == null)
        {
            await CreateUser(users, adminUser, adminPass, "System Administrator", Roles.Admin);
            logger.LogWarning("Default admin bana: {User}. Pehle login ke baad password badal dein.", adminUser);
        }

        if (cfg.GetValue<bool>("Seed:DemoData") && !await db.SanctionLetters.AnyAsync())
        {
            await SeedDemoAsync(db, users);
            logger.LogInformation("Demo data daal diya gaya.");
        }
    }

    private static async Task<ApplicationUser> CreateUser(UserManager<ApplicationUser> um, string userName, string pass,
        string fullName, string role, int? facilityId = null, int? vendorId = null)
    {
        var u = new ApplicationUser { UserName = userName, FullName = fullName, FacilityId = facilityId, VendorId = vendorId, EmailConfirmed = true };
        var res = await um.CreateAsync(u, pass);
        if (!res.Succeeded) throw new InvalidOperationException(string.Join("; ", res.Errors.Select(e => e.Description)));
        await um.AddToRoleAsync(u, role);
        return u;
    }

    // Aavantan aadesh 128 aur 129 (dinank 02.11.2026) ki pehli kuch lines - demo ke liye.
    private static readonly (string Line, decimal Bmw, decimal Other)[] DemoLines =
    {
        ("02-सहारनपुर-2662-मुख्य चिकित्सा अधीक्षक, --एस.बी.डी. चिकित्सालय - सहारनपुर", 2930457, 9648686),
        ("02-सहारनपुर-2663-मुख्य चिकित्सा अधीक्षिका , --महिला चिकित्सालय", 793966, 5494446),
        ("02-सहारनपुर-2669- निदेशक - मु0चिकि0अधि0 , --टी.बी. सैनीटोरियम चिकि0- सहारनपुर", 421903, 1711887),
        ("03-मुजफ्फर नगर-2662-मुख्य चिकित्सा अधीक्षक, --जिला चिकित्सालय", 950225, 5304791),
        ("03-मुजफ्फर नगर-2663-मुख्य चिकित्सा अधीक्षिका , --महिला चिकित्सालय", 799404, 5122305),
        ("04-मेरठ-2662-मुख्य चिकित्सा अधीक्षक, --पी.एल. शर्मा जिला चिकित्सालय- मेरठ", 1679992, 9097518),
        ("04-मेरठ-2663-मुख्य चिकित्सा अधीक्षिका , --महिला चिकित्सालय", 1035362, 6519251),
        ("06-अलीगढ़-2662-मुख्य चिकित्सा अधीक्षक, --मलखान सिंह जिला चिकित्सालय- अलीगढ़", 1674547, 10014843),
        ("08-आगरा-2662-मुख्य चिकित्सा अधीक्षक, --जिला चिकित्सालय", 695981, 4748623),
        ("08-आगरा-2663-मुख्य चिकित्सा अधीक्षिका , --लेडी लायल महिला- चिकित्सालय- आगरा", 1644596, 7026905),
        ("11-बरेली-2662-मुख्य चिकित्सा अधीक्षक, --महाराणाप्रताप संयुक्त चिकित्सालय- बरेली", 1513477, 11265273),
    };

    private static async Task SeedDemoAsync(AppDbContext db, UserManager<ApplicationUser> um)
    {
        var fy = await db.FinancialYears.FirstAsync(f => f.Name == "2026-27");
        const string go = "उ0प्र0 शासन, चिकित्सा अनुभाग-9 का शासनादेश संख्या-2026/1699/2026-5-6099/178/2026, दिनांक 22.10.2026";

        var bmwLetter = new SanctionLetter
        {
            FinancialYearId = fy.Id, LetterNo = "128-17F-नि0व0-2026-27", LetterDate = new(2026, 11, 2), Quarter = 3,
            Subject = "वित्तीय वर्ष 2026-27 में राष्ट्रीय स्वास्थ्य मिशन, उ0प्र0 द्वारा संचालित आई0एम0ई0पी0 योजनाओं के अन्तर्गत बायोमेडिकल वेस्ट मैनेजमेंट सेवाओं हेतु धनराशि का आवंटन",
            GoReference = go, DirectorateReference = "निदेशक, चिकित्सा उपचार का पत्र संख्या-11फ-2026-27/16152 दिनांक 30.10.2026",
            TotalAmount = 133606617, SignedBy = "वित्त नियंत्रक",
            Services = { new SanctionLetterService { Service = ServiceType.BiomedicalWaste } }
        };
        var otherLetter = new SanctionLetter
        {
            FinancialYearId = fy.Id, LetterNo = "129-17F-नि0व0-2026-27", LetterDate = new(2026, 11, 2), Quarter = 3,
            Subject = "वित्तीय वर्ष 2026-27 में आई0एम0ई0पी0 योजनाओं के अन्तर्गत मैकेनाइज्ड लाण्ड्री, मैकेनाइज्ड क्लीनिंग व गार्डनिंग तथा मैनुअल लाण्ड्री एवं क्लीनिंग व गार्डनिंग हेतु धनराशि का आवंटन",
            GoReference = go, DirectorateReference = "निदेशक, चिकित्सा उपचार का पत्र संख्या-11फ-2026-27/15895 दिनांक 27.10.2026",
            TotalAmount = 712076187, SignedBy = "वित्त नियंत्रक",
            Services =
            {
                new SanctionLetterService { Service = ServiceType.MechanisedLaundry },
                new SanctionLetterService { Service = ServiceType.CleaningGardening },
                new SanctionLetterService { Service = ServiceType.ManualLaundry }
            },
            Remarks = "Demo: is letter ke sirf pehle 11 chikitsalay daale gaye hain. Baaki Excel import se daalein."
        };
        bmwLetter.Remarks = otherLetter.Remarks;
        db.SanctionLetters.AddRange(bmwLetter, otherLetter);

        var districts = new Dictionary<string, District>();
        var facilities = new List<(Facility F, decimal Bmw, decimal Other)>();
        foreach (var (line, bmw, other) in DemoLines)
        {
            var p = ExcelService.ParseOfficeLine(line)!;
            if (!districts.TryGetValue(p.DistrictCode, out var d))
                districts[p.DistrictCode] = d = new District { Code = p.DistrictCode, NameHi = p.DistrictName };
            var f = new Facility
            {
                District = d, DdoCode = p.DdoCode, NameHi = p.FacilityName, OfficerDesignation = p.Officer,
                OfficerType = ExcelService.GuessOfficerType(p.Officer)
            };
            db.Facilities.Add(f);
            bmwLetter.Allotments.Add(new Allotment { Facility = f, Amount = bmw });
            otherLetter.Allotments.Add(new Allotment { Facility = f, Amount = other });
            facilities.Add((f, bmw, other));
        }

        var vBmw = new Vendor { Name = "Demo Biomedical Waste Services Pvt. Ltd.", Gstin = "09AAAAA0000A1Z5", Mobile = "9000000001", ContactPerson = "Demo Manager" };
        var vClean = new Vendor { Name = "Demo Clean & Green Facility Services", Gstin = "09BBBBB0000B1Z5", Mobile = "9000000002" };
        var vLaundry = new Vendor { Name = "Demo Mechanised Laundry Co.", Gstin = "09CCCCC0000C1Z5", Mobile = "9000000003" };
        db.Vendors.AddRange(vBmw, vClean, vLaundry);
        await db.SaveChangesAsync();

        var rnd = new Random(42);
        var start = new DateOnly(2026, 4, 1);
        foreach (var (f, bmw, other) in facilities)
        {
            var specs = new List<(Vendor V, ServiceType S, Allotment A, decimal Monthly)>
            {
                (vBmw, ServiceType.BiomedicalWaste, bmwLetter.Allotments.First(a => a.FacilityId == f.Id), Math.Round(bmw / 12, 0)),
                (vClean, ServiceType.CleaningGardening, otherLetter.Allotments.First(a => a.FacilityId == f.Id), Math.Round(other * 0.6m / 12, 0)),
            };
            if (f.DdoCode == "2662")
                specs.Add((vLaundry, ServiceType.MechanisedLaundry, otherLetter.Allotments.First(a => a.FacilityId == f.Id), Math.Round(other * 0.3m / 12, 0)));

            foreach (var (v, s, a, monthly) in specs)
            {
                var c = new VendorContract
                {
                    Vendor = v, FacilityId = f.Id, Service = s, StartDate = start, MonthlyValue = monthly,
                    ContractNo = $"GeM/{f.District!.Code}/{f.DdoCode}/{s.Short()[..3].ToUpper()}/2026"
                };
                db.VendorContracts.Add(c);

                // Apr-Oct ke bill vendor ne diye; Apr-Sep ka bhugtan CMS ne Nov mein kiya.
                for (var m = 0; m < 7; m++)
                {
                    var month = start.AddMonths(m);
                    var bill = Math.Round(monthly * (0.9m + (decimal)rnd.NextDouble() * 0.2m), 0);
                    var paid = m < 6 ? bill : 0;
                    if (paid > 0)
                        db.FacilityPayments.Add(new FacilityPayment
                        {
                            Allotment = a, VendorContract = c, BillMonth = month, BillAmount = bill, PaidAmount = paid,
                            TdsAmount = Math.Round(paid * 0.02m, 0), PaymentDate = new DateOnly(2026, 11, 5 + rnd.Next(10)),
                            PaymentMode = PaymentMode.Pfms, VendorBillNo = $"INV-{month:yyMM}-{f.DdoCode}", TransactionRef = $"PFMS{rnd.Next(100000, 999999)}"
                        });

                    // Vendor ki taraf se - kuch jagah jaan-boojh kar antar rakha hai taaki milan report dikhe.
                    var received = paid;
                    if (m == 5 && f.DdoCode == "2663") received = 0;               // vendor ne abhi "mila" update nahi kiya
                    if (m == 4 && f.District.Code == "04") received = paid - 5000; // antar
                    db.VendorStatements.Add(new VendorStatement
                    {
                        VendorContract = c, FinancialYearId = a.SanctionLetter?.FinancialYearId ?? bmwLetter.FinancialYearId,
                        BillMonth = month, BillNo = $"INV-{month:yyMM}-{f.DdoCode}", BillAmount = bill, AmountReceived = received,
                        BillSubmittedOn = month.AddMonths(1).AddDays(4), LastReceivedOn = received > 0 ? new DateOnly(2026, 11, 15) : null
                    });
                }
            }
        }
        await db.SaveChangesAsync();

        await CreateUser(um, "dept", "Dept@123", "Vitt Anubhag (Demo)", Roles.Department);
        await CreateUser(um, "viewer", "Viewer@123", "Adhikari - Read only (Demo)", Roles.Viewer);
        await CreateUser(um, "cms_sre_2662", "Cms@1234", "CMS, SBD Chikitsalay Saharanpur (Demo)", Roles.Facility, facilityId: facilities[0].F.Id);
        await CreateUser(um, "cms_mrt_2662", "Cms@1234", "CMS, PL Sharma Meerut (Demo)", Roles.Facility, facilityId: facilities[5].F.Id);
        await CreateUser(um, "vendor_bmw", "Vendor@123", "Demo BMW Vendor", Roles.Vendor, vendorId: vBmw.Id);
        await CreateUser(um, "vendor_clean", "Vendor@123", "Demo Cleaning Vendor", Roles.Vendor, vendorId: vClean.Id);
    }
}
