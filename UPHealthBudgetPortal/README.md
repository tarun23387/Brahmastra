# आई0एम0ई0पी0 सेवा बजट एवं भुगतान निगरानी पोर्टल
**UP Health – IMEP Services Budget & Payment Monitoring Portal**

महानिदेशालय, चिकित्सा एवं स्वास्थ्य सेवायें, उ0प्र0 द्वारा CMS/CMO को आवंटित धनराशि (बायोमेडिकल वेस्ट, मैकेनाइज्ड/मैनुअल लाण्ड्री, क्लीनिंग व गार्डनिंग) का हिसाब रखने के लिए:

```
विभाग → आवंटन आदेश (letter) → चिकित्सालय-वार आवंटन → CMS/CMO का वेंडर को भुगतान → शेष
                                                              ↕ मिलान (Reconciliation)
                                                   वेंडर: कितना बिल दिया, कितना मिला, कितना बाकी
```

**Tech:** ASP.NET Core 8 MVC · Entity Framework Core 8 · SQL Server · ASP.NET Identity (login) · ClosedXML (Excel) · Bootstrap 5

---

## 1. कौन क्या करेगा (Roles)

| Role | कौन | क्या कर सकता है |
|---|---|---|
| **Admin** | सिस्टम एडमिन | सब कुछ + users बनाना, वित्तीय वर्ष |
| **Department** | वित्त अनुभाग (महानिदेशालय) | आवंटन आदेश दर्ज करना, PDF लगाना, चिकित्सालय-वार आवंटन (Excel/manual), masters, सभी reports |
| **Viewer** | अधिकारी / ऑडिट | सब देख सकता है, बदल नहीं सकता |
| **Facility** (CMS/CMO) | हर चिकित्सालय का एक login | सिर्फ अपना आवंटन देखना, वेंडर को किया भुगतान दर्ज करना |
| **Vendor** | हर फर्म का एक login | अपने हर चिकित्सालय/माह का बिल और कितना मिला दर्ज करना |

CMS को सिर्फ अपना चिकित्सालय और वेंडर को सिर्फ अपना data दिखता है — यह server पर लागू है, URL बदलने से नहीं बदलेगा।

## 2. मुख्य features

- **आवंटन आदेश (Sanction letter):** पत्र संख्या, दिनांक (तिमाही अपने आप), वित्तीय वर्ष, सेवायें (एक पत्र में कई सेवायें हो सकती हैं, जैसे पत्र 129), शासनादेश, लेखाशीर्षक (32 / 2210-01-200-04 / 42-अन्य व्यय), कुल धनराशि, **PDF/scan attach**।
- **चिकित्सालय-वार आवंटन:** पत्र की तालिका को **Excel से एक बार में** import करें। पत्र की लाइन जैसी है वैसी चलती है:
  `02-सहारनपुर-2662-मुख्य चिकित्सा अधीक्षक, --एस.बी.डी. चिकित्सालय - सहारनपुर` → जनपद 02, DDO 2662, अधिकारी, चिकित्सालय का नाम अपने आप अलग हो जाते हैं। नया जनपद/चिकित्सालय अपने आप बनता है। पत्र के योग से मिलान दिखता है।
- **CMS/CMO भुगतान:** वेंडर + सेवा चुनते ही केवल उसी सेवा वाले आवंटन दिखते हैं, शेष राशि दिखती है। जाँचें:
  - आवंटन के शेष से ज़्यादा भुगतान नहीं
  - पत्र की शर्त 8: **केवल उसी वित्तीय वर्ष की देयता** (बिल माह उसी FY का)
  - भुगतान दिनांक आवंटन आदेश से पहले नहीं, भविष्य का नहीं
