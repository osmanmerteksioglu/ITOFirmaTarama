using System.Windows;
using ITOFirmaTarama.Models;
using ITOFirmaTarama.Services;
using ITOFirmaTarama.ViewModels;
using Microsoft.Win32;

namespace ITOFirmaTarama.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly ExcelImportService _excelService = new();

    public MainWindow()
    {
        InitializeComponent();

        _vm = new MainViewModel();
        DataContext = _vm;

        // Excel dosyası seçme diyaloğu
        _vm.DosyaSecDialogAta(() =>
        {
            var dlg = new OpenFileDialog
            {
                Title = "Komite Excel Dosyası Seç",
                Filter = "Excel Dosyaları (*.xlsx)|*.xlsx|Tüm Dosyalar (*.*)|*.*"
            };
            return dlg.ShowDialog() == true ? dlg.FileName : null;
        });

        // Sayfa / durum seçim diyaloğu
        _vm.DosyaSecimDialogAc = dosyaYolu =>
        {
            var tumSayfalar = _excelService.GetSheetNames(dosyaYolu);
            var onerilen = _excelService.GetOnerilenSayfalar(dosyaYolu);
            var tahminDurum = _excelService.TahminEtDurum(dosyaYolu);

            var dialog = new DosyaEkleWindow(dosyaYolu, tumSayfalar, onerilen, tahminDurum) { Owner = this };
            var sonuc = dialog.ShowDialog();

            if (sonuc != true)
                return (false, new List<string>(), CompanyStatus.Faal);

            return (true, dialog.SeciliSayfalar, dialog.SeciliDurum);
        };

        // Şablon bulunamazsa manuel seçim
        _vm.SablonYoluSecDialogAc = () =>
        {
            var dlg = new OpenFileDialog
            {
                Title = "Yetki Belgesi Şablonunu Seç (.docx)",
                Filter = "Word Belgesi (*.docx)|*.docx"
            };
            return dlg.ShowDialog() == true ? dlg.FileName : null;
        };
    }
}
