using System.IO;

namespace ITOFirmaTarama.Services;

/// <summary>Dosya adı oluştururken Windows'ta yasak/istenmeyen karakterleri temizleyen
/// ortak yardımcı (hem Yetki Belgesi hem Excel dışa aktarma tarafından kullanılır).</summary>
public static class DosyaAdiYardimcisi
{
    public static string Guvenli(string ham)
    {
        var gecersiz = Path.GetInvalidFileNameChars();
        var temiz = new string(ham.Where(c => !gecersiz.Contains(c)).ToArray()).Trim();
        temiz = temiz.Replace(' ', '_');
        while (temiz.Contains("__")) temiz = temiz.Replace("__", "_");
        return temiz.Length > 120 ? temiz[..120] : temiz;
    }
}