- **मासिक व्यय विवरण + Lock (पत्र की शर्त: हर माह 10 तारीख तक):** CMS हर माह के भुगतान (भुगतान दिनांक के अनुसार) का विवरण अगले माह की 10 तारीख तक *जमा करें और Lock करें*। Lock के बाद उस माह की कोई भुगतान entry जोड़ी/बदली/हटाई नहीं जा सकती। गलती हो तो विभाग **कारण लिखकर unlock** करता है (कारण, किसने, कब — सब दर्ज)। विवरण उस माह से देय है जिस माह चिकित्सालय को उस वर्ष का पहला आवंटन आदेश मिला; शून्य (Nil) विवरण भी जमा होता है। विभाग को *रिपोर्ट → मासिक विवरण जमा स्थिति* में चिकित्सालय × माह का matrix (समय पर / देर से / देय / विलंबित) और डैशबोर्ड पर विलंबित संख्या दिखती है।
- **GST / TDS:** वेंडर का बिल **GST सहित** दर्ज होता है। CMS का "भुगतान" = आवंटन से खर्च हुई राशि = वेंडर को नेट + कटा TDS/GST-TDS (TDS भुगतान में गिना जाता है)। उदाहरण: बिल 1,00,000, TDS 2,000, वेंडर को 98,000 → भुगतान 1,00,000। वेंडर भी "प्राप्त" TDS सहित लिखता है, ताकि मिलान सही हो।
- **आवंटन letter-wise है:** हर आवंटन आदेश का अपना शेष; तिमाही केवल रिपोर्ट के लिए पत्र दिनांक से निकलती है।
- **वेंडर विवरण:** हर चिकित्सालय + सेवा + माह की एक entry — बिल राशि, अब तक प्राप्त, बकाया।
- **मिलान (Reconciliation):** CMS ने जितना दिया बनाम वेंडर ने जितना मिला बताया, माह-वार। अंतर, "वेंडर ने नहीं भरा", "CMS ने नहीं भरा", "भुगतान लंबित" अलग-अलग दिखते हैं।
- **Reports (सब Excel export + Print):** विभागीय डैशबोर्ड (स्वीकृत/आवंटित/भुगतान/शेष/वेंडर बकाया, सेवा-वार, तिमाही-वार, माह-वार, कम उपयोग वाले चिकित्सालय), चिकित्सालय-वार, जनपद-वार, वेंडर-वार, मिलान।
- **Audit:** हर record पर किसने बनाया/बदला और कब (`CreatedBy/On`, `UpdatedBy/On`)।
- **Security:** login lockout (5 गलत प्रयास → 15 मिनट), CSRF token, PDF `wwwroot` के बाहर (बिना login नहीं खुलती), भुगतान वाले आवंटन/आदेश delete नहीं होते।

---

## 3. चलाने के लिए क्या चाहिए

1. **.NET 8 SDK** — https://dotnet.microsoft.com/download/dotnet/8.0
2. **SQL Server** — Express या Developer edition (free) + **SSMS** (database देखने के लिए)
3. (Optional) **Visual Studio 2022** (Community free) — "ASP.NET and web development" workload के साथ

जाँचें:
```bash
dotnet --version
```
(8.0.x आना चाहिए)

## 4. पहली बार चलाना (SQL Server के साथ)

