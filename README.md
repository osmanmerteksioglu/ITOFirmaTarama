# İTO Komite Firma Tarama

Komite Excel listelerini birleştirip filtreleyen ve seçilen firma için "Seçim Yetki
Belgesi" dilekçesini otomatik dolduran WPF (Windows) masaüstü uygulaması.

## 1) Kurulum (Visual Studio)

1. **Visual Studio 2022** kurulu değilse indirin (Community sürümü ücretsiz).
   Kurulum sırasında **".NET masaüstü geliştirme" (".NET desktop development")**
   iş yükünü işaretlediğinizden emin olun.
2. Bu klasördeki `ITOFirmaTarama.sln` dosyasına çift tıklayıp Visual Studio'da açın.
   - Alternatif: Visual Studio'yu açın → **Dosya Aç → Proje/Çözüm** → `ITOFirmaTarama.sln`.
3. Visual Studio ilk açılışta NuGet paketlerini (ClosedXML, DocumentFormat.OpenXml)
   otomatik indirecektir. İnternet bağlantınız olduğundan emin olun. Manuel gerekirse:
   - Çözüm Gezgini'nde projeye sağ tık → **NuGet Paketlerini Yönet** → Gözat sekmesinden
     `ClosedXML` ve `DocumentFormat.OpenXml` paketlerini yükleyin.
4. Üstteki yeşil **▶ Başlat (F5)** tuşuna basın. Uygulama açılmalı.

## 2) İlk kullanım

1. Sol üstten **"+ Excel Dosyası Ekle"** butonuna basın, bir komite dosyasını seçin
   (ör. `19_-_MALİ_MÜŞAVİRLİK_-_FAAL.xlsx`).
2. Açılan pencerede:
   - **Durum**: dosya adında "ASKI" geçiyorsa otomatik "Askıda" işaretlenir, siz de
     elle değiştirebilirsiniz.
   - **Sayfa(lar)**: genelde sadece `Sayfa1` işaretli gelir (asıl firma listesi).
     Dosyada başka sekmeler varsa (ör. `52` ve `54` dosyalarındaki YEDPA/MASLAK/Kadosan
     sekmeleri) isterseniz onları da işaretleyip ayrıca içe aktarabilirsiniz.
   - **İçe Aktar**'a basın.
3. Bunu elinizdeki tüm komite dosyaları için (FAAL ve varsa ASKI) tekrarlayın.
   Uygulama hangi dosyaları yüklediğinizi hatırlar; bir sonraki açılışta otomatik
   yeniden okunurlar (kaynak Excel dosyasını güncellerseniz değişiklik yansır).
4. Soldaki **Komite**, **İlçe**, **Durum**, **Ünvan**, **Yetkili**, **Adres**
   filtrelerini kullanarak arama yapın. Sonuçlar sağda anında güncellenir; üstte
   toplam/faal/askıda sayıları ve ilçeye göre dağılım görünür.
5. Tablodan bir firmaya tıklayın, sağ alttaki **"Seçili Firma İçin Yetki Belgesi
   Oluştur"** butonuna basın. Belge `Belgelerim\Yetki Belgeleri` klasörüne
   `YetkiBelgesi_<Ünvan>_<tarih>.docx` adıyla kaydedilir ve klasörü açmanız
   sorulur.

## 3) Yetki belgesi doldurma kuralı

Şablondaki cümle:

> "...**\_\_\_\_\_\_\_\_** ticaret sicil numarasında kayıtlı **\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_**
> unvanlı firmamız adına ... **\_\_\_\_\_\_\_** kimlik numaralı **\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_\_**
> oy kullanacaktır."

- **1. boşluk → Ticaret Sicil No** (otomatik dolduruluyor)
- **2. boşluk → Ünvan** (otomatik dolduruluyor)
- **3. ve 4. boşluk** (yetkilinin kimlik no ve adı-soyadı) **kasıtlı olarak boş
  bırakılıyor** — elle doldurulacak.

Şablon dosyası `Templates/Yetki_Belgesi_Sablon.docx` içinde duruyor. Farklı bir
şablon kullanmak isterseniz o dosyanın üzerine yazabilir ya da uygulama şablonu
bulamadığında açılan "dosya seç" penceresinden başka bir şablon gösterebilirsiniz.
**Şablon metnini değiştirirseniz** "ticaret sicil numarasında" ifadesi ve
boşlukların sırası aynı kalmalı, aksi halde otomatik doldurma çalışmaz.

## 4) Proje yapısı

```
ITOFirmaTarama/
  Models/          Company, filtre/seçim modelleri
  Services/
    ExcelImportService.cs   Excel okuma (ClosedXML), sütun adına göre eşleme
    WordTemplateService.cs  Word şablonunu doldurma (OpenXML SDK)
    AppSettingsService.cs   Hangi dosyaların yüklü olduğunu %AppData%'da saklar
    TurkishText.cs          Türkçe karakterlere duyarlı arama (İ/i, I/ı)
  ViewModels/
    MainViewModel.cs        Filtreleme mantığının tamamı burada
  Views/
    MainWindow.xaml(.cs)    Ana ekran
    DosyaEkleWindow.xaml(.cs)  Dosya içe aktarma penceresi (sayfa/durum seçimi)
  Templates/
    Yetki_Belgesi_Sablon.docx  Word şablonu (uygulamayla birlikte kopyalanır)
```

## 5) Bilinen sınırlamalar / ileride eklenebilecekler

- **Sütun adları değişirse**: içe aktarma sütun **başlığına göre** eşleştiği için
  (`Ticaret Sicil no`, `Ünvan`, `İlçe`, ...) sütun sırası değişse bile çalışır;
  ama başlık **metni** değişirse (ör. "Ünvan" yerine "Firma Adı") o sütun boş
  gelir. Gerekirse `ExcelImportService.cs` içindeki metin eşleşmelerini güncelleyin.
- **Aynı firma birden fazla komitede** olabilir (bir firma birden fazla meslek
  grubuna kayıtlı olabilir) — bu normal kabul edilip mükerrer kayıt silinmiyor;
  isterseniz "Ticaret Sicil No + Komite" bazında tekilleştirme eklenebilir.
- **Toplu yetki belgesi** (filtrelenen tüm firmalar için tek seferde belge
  üretme) şu an yok, istenirse kolayca eklenir.
- **Excel'e/CSV'ye aktarma** (filtrelenmiş sonuç listesini dışa aktarma) şu an yok.
- Uygulama şu an **tek kullanıcılı, yerel** çalışıyor (veriler sadece kendi
  bilgisayarınızda, bellek + ayar dosyasında tutuluyor); ekip olarak ortak
  kullanmak isterseniz paylaşımlı bir veritabanına taşımak gerekir.

Bunlardan istediğinizi söyleyin, bir sonraki adımda ekleyelim.
