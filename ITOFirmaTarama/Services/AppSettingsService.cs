using System.IO;
using System.Text.Json;
using ITOFirmaTarama.Models;

namespace ITOFirmaTarama.Services;

public class AppSettings
{
    public List<IceAktarilanDosya> Dosyalar { get; set; } = new();
    public string? SablonYolu { get; set; }
    public string? CiktiKlasoru { get; set; }
}

/// <summary>
/// Hangi Excel dosyalarının (ve hangi sayfalarının, hangi durumla) içe aktarıldığını
/// %AppData%\ITOFirmaTarama\ayarlar.json içinde saklar. Uygulama her açıldığında
/// bu listedeki dosyalar diskten yeniden okunur (kaynak Excel'ler güncellenmiş olabilir).
/// </summary>
public class AppSettingsService
{
    private readonly string _dosyaYolu;

    public AppSettingsService()
    {
        var klasor = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "ITOFirmaTarama");
        Directory.CreateDirectory(klasor);
        _dosyaYolu = Path.Combine(klasor, "ayarlar.json");
    }

    public AppSettings Yukle()
    {
        if (!File.Exists(_dosyaYolu)) return new AppSettings();
        try
        {
            var json = File.ReadAllText(_dosyaYolu);
            return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Kaydet(AppSettings settings)
    {
        var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_dosyaYolu, json);
    }
}
