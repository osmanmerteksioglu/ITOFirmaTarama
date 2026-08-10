using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Input;
using ITOFirmaTarama.Models;
using ITOFirmaTarama.Services;

namespace ITOFirmaTarama.ViewModels;

public class YuklenmisDosya
{
    public string DosyaYolu { get; set; } = "";
    public string SayfaAdi { get; set; } = "";
    public CompanyStatus Durum { get; set; }
    public int KayitSayisi { get; set; }
    public string GosterimAdi => $"{Path.GetFileName(DosyaYolu)} [{SayfaAdi}] — {(Durum == CompanyStatus.Faal ? "Faal" : "Askıda")} ({KayitSayisi})";
}

public class MainViewModel : ObservableObject
{
    private readonly ExcelImportService _excelService = new();
    private readonly ExcelExportService _excelExportService = new();
    private readonly WordTemplateService _wordService = new();
    private readonly AppSettingsService _settingsService = new();

    private readonly List<Company> _tumFirmalar = new();

    public ObservableCollection<Company> Sonuclar { get; } = new();
    public ObservableCollection<SecilebilirOge> KomiteSecimleri { get; } = new();
    public ObservableCollection<SecilebilirOge> IlceSecimleri { get; } = new();
    public ObservableCollection<IlceOzet> IlceDagilimi { get; } = new();
    public ObservableCollection<YuklenmisDosya> YuklenmisDosyalar { get; } = new();

    private string _unvanMetni = "";
    public string UnvanMetni { get => _unvanMetni; set { SetProperty(ref _unvanMetni, value); Filtrele(); } }

    private string _yetkiliMetni = "";
    public string YetkiliMetni { get => _yetkiliMetni; set { SetProperty(ref _yetkiliMetni, value); Filtrele(); } }

    private string _adresMetni = "";
    public string AdresMetni { get => _adresMetni; set { SetProperty(ref _adresMetni, value); Filtrele(); } }

    private bool _faalGoster = true;
    public bool FaalGoster { get => _faalGoster; set { SetProperty(ref _faalGoster, value); Filtrele(); } }

    private bool _askidaGoster = true;
    public bool AskidaGoster { get => _askidaGoster; set { SetProperty(ref _askidaGoster, value); Filtrele(); } }

    private int _toplamSonuc;
    public int ToplamSonuc { get => _toplamSonuc; set => SetProperty(ref _toplamSonuc, value); }

    private int _faalSonucSayisi;
    public int FaalSonucSayisi { get => _faalSonucSayisi; set => SetProperty(ref _faalSonucSayisi, value); }

    private int _askidaSonucSayisi;
    public int AskidaSonucSayisi { get => _askidaSonucSayisi; set => SetProperty(ref _askidaSonucSayisi, value); }

    private Company? _secilenFirma;
    public Company? SecilenFirma { get => _secilenFirma; set => SetProperty(ref _secilenFirma, value); }

    private string _durumMesaji = "Başlamak için soldan Excel dosyası ekleyin.";
    public string DurumMesaji { get => _durumMesaji; set => SetProperty(ref _durumMesaji, value); }

    public ICommand DosyaEkleCommand { get; }
    public ICommand FiltreleCommand { get; }
    public ICommand TumKomiteleriSecCommand { get; }
    public ICommand TumKomiteleriKaldirCommand { get; }
    public ICommand TumIlceleriSecCommand { get; }
    public ICommand TumIlceleriKaldirCommand { get; }
    public ICommand YetkiBelgesiOlusturCommand { get; }
    public ICommand DosyaKaldirCommand { get; }
    public ICommand ExcelDisaAktarCommand { get; }

    // Excel Ekle dialog'unu açması için MainWindow'a devredilen fonksiyon
    public Func<string, (bool DevamEt, List<string> SeciliSayfalar, CompanyStatus Durum)>? DosyaSecimDialogAc { get; set; }
    public Func<string?>? SablonYoluSecDialogAc { get; set; }
    public Func<string?>? CiktiKlasoruSecDialogAc { get; set; }

