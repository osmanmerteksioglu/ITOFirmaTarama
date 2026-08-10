using System.IO;
using ClosedXML.Excel;
using ITOFirmaTarama.Models;

namespace ITOFirmaTarama.Services;

/// <summary>
/// İTO komite listelerini (Ticaret Sicil no, Meslek Grubu, Ünvan, Adres, İlçe, ...)
/// okuyup Company listesine çevirir. Sütunlar isme göre eşleştirilir (sıraları
/// değişse, yeni sütun eklense bile kırılmaz); "Ticaret Sicil no" boş olan satırlar atlanır.
/// </summary>
public class ExcelImportService
{
    /// <summary>Bir Excel dosyasındaki sayfa adlarını döner (kullanıcı hangi sayfaları
    /// içe aktaracağını seçebilsin diye).</summary>
    public List<string> GetSheetNames(string filePath)
    {
        using var wb = new XLWorkbook(filePath);
        return wb.Worksheets.Select(w => w.Name).ToList();
    }

    /// <summary>Sayfa1'in olup olmadığına göre önerilen varsayılan sayfa(lar).</summary>
    public List<string> GetOnerilenSayfalar(string filePath)
    {
        var hepsi = GetSheetNames(filePath);
        var sayfa1 = hepsi.FirstOrDefault(s => string.Equals(s, "Sayfa1", StringComparison.OrdinalIgnoreCase));
        return sayfa1 != null ? new List<string> { sayfa1 } : new List<string> { hepsi.First() };
    }

    /// <summary>Dosya adına bakarak Faal mi Askıda mı olduğunu tahmin eder (kullanıcı
    /// içe aktarma ekranında bunu değiştirebilir).</summary>
    public CompanyStatus TahminEtDurum(string filePath)
    {
        var ad = Path.GetFileNameWithoutExtension(filePath);
        var upper = ad.ToUpperInvariant();
        if (upper.Contains("ASKI")) return CompanyStatus.Askida;
        return CompanyStatus.Faal;
    }

    /// <summary>"Sayfa1" içindeki en sık geçen Meslek Grubu değerini döner. Bazı ek
    /// sayfalarda (YEDPA, MASLAK, Kadosan...) Meslek Grubu sütunu bulunmuyor;
    /// bu durumda komite adını dosyanın ana sayfasından tamamlarız.</summary>
    public string? GetVarsayilanKomite(string filePath)
    {
        try
        {
            using var wb = new XLWorkbook(filePath);
            var ws = wb.Worksheets.FirstOrDefault(w => string.Equals(w.Name, "Sayfa1", StringComparison.OrdinalIgnoreCase));
            if (ws is null) return null;
            var usedRange = ws.RangeUsed();
            if (usedRange is null) return null;
            var headerRow = usedRange.FirstRow();
            int? komiteCol = headerRow.Cells()
                .FirstOrDefault(c => string.Equals(c.GetString().Trim(), "Meslek Grubu", StringComparison.OrdinalIgnoreCase))
                ?.Address.ColumnNumber;
            if (komiteCol is null) return null;
            var ikinciSatir = usedRange.RowsUsed().Skip(1).FirstOrDefault();
            return ikinciSatir?.Cell(komiteCol.Value).GetString().Trim();
        }
        catch
        {
            return null;
        }
    }

    public List<Company> Import(string filePath, string sheetName, CompanyStatus durum)
    {
        var list = new List<Company>();
        using var wb = new XLWorkbook(filePath);
        var ws = wb.Worksheets.FirstOrDefault(w => string.Equals(w.Name, sheetName, StringComparison.OrdinalIgnoreCase))
                  ?? throw new InvalidOperationException($"'{sheetName}' adlı sayfa bulunamadı: {filePath}");

        var usedRange = ws.RangeUsed();
        if (usedRange is null) return list;

        var headerRow = usedRange.FirstRow();
        var colMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var cell in headerRow.Cells())
        {
            var h = cell.GetString().Trim();
            if (!string.IsNullOrEmpty(h) && !colMap.ContainsKey(h))
                colMap[h] = cell.Address.ColumnNumber;
        }

        string Get(IXLRangeRow row, string header) =>
            colMap.TryGetValue(header, out var c) ? row.Cell(c).GetString().Trim() : "";

        var dataRows = usedRange.RowsUsed().Skip(1); // header hariç
        var fileName = Path.GetFileName(filePath);

        // Bu sayfada "Meslek Grubu" sütunu yoksa (YEDPA/MASLAK/Kadosan gibi ek sayfalar),
        // komite adını dosyanın ana Sayfa1'inden tamamla.
        string? varsayilanKomite = colMap.ContainsKey("Meslek Grubu") ? null : GetVarsayilanKomite(filePath);

        foreach (var row in dataRows)
        {
            var ticaretNo = Get(row, "Ticaret Sicil no");
            var unvan = Get(row, "Ünvan");
            if (string.IsNullOrWhiteSpace(ticaretNo) && string.IsNullOrWhiteSpace(unvan))
                continue; // tamamen boş satır

            var komite = Get(row, "Meslek Grubu");
            if (string.IsNullOrWhiteSpace(komite) && varsayilanKomite != null)
                komite = varsayilanKomite;

            list.Add(new Company
            {
                TicaretSicilNo = ticaretNo,
                Komite = komite,
                Unvan = unvan,
                Adres = Get(row, "Adres"),
                Ilce = Get(row, "İlçe"),
                NaceKod = Get(row, "Nace Kod"),
                NaceKodTanim = Get(row, "Nace Kod Tanım"),
                NeviGrup = Get(row, "Nevi Grup"),
                WebSitesi = Get(row, "Web Sitesi"),
                KurumsalTel = Get(row, "Kurumsal Tel"),
                Yetkili1 = Get(row, "Yetkili 1"),
                Yetkili2 = Get(row, "Yetkili 2"),
                Yetkili3 = Get(row, "Yetkili 3"),
                Yetkili4 = Get(row, "Yetkili 4"),
                Yetkili5 = Get(row, "Yetkili 5"),
                Durum = durum,
                KaynakDosya = fileName,
                KaynakSayfa = sheetName
            });
        }

        return list;
    }
}
