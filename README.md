# Saat Dükkanı

Unity ile geliştirilen, telefonda (dikey ekran) oynanan bir saat dükkanı işletme oyunu.
Mahalle arasında markasız, ucuz saatler satan küçük bir dükkanla başlarsın; müşterilerle pazarlık
ederek para ve itibar kazanır, dükkanını geliştirir ve sonunda Nişantaşı'nda lüks saat satarsın.

Bu ilk sürümdür. Oyun gün gün geliştirilecek.

---

## İçindekiler

1. [Projeyi açma ve oynama](#1-projeyi-açma-ve-oynama)
2. [Telefonda deneme (Android)](#2-telefonda-deneme-android)
3. [Oyun nasıl oynanır?](#3-oyun-nasıl-oynanır)
4. [Proje yapısı](#4-proje-yapısı)
5. [Oyunu değiştirmek: neyi nereden ayarlarım?](#5-oyunu-değiştirmek-neyi-nereden-ayarlarım)
6. [Testler](#6-testler)
7. [Sorun giderme](#7-sorun-giderme)
8. [Sonraki adımlar için fikirler](#8-sonraki-adımlar-için-fikirler)

---

## 1. Projeyi açma ve oynama

**Gerekenler:** Unity Hub ve **Unity 6** sürümlerinden biri. Önerilen sürüm **Unity 6.3 LTS (6000.3.x)**.

1. Unity Hub'ı aç: **Projects → Add → Add project from disk** ile bu klasörü seç.
   (`Assets`, `Packages` ve `ProjectSettings` klasörlerinin olduğu klasör.)
2. Hub, projenin sürümünü (6000.3.0f1) bilgisayarında bulamazsa yüklü olan bir Unity 6 sürümünü seçmen yeterli.
3. Proje ilk kez açılınca kurulum kendiliğinden yapılır:
   - `Assets/Scenes/Main.unity` sahnesi oluşturulup açılır,
   - sahne derleme listesine eklenir,
   - uygulama adı **Saat Dükkanı**, ekran yönü **dikey** olarak ayarlanır.

   Bu adım bir sebeple olmazsa üst menüden **Saat Oyunu → Projeyi Kur (Sahne + Ayarlar)**'a tıkla.
4. **Play** tuşuna bas. Oyunun tüm arayüzü koddan kurulur; sahneye bir şey sürüklemen gerekmez.
5. Görüntünün telefondaki gibi olması için **Game** penceresinin üstündeki çözünürlük listesinden dikey bir boyut seç
   (yoksa **+** ile `1080 x 1920` ekle). İstersen aynı yerden **Simulator** görünümüne geçip bir telefon modeli de seçebilirsin.

Oyun her değişiklikte kendini otomatik kaydeder. Play'den çıkıp tekrar girdiğinde kaldığın yerden devam edersin.

---

## 2. Telefonda deneme (Android)

1. Unity Hub → **Installs** → kullandığın Unity sürümünün ⚙ menüsü → **Add modules** →
   **Android Build Support** (OpenJDK ve Android SDK & NDK ile birlikte) kur.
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
