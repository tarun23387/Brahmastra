using System.Text.RegularExpressions;
using BudgetPortal.Web.Data;
using BudgetPortal.Web.Data.Entities;
using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;

namespace BudgetPortal.Web.Services;

public class ImportResult
{
    public int Added { get; set; }
    public int Updated { get; set; }
    public int NewFacilities { get; set; }
    public int NewDistricts { get; set; }
    public decimal Total { get; set; }
    public List<string> Errors { get; } = new();
    public bool Ok => Errors.Count == 0;
}

/// <summary>Letter ki "अधिकारी / जनपद" wali line ko todta hai.</summary>
public record ParsedOfficeLine(string DistrictCode, string DistrictName, string DdoCode, string Officer, string FacilityName);

public class ExcelService
{
    private readonly AppDbContext _db;
    public ExcelService(AppDbContext db) => _db = db;

    // 02-सहारनपुर-2662-मुख्य चिकित्सा अधीक्षक, --एस.बी.डी. चिकित्सालय - सहारनपुर
    // Janpad ke naam mein bhi hyphen ho sakta hai (64-सिविल लाइंस-प्रयागराज-2662-...),
    // isliye pehla "-4 ank ka DDO code-" hi janpad ka ant maana jaata hai.
    private static readonly Regex OfficeLine = new(@"^\s*(\d{1,3})\s*-\s*(.+?)\s*-\s*(\d{4})\s*-\s*(.+)$", RegexOptions.Compiled);

    public static ParsedOfficeLine? ParseOfficeLine(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        text = Regex.Replace(text.Replace('\n', ' ').Replace('\r', ' '), @"\s+", " ").Trim();
        var m = OfficeLine.Match(text);
        if (!m.Success) return null;

        var rest = m.Groups[4].Value.Trim();
        string officer, name;
        var dash = rest.IndexOf("--", StringComparison.Ordinal);
        if (dash >= 0)
        {
            officer = rest[..dash];
            name = rest[(dash + 2)..];
        }
        else
        {
            var sep = rest.IndexOf(" - ", StringComparison.Ordinal);
            officer = sep >= 0 ? rest[..sep] : rest;
            name = sep >= 0 ? rest[(sep + 3)..] : rest;
        }
        officer = officer.Trim().TrimEnd(',', ' ', '-');
        name = name.Trim().TrimStart(',', ' ', '-');
        if (name.Length == 0) name = officer;

        return new ParsedOfficeLine(m.Groups[1].Value.PadLeft(2, '0'), m.Groups[2].Value.Trim(), m.Groups[3].Value, officer, name);
    }

    public static OfficerType GuessOfficerType(string officer) =>
        officer.Contains("अधीक्षिका") ? OfficerType.CmsFemale :
        officer.Contains("अधीक्षक") ? OfficerType.Cms :
        officer.Contains("चिकित्साधिकारी") ? OfficerType.Cmo :
        officer.Contains("निदेशक") ? OfficerType.Director : OfficerType.Other;

    /// <summary>Allotment import ke liye khaali template (letter jaisa hi format).</summary>
    public byte[] AllotmentTemplate()
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Allotment");
        ws.Cell(1, 1).Value = "अधिकारी / जनपद (letter mein jaisa likha hai)";
        ws.Cell(1, 2).Value = "धनराशि / Amount (Rs.)";
        ws.Cell(1, 3).Value = "दावेदार का नाम / Claimant Ref (optional)";
        ws.Cell(2, 1).Value = "02-सहारनपुर-2662-मुख्य चिकित्सा अधीक्षक, --एस.बी.डी. चिकित्सालय - सहारनपुर";
        ws.Cell(2, 2).Value = 2930457;
        ws.Cell(2, 3).Value = "निदेशक, चिकित्सा उपचार के पत्र संख्या-11फ-2026-27/16152 दिनांक-30-10-2026 के क्रम में।";
        ws.Cell(3, 1).Value = "02-सहारनपुर-2663-मुख्य चिकित्सा अधीक्षिका , --महिला चिकित्सालय";
        ws.Cell(3, 2).Value = 793966;
        var h = ws.Range(1, 1, 1, 3);
        h.Style.Font.Bold = true;
        h.Style.Fill.BackgroundColor = XLColor.FromHtml("#DCE6F1");
        ws.Column(1).Width = 80;
        ws.Column(2).Width = 20;
        ws.Column(3).Width = 60;

