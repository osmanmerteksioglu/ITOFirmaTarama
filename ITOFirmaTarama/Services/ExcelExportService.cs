using ClosedXML.Excel;
using ITOFirmaTarama.Models;

namespace ITOFirmaTarama.Services;

/// <summary>
/// O an ekranda filtrelenmiş olan firma sonuç listesini biçimlendirilmiş bir
/// Excel (.xlsx) dosyası olarak dışa aktarır.
/// </summary>
public class ExcelExportService
{
    public void Export(string outputPath, IEnumerable<Company> firmalar)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Firmalar");

        string[] basliklar =
        {
            "Durum", "Ticaret Sicil No", "Ünvan", "Adres", "İlçe", "Komite",
            "Yetkili(ler)", "Kurumsal Tel", "Web Sitesi", "Nace Kod", "Nace Kod Tanım"
        };
        for (int i = 0; i < basliklar.Length; i++)
            ws.Cell(1, i + 1).Value = basliklar[i];

        var baslikSatiri = ws.Row(1);
        baslikSatiri.Style.Font.Bold = true;
        baslikSatiri.Style.Fill.BackgroundColor = XLColor.FromHtml("#1F2430");
        baslikSatiri.Style.Font.FontColor = XLColor.White;

        int r = 2;
        foreach (var f in firmalar)
        {
            ws.Cell(r, 1).Value = f.DurumMetni;
            ws.Cell(r, 2).Value = f.TicaretSicilNo;
            ws.Cell(r, 3).Value = f.Unvan;
            ws.Cell(r, 4).Value = f.Adres;
            ws.Cell(r, 5).Value = f.Ilce;
            ws.Cell(r, 6).Value = f.Komite;
            ws.Cell(r, 7).Value = f.YetkililerMetni;
            ws.Cell(r, 8).Value = f.KurumsalTel;
            ws.Cell(r, 9).Value = f.WebSitesi;
            ws.Cell(r, 10).Value = f.NaceKod;
            ws.Cell(r, 11).Value = f.NaceKodTanim;
            r++;
        }

        var kullanilanAlan = ws.RangeUsed();
        kullanilanAlan?.SetAutoFilter();
        ws.SheetView.FreezeRows(1);
        ws.Columns().AdjustToContents();

        // Adres/Ünvan gibi uzun metinli sütunlar aşırı genişlemesin diye üst sınır koy
        foreach (var col in ws.ColumnsUsed())
            if (col.Width > 55) col.Width = 55;

        wb.SaveAs(outputPath);
    }
}