    private string _sablonYolu;
    private string _ciktiKlasoru;

    public MainViewModel()
    {
        var ayarlar = _settingsService.Yukle();

        var uygulamaKlasoru = AppDomain.CurrentDomain.BaseDirectory;
        _sablonYolu = !string.IsNullOrWhiteSpace(ayarlar.SablonYolu) && File.Exists(ayarlar.SablonYolu)
            ? ayarlar.SablonYolu!
            : Path.Combine(uygulamaKlasoru, "Templates", "Yetki_Belgesi_Sablon.docx");

        _ciktiKlasoru = !string.IsNullOrWhiteSpace(ayarlar.CiktiKlasoru)
            ? ayarlar.CiktiKlasoru!
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Yetki Belgeleri");

        DosyaEkleCommand = new RelayCommand(DosyaEkle);
        FiltreleCommand = new RelayCommand(Filtrele);
        TumKomiteleriSecCommand = new RelayCommand(() => { SetTumu(KomiteSecimleri, true); Filtrele(); });
        TumKomiteleriKaldirCommand = new RelayCommand(() => { SetTumu(KomiteSecimleri, false); Filtrele(); });
        TumIlceleriSecCommand = new RelayCommand(() => { SetTumu(IlceSecimleri, true); Filtrele(); });
        TumIlceleriKaldirCommand = new RelayCommand(() => { SetTumu(IlceSecimleri, false); Filtrele(); });
        YetkiBelgesiOlusturCommand = new RelayCommand(YetkiBelgesiOlustur, _ => SecilenFirma != null);
        DosyaKaldirCommand = new RelayCommand(param => DosyaKaldir(param as YuklenmisDosya));
        ExcelDisaAktarCommand = new RelayCommand(ExcelDisaAktar, _ => Sonuclar.Count > 0);

        // Önceden içe aktarılmış dosyaları yeniden yükle
        foreach (var kayit in ayarlar.Dosyalar)
        {
            if (File.Exists(kayit.DosyaYolu))
                IceAktarVeEkle(kayit.DosyaYolu, kayit.SayfaAdi, kayit.Durum, ayarlariKaydet: false);
        }
        Filtrele();
    }

    private static void SetTumu(IEnumerable<SecilebilirOge> liste, bool deger)
    {
        foreach (var o in liste) o.Secili = deger;
    }

