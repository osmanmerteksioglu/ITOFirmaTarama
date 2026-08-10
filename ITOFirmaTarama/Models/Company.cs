namespace ITOFirmaTarama.Models;

public enum CompanyStatus
{
    Faal,
    Askida
}

public class Company
{
    public string TicaretSicilNo { get; set; } = "";
    public string Komite { get; set; } = "";
    public string Unvan { get; set; } = "";
    public string Adres { get; set; } = "";
    public string Ilce { get; set; } = "";
    public string NaceKod { get; set; } = "";
    public string NaceKodTanim { get; set; } = "";
    public string NeviGrup { get; set; } = "";
    public string WebSitesi { get; set; } = "";
    public string KurumsalTel { get; set; } = "";
    public string Yetkili1 { get; set; } = "";
    public string Yetkili2 { get; set; } = "";
    public string Yetkili3 { get; set; } = "";
    public string Yetkili4 { get; set; } = "";
    public string Yetkili5 { get; set; } = "";
    public CompanyStatus Durum { get; set; } = CompanyStatus.Faal;
    public string KaynakDosya { get; set; } = "";
    public string KaynakSayfa { get; set; } = "";

    public string DurumMetni => Durum == CompanyStatus.Faal ? "Faal" : "Askıda";

    public IEnumerable<string> TumYetkililer =>
        new[] { Yetkili1, Yetkili2, Yetkili3, Yetkili4, Yetkili5 }
            .Where(y => !string.IsNullOrWhiteSpace(y));

    public string YetkililerMetni => string.Join(", ", TumYetkililer);
}