        var help = wb.AddWorksheet("Help");
        help.Cell(1, 1).Value = "Column A: letter ki 'अधिकारी / जनपद' wali line jaisi hai waisi (format: जनपद कोड-जनपद-DDO कोड-अधिकारी, --चिकित्सालय)";
        help.Cell(2, 1).Value = "Column B: aavantit dhanrashi (sirf number, comma ke bina bhi chalega)";
        help.Cell(3, 1).Value = "Column C: daavedar ka naam / sandarbh (optional)";
        help.Cell(4, 1).Value = "Agar janpad ya chikitsalay system mein nahi hai to apne aap ban jayega.";
        help.Cell(5, 1).Value = "Ek hi letter mein wahi chikitsalay dobara aaya to uski amount update ho jayegi.";
        help.Column(1).Width = 120;
        return ToBytes(wb);
    }

    /// <summary>
    /// Excel se allotment chadhata hai. Koi bhi line galat ho to kuch bhi save nahi hota (sab ya kuch nahi).
    /// </summary>
    public async Task<ImportResult> ImportAllotmentsAsync(int letterId, Stream file)
    {
        var res = new ImportResult();
        XLWorkbook wb;
        try { wb = new XLWorkbook(file); }
        catch (Exception ex) { res.Errors.Add("Excel file khul nahi payi: " + ex.Message); return res; }

        using (wb)
        {
            var ws = wb.Worksheets.First();
            var districts = await _db.Districts.ToDictionaryAsync(d => d.Code);
            var facilities = await _db.Facilities.Include(f => f.District).ToListAsync();
            var existing = await _db.Allotments.Where(a => a.SanctionLetterId == letterId).ToDictionaryAsync(a => a.FacilityId);
            var seen = new HashSet<Facility>(); // reference se - naye (Id=0) facility bhi pakde jaate hain

            foreach (var row in ws.RowsUsed().Skip(1))
            {
                var r = row.RowNumber();
                var text = row.Cell(1).GetString();
                if (string.IsNullOrWhiteSpace(text)) continue;
                if (text.Trim().StartsWith("योग") || text.Trim().StartsWith("Total", StringComparison.OrdinalIgnoreCase)) continue;

                var p = ParseOfficeLine(text);
                if (p == null) { res.Errors.Add($"Row {r}: '{Short(text)}' format samajh nahi aaya (02-जनपद-2662-अधिकारी, --चिकित्सालय)"); continue; }

                if (!TryAmount(row.Cell(2), out var amount) || amount <= 0)
                { res.Errors.Add($"Row {r}: dhanrashi '{row.Cell(2).GetString()}' sahi nahi hai"); continue; }

                if (!districts.TryGetValue(p.DistrictCode, out var district))
                {
                    district = new District { Code = p.DistrictCode, NameHi = p.DistrictName };
                    _db.Districts.Add(district);
                    districts[p.DistrictCode] = district;
                    res.NewDistricts++;
                }

                var fac = facilities.FirstOrDefault(f => f.District?.Code == p.DistrictCode && f.DdoCode == p.DdoCode);
                if (fac == null)
                {
                    fac = new Facility
                    {
                        District = district, DdoCode = p.DdoCode, NameHi = p.FacilityName,
                        OfficerDesignation = p.Officer, OfficerType = GuessOfficerType(p.Officer)
                    };
                    _db.Facilities.Add(fac);
                    facilities.Add(fac);
                    res.NewFacilities++;
                }

                if (!seen.Add(fac))
                { res.Errors.Add($"Row {r}: {p.DistrictCode}-{p.DdoCode} is file mein dobara aaya hai"); continue; }

                var claimant = row.Cell(3).GetString().Trim();
                if (fac.Id != 0 && existing.TryGetValue(fac.Id, out var a))
                {
                    a.Amount = amount;
                    if (claimant.Length > 0) a.ClaimantReference = claimant;
                    res.Updated++;
                }
                else
                {
                    _db.Allotments.Add(new Allotment
                    {
                        SanctionLetterId = letterId, Facility = fac, Amount = amount,
                        ClaimantReference = claimant.Length > 0 ? claimant : null
                    });
                    res.Added++;
                }
                res.Total += amount;
            }
        }

        if (res.Added + res.Updated == 0 && res.Errors.Count == 0) res.Errors.Add("File mein koi data row nahi mili.");
        if (!res.Ok) { _db.ChangeTracker.Clear(); return res; }
        await _db.SaveChangesAsync();
        return res;
    }

    private static bool TryAmount(IXLCell c, out decimal v)
    {
        if (c.DataType == XLDataType.Number) { v = (decimal)c.GetDouble(); return true; }
        var s = c.GetString().Replace(",", "").Replace("₹", "").Replace("/-", "").Trim();
        return decimal.TryParse(s, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out v);
    }

    private static string Short(string s) => s.Length > 60 ? s[..60] + "…" : s;

    /// <summary>Kisi bhi report table ko Excel mein badalta hai.</summary>
    public static byte[] Export(string sheet, string title, IReadOnlyList<string> headers, IEnumerable<object?[]> rows)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet(sheet);
        ws.Cell(1, 1).Value = title;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 13;
        ws.Cell(2, 1).Value = "Generated: " + DateTime.Now.ToString("dd-MM-yyyy HH:mm");

        for (var i = 0; i < headers.Count; i++) ws.Cell(4, i + 1).Value = headers[i];
        var hr = ws.Range(4, 1, 4, headers.Count);
        hr.Style.Font.Bold = true;
        hr.Style.Fill.BackgroundColor = XLColor.FromHtml("#DCE6F1");

        var r = 5;
        foreach (var row in rows)
        {
            for (var i = 0; i < row.Length; i++)
            {
                var cell = ws.Cell(r, i + 1);
                switch (row[i])
                {
                    case null: break;
                    case decimal d: cell.Value = d; cell.Style.NumberFormat.Format = "#,##,##0.00"; break;
                    case int n: cell.Value = n; break;
                    case DateOnly dt: cell.Value = dt.ToDateTime(TimeOnly.MinValue); cell.Style.DateFormat.Format = "dd-mm-yyyy"; break;
                    default: cell.Value = row[i]!.ToString(); break;
                }
            }
            r++;
        }
        ws.Range(4, 1, Math.Max(4, r - 1), headers.Count).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        ws.Range(4, 1, Math.Max(4, r - 1), headers.Count).Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        ws.Columns().AdjustToContents(4, r, 10, 60);
        ws.SheetView.FreezeRows(4);
        return ToBytes(wb);
    }

    private static byte[] ToBytes(XLWorkbook wb)
    {
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }
}
