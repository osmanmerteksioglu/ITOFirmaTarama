using System.Globalization;
using System.Text.RegularExpressions;

namespace ITOFirmaTarama.Services;

/// <summary>
/// Türkçe metin arama/karşılaştırma yardımcıları.
///
/// Sadece tr-TR kültürüyle büyük/küçük harf duyarsız karşılaştırma yapmakla kalmaz,
/// adres ve ünvanlarda sık geçen KISALTMALARI da ortak bir forma indirger:
/// "Mahallesi", "Mahalle", "Mah.", "Mh." hepsi normalize edilince "mah" olur.
/// Böylece kullanıcı "Mimar Sinan Mahallesi" yazsa da, kayıtta "Mimar Sinan Mh."
/// geçse de eşleşme bulunur — ve tersi de geçerlidir.
///
/// Arama ifadesi birden fazla kelimeden oluşuyorsa, kelimelerin HEPSİNİN (sırası
/// önemli olmaksızın) normalize edilmiş kaynak metinde geçmesi yeterli sayılır.
/// </summary>
public static class TurkishText
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    // Sık kullanılan adres / ünvan kısaltmaları -> ortak kısa form.
    // Desenler normalize edilmiş (küçük harf, Türkçe karakterleri sadeleştirilmiş,
    // noktalama boşluğa çevrilmiş, boşlukları sadeleştirilmiş) metin üzerinde çalışır.
    private static readonly (Regex Desen, string Yerine)[] Kisaltmalar =
    {
        (new Regex(@"\bmahallesi\b|\bmahalle\b|\bmah\b|\bmh\b", RegexOptions.Compiled), "mah"),
        (new Regex(@"\bsokagi\b|\bsokak\b|\bsok\b|\bsk\b", RegexOptions.Compiled), "sok"),
        (new Regex(@"\bcaddesi\b|\bcadde\b|\bcad\b|\bcd\b", RegexOptions.Compiled), "cad"),
        (new Regex(@"\bbulvari\b|\bbulvar\b|\bbulv\b|\bblv\b", RegexOptions.Compiled), "bul"),
        (new Regex(@"\bapartmani\b|\bapartman\b|\bapt\b", RegexOptions.Compiled), "apt"),
        (new Regex(@"\bsitesi\b|\bsite\b", RegexOptions.Compiled), "site"),
        (new Regex(@"\bnumarasi\b|\bnumara\b|\bno\b|\bnu\b", RegexOptions.Compiled), "no"),
        (new Regex(@"\bblok\b|\bblk\b", RegexOptions.Compiled), "blok"),
        (new Regex(@"\bkati\b|\bkat\b", RegexOptions.Compiled), "kat"),
        (new Regex(@"\bplaza\b|\bplz\b", RegexOptions.Compiled), "plaza"),
        (new Regex(@"\blimited sirketi\b|\bltd\s*sti\b|\bltd\b", RegexOptions.Compiled), "ltd sti"),
        (new Regex(@"\banonim sirketi\b|\ba\s*s\b", RegexOptions.Compiled), "as"),
    };

    /// <summary>Metni küçük harfe indirir (tr-TR), Türkçe karakterleri ASCII'ye çevirir,
    /// noktalama işaretlerini boşlukla değiştirir, sık kısaltmaları ortak forma indirger
    /// ve boşlukları sadeleştirir.</summary>
    private static string Normalize(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";

        var t = s.Trim().ToLower(Tr);

        // Türkçe karakterleri sadeleştir: "İzmit"/"izmit", "Şişli"/"Sisli" gibi
        // yazım farkları da eşleşsin diye.
        t = t.Replace('ı', 'i').Replace('İ', 'i')
             .Replace('ş', 's').Replace('Ş', 's')
             .Replace('ğ', 'g').Replace('Ğ', 'g')
             .Replace('ü', 'u').Replace('Ü', 'u')
             .Replace('ö', 'o').Replace('Ö', 'o')
             .Replace('ç', 'c').Replace('Ç', 'c');

        // Noktalama işaretlerini boşlukla değiştir (kelime sınırlarını korumak için)
        t = Regex.Replace(t, @"[.,/\\\-_()]", " ");
        t = Regex.Replace(t, @"\s+", " ").Trim();

        foreach (var (desen, yerine) in Kisaltmalar)
            t = desen.Replace(t, yerine);

        t = Regex.Replace(t, @"\s+", " ").Trim();
        return t;
    }

    /// <summary>Kaynak metinde arama ifadesinin -kısaltma/varyasyon farkı gözetmeksizin-
    /// geçip geçmediğini döner. Arama birden fazla kelimeden oluşuyorsa hepsi (sırası
    /// önemli olmadan) kaynakta bulunmalıdır. Boş arama her zaman eşleşir.</summary>
    public static bool Contains(string? source, string? search)
    {
        if (string.IsNullOrWhiteSpace(search)) return true;
        if (string.IsNullOrWhiteSpace(source)) return false;

        var kaynakNorm = Normalize(source);
        var aramaNorm = Normalize(search);
        if (aramaNorm.Length == 0) return true;

        var kelimeler = aramaNorm.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return kelimeler.All(k => kaynakNorm.Contains(k, StringComparison.Ordinal));
    }

    public static bool Equals(string? a, string? b)
    {
        if (a is null || b is null) return a == b;
        return Normalize(a) == Normalize(b);
    }

    /// <summary>Aynı firmayı farklı yazımlarla (kısaltma, Türkçe karakter farkı, boşluk)
    /// tanımak için kullanılan tekilleştirme anahtarı üretir (ör. yinelenen kayıt tespiti).</summary>
    public static string NormalizeForKey(string? s) => Normalize(s);
}