    private void DosyaEkle(object? _)
    {
        var dosyaYolu = DosyaSecDialogAc();
        if (string.IsNullOrEmpty(dosyaYolu)) return;

        List<string> sayfalar;
        CompanyStatus durum;
        try
        {
            var tumSayfalar = _excelService.GetSheetNames(dosyaYolu);
            var onerilen = _excelService.GetOnerilenSayfalar(dosyaYolu);
            var tahminDurum = _excelService.TahminEtDurum(dosyaYolu);

            if (DosyaSecimDialogAc == null)
            {
                sayfalar = onerilen;
                durum = tahminDurum;
            }
            else
            {
                var sonuc = DosyaSecimDialogAc(dosyaYolu);
                if (!sonuc.DevamEt) return;
                sayfalar = sonuc.SeciliSayfalar.Count > 0 ? sonuc.SeciliSayfalar : onerilen;
                durum = sonuc.Durum;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Dosya okunamadı:\n{ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
            return;
        }

        foreach (var sayfa in sayfalar)
            IceAktarVeEkle(dosyaYolu, sayfa, durum, ayarlariKaydet: true);

        Filtrele();
    }

    private Func<string?> DosyaSecDialogAc = () => null; // MainWindow.xaml.cs içinde atanır

    public void DosyaSecDialogAta(Func<string?> fn) => DosyaSecDialogAc = fn;

    private void IceAktarVeEkle(string dosyaYolu, string sayfaAdi, CompanyStatus durum, bool ayarlariKaydet)
    {
        try
        {
            var yeniKayitlar = _excelService.Import(dosyaYolu, sayfaAdi, durum);
            _tumFirmalar.AddRange(yeniKayitlar);

            YuklenmisDosyalar.Add(new YuklenmisDosya
            {
                DosyaYolu = dosyaYolu,
                SayfaAdi = sayfaAdi,
                Durum = durum,
                KayitSayisi = yeniKayitlar.Count
            });

            RebuildKomiteVeIlceListeleri();
            DurumMesaji = $"{yeniKayitlar.Count} kayıt eklendi: {Path.GetFileName(dosyaYolu)} [{sayfaAdi}]";

            if (ayarlariKaydet) AyarlariKaydet();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"'{sayfaAdi}' sayfası içe aktarılamadı:\n{ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void DosyaKaldir(YuklenmisDosya? dosya)
    {
        if (dosya is null) return;
        _tumFirmalar.RemoveAll(c => c.KaynakDosya == Path.GetFileName(dosya.DosyaYolu) && c.KaynakSayfa == dosya.SayfaAdi);
        YuklenmisDosyalar.Remove(dosya);
        RebuildKomiteVeIlceListeleri();
        Filtrele();
        AyarlariKaydet();
    }

    private void AyarlariKaydet()
    {
        var ayarlar = new AppSettings
        {
            SablonYolu = _sablonYolu,
            CiktiKlasoru = _ciktiKlasoru,
            Dosyalar = YuklenmisDosyalar.Select(d => new IceAktarilanDosya
            {
                DosyaYolu = d.DosyaYolu,
                SayfaAdi = d.SayfaAdi,
                Durum = d.Durum
            }).ToList()
        };
        _settingsService.Kaydet(ayarlar);
    }

    private void RebuildKomiteVeIlceListeleri()
    {
        var mevcutKomiteler = KomiteSecimleri.ToDictionary(k => k.Ad, k => k.Secili);
        var mevcutIlceler = IlceSecimleri.ToDictionary(i => i.Ad, i => i.Secili);

        KomiteSecimleri.Clear();
        foreach (var k in _tumFirmalar.Select(c => c.Komite).Where(k => !string.IsNullOrWhiteSpace(k)).Distinct().OrderBy(k => k))
            KomiteSecimleri.Add(new SecilebilirOge { Ad = k, Secili = mevcutKomiteler.TryGetValue(k, out var s) ? s : true });

        IlceSecimleri.Clear();
        foreach (var i in _tumFirmalar.Select(c => c.Ilce).Where(i => !string.IsNullOrWhiteSpace(i)).Distinct().OrderBy(i => i))
            IlceSecimleri.Add(new SecilebilirOge { Ad = i, Secili = mevcutIlceler.TryGetValue(i, out var s) ? s : true });

        // Checkbox değişince otomatik filtrele
        foreach (var k in KomiteSecimleri) k.PropertyChanged += (_, __) => Filtrele();
        foreach (var i in IlceSecimleri) i.PropertyChanged += (_, __) => Filtrele();
    }

    public void Filtrele()
    {
        var secilenKomiteler = KomiteSecimleri.Where(k => k.Secili).Select(k => k.Ad).ToHashSet();
        var secilenIlceler = IlceSecimleri.Where(i => i.Secili).Select(i => i.Ad).ToHashSet();

        var sonuc = _tumFirmalar.Where(c =>
                (secilenKomiteler.Count == 0 || secilenKomiteler.Contains(c.Komite)) &&
                (secilenIlceler.Count == 0 || secilenIlceler.Contains(c.Ilce)) &&
                ((FaalGoster && c.Durum == CompanyStatus.Faal) || (AskidaGoster && c.Durum == CompanyStatus.Askida)) &&
                TurkishText.Contains(c.Unvan, UnvanMetni) &&
                TurkishText.Contains(c.Adres, AdresMetni) &&
                (string.IsNullOrWhiteSpace(YetkiliMetni) || c.TumYetkililer.Any(y => TurkishText.Contains(y, YetkiliMetni))))
            .ToList();

        sonuc = Tekillestir(sonuc)
            .OrderBy(c => c.Ilce).ThenBy(c => c.Unvan)
            .ToList();

        Sonuclar.Clear();
        foreach (var s in sonuc) Sonuclar.Add(s);

        ToplamSonuc = sonuc.Count;
        FaalSonucSayisi = sonuc.Count(c => c.Durum == CompanyStatus.Faal);
        AskidaSonucSayisi = sonuc.Count(c => c.Durum == CompanyStatus.Askida);

        IlceDagilimi.Clear();
        foreach (var g in sonuc.GroupBy(c => c.Ilce).OrderByDescending(g => g.Count()).ThenBy(g => g.Key))
            IlceDagilimi.Add(new IlceOzet { Ilce = g.Key, Adet = g.Count() });
    }

    /// <summary>Aynı firmanın farklı dosya/sayfalardan birden fazla kez eklenmiş olma
    /// ihtimaline karşı sonuç listesini tekilleştirir. Eşleşme önce Ticaret Sicil No'ya
    /// göre yapılır (varsa); sicil no boşsa Ünvan'a göre (kısaltma/Türkçe karakter
    /// farkına duyarsız) eşleştirilir. Birden fazla kopya bulunursa, alanları en dolu
    /// olan kayıt tutulur.</summary>
    private static List<Company> Tekillestir(IEnumerable<Company> kaynak)
    {
        var secilenler = new Dictionary<string, Company>();
        foreach (var firma in kaynak)
        {
            var anahtar = TekillestirmeAnahtari(firma);
            if (!secilenler.TryGetValue(anahtar, out var mevcut) || BilgiSkoru(firma) > BilgiSkoru(mevcut))
                secilenler[anahtar] = firma;
        }
        return secilenler.Values.ToList();
    }

    private static string TekillestirmeAnahtari(Company c)
    {
        if (!string.IsNullOrWhiteSpace(c.TicaretSicilNo))
            return "sicil:" + c.TicaretSicilNo.Trim().TrimStart('0');
        return "unvan:" + TurkishText.NormalizeForKey(c.Unvan);
    }

    /// <summary>Bir kaydın ne kadar "dolu" (bilgi bakımından zengin) olduğunu, dolu alan
    /// sayısına göre puanlar; tekilleştirmede yinelenen kayıtlardan hangisinin
    /// tutulacağına bu puana göre karar verilir.</summary>
    private static int BilgiSkoru(Company c)
    {
        int skor = 0;
        if (!string.IsNullOrWhiteSpace(c.Adres)) skor++;
        if (!string.IsNullOrWhiteSpace(c.Ilce)) skor++;
        if (!string.IsNullOrWhiteSpace(c.Komite)) skor++;
        if (!string.IsNullOrWhiteSpace(c.NaceKod)) skor++;
        if (!string.IsNullOrWhiteSpace(c.NaceKodTanim)) skor++;
        if (!string.IsNullOrWhiteSpace(c.WebSitesi)) skor++;
        if (!string.IsNullOrWhiteSpace(c.KurumsalTel)) skor++;
        skor += c.TumYetkililer.Count();
        return skor;
    }

    private void YetkiBelgesiOlustur(object? _)
    {
        if (SecilenFirma is null) return;

        if (!File.Exists(_sablonYolu))
        {
            var secilen = SablonYoluSecDialogAc?.Invoke();
            if (string.IsNullOrEmpty(secilen))
            {
                MessageBox.Show("Yetki belgesi şablonu bulunamadı. Lütfen şablon dosyasını seçin.",
                    "Şablon bulunamadı", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            _sablonYolu = secilen;
        }

        try
        {
            Directory.CreateDirectory(_ciktiKlasoru);
            var dosyaAdiTemel = _wordService.GuvenliDosyaAdi(SecilenFirma.Unvan);
            var ciktiYolu = Path.Combine(_ciktiKlasoru, $"YetkiBelgesi_{dosyaAdiTemel}_{DateTime.Now:yyyyMMdd_HHmm}.docx");

            _wordService.FillTemplate(_sablonYolu, ciktiYolu, SecilenFirma.TicaretSicilNo, SecilenFirma.Unvan);

            AyarlariKaydet();
            DurumMesaji = $"Yetki belgesi oluşturuldu: {ciktiYolu}";

            var ac = MessageBox.Show(
                $"Yetki belgesi oluşturuldu:\n{ciktiYolu}\n\nKlasörü açmak ister misiniz?",
                "Başarılı", MessageBoxButton.YesNo, MessageBoxImage.Information);

            if (ac == MessageBoxResult.Yes)
                System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{ciktiYolu}\"");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Yetki belgesi oluşturulamadı:\n{ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private void ExcelDisaAktar(object? _)
    {
        if (Sonuclar.Count == 0)
        {
            MessageBox.Show("Dışa aktarılacak sonuç yok. Önce bir filtre uygulayın.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            var klasor = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "İTO Firma Tarama", "Excel Aktarımlar");
            Directory.CreateDirectory(klasor);

            var dosyaAdi = OnerilenExcelDosyaAdi() + ".xlsx";
            var ciktiYolu = Path.Combine(klasor, dosyaAdi);

            _excelExportService.Export(ciktiYolu, Sonuclar);

            DurumMesaji = $"Excel'e aktarıldı ({Sonuclar.Count} firma): {ciktiYolu}";

            var ac = MessageBox.Show(
                $"Excel dosyası oluşturuldu ({Sonuclar.Count} firma):\n{ciktiYolu}\n\nKlasörü açmak ister misiniz?",
                "Başarılı", MessageBoxButton.YesNo, MessageBoxImage.Information);

            if (ac == MessageBoxResult.Yes)
                System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{ciktiYolu}\"");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Excel dosyası oluşturulamadı:\n{ex.Message}", "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>Uygulanan filtreye göre otomatik, anlamlı bir dosya adı üretir.
    /// Örn: Firma_Listesi_54_Komite_Kadikoy_Faal_20260810_1432</summary>
    private string OnerilenExcelDosyaAdi()
    {
        var parcalar = new List<string> { "Firma_Listesi" };

        var seciliKomiteler = KomiteSecimleri.Where(k => k.Secili).ToList();
        if (seciliKomiteler.Count > 0 && seciliKomiteler.Count < KomiteSecimleri.Count)
        {
            parcalar.Add(seciliKomiteler.Count == 1
                ? seciliKomiteler[0].Ad
                : $"{seciliKomiteler.Count}_Komite");
        }

        var seciliIlceler = IlceSecimleri.Where(i => i.Secili).ToList();
        if (seciliIlceler.Count > 0 && seciliIlceler.Count < IlceSecimleri.Count)
        {
            parcalar.Add(seciliIlceler.Count == 1
                ? seciliIlceler[0].Ad
                : $"{seciliIlceler.Count}_Ilce");
        }

        if (FaalGoster && !AskidaGoster) parcalar.Add("Faal");
        else if (!FaalGoster && AskidaGoster) parcalar.Add("Askida");

        if (!string.IsNullOrWhiteSpace(UnvanMetni)) parcalar.Add($"Unvan-{UnvanMetni.Trim()}");
        if (!string.IsNullOrWhiteSpace(AdresMetni)) parcalar.Add($"Adres-{AdresMetni.Trim()}");
        if (!string.IsNullOrWhiteSpace(YetkiliMetni)) parcalar.Add($"Yetkili-{YetkiliMetni.Trim()}");

        parcalar.Add(DateTime.Now.ToString("yyyyMMdd_HHmm"));

        return DosyaAdiYardimcisi.Guvenli(string.Join("_", parcalar));
    }
}
