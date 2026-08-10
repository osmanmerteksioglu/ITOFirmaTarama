using System.IO;
using System.Text.RegularExpressions;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace ITOFirmaTarama.Services;

/// <summary>
/// "Seçim Yetki Belgesi" dilekçe şablonunu doldurur.
///
/// Şablondaki cümle: "...________ ticaret sicil numarasında kayıtlı ________ unvanlı
/// firmamız adına ... ________ kimlik numaralı ________ oy kullanacaktır."
///
/// Kural: 1. boşluk = Ticaret Sicil No, 2. boşluk = Ünvan. Diğer boşluklar
/// (kimlik no, yetkili ad-soyad) kasıtlı olarak DOLDURULMAZ, elle yazılmak üzere
/// boş bırakılır.
///
/// Not: Word bir paragrafın metnini görünürde tek parça gibi göstersede, dosya
/// içinde birden fazla "run" (metin parçası) olarak saklayabilir - imla denetimi,
/// otomatik düzeltme gibi nedenlerle. Boşluklardan biri iki run'ın arasında
/// bölünmüş olabilir. Bu yüzden ilgili paragrafın TÜM metnini birleştirip,
/// boşlukları değiştirdikten sonra paragrafı ilk run'ın biçimini koruyarak
/// tek bir run halinde yeniden yazıyoruz.
/// </summary>
public class WordTemplateService
{
    private static readonly Regex BlankRegex = new("_{3,}", RegexOptions.Compiled);

    public void FillTemplate(string templatePath, string outputPath, string ticaretSicilNo, string unvan)
    {
        if (!File.Exists(templatePath))
            throw new FileNotFoundException("Yetki belgesi şablonu bulunamadı.", templatePath);

        File.Copy(templatePath, outputPath, overwrite: true);

        using var doc = WordprocessingDocument.Open(outputPath, true);
        var body = doc.MainDocumentPart?.Document?.Body
            ?? throw new InvalidOperationException("Şablon dosyasının içeriği okunamadı.");

        bool dolduruldu = false;

        foreach (var para in body.Elements<Paragraph>())
        {
            var fullText = string.Concat(para.Descendants<Text>().Select(t => t.Text));

            // Doldurulacak boşlukları içeren cümleyi bul (şablon metniyle eşleşen anahtar ifade)
            if (!fullText.Contains("ticaret sicil numarasında", StringComparison.OrdinalIgnoreCase))
                continue;

            int blankIndex = 0;
            var newText = BlankRegex.Replace(fullText, m =>
            {
                blankIndex++;
                return blankIndex switch
                {
                    1 => ticaretSicilNo,   // 1. boşluk: Ticaret Sicil No
                    2 => unvan,            // 2. boşluk: Ünvan
                    _ => m.Value           // diğerleri (kimlik no, ad soyad): dokunma
                };
            });

            // İlk run'ın biçimini (font, boyut vb.) koru, paragrafı tek run olarak yeniden yaz
            var ilkRun = para.Elements<Run>().FirstOrDefault();
            var runProps = ilkRun?.RunProperties?.CloneNode(true) as RunProperties;

            foreach (var run in para.Elements<Run>().ToList())
                run.Remove();

            var yeniRun = new Run();
            if (runProps != null) yeniRun.RunProperties = runProps;
            yeniRun.Append(new Text(newText) { Space = SpaceProcessingModeValues.Preserve });
            para.Append(yeniRun);

            dolduruldu = true;
        }

        doc.MainDocumentPart!.Document.Save();

        if (!dolduruldu)
            throw new InvalidOperationException(
                "Şablonda beklenen 'ticaret sicil numarasında' ifadesi bulunamadı. " +
                "Şablon metni değiştirilmiş olabilir.");
    }

    /// <summary>Dosya adı için güvenli hale getirir (Windows'ta yasak karakterleri temizler).</summary>
    public string GuvenliDosyaAdi(string unvan) => DosyaAdiYardimcisi.Guvenli(unvan);
}
