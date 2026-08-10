using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using ITOFirmaTarama.Models;
using ITOFirmaTarama.ViewModels;

namespace ITOFirmaTarama.Views;

public class DosyaEkleViewModel : ObservableObject
{
    public string DosyaAdi { get; set; } = "";
    public ObservableCollection<SecilebilirOge> Sayfalar { get; } = new();

    private bool _faalSecili = true;
    public bool FaalSecili
    {
        get => _faalSecili;
        set { SetProperty(ref _faalSecili, value); if (value) AskidaSecili = false; }
    }

    private bool _askidaSecili;
    public bool AskidaSecili
    {
        get => _askidaSecili;
        set { SetProperty(ref _askidaSecili, value); if (value) FaalSecili = false; }
    }
}

public partial class DosyaEkleWindow : Window
{
    public DosyaEkleViewModel Vm { get; }
    public bool DevamEt { get; private set; }

    public DosyaEkleWindow(string dosyaYolu, List<string> tumSayfalar, List<string> onerilenSayfalar, CompanyStatus tahminDurum)
    {
        InitializeComponent();

        Vm = new DosyaEkleViewModel { DosyaAdi = Path.GetFileName(dosyaYolu) };
        Vm.FaalSecili = tahminDurum == CompanyStatus.Faal;
        Vm.AskidaSecili = tahminDurum == CompanyStatus.Askida;

        foreach (var s in tumSayfalar)
            Vm.Sayfalar.Add(new SecilebilirOge { Ad = s, Secili = onerilenSayfalar.Contains(s) });

        DataContext = Vm;
    }

    public List<string> SeciliSayfalar => Vm.Sayfalar.Where(s => s.Secili).Select(s => s.Ad).ToList();
    public CompanyStatus SeciliDurum => Vm.FaalSecili ? CompanyStatus.Faal : CompanyStatus.Askida;

    private void Aktar_Click(object sender, RoutedEventArgs e)
    {
        if (SeciliSayfalar.Count == 0)
        {
            MessageBox.Show("En az bir sayfa seçmelisiniz.", "Uyarı", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        DevamEt = true;
        DialogResult = true;
    }

    private void Vazgec_Click(object sender, RoutedEventArgs e)
    {
        DevamEt = false;
        DialogResult = false;
    }
}