**Step 1 — connection string सेट करें.** `src/BudgetPortal.Web/appsettings.json` खोलें:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost;Database=UPHealthBudgetPortal;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
}
```
- SQL Server Express है तो: `Server=localhost\\SQLEXPRESS;...`
- SQL login (user/password) से: `Server=SERVERNAME;Database=UPHealthBudgetPortal;User Id=portal_user;Password=...;TrustServerCertificate=True`

**Step 2 — चलायें:**
```bash
cd UPHealthBudgetPortal/src/BudgetPortal.Web
```
```bash
dotnet run --launch-profile "SqlServer (Development)"
```
पहली बार चलने पर app **अपने आप database और सारी tables बना देता है** (EF Core migration) और default admin बना देता है। Development mode में demo data (पत्र 128 व 129 की पहली 11 लाइनें, 3 demo वेंडर, भुगतान) भी आ जाता है।

**Step 3 — browser में खोलें:** https://localhost:7112 (या http://localhost:5017)

Visual Studio से: `UPHealthBudgetPortal.sln` खोलें → ऊपर profile में **SqlServer (Development)** चुनें → F5।

### बिना SQL Server के सिर्फ demo देखना हो
```bash
dotnet run --launch-profile "Demo (SQLite, bina SQL Server)"
```
यह `App_Data/budgetportal-demo.db` (SQLite file) बनाता है। **यह केवल देखने/training के लिए है — असली काम SQL Server पर ही करें।**

### Demo logins (केवल demo data में)

| User ID | Password | Role |
|---|---|---|
| `admin` | `Admin@123` | Admin |
| `dept` | `Dept@123` | विभाग (वित्त) |
| `viewer` | `Viewer@123` | केवल देखें |
| `cms_sre_2662` | `Cms@1234` | CMS, एस.बी.डी. चिकित्सालय सहारनपुर |
| `cms_mrt_2662` | `Cms@1234` | CMS, पी.एल. शर्मा जिला चिकित्सालय मेरठ |
| `vendor_bmw` | `Vendor@123` | Demo BMW वेंडर |
| `vendor_clean` | `Vendor@123` | Demo Cleaning वेंडर |

---

## 5. रोज़ का काम कैसे करें

**विभाग (Department):**
1. *आवंटन आदेश → + नया आवंटन आदेश* — पत्र संख्या, दिनांक, सेवायें, कुल धनराशि भरें, PDF लगायें → Save
2. उसी पत्र के page पर *⬆ Excel से आवंटन* — template डाउनलोड करें, पत्र की तालिका (अधिकारी/जनपद | धनराशि) उसमें paste करें, upload करें। ऊपर "✓ पत्र के योग से मेल खाता है" दिखना चाहिए।
   **पत्र 128 और 129 (02.11.2026) की तैयार फ़ाइलें** `data/` folder में हैं — स्कैन PDF से पढ़कर बनाई गई हैं, दोनों का योग पत्र से मेल खाता है:
   - `data/Allotment_128-17F_BMW_2026-27.xlsx` — 142 चिकित्सालय, ₹13,36,06,617
   - `data/Allotment_129-17F_Laundry_Cleaning_2026-27.xlsx` — 136 चिकित्सालय, ₹71,20,76,187
   Column D में पत्र का पृष्ठ नंबर है (जाँच के लिए)। Import से पहले कुछ rows पत्र से मिला लें।
3. *मास्टर → वेंडर* में फर्म जोड़ें, *अनुबंध* में बतायें कौन वेंडर किस चिकित्सालय में कौन सी सेवा देता है।
4. *मास्टर → यूज़र* (Admin) — हर CMS/CMO और हर वेंडर का login बनायें।
5. डैशबोर्ड और *रिपोर्ट* से निगरानी; *मिलान* में अंतर वाले मामले देखें।

**CMS/CMO:** लॉगिन → *+ नया भुगतान* → वेंडर-सेवा चुनें → आवंटन चुनें (शेष दिखेगा) → बिल माह, बिल (GST सहित), भुगतान (TDS सहित), TDS, PFMS ref → Save।
माह खत्म होने पर *मासिक विवरण 🔒* → उस माह पर *जमा करें* → भुगतान की सूची जाँचें → प्रमाणित करें → *जमा करें और Lock करें* (अगले माह की 10 तारीख तक)। Dashboard पर देय/विलंबित माह लाल/पीले बटन में दिखते हैं।

**विभाग — unlock:** *रिपोर्ट → मासिक विवरण जमा स्थिति* → ✓ पर क्लिक → कारण लिखें → *Unlock करें*। CMS सुधार करके दोबारा जमा करता है।

**वेंडर:** लॉगिन → *+ बिल / प्राप्ति* → चिकित्सालय-सेवा, माह, बिल राशि, अब तक प्राप्त → Save। बाद में पैसा आये तो उसी entry को edit करके "प्राप्त" बढ़ायें।

---

## 6. Server (IIS) पर लगाना

1. Server पर **ASP.NET Core 8 Hosting Bundle** install करें।
2. Publish:
   ```bash
   dotnet publish src/BudgetPortal.Web -c Release -o C:\inetpub\UPHealthBudgetPortal
   ```
3. IIS → नई Site → उस folder को point करें; Application Pool: *No Managed Code*।
4. Publish folder के `appsettings.json` में production connection string डालें, `"DemoData": false` रखें, और `"UploadPath"` में कोई folder (जैसे `D:\PortalUploads`) दें जिस पर App Pool user को write permission हो।
5. HTTPS certificate लगायें। पहला login `admin` / `Admin@123` → **तुरंत password बदलें** (ऊपर "पासवर्ड" बटन)।

अगर DBA app को खुद tables नहीं बनाने देना चाहते तो `database/CreateDatabase_SqlServer.sql` (idempotent script) SSMS में चलवा दें।

## 7. आगे बदलाव (Developers के लिए)

Entity बदलने के बाद नई migration:
```bash
dotnet tool install --global dotnet-ef --version 8.0.11
```
```bash
cd src/BudgetPortal.Web && dotnet ef migrations add <NaamBadlav> -o Data/Migrations
```
अगली बार app चलते ही database update हो जायेगा।

### Folder structure
```
src/BudgetPortal.Web/
  Data/Entities/        Tables: FinancialYear, District, Facility, Vendor, VendorContract,
                        SanctionLetter(+Services), Allotment, FacilityPayment, VendorStatement, ApplicationUser
  Data/AppDbContext.cs  Relations, unique keys, audit
  Data/DbSeeder.cs      Roles, admin, FY, demo data
  Data/Migrations/      SQL Server migration
  Services/             ReportService (सारी गणना), ExcelService (import/export), LookupService
  Controllers/          Home(dashboards), SanctionLetters, Payments, VendorStatements, Reports, Masters, Users, Account
  Views/                Razor pages (Hindi + English)
database/               SQL Server script
```

### Database (मुख्य tables)
- `SanctionLetters` 1—* `Allotments` *—1 `Facilities` *—1 `Districts`
- `Allotments` 1—* `FacilityPayments` *—1 `VendorContracts` *—1 `Vendors`
- `VendorContracts` 1—* `VendorStatements` (वेंडर का पक्ष)
- `Facilities` 1—* `MonthlyReturns` (माह-वार जमा/lock, snapshot, unlock इतिहास)
- **शेष** = Allotment.Amount − Σ FacilityPayment.PaidAmount
- **वेंडर बकाया** = Σ VendorStatement.BillAmount − Σ AmountReceived
- **अंतर** = CMS PaidAmount − वेंडर AmountReceived (उसी अनुबंध + माह के लिए)
