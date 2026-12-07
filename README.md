# Saat Dükkanı

Unity ile geliştirilen, telefonda (dikey ekran) oynanan bir saat dükkanı işletme oyunu.
Mahalle arasında markasız, ucuz saatler satan küçük bir dükkanla başlarsın; müşterilerle pazarlık
ederek para ve itibar kazanır, dükkanını geliştirir ve sonunda Nişantaşı'nda lüks saat satarsın.

Bu ilk sürümdür. Oyun gün gün geliştirilecek.

---

## İçindekiler

1. [Kurulum ve oynama](#1-kurulum-ve-oynama)
2. [Telefonda deneme (Android)](#2-telefonda-deneme-android)
3. [Oyun nasıl oynanır?](#3-oyun-nasıl-oynanır)
4. [Proje yapısı](#4-proje-yapısı)
5. [Oyunu değiştirmek: neyi nereden ayarlarım?](#5-oyunu-değiştirmek-neyi-nereden-ayarlarım)
6. [Testler](#6-testler)
7. [Sorun giderme](#7-sorun-giderme)
8. [Sonraki adımlar için fikirler](#8-sonraki-adımlar-için-fikirler)

---

## 1. Kurulum ve oynama

### Adım 1: Unity'yi kur (bir kerelik)

1. [unity.com/download](https://unity.com/download) adresinden **Unity Hub**'ı indir ve kur.
2. Hub'ı aç ve Unity hesabınla giriş yap (hesabın yoksa ücretsiz oluşturabilirsin). Lisans sorulursa ücretsiz
   **Personal** lisansı seç.
3. **Installs → Install Editor** → **Unity 6.3 LTS (6000.3.x)** sürümünü seç.
4. Eklenecek modüllerde şunları işaretle:
   - **Android Build Support** (altındaki **OpenJDK** ve **Android SDK & NDK Tools** ile): telefonda denemek için.
   - **Microsoft Visual Studio Community**: kodu açıp okumak için. İsteğe bağlıdır, zaten yüklüyse gerekmez.
5. **Install**'a bas. Kurulum birkaç GB indirir, biraz sürebilir.

### Adım 2: Projeyi GitHub'dan indir

Depo gizli (private) olduğu için iki yolda da GitHub hesabınla giriş yapman gerekir.

**Yol A: GitHub Desktop (önerilen).** Oyunu gün gün geliştireceğimiz için en rahat yol budur; yeni güncellemeleri tek tıkla alırsın.

1. [desktop.github.com](https://desktop.github.com) adresinden GitHub Desktop'ı indir, kur ve GitHub hesabınla giriş yap.
2. **File → Clone repository** → listeden **Saat-oyunu**'nu seç.
3. **Local path** olarak kısa bir yol seç, örneğin `C:\Unity\Saat-oyunu` → **Clone**.

**Yol B: ZIP olarak indir (hızlı deneme).**

1. Tarayıcıda [github.com/rhymer263-netizen/Saat-oyunu](https://github.com/rhymer263-netizen/Saat-oyunu) sayfasını aç.
2. Yeşil **Code** butonu → **Download ZIP**.
3. ZIP dosyasına sağ tıkla → **Tümünü ayıkla** → örneğin `C:\Unity\` klasörüne çıkar.

Doğru klasör, içinde **Assets**, **Packages** ve **ProjectSettings** klasörlerinin doğrudan bulunduğu klasördür
(ZIP bazen bunları bir klasör daha içine koyar).

> **İpucu:** Projeyi Masaüstü ya da Belgeler gibi OneDrive ile eşitlenen klasörlere koyma. Unity binlerce küçük dosya
> üretir; eşitleme yavaşlar ve sorun çıkabilir. `C:\Unity\` gibi kısa bir yol en iyisidir.
> Mac'te kendi kullanıcı klasöründe `Unity/Saat-oyunu` gibi bir yer seçebilirsin.

### Adım 3: Unity Hub'da aç

1. Unity Hub → **Projects** → sağ üstteki **Add** okuna tıkla → **Add project from disk**.
2. Adım 2'deki klasörü seç (içinde Assets olan klasör) → **Add Project**.
3. Proje listede görünür. Yanında sürüm uyarısı çıkarsa sürüm yazısına tıklayıp yüklediğin **6000.3.x** sürümünü seç.
   Sürüm değişikliğiyle ilgili bir soru gelirse onayla.
4. Projeye tıkla. İlk açılış birkaç dakika sürebilir, çünkü Unity `Library` klasörünü hazırlar.

İlk açılışta kurulum kendiliğinden yapılır:

- `Assets/Scenes/Main.unity` sahnesi oluşturulup açılır,
- sahne derleme listesine eklenir,
- uygulama adı **Saat Dükkanı**, ekran yönü **dikey** olarak ayarlanır.

Bu adım bir sebeple olmazsa üst menüden **Saat Oyunu → Projeyi Kur (Sahne + Ayarlar)**'a tıkla.

> Açılışta **Safe Mode** sorusu çıkarsa kodda bir derleme hatası var demektir. **Enter Safe Mode** de ve
> **Console** penceresindeki kırmızı hataların ekran görüntüsünü paylaş.

### Adım 4: Oyna

1. **Game** sekmesinin üstündeki çözünürlük menüsünden (başta "Free Aspect" yazar) dikey bir boyut seç. Listede yoksa
   **+** ile `1080 x 1920` ekle. İstersen aynı yerden **Simulator** görünümüne geçip bir telefon modeli seçebilirsin.
2. Üstteki **▶ (Play)** tuşuna bas ve fareyle tıklayarak oyna. Durdurmak için ▶'e tekrar bas.

Oyunun tüm arayüzü koddan kurulur; sahneye bir şey sürüklemen gerekmez. Oyun her değişiklikte kendini otomatik
kaydeder, Play'den çıkıp tekrar girdiğinde kaldığın yerden devam edersin.

### Güncellemeleri almak

Oyuna yeni özellikler eklendikçe:

- **GitHub Desktop** kullanıyorsan: **Fetch origin** → **Pull origin**. Sonra Unity'ye dön; değişiklikler
  kendiliğinden yüklenir. Unity'nin kendi oluşturduğu dosyalar GitHub Desktop'ta **Changes** listesinde görünür,
  onlara dokunmana gerek yok.
- **ZIP** kullandıysan: Unity'yi kapat, proje klasöründeki **Assets** klasörünü sil, yeni ZIP'ten çıkan **Assets**,
  **Packages** ve **ProjectSettings** klasörlerini proje klasörüne kopyala (üzerine yazmayı onayla).
  Düzenli güncelleme alacaksan GitHub Desktop'a geçmek daha kolaydır.

Oyun kaydın proje klasöründe değil, ayrı bir yerde tutulur; güncelleme yapınca kaybolmaz.

---

## 2. Telefonda deneme (Android)

1. Kurulumda Android modülünü seçmediysen: Unity Hub → **Installs** → kullandığın Unity sürümünün ⚙ menüsü →
   **Add modules** → **Android Build Support** (OpenJDK ve Android SDK & NDK ile birlikte) kur.
2. Telefonda geliştirici seçeneklerini aç (**Ayarlar → Telefon hakkında → Yapım numarası**na 7 kez dokun),
   sonra **USB hata ayıklama**yı aç ve telefonu USB kablosuyla bağla.
3. Unity'de **File → Build Profiles** → **Android** → **Switch Platform**.
4. **Build And Run**'a bas, APK için bir dosya adı ver. Oyun yüklenip telefonda açılır.

iPhone için Mac ve Xcode gerekir (aynı pencereden **iOS** seçilir).

---

## 3. Oyun nasıl oynanır?

### Gün döngüsü

Her gün üç bölümden oluşur:

1. **Sabah:** Dükkan kapalıdır. Vitrini düzenler, toptancıdan saat alır, geliştirme yapar,
   hangi dükkanında çalışacağını seçersin. Hazır olunca **DÜKKANI AÇ**.
2. **Dükkan açık:** Müşteriler tek tek gelir. Gelen müşteri sayısı semte, reklama ve itibarına göre değişir.
3. **Akşam:** Gün sonu raporu: satışlar, alışlar, kira, şube gelirleri, kasa ve itibar değişimi.
   **YENİ GÜNE BAŞLA** ile ertesi sabaha geçilir.

### Müşteriler

- **Satıcılar** kendi saatlerini sana satmak ister. İstedikleri fiyatı kabul edebilir, daha düşük bir
  karşı teklif verebilir ya da reddedebilirsin.
- **Alıcılar** vitrindeki bir saati almak ister ve etiket fiyatına göre teklif verir.
  Kabul edebilir, daha yüksek bir fiyat isteyebilir ya da satmayabilirsin.
- Her müşterinin **sabrı** vardır (ekrandaki noktalar). Çok pazarlık edersen kızıp gider ve itibarın düşer.
- Aradığını vitrinde bulamayan alıcı eli boş döner. Sonuç ekranında ne aradığını ve bütçesini görürsün:
  vitrine ne koyman gerektiğini buradan anlarsın.

### Saatler

Beş sınıf vardır: **Markasız → Ekonomik → Orta Segment → Premium → Lüks**.
Saatin değeri modeline ve durumuna bağlıdır (Hasarlı, Yıpranmış, İyi, Çok İyi, Sıfır).
Pahalı saatlerde müşteriler piyasayı daha iyi bilir, bu yüzden kâr marjı yüzde olarak daralır
ama tutar olarak büyür.

### Sekmeler

| Sekme | Ne işe yarar? |
|---|---|
| **Dükkan** | Sabah hazırlığı, müşterilerle pazarlık, gün sonu raporu |
| **Vitrin** | Eldeki saatler ve etiket fiyatları (tek tek ya da toplu: piyasa, +%15, +%30, +%50) |
| **Toptancı** | Her sabah yenilenen sıfır saat teklifleri (pazarlıksız) |
| **Geliştir** | Aktif dükkanın geliştirmeleri |
| **Semtler** | Yeni dükkan açma ve çalışılacak dükkanı seçme |

### Geliştirmeler (her dükkan için ayrı)

| Geliştirme | Etkisi |
|---|---|
| **Vitrin** | Daha fazla saat sergileyebilirsin (başta 4, seviye başına +2) |
| **Dekorasyon** | Alıcılar daha cömert olur, daha pahalı saat arayan zengin müşteri gelme şansı artar |
| **Reklam** | Günde daha fazla müşteri gelir |
| **Güvenlik** | Premium ve Lüks saat müşterileri ancak güvenlikli dükkana gelir |

### Semtler ve şubeler

| Semt | Açılış bedeli | Gereken itibar | Müşteriler |
|---|---|---|---|
| Mahalle Arası | başlangıç | - | Markasız ve ekonomik saatler |
| Kapalıçarşı | 6.000 TL | 25 | Ekonomik ağırlıklı; markasız ve orta segment de var |
| Kadıköy | 75.000 TL | 120 | Orta segment, biraz premium |
| Bağdat Caddesi | 750.000 TL | 400 | Premium ağırlıklı, lüks başlıyor |
| Nişantaşı | 5.000.000 TL | 900 | Premium ve lüks |

Yeni bir semtte dükkan açınca eski dükkanın kapanmaz: **şube** olarak her gün sen yokken de para kazandırır
(geliştirmeleri arttıkça daha çok). Her sabah hangi dükkanda çalışacağını **Semtler** sekmesinden seçebilirsin.
Her dükkanın günlük kirası vardır; kasa eksiye düşerse saat satarak toparlanman gerekir.

### İtibar

- Adil fiyata (piyasa değerinin en az %70'i) saat aldıkça ve saat sattıkça artar.
- Sabrı tükenip kızarak giden müşteri itibarı düşürür.
- Yüksek itibar daha çok müşteri getirir ve yeni semtlerin kilidini açar.

### Markalar hakkında

Oyundaki markalar (Tiktak, Zamanix, Akrep, Kadran, Meridyen, Vega, Monteva, Valtore, Lunaris, Regalis,
Imperia, Aurelius) **hayalidir**. Rolex gibi gerçek markalar tescilli olduğu için mağazada yayınlanacak bir
oyunda izinsiz kullanılmamalıdır. Bütün isimler ve fiyatlar `Assets/Scripts/Core/Catalog.cs` içinde,
istediğin gibi değiştirebilirsin.

### Geliştirici tuşları

Editörde ve "Development Build" sürümlerinde **MENÜ** penceresinde test için **+10 bin TL**, **+1 milyon TL** ve
**+100 itibar** tuşları görünür. Normal sürümde görünmezler.

---

## 4. Proje yapısı

```
Assets/Scripts/
  Core/        Oyunun kuralları (saf C#, Unity'ye bağlı değil, test edilebilir)
    Catalog.cs       Saat modelleri, markalar, sınıflar, fiyatlar, durumlar
    Districts.cs     Semtler (kira, müşteri profili, açılış bedeli...)
    Upgrades.cs      Geliştirmeler ve maliyetleri
    ShopGame.cs      Oyunun beyni: gün döngüsü, müşteri üretimi, pazarlık, alım-satım
    Negotiation.cs   Pazarlık durumu (teklif, sabır, sonuç)
    Dialogue.cs      Müşteri isimleri ve konuşmaları
    GameState.cs     Kaydedilen oyun durumu
    Money.cs, Rng.cs Para biçimi, tekrarlanabilir rastgele sayılar
  App/         Unity bağlantısı: oyunu başlatma, kaydetme/yükleme
  Views/       Arayüz (tamamen koddan kurulur, prefab yok)
    GameUI.cs        Üst çubuk, sekmeler, ekran değiştirme
    Theme.cs         Renkler, yazı boyutları
    UIKit.cs         Panel, yazı, buton, liste gibi yapı taşları
    WatchIcon.cs     Saat çizimi (model renklerine göre)
    CustomerAvatar.cs Müşteri portresi
    Screens/         Dükkan, Vitrin, Toptancı, Geliştir, Semtler ekranları ve Menü
  Editor/      İlk açılışta sahneyi ve ayarları kuran editör scripti
Tests/
  CoreTests/         Oyun kuralları testleri + ekonomi simülasyonu
  UnityCompileCheck/ Unity olmadan tüm kodun derlendiğini kontrol eden araç
```

Kurallar (`Core`) ile görüntü (`Views`) ayrıdır. Arayüz, oyun durumu her değiştiğinde ilgili ekranı baştan çizer;
bu sayede ekranda görünen ile oyunun gerçek durumu hiç ayrışmaz.

---

## 5. Oyunu değiştirmek: neyi nereden ayarlarım?

| Değiştirmek istediğin | Dosya |
|---|---|
| Saat modelleri, marka adları, fiyatlar | `Core/Catalog.cs` |
| Semtler, kira, açılış bedeli, müşteri profili | `Core/Districts.cs` |
| Geliştirme fiyatları ve etkileri | `Core/Upgrades.cs` |
| Başlangıç parası, pazarlık davranışı, itibar kuralları | `Core/ShopGame.cs` |
| Müşteri isimleri ve konuşmaları | `Core/Dialogue.cs` |
| Renkler ve yazı boyutları | `Views/Theme.cs` |

Ekonomide değişiklik yaptıktan sonra simülasyonu çalıştırıp (bkz. Testler) oyunun hızını kontrol etmek iyi olur.

---

## 6. Testler

Oyun kuralları Unity açmadan test edilebilir. Bunun için [.NET 8 SDK](https://dotnet.microsoft.com/download) gerekir.

```bash
# Tüm testler + kısa ekonomi özeti
dotnet run --project Tests/CoreTests

# Ayrıntılı ekonomi simülasyonu (otomatik oyuncu 40 oyun x 250 gün oynar)
dotnet run --project Tests/CoreTests -- sim
```

Şu anki dengede otomatik oyuncu genellikle (medyan) Kapalıçarşı'yı ~18., Kadıköy'ü ~50., Bağdat Caddesi'ni ~88.,
Nişantaşı'nı ~116. günde açıyor.

Unity kodunun (arayüz, kayıt, editör scripti) derlendiğini Unity olmadan kontrol etmek için:

```bash
Tests/UnityCompileCheck/check.sh
```

Bu araç NuGet'ten Unity'nin referans kütüphanelerini indirir (ilk seferde internet gerekir). Sonunda
`TAMAM: tüm kod derlendi.` yazmalıdır.

---

## 7. Sorun giderme

- **Tıklamalar / dokunmalar çalışmıyor:** **Edit → Project Settings → Player → Other Settings → Active Input Handling**
  ayarını **Both** ya da **Input Manager (Old)** yap (Unity yeniden başlar). "Input System Package (New)" seçiliyse
  Package Manager'dan **Input System** paketini kurman gerekir.
- **Sahne yok ya da Play'e basınca boş ekran:** **Saat Oyunu → Projeyi Kur (Sahne + Ayarlar)** menüsünü çalıştır.
  Oyun aslında hangi sahnede olursan ol Play'e basınca kendini kurar.
- **Sıfırdan başlamak:** Oyunda **MENÜ → YENİ OYUN**, ya da editörde **Saat Oyunu → Kayıt Dosyasını Sil**.
- **Kayıt dosyası nerede?** **Saat Oyunu → Kayıt Klasörünü Aç** menüsü klasörü açar (`save.json`).

---

## 8. Sonraki adımlar için fikirler

- Sahte saatler ve ekspertiz (alırken saatin orijinal olup olmadığını anlamak)
- Saat tamiri ve bakım: hasarlı saati ucuza alıp onararak değerlendirmek
- Tezgâhtar / çalışan tutma, şubelerin yönetimi
- Farklı müşteri tipleri: koleksiyoncu, turist, acil parası olan satıcı
- Özel günler ve kampanyalar (bayram, sevgililer günü, indirim günleri)
- Ses efektleri, animasyonlar, gerçek saat ve dükkan görselleri
- Oyunun ileri aşamaları için yeni hedefler: prestij, koleksiyon, yatırım, başarımlar
