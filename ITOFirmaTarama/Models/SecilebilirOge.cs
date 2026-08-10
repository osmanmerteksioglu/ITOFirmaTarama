using ITOFirmaTarama.ViewModels;

namespace ITOFirmaTarama.Models;

/// <summary>
/// Komite / İlçe checkbox listeleri için: bir etiket + seçili olup olmadığı.
/// </summary>
public class SecilebilirOge : ObservableObject
{
    public string Ad { get; set; } = "";

    private bool _secili = true;
    public bool Secili
    {
        get => _secili;
        set => SetProperty(ref _secili, value);
    }
}

public class IlceOzet
{
    public string Ilce { get; set; } = "";
    public int Adet { get; set; }
}

/// <summary>
/// Bir dosyanın içe aktarılmış kaydı (ayarlarda saklanır, uygulama açılışında yeniden okunur).
/// </summary>
public class IceAktarilanDosya
{
    public string DosyaYolu { get; set; } = "";
    public string SayfaAdi { get; set; } = "";
    public CompanyStatus Durum { get; set; }
}
