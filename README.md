# Saat Dükkanı

Unity ile geliştirilen, telefonda (dikey ekran) oynanan bir saat dükkanı işletme oyunu.
Mahalle arasında markasız, ucuz saatler satan küçük bir dükkanla başlarsın; müşterilerle pazarlık
ederek para ve itibar kazanır, dükkanını geliştirir ve sonunda Nişantaşı'nda lüks saat satarsın.

Oyun bir dükkânın içinden oynanır: müşteri tezgâhın önüne gelir, konuşma balonunda teklifini söyler, saati
tezgâhtaki yastığın üstünde görürsün ve fiyatı bir kaydırma çubuğuyla pazarlık edersin. Saatlerin camlı bir dolapta
etiketleriyle durur; yeni dükkânları İstanbul haritası üzerinden açarsın. Oyun gün gün geliştiriliyor.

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
>
> **Önemli (telefona atacaksan):** Klasörün yolunda **Türkçe harf** (ğ, ı, ş, ç, ö, ü, İ) ve **boşluk** olmasın.
> Windows kullanıcı adın Türkçe harf içeriyorsa (ör. `C:\Users\Yağız ...`) Masaüstü ve Belgeler de bu yüzden olmaz:
> Unity Android araçları böyle yollarda çalışmaz ve "Invalid project path ... non-ASCII characters" der.
> `C:\Unity\Saat-oyunu` gibi bir yer kullan.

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
   **+** ile `1080 x 1920` ekle. Daha gerçekçi görmek için aynı yerden **Simulator** görünümüne geçip bir telefon
   modeli seç: arayüz çentiğe ve alt çubuğa göre kendini ayarlar.
2. Üstteki **▶ (Play)** tuşuna bas ve fareyle tıklayarak oyna. Oyun **ana menüyle** açılır: **DÜKKÂNA GİR**'e bas.
   Durdurmak için ▶'e tekrar bas.

Oyunun tüm arayüzü koddan kurulur; sahneye bir şey sürüklemen gerekmez. Çizimler (dükkân, müşteriler, saatler,
harita, ikonlar) `Assets/Resources/Art` klasöründen yüklenir. Oyun her değişiklikte kendini otomatik kaydeder,
Play'den çıkıp tekrar girdiğinde kaldığın yerden devam edersin.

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
3. Proje klasörünün yolunda Türkçe harf ve boşluk olmadığından emin ol (ör. `C:\Unity\Saat-oyunu`; bkz. Adım 2).
4. Unity'de **File → Build Profiles** → **Android** → **Switch Platform**.
5. **Build And Run**'a bas, APK için bir dosya adı ver. Oyun yüklenip telefonda açılır.

iPhone için Mac ve Xcode gerekir (aynı pencereden **iOS** seçilir).

### APK'yı GitHub çıkarsın

`.github/workflows/apk.yml`, oyun her güncellendiğinde APK'yı GitHub'ın sunucusunda derler ve hep aynı adrese koyar:
`https://github.com/<hesap>/<depo>/releases/download/apk/SaatDukkani.apk`. Depo herkese açıksa bu adres de herkese açıktır.
Aşağıdaki gizli ayarlar girilmeden hiçbir şey derlemez.

1. Bilgisayarda Unity Hub → **Preferences → Licenses → Add → Get a free personal license**. Listede lisans görünüyor ama
   2. adımdaki dosya yoksa lisansı buradan yeniden ekle.
2. `C:\ProgramData\Unity\Unity_lic.ulf` dosyasını Not Defteri'yle aç (`ProgramData` gizli klasördür, adresi elle yaz).
3. GitHub'da depo → **Settings → Secrets and variables → Actions → New repository secret** ile şunları ekle:

   | Ad | Değer |
   |---|---|
   | `UNITY_LICENSE` | `Unity_lic.ulf` dosyasının içindeki yazının tamamı |
   | `UNITY_EMAIL` | Unity hesabının e-postası |
   | `UNITY_PASSWORD` | Unity hesabının şifresi (Google ile giriyorsan önce Unity hesabına şifre belirle) |
   | `APK_ANAHTARI` | İmza anahtarı, `parola:base64` biçiminde; anahtarın adı `saatdukkani` olmalı |

4. **Actions → APK → Run workflow**. Bitince APK, deponun **Releases** bölümünde durur.

`APK_ANAHTARI` isteğe bağlıdır ama ekle: hep aynı anahtarla imzalanan APK eskisinin üstüne kurulur, kayıt silinmez. Anahtarı
kaybetme. Kendi bilgisayarından kurduğun oyun başka anahtarla imzalıdır; GitHub'ın APK'sını kurmadan önce onu telefondan silmek
gerekir (kaydı da gider). APK 64 bit Android telefonlar içindir.

Lisans, şifre ve anahtar yalnız bu gizli ayarlara yazılır; depoya hiçbir dosya olarak konmaz. İstemezsen `apk.yml`'yi silmen
yeterli, oyuna etkisi olmaz.

---

## 3. Oyun nasıl oynanır?

### Ana menü (giriş ekranı)

Oyun her açılışta bu ekranla başlar (siyahtan yavaşça açılır). Oyun sırasında sol üstteki **menü** düğmesi (☰) ya da
telefonun **geri** tuşu (bilgisayarda **Esc**) da buraya getirir. Menüdeyken üst çipler ve sekmeler gizlenir ve akşamın
sakin vapur parçası çalar.

Arkada **kendi dükkânın** durur: semtin arka planı, seçtiğin duvar rengi, aldığın mobilyalar ve kupa rafı (dükkânı
güzelleştirdikçe menü de değişir). Üstte koyulaşan bir geçişin üstünde ince serifli, krem renkli harflerle oyunun adı
(**Saat Dükkanı**). En altta tezgâh: camlı bölmesinde vitrindeki saatlerin, ortasında kadife yastıkta **en değerli
saatin** (dokununca 3 boyutlu açılır). Düğmeler ortadadır ve saatlere asılan **kâğıt fiyat etiketleri** gibidir:
krem kâğıt, ucunda pirinç halkalı delik, kenarında kesik çizgi, hafif yamuk asılı. Büyük etikette **DÜKKÂNA GİR** ve
altında gün ile semt (ilk açılışta "İlk gün"), altında üç küçük etiket. Başlık, saat ve etiketler açılışta yavaşça
belirir; başka hareket yoktur.

- **Dükkâna gir:** büyük etiket, dükkâna götürür. Oyunun ortasında menüyü açtıysan geri tuşu (Esc) seni
  menüyü açtığın yere geri götürür.
- **Başarımlar:** 37 rozet; kilitli rozetlerde ilerleme çubuğu (ör. "Satıcı: 7 / 25", "Büyük Satış: 4.200 TL /
  10.000 TL") ve hedefe en yakın olan en üstte. Açılan rozetin ödülü buradan (ya da telefondaki Rozetler'den) alınır.
  Ödülü bekleyen rozet varsa etiketin sağ üst köşesinde ve oyundaki menü düğmesinde kırmızı sayı görünür.
- **Koleksiyon:** müze duvarını açar; duvarın **Menü** çipi buraya döner.
- **Ayarlar:** müzik ve efektler için ayrı **aç/kapa** ve **10 basamaklı ses seviyesi**, **Ekran kararmasın**
  (oyun açıkken telefon ekranı kapanmaz), oyun bilgisi (gün, dükkân, kasa), **Yeni oyun** (onay ister) ve
  **Öğretici** bölümü (**Gösteren el**, **Nasıl oynanır filmleri**, **Öğreticileri baştan göster**). Ayarlar cihazda saklanır, yeni
  oyunda silinmez.

Başarımlar ve Ayarlar, menünün üstünde aşağıdan kayan bir pencerede açılır; **X**'e, pencerenin dışına ya da geri
tuşuna basınca kapanır. Pencere kapalıyken geri tuşu, oyunun açılışında oyundan çıkmak isteyip istemediğini sorar.

Oyunun adı `Views/Prefs.cs` içindeki `GameInfo`'dadır; menüdeki başlık yazısı `Tools/ArtGen/title-art.js`'te
Cormorant Garamond yazı tipiyle çizilir (`Tools/ArtGen/fonts/`, SIL Open Font License). Adı değiştirmek istersen
ikisini ve `Editor/ProjectSetup.cs`'teki ürün adını değiştir, sonra başlığı yeniden üret (`ARTGEN_ONLY=Menu`).
Etiketlerin kâğıdı da aynı dosyada çizilir (`Menu/tag_big`, `Menu/tag_small`); etiketlerin yazısı, ikonu, yeri ve
eğikliği ile menünün renkleri `Views/Screens/MenuScreen.cs`'in başındadır.

### Öğretici: kısa filmler, gösteren el, ilk günler rehberi

Oyunu yazıyla değil **göstererek** öğretir; hiçbir yazı birkaç kelimeyi geçmez, hiçbir dokunuş engellenmez.

**1. Kısa film.** Önemli bir şeyi ilk kez yaparken 6-8 saniyelik, başa saran bir çizgi film çıkar: oyunun kendi
çizimleriyle el ne yapılacağını gösterir, altında birkaç kelime ve tek düğme (**HADİ BAŞLA** / **ANLADIM**) vardır.

| Film | Ne zaman çıkar |
|---|---|
| Saat sat, Saat al | İlk satış ve ilk alış pazarlığında |
| Fiyatı sen koy | Vitrin ilk açıldığında |
| Saatgram'da paylaş | Saatgram ilk açıldığında |
| Dükkânını döşe | Mobilyacıya ilk girişte |
| Canlı mezat | Mezat listesi ilk açıldığında |
| Dükkânı temizle, Hırsızı yakala | O mini oyunların ilkinde |
| Saati temizle, Kayış değiştir, Çiziği parlat, Makineyi tamir et | O bakımın ilkinde |

**2. Gösteren el.** Film kapanınca yarı saydam bir el hareketi tekrarlar, yanında "Pimi içeri it" gibi kısacık bir
yazı durur. Sen yapınca sıradaki adıma geçer. Yazının yanındaki **X** ipucunu kapatır. Mini oyunların süresi film
sürerken işlemez; temizlik, polisaj, tamir, dükkân temizliği ve kovalamacada ilk hamleyi oyunun kendi eli gösterir.

**3. İlk günler rehberi.** Yeni oyunda ilk 5 gün oyuncuyu elinden tutup her yere bir kez götürür. Her sabah o günün
iki üç küçük görevi bir kartta görünür; sıradaki görev sekmelerin üstündeki şeritte durur. El yolu gösterir
(ör. Harita sekmesi → Mobilyacı → ilk alınabilen eşya). Görev yapılınca şerit yeşile döner ve harçlık kasaya girer.

| Gün | Görevler (harçlık) |
|---|---|
| 1 | Dükkânı aç (100), 2 müşteriyle ilgilen (100), bir etiketi değiştir (100), Saatgram'da saat paylaş (500) |
| 2 | Mobilyacıdan eşya al (200), toptancıya uğra (100) |
| 3 | Kirli bir saati temizle (200, vitrinde kirli saat varsa), Zaman Bank'a bak (100), Canlı Mezat'a gir (100) |
| 4 | Takvime bak (100), reklam ajansına uğra (150) |
| 5 | Güvenlik şirketine uğra (150), Sarı Site'ye bak (300) |

Görevler zorunlu değildir, günü geçince kaybolmaz. Müşteriyle pazarlık ederken el araya girmez; o sırada da göstersin
istersen şeride dokun. Eski kayıtlarda rehber açılmaz, yalnız **yeni oyunda** başlar.

Ayarlar > Öğretici: **Gösteren el** filmleri ve eli kapatır, **Nasıl oynanır filmleri** hepsini yeniden izletir,
**İlk günler rehberi** (rehber sürerken görünür) görevleri kapatır, **Öğreticileri baştan göster** film ve ipuçlarını
sıfırlar. Görülenler cihazda saklanır (`tut_seen2`), rehberin ilerlemesi oyunun kaydındadır.

(Filmler: `Core/Clips.cs` ve `Core/Clips.Mini.cs`, oynatıcı `Views/ClipCard.cs`. Görevler: `Core/Onboarding.cs`, `Core/ShopGame.Guide.cs`,
şerit `Views/GuideStrip.cs`. El: `Views/Tutorial.cs`; kayış ve 3D incelemenin adımları kendi dosyalarındaki `Guide` bölümünde,
ekranlarınki `Tutorial.Tag` ve `Tutorial.Offer` satırlarındadır. Filmleri Unity'siz görmek için
`dotnet run --project Tests/CoreTests -c Release -- clips > clips.json`, sonra
`node Tools/ArtGen/clips-preview.js clips.json cikti`.)

### Gün döngüsü

Her gün üç bölümden oluşur:

1. **Sabah:** Dükkan kapalıdır. Vitrini düzenler, toptancıdan saat alır, geliştirme yapar,
   hangi dükkanında çalışacağını seçersin. Hazır olunca **DÜKKANI AÇ**: kapıdaki tabela **KAPALI**'dan **AÇIK**'a döner.
   - **Yaprak takvim:** duvarda asılı durur, üstünde dükkânının adı yazar. Her sabah dünkü yaprak (o günün havası ve
     kasasıyla) kopup düşer, altından bugünkü çıkar; pazarlar kırmızıdır. Günün en önemli olayı büyük resimle durur,
     aynı güne denk gelen ötekiler altında **AYRICA** diye sıralanır (yeşil iyi, kırmızı kötü), sığmayanlar "3 olay daha"
     satırında toplanır. Bir olaya dokununca açıklaması ve varsa **FUARA GİT** gibi düğmesi açılır. Sıra: kötü haberler,
     bugün yapılacak işler (siparişin son günü, servis teslimi), iyi haberler, yalnız bugün olanlar (özel gün, kupa,
     yayın, fuar, bit pazarı), günün olayı, sonra trend, hava ve hafta sonu. Olaysız günde **dedenin öğüdü** yazar.
     Sabah bir misafir varsa takvim alt panelin sağında küçük bir yaprak olur, olay sayısı köşesinde yazar.
     (Sıra ve yazılar: `Core/DayPage.cs`, çizimi `Views/DayCalendar.cs`.)
2. **Dükkan açık:** Müşteriler tek tek gelir. Gelen müşteri sayısı her gün değişir: semt, reklam, eşyalar ve itibarın yanında haftanın günü (hafta sonu kalabalık, pazartesi sakin) ve günün olayı da etkiler. Sabah panelinde bugün kaç müşteri beklendiği aralık olarak yazar.
3. **Akşam:** Gün sonu raporu: satışlar, alışlar, kira, şube gelirleri, kasa ve itibar değişimi. Kira ve maaşlardan
   sonra kasa eksideyse (vadeli hesap da yetmezse) **iflas edersin ve oyun biter** (bkz. Semtler ve şubeler).
   **YENİ GÜNE BAŞLA** ile ertesi sabaha geçilir.
   - **Ustanın tavsiyesi:** o gün bir şey para kaybettirdiyse (sabrı tükenen müşteriler, dolu ya da boş vitrin, çok
     pahalı etiket, bakımsız saatler, yaklaşan kira ya da sipariş günü) fişin üstünde tek cümleyle yazar. Her şey
     yolundaysa çıkmaz. (Ayarlar: `Core/DayTips.cs`.)
   - Bekleyen rozet ödülü varsa **ROZET ÖDÜLÜNÜ AL** düğmesi çıkar; hepsini tek dokunuşla alırsın.

Sabah panelindeki uyarıların sağında çözüme götüren düğme vardır: dolu vitrinde **BÜYÜT**, boş vitrinde **TOPTANCI**,
bakımı bitmemiş servis saatinde **BAKIMA GİT**, yetersiz güvenlikte **GÜVENLİK**. Vitrin müşteri tezgâhtayken dolarsa da
**VİTRİNİ BÜYÜT** ile olduğun yerden bir yer açabilirsin.

Pazarlıkta **TEKLİF VER** düğmesinin altında teklifin nasıl karşılanacağı yazar: "makul bir teklif" ya da "gücenebilir!"
(müşterinin son fiyatından %25'ten fazla uzak teklif sabrı iki kat azaltabilir).

### Müşteriler

- **Satıcılar** kendi saatlerini sana satmak ister. İstedikleri fiyatı kabul edebilir, daha düşük bir
  karşı teklif verebilir ya da reddedebilirsin.
- **Alıcılar** vitrindeki bir saati almak ister ve etiket fiyatına göre teklif verir.
  Kabul edebilir, daha yüksek bir fiyat isteyebilir ya da satmayabilirsin.
- **Takasçılar** (arada bir, 2. günden itibaren) kendi saatini getirip vitrindeki bir saatini ister; bkz. Takas.
- **Servis müşterileri** (3. günden itibaren) kendi saatini bakıma getirir ya da bakımdaki saatini almaya gelir; bkz.
  Servis tezgâhı.
- **Pazarlık:** alttaki paneldeki kaydırma çubuğuyla (ya da **−** / **+** tuşlarıyla) fiyatını seçip
  **TEKLİF VER**'e basarsın. Çubuğun altında müşterinin teklifi, saatin piyasa değeri ve (satarken) etiket fiyatı
  işaretlidir; büyük rakamın altında alırken piyasa değerinin yüzde kaçını önerdiğin, satarken saati kaça aldığın
  ve o fiyata kârın yazar (ör. "160 TL'ye aldın · bu fiyata kârın: +50 TL").
  Çubuk müşterinin kabul edebileceği aralıkla sınırlıdır ve önceki teklifinden geri adım attırmaz.
- Her müşterinin **sabrı** vardır (yüzünün yanındaki yeşil noktalar, 4-7 tur). Pazarlık karşılıklıdır: her
  karşı teklifinde müşteri kendi fiyatından **biraz** geri adım atar (yorgunlaştıkça daha çok). Fiyatın onun sınırına
  girse bile ilk turlarda hemen "tamam" demeyip **ortada buluşmayı** önerebilir. Konuşma balonunun altında o ana kadar
  söylenen fiyatlar sırayla yazar ("Sen 900 › O 1.300 › Sen 1.000 …").
  Balon tezgâhtaki saatin hemen üstünden başlar ve yukarı doğru büyür: müşteri uzun konuşsa da saat kapanmaz
  (sahneye sığmazsa yazı küçülür).
- **Pahalı saatte kâr oranı dardır** (`Core/Margins.cs`): sıfır fiyatı 200 bin TL'nin altındaki saatlerde etkisi yoktur,
  5 milyon TL'ye kadar yavaş yavaş artar. Milyonluk saatin sahibi de alıcısı da değerini bilir; trend, eşya ve
  kusur etkileri de küçülür. Takas, Saatgram, mezat, fuar ve şubeler aynı ayarı kullanır. Oranları görmek için:
  `dotnet run --project Tests/CoreTests -c Release -- kar`.
- Müşterinin fiyatından çok uzak (%25'ten fazla) bir teklif onu **kızdırır**: sabrı bir değil iki azalır.
  Sabrı biterse kızıp gider ve itibarın düşer.
- Aradığını vitrinde bulamayan alıcı eli boş döner. Sonuç ekranında ne aradığını ve bütçesini görürsün:
  vitrine ne koyman gerektiğini buradan anlarsın.

### Müşteri tipleri, hikâyeli müşteriler ve kararsız müşteri

**Müşteri tipleri.** Dükkâna 13 tip insan gelir: sıradan müşteri, öğrenci, emekli, iş insanı, sanatçı, sporcu, turist,
esnaf, mahallenin teyzesi, rockçı, doktor, saat meraklısı ve yazılımcı. Her tipin kendi görünüşü (başörtüsü, bere,
kasket, güneş şapkası, kulaklık, steteskop, fotoğraf makinesi, deri ceket, kapüşonlu, eşofman, önlük, hırka, Hawaii
gömleği, papyon, yuvarlak gözlük, kırışıklık, çil, keçi sakalı...), bütçesi, sabrı, pazarlık huyu, sevdiği/sevmediği
saat türleri ve **kendine özgü konuşması** vardır. Emekli "evladım" diye başlayıp eski günleri anlatır, turist yarım
Türkçe "okey?" der, yazılımcı "404: anlaşma bulunamadı" deyip gider. Semte göre tip karışımı değişir (Nişantaşı'nda iş insanı, Kadıköy'de
rockçı, Kapalıçarşı'da turist çok olur). Konuşma balonunda ismin altında müşterinin tanımı yazar
("Üniversite öğrencisi · İlk maaşını almış"). Müşteriler aynı cümleleri tekrar etmez: oyun son söylenen
cümleleri hatırlar ve yenilerini seçer.

**Hikâyeli müşteriler** (2. günden itibaren, alıcıların ~%20'si, satıcıların ~%15'i) bir senaryoyla gelir ve
pazarlık boyunca o hikâyeye uygun konuşur:

- Alıcılar: arkadaşının saatini kırmış (aynısını ya da benzerini arar), babasına emeklilik hediyesi, yarın iş
  görüşmesi, ilk maaşını almış, dalış tatili, söz hediyesi, dedesinin saatine benzer bir saat, koşuya başlamış,
  pilotaj okulunu kazanmış, saatini vapurda denize düşürmüş.
- Satıcılar: eski eşinin hediyesini satıyor, yurt dışına taşınıyor, babasından kalan saat, düğün masrafı,
  koleksiyonunu küçültüyor, bit pazarında bulmuş.
- Belli bir saati arayan müşterinin üstünde **"<MARKA> ARIYOR"** etiketi vardır. Aradığı model vitrindeyse çok
  sevinir (daha cömert olur); yoksa **benzerini** (aynı marka, aynı tür, aynı sınıf) kabul eder. Hiç benzeri
  yoksa sonuç ekranında ne aradığı yazar.

**Kararsız müşteri** (3. günden itibaren, alıcıların ~%14'ü, vitrinde en az 2 saat varken; **KARARSIZ** etiketi)
ne alacağını bilmez: "Bir saat almak istiyorum ama hangisi, bilmiyorum. Hep dalgıç saatlere bakarım. ...
Bütçem 4.000 TL civarı." Konuşmasındaki ipuçlarına (sevdiği tür, sevmediği tür, bütçesi) bakıp ona **vitrinden saat gösterirsin**:

- Alttaki şeritte vitrindeki saatlerin durur: birine dokununca tezgâha konur ve müşteri tepki verir.
  **Kalp**: beğendi, o saat için pazarlık hemen başlar. **Kararsız yüz**: beğendi ama emin değil.
  **Çarpı**: beğenmedi (bozuk, çok pahalı, çok sade/çok gösterişli, sevmediği tür...).
- Kararsız kaldığı saat için **İKNA ET** düğmesiyle bir kez ikna etmeyi deneyebilirsin (düğmenin altında şansın:
  yüksek / orta / düşük / çok düşük). İkna olursa pazarlık başlar ama biraz daha az ödemeye razıdır.
- Müşterinin kaç saate daha bakacağı yüzünün yanındaki noktalarda görünür. Bazısı ilk saati hemen beğenir,
  bazısı seçicidir, bazısı da **hepsine bakar ve hiçbirini beğenmez**. Bakış hakkı biterse ya da gösterecek
  saat kalmazsa eli boş gider. **Uğurla** ile istediğin an gönderebilirsin.
- Bilmeden **taklit** bir saati gösterirsen müşteri anlar: itibarın düşer ve saat taklit fiyatına iner.
- Ayarlar: `Core/Personas.cs` (tipler, görünüş seçimi için ağırlıklar, konuşmalar), `Core/Stories.cs`
  (hikâyeler), `Core/Browsing.cs` (kararsız müşteri), `Core/CustomerStyle.cs` (tipe göre kıyafet).

### Takas

Arada bir gelen müşteri (müşterilerin yaklaşık %6'sı) kendi saatini getirir ve vitrindeki bir saatini ister: "Benim
Sekio saatimi 8.000 TL sayın, üstüne 4.000 TL vereyim, değişelim mi?" Üstünde mavi **TAKAS İSTİYOR** etiketi
vardır. İstediği saat tezgâhın solunda (**SENİN SAATİN** etiketiyle), getirdiği saat yastığın üstünde durur.

- Senin saatin **etiket fiyatından** gider. Etiket piyasaya göre fahişse takasçı "etiketiniz biraz yüksek" deyip
  kendi fiyatını sayar (piyasa değerinin en fazla 1,2 katı).
- **Pazarlık onun saatine kaç para sayacağın üzerinedir** (takas değeri). Kaydırma çubuğuyla daha düşük bir takas
  değeri önerirsin. Büyük rakamın altında bunun piyasa değerinin yüzde kaçı olduğu ve aradaki para yazar.
  Bu para ya "müşteri üstüne 4.000 TL verir" ya da "sen 2.000 TL eklersin" olur. Çubukta **başa baş** noktası da
  işaretlidir. **Takas** düğmesinin altında aradaki para görünür (+ sana gelir, − senden çıkar).
- Takasçının saati çoğunlukla seninkinden ucuzdur; bazen daha pahalıdır ve farkı sen verirsin. Kasada o fark yoksa
  takas olmaz.
- Getirdiği saat de satıcılarınki gibi **kusurlu ya da taklit** olabilir: **İNCELE** ile büyüteç, arka kapak ve
  seri numarasına bak, şüphelenirsen sahte de. Takasçı da senin saatini inceler: vitrindeki saat taklitse anlar ve
  itibarın düşer.
- Takasta vitrin dolmaz (bir saat çıkar, bir saat girer). Satış ve alış ikisi de sayılır; adil takasta itibar biraz
  daha artar. Gün sonu raporunda takaslar ayrı bir satırda yazar. 10 takas yapınca **Takas Ustası** rozeti açılır.
- Ayarlar: `Core/Trades.cs` (sıklık, saatlerin değer oranı, konuşmalar).

### Servis tezgâhı

3. günden itibaren **haftada 2-3 müşteri** saat almaya ya da satmaya değil, **kendi saatini bakıma** getirir: "Saatim durdu usta. Babamın hatırası, tamir edebilir misiniz?"
Üstünde yeşil **SERVİS İSTİYOR** etiketi vardır. Küçük bir ek gelirdir.

- **Ücret pazarlıkla belirlenir:** müşteri az verir, sen tarifene doğru istersin. Adil ücret, işi ustaya vermenin
  ~1,25 katıdır; tarifen bunun 1,2 katı. Anlaşınca saat **servis rafına** konur ve müşteriye bir **teslim günü**
  verilir (1-3 gün sonra; tamir isteyen saatte en az 2 gün). Ücret teslimde ödenir.
- Müşterinin saati vitrine girmez, satılamaz. Vitrin dolabının üstündeki **SERVİS RAFI** kartında bekler (her saatin
  teslim günü ve kalan işi yazar). **BAKIM** düğmesi atölye penceresini açar: her iş için **KENDİN YAP** (mini oyun,
  malzeme harcar) ya da **USTAYA VER** (parası kasadan çıkar). İş bitince saatin yanında **HAZIR** yazar.
- **Raf:** her dükkânda 4 saat; atölye aleti **Saatçi Tezgâhı** varsa 6. Raf doluyken servis müşterisi gelmez.
- **Teslim günü** müşteri günün müşterileri arasında, kendi sırasında gelir (üstünde **SAATİNİ ALMAYA GELDİ** yazar;
  sabah notu hazır olmayan saatleri hatırlatır). Saat hazırsa **TESLİM ET**: ücret kasaya girer, zamanında teslimde
  **itibar +1**. Bakımı ustalıkla yaptıysan (ustalık bonusu 4 ve üstü) ücretin %10'u kadar **bahşiş** de bırakır.
- Saat hazır değilse: **HEMEN YAP** (müşteri bekler, atölye açılır), **YARINA KALSIN** (müşteri söylenir, ücretten
  %20 indirim ister, itibar -1; en çok iki kez) ya da **OLDUĞU GİBİ VER** (ücret yok, itibar -2).
- Teslimden sonra vitrinde saat varsa bir kez **YENİSİNE BAKAR MISINIZ?** diyebilirsin. Müşteri razı olursa (~%30;
  saati yıpranmışsa ya da tamir gördüyse daha çok) **kararsız alıcıya** döner ve vitrinden saat göstermeni bekler.
  Değilse **UĞURLA**. (Bu sırada oyunu kapatıp açsan da aynı müşteri tezgâhta seni bekler.)
- Sırası gelmeden dükkânı kapatırsan müşteri ertesi gün yine gelir ama söylenir (itibar -1). Başka dükkânda
  çalıştığın gün o dükkânın tezgâhtarı saati teslim eder (iş bitmemişse ustaya yaptırır, ücret yine kasaya girer).
  Orada tezgâhtar yoksa müşteri kapıyı kapalı bulur (itibar -1); üçüncüsünde saatini komşu esnaftan alıp gider ve
  herkese anlatır (ücret yok, itibar -3).
- Gün sonu fişinde "Servis: 2 iş alındı, 1 teslim" satırı ve servis geliri yazar. 10 servis teslim edince **Servis
  Ustası** rozeti açılır. (Ayarlar: `Core/Services.cs`; kurallar `Core/ShopGame.Service.cs`.)

### Saatler

Altı sınıf vardır: **Markasız → Ekonomik → Orta Segment → Premium → Lüks → Ultra Lüks**. En ucuzlar dışında hepsi markalıdır:

| Sınıf | Markalar (fiyat aralığı, sıfır) |
|---|---|
| Markasız | Dijital, klasik, silikon, hasır, altın görünümlü, çocuk, taraftar, askeri tarz, akıllı bileklik, gül altın kadın, krono görünümlü, ahşap kasa (150 – 650 TL) |
| Ekonomik | Kasi, People, Sekio, Lorien, Timeks, Dizel, Svoç (750 – 3.800 TL) |
| Orta Segment | People, Sekio, Kissot, Versene, Mango, Hamilten, Lorien, Svoç (6.200 – 19.000 TL) |
| Premium | Tagg, Shortines, Sekio, Psi, Cartir (36.000 – 120.000 TL) |
| Lüks | Roler, Cartir, Ad, Petek (380.000 – 9.500.000 TL) |
| Ultra Lüks | Yakup&Ko, Hublo, Sekio, Tagg, Roler, Lui Viton, Purnel, Yeger (14.000.000 – 60.000.000 TL) |

Toplam 99 model var (dalgıç, kronograf, pilot, GMT, ay fazı, tourbillon...). Başlangıçta sık görülen ilk üç sınıf
kalabalıktır (12 markasız, 22 ekonomik, 24 orta segment) ve gerçekte en çok satan, en sevilen saatlerden esinlenir:
efsane F-91 dijital, tuş takımlı hesap makineli Kasi, gümüş retro dijital, renkli plastik Svoç, Ay Görevi bioseramik
krono, Sekio'nun 5 numaralı asker saati, Samuray'ı ve panda Hız Ölçer'i, Hamilten'in haki saha saati, Caz Ustası,
film yıldızı Murf'u ve sivri ucu kurma koluna bakan üçgen kasalı Ventura Elektrik'i, People'ın sarı kadranlı
Güçlü'sü, Lorien'in güç rezervli Yıldız'ı. Markasızlar da çarşıda gördüğün saatler: çocuk saati, taraftar saati,
askeri tarz saat, akıllı bileklik, krono görünümlü saat. **Her yeni oyunda başlangıç vitrinindeki 3 markasız saat
farklıdır.**
Her model esinlendiği saatin tanınan çizgilerini taşır: tırtıllı bezel ve büyüteçli tarih, Pepsi GMT bezeli, kulaklı lomboz
kasa, Panda krono kadranı, waffle desenli entegre bilezik, mavi Breguet rakamları, kaplumbağa kasa, 4 saat dilimli dev
Dizel, Timeks'in 24 saatlik saha kadranı ve NATO kayışı gibi. Görünüş `Catalog.cs`'teki her modelin özellik listesinden
(`"diver,date,bezelnums,dots,sword"` gibi) çizilir; Versene, Cartir ve Ad saatleri kendi eski çizimlerini korur.
Toptancı ve Canlı Mezat, o gün çalıştığın dükkânın semtine uygun saatler getirir: Nişantaşı'nda markasız saat çıkmaz.

### Ultra Lüks saatler

Lüksün de üstünde, milyonluk tek parça saatlerden oluşan en pahalı sınıf (sınıf rengi kırmızı-pembe). 10 model var,
her biri gerçek bir hiper lüks saatin tanınan çizgileriyle çizildi:

| Model | Fiyat (sıfır) | Görünüşü |
|---|---|---|
| Yakup&Ko **Kumarhane Rulet** | 14.000.000 TL | Gül altın kasa, kadranın çevresinde numaralı rulet çarkı ve topu, ortada uçurtma indeksler, kırmızı ibreler, solda ruleti çeviren kol |
| Hublo **Büyük Patlama Mor Safir** | 15.000.000 TL | Mor safir (şeffaf) kasa ve entegre bilezik, H vidalı çerçeve, iskelet mekanizma, tourbillon |
| Sekio **Büyük Kodo Tourbillon** | 16.000.000 TL | Platin kasa, iskelet kadran, sabit güç mekanizmalı tourbillon, krem devekuşu derisi kayış |
| Tagg **Karera Plazma** | 18.000.000 TL | Siyah kasa, baget pırlanta çerçeve ve kulplar, çok kristalli elmas kadran, krono, tourbillon, pırlantalı kurma kolu |
| Roler **Kozmograf Gökkuşağı** | 20.000.000 TL | Gökkuşağı renkli baget taşlı çerçeve ve indeksler, pırlantalı kulplar, meteor taşı alt kadranlar |
| Yakup&Ko **Süper Motor V16** | 22.000.000 TL | Süper araba gövdesi gibi karbon kasa, kadranda şeffaf silindirli motor, altta üç egzoz, mavi kayış |
| Lui Viton **Tambur Safir Tourbillon** | 25.000.000 TL | Şeffaf safir kasa, altın köprülü iskelet, vidalı çerçeve, beyaz kayış |
| Yakup&Ko **Baba Opera** | 30.000.000 TL | Gül altın, güneş ışınlı küçük saat kadranı, piyano, iki müzik silindiri ve tarak, film plakası |
| Purnel **Kaçış Kırmızı Safir** | 40.000.000 TL | Kırmızı safir kasa, iskelet kadran, iki küresel kırmızı tourbillon |
| Yeger **Ters Yüz Hibris** | 60.000.000 TL | Dikdörtgen ters yüz kasa (oluklu), gün-ay pencereleri, tarih, tourbillon, mavi ibreler |

- **Sadece Nişantaşı'nda** satılır ve ancak dükkânda **3. seviye güvenlik** varsa (1.500.000 TL'lik seviye) ultra lüks
  müşteri gelir. Nişantaşı dükkânı 2. seviye güvenlikle açılır; 3. seviyeyi Güvenlik şirketinden alırsın.
- **Bayide satılmaz**: ultra lüks saati ancak Nişantaşı'nda saatini satmaya gelen müşteriden alırsın (bir tane satsan
  da bayi dergisinde açılmaz). Mezat, fuar, bit pazarı, gizemli kutu ve toptancıdan da çıkmaz; parçası satılmaz,
  atölyede sökülmez.
- Koleksiyonda prestiji **14** (lüks 8). Sınıf Merdiveni seti yine markasızdan lükse 5 sınıf ister.
- Hileler sayfasında **Ultra lüks** düğmesi vitrine bir ultra lüks saat koyar.
Saatin değeri modeline ve durumuna bağlıdır (Hasarlı, Yıpranmış, İyi, Çok İyi, Sıfır).
Pahalı saatlerde müşteriler piyasayı daha iyi bilir, bu yüzden kâr marjı yüzde olarak daralır
ama tutar olarak büyür.

### Kutu ve belge (tam takım)

Markalı saatlerde **orijinal kutu** ve **garanti belgesi** saatin değerini artırır. İkisi birden varsa saat
**tam takım**dır ve üstüne bir de takım bonusu gelir:

| | Ekonomik | Orta Segment | Premium | Lüks | Ultra Lüks |
|---|---|---|---|---|---|
| Kutu | +%5 | +%6 | +%7 | +%8 | +%9 |
| Belge | +%5 | +%7 | +%9 | +%11 | +%13 |
| Tam takım (kutu + belge + %3) | +%13 | +%16 | +%19 | +%22 | +%25 |

- Satıcının getirdiği saat iyi durumdaysa çoğunlukla kutusuyla gelir, belge daha nadirdir; hasarlı saat genelde
  çıplaktır. Satıcı bunu söyler ("Kutusu da garanti belgesi de yanımda, tam takım."). **Çalıntı mal hiç belgeli gelmez**;
  taklitçiler ise kutu ve belge de basar, yani kutu orijinalliğin kanıtı değildir.
- Toptancının saatleri sıfır ve kutuludur ama belgesizdir (paralel ithalat). Belgeli sıfır saat yalnızca **bayiden** gelir.
- Markasız saatlerde kutu ve belge bir şey değiştirmez.
- Vitrin dolabında bir saate dokununca **Kutu var/yok**, **Belge var/yok** ve kattıkları değer yazar.
  Kutusu eksik markalı saat için **KUTU BUL** düğmesi Sarı Site'den ikinci el orijinal kutu bulur (fiyatı düğmede
  yazar, gün sonu fişinde "bakım, tamir ve kutu" satırına girer). Kutu, kendi fiyatından fazla değer katar.
  Etiket fiyatı da aynı oranda artar.
- Tam takım saati gören alıcı bunu fark eder ("Tam takım mı? İşte bu önemli benim için."). Tezgâhtaki kartta da
  kutu ve belge simgeleri görünür. 5 tam takım saat satınca **Tam Takım** rozeti açılır.

### Kusurlu saatler ve bakım

Satıcılar bazen **kirli**, **çizik**, **kayışı eski** ya da **bozuk** saat getirir (yıpranmış saatlerde daha sık,
sıfır saatlerde hiç). Satıcı bunu pazarlıkta söyler; tezgâhtaki kartta da kırmızıyla yazar ve saatin resminde görünür
(leke, çizik, yırtık kayış, çatlak cam). Kusurlu saatin piyasa değeri düşüktür, satıcı da ucuza verir.

Vitrin dolabında kusurlu saatin rafında anahtar rozeti olur. Saate dokun, **BAKIM**'a bas:

| Kusur | Bakım | Bedeli (modelin sıfır fiyatına göre) | Kusurken değer |
|---|---|---|---|
| Kirli | Temizlik | %2 (en az 10 TL) | %88 |
| Çizik | Pasta-Polisaj | %4 (en az 20 TL) | %85 |
| Kayışı eski | Kayış Değişimi | %4 (en az 20 TL) | %90 |
| Bozuk | Tamir | %12 (en az 30 TL) | %45, ve **alıcılar bozuk saati almaz** |

Bakımdan sonra saatin değeri ve etiketi yükselir; bakım bedeli saatin maliyetine eklenir (kâr doğru hesaplanır).
Ucuz bir saati tamir etmek her zaman kârlı değildir: hesabını yap, gerekirse mezatta sat. **Bozuk** saat ise mezata
konamaz (alıcı da almaz): önce tamir ettirmelisin.

**Atölye aletleri ve tecrübe.** **Temizlik** her zaman açıktır. Diğer bakımlar için atölyene alet almalısın;
aletler itibarla değil **tecrübeyle** açılır: yaptığın bakımlar sayılır (kendin yap ya da ustaya ver, ikisi de sayılır;
tutmayan tamir sayılmaz). Şart dolunca sabah haberlerinde "YENİ ALET AÇILDI" yazar ve alet toptancıda satışa çıkar.
Aletler bütün dükkânlarında geçerlidir. Bakım Atölyesi penceresinde ve toptancının Atölye sekmesinde kilitli aletin
altında ilerleme çubukları görünür (ör. *Temizlik 2/4*).

| Alet | Açtığı bakım | Fiyatı | Ne zaman açılır? |
|---|---|---|---|
| — | Temizlik | — | Hep açık |
| Kayış Pim Seti | Kayış Değişimi | 600 TL | 4 temizlikten sonra |
| Polisaj Motoru | Pasta-Polisaj | 2.500 TL | Toplam 10 temizlik ve 3 kayış değişiminden sonra |
| Saatçi Tezgâhı | Tamir | 9.000 TL | 5 pasta-polisajdan sonra |

Aleti olmayan bozuk saati tamir edemezsin ve mezat da bozuk saat kabul etmez: Saatçi Tezgâhı'n yoksa bozuk saati hiç alma.
(Eski kayıtlarda alınmış aletler yerinde kalır. Ayarlar: `Repairs.Tools`; sayaçlar: `LifetimeStats.repairsDone`.)

Her bakımı iki şekilde yaptırabilirsin:

- **USTAYA VER**: anında biter, bonus yok; bedeli (yukarıdaki tablo) kasadan ödenir.
- **KENDİN YAP**: mini oyun açılır; para yerine atölyedeki **malzemeden 1 adet** harcanır (vazgeçersen gitmez).

**Atölye malzemesi (toptancıdan).** Haritadaki **Toptancı**'da **ATÖLYE** sekmesi var. Her bakımın kendi malzemesi
vardır: *Temizlik Solüsyonu*, *Polisaj Pastası*, *Yedek Kayış*, *Yedek Parça Kiti*. Malzemenin kalitesi saatin sınıfına
uymalıdır: markasız saate **Basit**, ekonomiğe **Standart**, orta segmente **Kaliteli**, premiuma **Premium**, lükse
**Lüks** malzeme. Malzeme, ustaya vereceğin paranın yaklaşık **%60**'ına gelir. Yeni oyunda atölyede 3 basit ve
2 standart temizlik solüsyonu hazırdır. Alışveriş **raftan sepete** yapılır:

- **Raf**: dört sırada temizlik, kayış, polisaj ve tamir malzemesi, soldan sağa beş kalite, altında fiyat şeridi.
  Dokunulan ürün sepete düşer. Yeşil rozet atölyendeki stoğu, turuncu **LAZIM** etiketi vitrinindeki kusurlu saatler
  için eksik olanı gösterir. Aleti olmayan işin malzemesi soluk durur; dokununca Rıza Usta uyarır, istersen **+** ile alırsın.
- **Levhalar** (rafın solunda): o işin aleti; satılıksa fiyatı, kilitliyse kilidi. Dokununca aletin penceresi açılır:
  açıklama, tecrübe çubukları ve **ALETİ AL**.
- **Panel**: seçili malzemenin stoğu, **− adet +**, **EKSİKLERİ KOY** (vitrindeki bütün bakımların malzemesini sepete
  koyar), **BOŞALT**, **NADİR ALET** ve **KASADA ÖDE** (sepetin hepsi tek seferde ödenir, para yetmezse hiçbiri alınmaz).
- Tezgâhtaki paketler hediye kutusudur.

Bakım penceresinde malzeme yoksa **MALZEME YOK** düğmesi seni toptancının rafına götürür; o saatin malzemesi sepette
hazır bekler. Ödedikten sonra **BAKIMA DÖN** aynı saatin bakım penceresini yeniden açar.
(Ayarlar: `Repairs.SupplyPrice`, `Repairs.SupplyDiscount`; eksik listesi: `ShopGame.MissingSupplies`.)

Mini oyunlar (süre ilk dokunuşta başlar, ilk hamleyi bir el gösterir):

  - *Temizlik* (FIRÇA, SPREY, BEZ): alttaki tepsiden alet seçilir, seçili alet parmağını izler. **Tozu** fırçayla al,
    **yağlı parmak izlerine** sprey sık, bezle sil, kalan **su damlalarını** kurula. Bezi toza sürtersen cam çizilir:
    hata sayılır ve ince bir iz kalır.
  - *Pasta-Polisaj*: saat dönen keçe çarkın üstünde asılı durur. **Basılı tut**, çizik çarkta silinsin; göstergenin ibresi
    **yeşildeyken bırak**. Erken bırakırsan çizik kalır, geç kalırsan kasa yanar. Derin çizik daha uzun sürer.
  - *Kayış Değişimi*: kayışı tutan **pimin ucunu** (parlayan halka) içeri doğru it, serbest kalan eski kayışı dışarı at.
    Kayışlar saatin kendi kayışıdır (deri, timsah, kauçuk, NATO, hasır, bilezik); **dijital kumpas** kulpların arasını ölçer.
    Tepside dört yeni kayış var; **kulp ölçüsüne** (ör. 20 mm) uyan iki parçayı seç: tokalı üste, delikli alta.
    Geniş ya da dar kayış ve ters takmak hata sayılır. Yuvaya konan kayışın pimini içeri itince "tık" diye oturur.
  - *Tamir*: bozuk saatin **dört çeşit arızası** var; bakım penceresinde adı yazar ve o saatte değişmez. Mekanik saatte
    çark ya da zemberek, pilli saatte pil ya da devre çıkar (`Core/Faults.cs`).
  - *Pil Değişimi*: akmış pili çek, yuvadaki pası pamukla sil, doğru boydaki pili artı yüzü üstte tak, saati ayarla.
  - *Devre Tamiri*: tüten yanık çipleri cımbızla çek, sonra pilden başlayan **tek yolu** bağla: sıradaki karo altın çerçeveyle
    parlar, dokundukça döner, doğru gelince kilitlenir ve akım bir kare ilerler. Üç eki havyayla tuttur; lamba, ekran ve zil canlanır.
  - *Zemberek Tamiri*: kapağı çevirip aç, kopan zembereği çıkar, yenisini sar ve kararında kur.
  - *Çark Değişimi*, dört kısa adım: **Sök** (KIRIK yazan çarka dokun), **Tak** (altın, bakır ve gümüş çarkı aynı boy ve renkteki
    yuvaya sürükle), **Kur** (kurma kolunu sağa sola çevir, çarklar dönmeye başlar), **Ayar** (kolu kaydırıp ayar
    cihazındaki noktalı çizgiyi dümdüz yap; iki tur). Çarkların dizilişi her seferinde değişir.

Geri sayım, uçan yazı ve kombo yoktur; ne yapacağın alttaki durum satırında yazar. Süre çubuğunun üstündeki işaret
3 yıldızın sınırıdır: süre onu geçince yıldızlar söner. Sesler kodla üretilir (keçe çark, süpürge gibi sürekli sesler
dahil); ana menüdeki **Ayarlar**'dan kapatılır ya da kısılır. Sonuçta yıldızlar sırayla yanar, 3 yıldızda konfeti yağar.

Hızlı ve hatasız iş yıldız getirir: **3 yıldız (kusursuz iş) değer +%4**, **2 yıldız (temiz iş) +%2**, 1 yıldız bonussuz.
Ustalık bonusu bir saatte en fazla **+%10** olur ve kayıtta kalır. Tamirde süre biterse ya da çok yavaş ve hatalı olursan
**tamir tutmaz**: parça kiti (ustada parça parası) gider, saat bozuk kalır; tekrar deneyebilirsin. (Ayarlar: `Repairs.Grade`,
`Repairs.CraftBonus`, `Repairs.MaxCraft`; oyunlar: `Core/Mini/MiniClean.cs`, `MiniPolish.cs`, `MiniRepair.cs`, `MiniBattery.cs`,
`MiniCircuit.cs`, `MiniSpring.cs` ve `Views/StrapGame.cs`.)

### Sahte saatler

Satıcılar bazen markalı pahalı saatlerin (orta segment, premium, lüks) **çok iyi taklitlerini** getirir (orta segmentte
~%17, premiumda ~%21, lüks saatte ~%25 olasılıkla): temiz görünür,
fiyatı da cazip (piyasanın %72-92'si). Tezgâhta saatin yanındaki **İNCELE** düğmesine bas; üç kontrol var:

- **Büyüteç: kadran yazısı.** Taklitte markada küçük bir harf hatası olabilir: `ROLLER`, `R0LER`, `ROELR`...
- **Arka kapak: makine.** Otomatik (mekanik) saatin saniyesi akıcı süzülür; taklitlerde çoğu zaman ucuz pilli (quartz)
  makine vardır ve saniye **tik tak** atlar. Modelin makinesi pencerede yazar.
- **Seri numarası.** Arka kapaktaki numara marka kayıtlarında sorgulanır. (İyi taklitler gerçek bir numarayı kopyalar.)

Markasız ve ekonomik saatlerin taklidi yapılmaz: onlarda **İNCELE** yerine doğrudan **3D** düğmesi vardır. *Timeks Marlin*
ve *Hamilten Haki* **kurmalı** saattir: saniyesi akıcı süzülür ama arka camında rotor yoktur.

Her taklitte bu izlerden en az biri vardır; çok iyi taklitlerde yalnızca biri. Arka kapağı açmak ve seri sorgulamak
satıcıyı biraz sabırsızlandırır. Emin olunca **SAHTE!** de: haklıysan **itibar +2**; orijinale sahte dersen **itibar -2**
ve satıcı kırılıp gider. Aynı ipuçları 3 boyutlu incelemede de var (kadran yazısı, saniyenin hareketi, arka kapakta seri no).

**Yakalayamazsan zarara girersin:** taklit vitrinde orijinal gibi görünür ama gerçek değeri modelin sıfır fiyatının
yalnızca %4'üdür. Onu almak isteyen alıcı sahteyi anlar: **itibar -3**, saat "SAHTE" olarak işaretlenir ve artık
müşteriye satılmaz. Mezattaki ekspertiz de yakalar; saat ancak taklit fiyatına satılır. Şüphelendiğin saati vitrinde
**İNCELE → EKSPERTİZ** ile (değerinin %2'si) kesin olarak kontrol ettirebilirsin. (Ayarlar: `Core/Fakes.cs`.)

### 3 boyutlu inceleme

Tezgâhtaki saate dokun (ya da yanındaki **3D** düğmesine bas), vitrinde de saatin sayfasındaki **3D** düğmesine bas:
saat 3 boyutlu açılır. Parmağınla kaydırarak çevir (arkasına, yanına bak), iki parmakla ya da **+/−** ile yakınlaştır;
**Ön / Yan / Arka** düğmeleri hazır açılara götürür. Saat gerçek saati gösterir (saniye ilerler).

3D saat, **resimdeki saatin aynısıdır**: kadran, çerçeve (bezel) yazıları, akrep-yelkovan ve kayış deseni saatin kendi
çiziminden üretilen dokulardır; kasa, çerçeve ve kadran da çizimdeki hatlardan (yuvarlak, kare, sekizgen, yastık,
lombar, tank...) döndürülerek kurulur. Kurma kolları ve kronograf düğmeleri, koruyucular, helyum valfi, kulplar,
kayış (deri, kauçuk, NATO, hasır, çelik bilezik; delikli ve tokalı), cam ve tarih büyüteci de vardır. Marka yazısı,
tarih ve dijital ekran gerçek yazıdır: tarih bugünü, dijital ekran saati gösterir; taklit saatte kadrandaki marka
yazısının harf hatası görünür. Arka kapakta marka, seri numarası ve makine (OTOMATİK / QUARTZ) kazılıdır.

**Arka kapak saatin türüne göre değişir:**
- Otomatik saatlerin arkası **camdır**: denge çarkı salınır, saati çevirince rotor sallanır. Makine sınıfa göre süslenir
  (çelik, altın rotorlu, ultra lükste siyah-altın).
- Pilli ve dijital saatlerin arkası vidalı düz çelik kapaktır.
- Dalgıçların arkası da kapalıdır: kazınmış dalgalar, derinlik yazısı ve anahtar yuvaları.
- Pilli makineli bir taklit otomatiğin kapağı da kapalıdır; gerçeğinin arkası camsa bu bir ipucudur.

Kusurlar da görünür: kirli saatte lekeler, çizikte camda çizgiler, eski kayışta aşınma ve kopuk uç, bozuk saatte
çatlak cam ve 10:08'de duran akrep-yelkovan. Satıcının getirdiği saati almadan önce incelemek için idealdir.

Teknik:
- Şekil Unity'siz kurulur (`Core/WatchShape.cs`): ağlar, malzemeler, yazılar ve dönme noktaları. Ölçüler
  `Core/WatchFaces.Generated.cs` dosyasından gelir (çizim üreticisi her saatin kasa/çerçeve/kadran hattını, kulplarını,
  kurma kollarını, kayış türünü ve yazı yerlerini buraya yazar). `Views/Watch3D.cs` bunu Unity ağlarına çevirir.
- Cam arkadaki makinenin katmanları `Resources/Art/Watch3D/cal_*` (çizim: `Tools/ArtGen/caliber-art.js`), kabarık kadran
  işaretleri `<model>_marks.png`. Hangi saatin arkasının cam olacağı: `WatchShape.HasGlassBack`.
- Kayışın dikişi, dolgusu, tokası ve bilezik baklaları gerçek geometridir (`Core/WatchShape.Straps.cs`; hangi markada hangi
  bakla: `StyleOf`). Desenler ve 2D saat resimlerindeki kayış `Tools/ArtGen/strap-art.js`'te çizilir; bakla türleri iki
  dosyada da aynı olmalı.
- Dokular `Resources/Art/Watch3D/<model>_face.jpg` (kadran+çerçeve, yazısız), `_hands.png` (akrep, yelkovan,
  saniye, GMT) ve `_strap.jpg` (kayışın tekrar eden deseni; bilezikte yok). `node Tools/ArtGen/build.js` ile 2D çizimlerle birlikte üretilir.
- Saat ayrı bir kamerayla (katman 31, sahnenin uzak bir köşesinde) bir RenderTexture'a çizilir. Metalin parlaması için
  stüdyo ışığı gibi bir küp doku üretilip yansıma kaynağı (ReflectionProbe) olarak konur.
- Malzemeler `Resources/Materials/`: `Watch3D.mat` (Standard, opak), `Watch3DCutout.mat` (akrep-yelkovan),
  `Watch3DFade.mat` (cam, lekeler) ve `WatchText.mat`. Bu dosyalar gölgelendiricilerin derlemeye girmesini de sağlar.
- Yazılar `Shaders/WatchText.shader` ile çizilir: derinliğe uyar, böylece kadran yazısı kasanın arkasından, arka kapak
  yazısı da kadranın önünden görünmez (Unity'nin hazır yazı gölgelendiricisi her şeyin üstüne çizer).
- Unity olmadan görsel kontrol: `cd Tools/ArtGen && npm install && node preview3d/run.js t4_roler_gmt t4_petek_gezgin`
  (three.js ile aynı ışıklarla çizip PNG yazar; model verilmezse bütün saatler; `--defects 15` kusurlu hâli).
  Şekli JSON olarak almak için: `dotnet run --project Tests/CoreTests -c Release -- shape3d <modelId>`.

### Ultra lüks saatlerin gösterisi

Yalnız **Ultra Lüks** saatlerin 3D incelemesinde altın renkli bir düğme daha çıkar: saatin kendi özelliği sesiyle birlikte
çalışır. Bu sırada dükkânın müziği susar, ışıklar kısılır; düğme **Durdur** olur. Saat çalışırken de çevrilip yakınlaştırılabilir.

| Saat | Düğme | Ne olur |
|---|---|---|
| Baba Opera | Piyanoyu Çal | Kadife perde kapanıp açılır, kadrandaki piyanonun tuşları gerçekten çalınan notalara basar, silindirler döner, sonunda alkış. Sırayla Mozart *Türk Marşı* ve Beethoven *Für Elise* |
| Kumarhane | Ruleti Çevir | Çark ve top döner, top sekerek bir sayıya düşer; her seferinde başka sayı |
| Mor Safir | Büyük Patlama | Işıklar ortada toplanır, kadrandan dört renkli patlama çıkar |
| Süper Motor | Motoru Çalıştır | Marş, rölanti, gaz: 8 piston iner kalkar, egzozlar dışarı sürülür ve alev atar, devir yazar |
| Gökkuşağı | Gökkuşağını Çal | Çerçevedeki her taş bir notadır: Beethoven *Neşeye Övgü* |
| Büyük Kodo | Kalbini Dinle | Kalp atışı, kadrandan elektro çizgisi geçer, nabız yazar |
| Plazma | Plazmayı Yak | Ortadan çerçeveye şimşekler çakar, pırlantalar parlar |
| Tambur | Darbukaya Vur | Her düm ve tek kadranı aydınlatır |
| Kaçış | Fırıldat | İki küresel tourbillon üç eksende hızlanır, kıvılcım saçar |
| Ters Yüz | Ters Çevir | Gövde kalkıp takla atar; arkasında İstanbul gecesi, çan sesleri |

Bozuk saat çalışmaz (*önce tamir edilmeli*). Pilli makineli ucuz taklitte mekanizma birkaç saniye sonra takılır: bu da bir
sahtelik ipucudur.

- Hareketler `Core/WatchShow.cs` (saniyeye göre duruş, Unity'siz), parçalar `Core/WatchShape.Show.cs`, düğme ve ışıklar
  `Views/Watch3DViewer.cs`. Parça ve ışık çizimleri `Tools/ArtGen/watch-show.js` → `Art/Watch3D/<model>_show.png`, `show_glow.png`.
- Sesler `Resources/Show/*.ogg`: hepsi `python3 Tools/MusicGen/gosteri.py` ile üretilir. Betik nota ve vuruş zamanlarını
  `Core/WatchShow.Generated.cs` dosyasına da yazar; hareket sesle bu yüzden aynı anda olur. Besteler telifsizdir (Mozart, Beethoven).
- Unity olmadan görmek için: `cd Tools/ArtGen && node preview3d/show.js t5_yakup_opera --at 0,1,4,14 --out kareler.png`,
  sesli video için `--video opera.mp4 --to 12` (ffmpeg gerekir).

### Trendler (Saatgram gündemi)

Arada bir Saatgram'a saat fotoğrafı değil **gündem haberi** düşer: "Ünlü bir aktör dün gece galaya 1960 model bir
dalgıç saatiyle geldi!" gibi. O tarz saatlerin fiyatı **1-2 günlüğüne %35-80 fırlar**. Bu, ucuz, orta segment ve
pahalı, her sınıftaki saat için geçerlidir. Kategoriler: dalgıç, kronograf, pilot, altın kasalı, dijital, deri kayışlı,
çelik bilezikli.

- Trend süresince alıcılar o tarz saatlere **daha çok para verir**, bütçelerini zorlar ve vitrinde önce onları sorar.
  Ama alıcılar etiketin üstüne çıkmaz: **etiketi yükseltmeyi unutma!**
- Mezatta satarsan trendli saat daha pahalıya gider.
- Satıcılar da haberi duyar: trenddeki saati biraz daha pahalıya satmak ister (artışın yaklaşık %40'ı kadar).
- Bazen haber bir gün önceden **söylenti** olarak düşer: fiyatlar yarın yükselecek. Elindeki saati bugün satma, bekle!
- Haber telefonda bildirim ve rozet olarak, sabah dükkândaki notta ve Saatgram'ın akışındaki renkli **GÜNDEM** kartında görünür
  (vitrininde o tarzda kaç saat olduğu da yazar). Vitrinde trenddeki saatlerin üstünde yeşil **TREND** etiketi,
  saat kartında trendli değeri olur.

En fazla iki trend aynı anda sürer. (Ayarlar: `Core/Trends.cs`.)

Her saatin kategorisi kartında yazar ("Kronograf · Çelik bilezik" gibi): vitrin dolabında, tezgâhtaki kâğıt kartta,
toptancıda, bayi dergisinde, mezatta, fuarda, bit pazarında ve koleksiyonda. Trendleri ve koleksiyoner siparişlerini
takip etmek böylece kolaylaşır. (Vitrin dolabının dar satırında en fazla iki kategori görünür.)

### Döviz kuru

İthal saatlerin fiyatı her gün kurla oynar. Üç döviz vardır:

| Döviz | Hangi saatler |
|---|---|
| **Frank** (İsviçre Frangı) | İsviçre markaları (aşağıdakiler dışındaki bütün markalı saatler) |
| **Yen** (Japon Yeni) | Kasi, Sekio, People, Lorien |
| **Dolar** (Amerikan Doları) | Timeks, Dizel, Versene |

- Kur her gün biraz dalgalanır ve yavaşça başlangıç seviyesine döner. 4. günden itibaren arada bir dövizlerden
  birinde **%8-15'lik sert bir sıçrama ya da düşüş** olur (çoğu yukarı). Kur başlangıcın %80'i ile %140'ı arasında
  kalır.
- Kurdaki değişimin **%80'i saat fiyatına yansır** (frank %10 yükselince İsviçre saatleri %8 pahalanır). Toptancı,
  bayi, fuar, mezattaki rakipler, satıcı müşteriler ve alıcılar bugünkü kuru bilir.
- **Kulis:** sıçramadan bir gün önce Zaman Bank'ta ve haberlerde **KUR KULİSİ** düşer: "Piyasada yarın frangın %12
  kadar fırlayacağı konuşuluyor." Kulis çoğunlukla (~%80) doğru çıkar. **Kur fırlamadan önce stok yapan kazanır**;
  düşecekse almayı bir gün bekle.
- İthal saatler pahalanınca **markasız (yerli) saatler öne çıkar**: alıcılar onlara yönelir ve fiyatları ortalama kur
  artışının %35'i kadar yükselir. Kur ucuzken ithal saat almak avantajlıdır.
- **Vitrindeki etiketler kendiliğinden değişmez:** kur oynayınca Vitrin'deki **Etiketler** düğmesiyle güncelle. Yeni
  gelen saatin önerilen etiketi bugünkü kurla hesaplanır. Vitrinde saat kartında "bugün · kur FRANK +%8" gibi bir
  kutucuk, toptancının tekliflerinde de kur satırı görünür (etki %2,5'ten büyükse).
- **Zaman Bank**'ın **Döviz** sekmesinde her dövizin TL karşılığı, günlük değişimi, son 30 günün grafiği, bu dövize
  bağlı markalar ve saat fiyatlarına bugünkü etkisi yazar. (Ayarlar: `Core/Fx.cs`; kur yolu tohumdan hesaplanır, kayda girmez.)

### Koleksiyoner siparişleri

Arada bir sabah (4. günden sonra, ~%12 olasılıkla) dükkâna bir **koleksiyoner** gelir: "Bana 3 gün içinde altın
kasalı, çalışır durumda bir saat bul. 9.000 TL veririm!" Şartlar: kategori, en düşük sınıf, en düşük durum (İyi ya da
Çok İyi), bazen de **hiç kusuru olmayacak**. Ödül, şartlara uyan en ucuz saatin değerinin **~2 katı**, üstüne itibar.

- Teklifin altında **nerede bulacağın** yazar: uyan saat o gün toptancıdaysa adı ve fiyatı, yoksa örnek modeller.
- **KABUL ET** ya da **İSTEMEM**. Cevap vermeden dükkânı açarsan koleksiyoner gider.
- Kabul edince süre işler (3-4 gün). Vitrin dolabının üstünde **SİPARİŞ** kartı çıkar: uyan saatler listelenir,
  **TESLİM ET** ile ödülü alırsın. Sabah notu kaç gün kaldığını hatırlatır.
- Süre dolarsa koleksiyoner küser: **itibar -3**. Sahte saat verirsen lupla anlar: sipariş iptal, **itibar -6**.
- Aynı anda bir sipariş olur. (Ayarlar: `Core/Orders.cs`.)

### Yetkili bayi (TIKIR dergisi)

Haritadaki **Toptancı**'nın **BAYİ** sekmesi, markaların yetkili bayisinin aylık **dergisidir**. Dergi masada durur;
**sayfası parmakla kaydırarak çevrilir** (kenara dokunmak da olur):

- **Kapak**: ayın saati, senin dükkânının adı ve kaç modelin açık olduğu. Her oyun ayında yeni sayı, yeni kapak çıkar;
  kapaktaki yazılara dokununca o sayfa açılır.
- **İçindekiler**: 18 marka, sayfa numarası ve sana açık model sayısı ("5 / 8"). Satıra dokun, sayfa açılsın.
- **Marka sayfaları**: her markanın kendi rengi, sözü ve fotoğrafı var. Dokunduğun saat kırmızı kalemle halka içine
  alınır; alttaki panelde piyasa değeri, kâr payın, teslim süresi, **3D İNCELE** ve **SİPARİŞ VER** görünür. Sipariş
  verince saatin üstüne "YOLDA" damgası iner.
- **Ustanın köşesi**: sahte saati üç adımda yakalama. **Bu sayının dükkânı**: kendi dükkânınla, kendi rakamlarınla söyleşi.
- **Sipariş fişi**: yoldaki ve gelen siparişler; **TESLİM AL** ve **İPTAL ET** burada.
- Derginin üstündeki renkli ayraçlar (LİSTE, EKONOMİK, ORTA, PREMİUM, LÜKS, FİŞ) bölümlere atlar. Kapak ve içindekiler
  sayfasındaki **AÇIK MODELLERİM** düğmesi sipariş verebileceklerini bir arada gösterir.
- Yazılar ve sayfa sırası `Core/Magazine.cs`, çizimi `Core/Mini/MiniMagazine.cs` ve `MiniMagazine.Pages.cs` içindedir.
  Başlık yazısı Playfair Display'dir (`Resources/Fonts`, SIL Open Font License; lisansı yanında).
- **Yalnızca daha önce sattığın modeller açıktır.** Bayi "bu modeli satmış dükkâna" mal verir: bir modeli müşteriye
  (pazarlıkta, takasta, mezatta ya da koleksiyoner siparişinde) satınca o model açılır. Açılmamış modeller
  dergide kilitli görünür ve siparişe kapalıdır. Markasız saatin bayisi yoktur.
- Bayiden gelen saat **sıfır, kutulu, garanti belgeli ve orijinaldir** (ekspertize gerek yok). Ama **kâr payı
  düşüktür**: bayi fiyatı, saatin sıfır tam takım değerinin %93'üdür. Yani bayi malından asıl kâr, etiketi biraz
  yukarıda tutup pazarlıkta kazanmaktan gelir.
- Para siparişte peşin ödenir. Ekonomik ve orta segment saatler **ertesi sabah**, premium saatler **2 gün sonra**
  gelir. **Lüks saatler bekleme listesindedir** (5 gün). Ultra lüks saatlerin bayisi yoktur.
- **Sadakat**: bir markadan her teslim aldığın siparişte o markanın fiyatı %1 düşer ve lüks bekleme süresi bir gün
  kısalır (en fazla 4 kez: %89 fiyat, 2 gün bekleme). Panelde "sadakatin 2 / 4" diye yazar.
- Aynı anda en fazla 3 açık siparişin olabilir. Yoldaki siparişi **İPTAL ET** ile bozabilirsin (%10 kesinti).
- Saat gelince sabah haberlerde yazar ve vitrine konur. **Vitrin doluysa saat bayinin deposunda bekler**: haritada
  toptancı tabelasında kırmızı rozet çıkar, yer açınca derginin **sipariş fişinden** **TESLİM AL**.
  Akşam bayi kapalıdır.
- 5 bayi siparişi teslim alınca **Bayinin Gözdesi** rozeti açılır. (Ayarlar: `Core/Dealer.cs`.)

### Koleksiyon (müze duvarı)

Vitrin dolabında saate dokunup **KOLEKSİYON** dersen saat satıştan çekilir ve dükkânın arkasındaki **müze duvarına**
asılır. Vitrin dolabının üstündeki **Koleksiyon n/4** çipi duvarı açar (çerçeveye dokun: 3D bak ya da **VİTRİNE AL**).

- **Yer**: başta 4 çerçeve; her 75 itibarda bir yer daha açılır (en fazla 12).
- Koleksiyondaki saat **satılmaz, vitrinde yer kaplamaz ve gece hırsızı ona dokunamaz**.
- **Bilet geliri**: her akşam ziyaretçiler koleksiyonun toplam değerinin binde biri kadar bırakır (tamamlanan her
  set %10 artırır). Gün sonu fişinde "koleksiyon ziyaretçileri" satırında yazar.
- **Prestij**: saatin sınıfı (markasız 1 ... lüks 8, ultra lüks 14), kutu (+1), belge (+1), kusursuz sıfır olması (+1) ve her
  tamamlanan set (+5). Prestij **zengin müşteri** gelme şansını artırır (en fazla +%12).
- **Setler**: bir markanın bütün modelleri (ör. "Sekio Ailesi"; 6'dan çok modeli olan markada herhangi 6 farklı model), bir kategoriden 3 farklı model (dalgıç, kronograf,
  altın...) ya da **Sınıf Merdiveni** (her sınıftan bir saat). Bir set ilk kez tamamlanınca setteki saatlerin
  değerinin %5'i kadar ödül ve itibar gelir (her set bir kez öder). Setlerin ilerlemesi duvarın altında yazar.
- **Taklit koyma!** Sahte olduğu bilinen saat duvara konmaz; ama bilmeden koyduğun taklidi gelen meraklılardan biri
  fark edebilir (her akşam %8): itibar -3, saat duvardan inip vitrine döner. Çalıntı mal da duvarda saklanamaz: polis
  ilanı çıkınca koleksiyondaki saati de bulur. Bozuk saat sergilenmez.
- İlk saati asınca **İlk Sergi**, 3 set tamamlayınca **Müzeci** rozeti açılır. (Ayarlar: `Core/Collection.cs`.)

### Dedenin kayıp saati (hikâye)

Dükkân, deden **Nihat Usta**'dan kalmadır. 4. gün sabahı arka odada onun defterini bulursun: ay fazlı Shortines'ini
(seri no **NT-1962-0417**) 94 kışında zor günde satmış, "bir gün geri alacağım" diye yazmış. Görev adım adım ilerler;
o an ne yapman gerektiği Koleksiyon ekranındaki **DEDENİN DEFTERİ** kartında yazar (bulduğun ipuçları da orada):

1. **Rahmi Usta** (dedenin eski kalfası) 3 gün sonra uğrar: saati Sahaf Nuri almış, torunu Kerem bit pazarında.
2. **Bit pazarı** açık olduğu gün Kerem'in tezgâhında **DEDENİN SAATİNİ SOR**: Nuri saati yıllar önce fuarda bir
   koleksiyonere satmış.
3. **Saat fuarında** koleksiyoner **Rüştü Bey**'in masasına git ve sor: saati bir mezatçıya vermiş, birkaç gün sonra
   **Zaman Mezat**'a düşecek (günü haberlerde ve defterde yazar).
4. O gün telefondaki **Canlı Mezat**'ta lotun üstünde **DEDENİN SAATİ!** yazar. Açılış değerinin %30'u, rakipler
   bugünkü değerinin 1,1-1,4 katına kadar çıkar. Parayı önceden biriktir!
5. Mezatı kaçırırsan ya da kaybedersen saati alan kişi telefonda ve defterde **GERİ SATIN AL** teklifiyle bekler
   (değerinin 1,5 katı, ya da mezat fiyatının 1,25 katı; hangisi yüksekse). Süre sınırı yok.
6. Saat bozuk, kirli ve çiziktir. Vitrin dolabındaki **DEDENİN SAATİ** kartından (**BAKIM**) ya da Koleksiyon'daki
   defterden (**BAKIMA AL**) atölyeye al ve onar (kendin ya da ustaya).

Onarılınca saat müze duvarının **başköşesine** asılır (satılmaz, vitrinde yer kaplamaz, çalınmaz; prestij +12),
**itibar +20** gelir, **Dedenin Saati** rozeti açılır ve hikâyenin son sahnesi gösterilir. Oyun sürer; çerçeveye dokunup
saate 3D bakabilir ya da **HİKÂYE** ile son sahneyi yeniden okuyabilirsin. (Ayarlar ve yazılar: `Core/Heirloom.cs`;
kurallar `Core/ShopGame.Heirloom.cs`.)

### Saat atölyesi ve fabrika (kendi saatini yap)

Oyundaki saatlerin parçalarından kendi saatini yaparsın: bir Sekio'nun bezeli, başka bir saatin kadranı, üçüncüsünün
akrep-yelkovanı... Kadrana **kendi logon** basılır.

- **Atölye (Bağdat Caddesi)**: Bağdat'ta dükkânın olunca haritada **ATÖLYE** tabelası çıkar (Sarı Site'nin Emlak sekmesinde de satılıktır). Kurulum 150.000 TL.
  Usta tezgâhı **günde 1 saat** yapar. Saat **sökmek** yalnızca atölyede olur.
- **Fabrika (Nişantaşı)**: Nişantaşı'nda dükkânın olunca **FABRİKA** tabelası çıkar (o da Emlak'ta). Kurulum 2.500.000 TL. Bant hattı
  günde **3 saat** yapar (bant geliştirmesiyle 5, 7, 9). Sıraya 60 saate kadar iş verilir.
- **Parçalar**: her saat 5 parçadan oluşur: **kasa, bezel, kadran, akrep-yelkovan, kayış**. Parçayı ya parça kutundan
  (sökülen saatlerden) kullanırsın ya da sipariş edersin. **Sadece bayi dergisinde açık saatlerin** (o modelden
  bir tanesini satmışsın) parçası sipariş edilir; parça fiyatı, o saatin sıfır fiyatındaki payının
  (%30 kasa, %15 bezel, %25 kadran, %10 ibre, %20 kayış) %45-60'ı kadardır. Bayide kapalı saatlerin, markasız
  saatlerin ve **lüks saatlerin parçası satılmaz**: ancak o saati atölyede sökerek çıkar.
- **Mor (Premium) saatler fabrikaya özel**: yapılacak saatin sınıfı (parçaların sınıflarının ortalaması) Premium ya da
  Lüks çıkıyorsa atölyede yapılamaz, sadece fabrikada yapılır.
- **Söküm**: atölyede vitrindeki bir saati **SÖK** dersen parçaları kutuya girer, saatin alış fiyatı parçalara
  paylaşılır. Yıpranmış ve hasarlı saatte parça kırılabilir (çizikte kasa/bezel, bozukta ibre; eski kayış hep kopar).
  **Söküm aletleri** geliştirmesi kırılmayı azaltır. Taklit saat sökerken anlaşılır, saat geri konur.
  Dijital, kare ve özel kasalı saatler sökülmez.
  **Elle söküm**: kayışı, ibreyi, kadranı, bezeli ve kasayı sırayla çekip ayırırsın; özenli sökersen parça daha az kırılır.
- **Sökmatik 3000** (250.000 TL, atölyeden alınır): saatleri kendi söken makine, **günde 5 saat**. Vitrinden saatleri seç, yandaki
  **kırmızı kolu aşağı çek**: kıskaçlar saati kavrar, ışık baştan aşağı tarar, saat cam odada kat kat açılır ve parçalar çekmecelerine
  uçar. Kırılan parça duman olur, taklit saati yaylı boks eldiveni dışarı atar. Dokunursan hızlanır, kolu basılı tutarsan ara
  vermeden devam eder, **GEÇ** ile atlanır. (`Core/Mini/MiniDismantler.cs`)
- **Tasarım stüdyosu**: **YENİ SAAT TASARLA** ile açılır, bütün ekranı kaplar. Saat **tokasından ucuna bütün
  kayışıyla** spot ışığında durur; sağdaki düğmelerle **bileğe takılır** ya da **parçalarına ayrılıp** havada kat kat görünür. Beş sekmede (kasa,
  bezel, kadran, ibre, kayış) parçalar tepside kayar, renk noktaları yalnız o rengi gösterir. Parça seçince eskisi fırlar, yenisi
  yerine oturur. Saatin bir parçasına dokunmak o sekmeyi açar, saati yana kaydırmak sıradaki parçayı dener. **Zar** parçaları slot
  makinesi gibi döndürüp yakışan bir saat bulur. Ada dokununca saate **kendi adını** verirsin. Tezgâhtaki pirinç etiketlerde
  değeri, masrafı ve kazancı canlı yazar.
- **Uyum yıldızları**: kasa ile bezelin metali, kayışın rengi, parçaların tarzı ve sınıfı birbirine yakışırsa yıldız artar; hepsi aynı
  saattense "kopya" sayılır. 3 / 4 / 5 yıldız saatin değerine **+%2 / 5 / 8** ekler (usta ve fabrika üretiminde de geçer). Yıldızlara
  dokununca neyin yakışıp yakışmadığı yazar: *"Takım elbiseye terlik giydirmişsin."* (`Core/Harmony.cs`)
- **KENDİN TOPLA**: seçtiğin parçaları sırayla sen takarsın (kasa, makine ve vidaları, bezel, kadran, ibre, kayış). Saat
  **hemen hazır** olur, iyi işçilik değerini **+%6 / 4 / 2** artırır. Günde bir kez; o gece usta ayrıca saat yapmaz. Fabrikada
  bir numune toplarsın, bonus bütün partiye geçer. Yarıda bırakırsan hiçbir şey harcanmaz.
- **USTAYA BIRAK** (fabrikada **ÜRETİME VER**): iş sıraya girer, gece yapılır. Parçalar alınır, işçilik (atölye 1.000, fabrika 2.500 TL/saat)
  peşin ödenir. Tasarımlar kaydedilir (**Bağdat No.1**, **Nişantaşı Seri 2**...), sonra tek dokunuşla tekrar yapılır.
  Bekleyen iş iptal edilebilir: parçalar kutuya döner, işçilik geri ödenir.
- **Değer**: saatin sıfır fiyatı = parçaların sıfır fiyat payları × **değer yüzdesi**. Değer yüzdesi %50'den başlar;
  markanın **ünü** (her satılan saatin +1, en fazla 100: +%30), atölyede **usta** (+%5/seviye), fabrikada **kalite
  kontrol** (+%4/seviye) ve **logo baskısı** (+%3/seviye) ile artar. Yapılan saat sıfır, kutulu ve belgelidir.
  Sınıfı parçaların sınıflarının ortalamasıdır; yerli üretim sayılır (döviz kurundan etkilenmez).
- **Teslim**: gece yapılan saatler yerin deposunda bekler (atölye 10, fabrika 40; depo dolunca üretim durur).
  **VİTRİNE AL** tek saati bugünkü dükkâna getirir, **HEPSİNİ DAĞIT** önce bugünkü vitrine, sonra tezgâhtarı olan
  şubelere dağıtır. Haritadaki tabelada bekleyen saat sayısı yazar.
- **Geliştirmeler**: Atölye: **Usta** (değer), **Logo baskısı** (değer, 2. seviyede satışta +1 ün daha),
  **Söküm aletleri** (kırılma). Fabrika: **Bant hattı** (günlük üretim), **Kalite kontrol** (değer), **Toplu alım**
  (parça fiyatı -%10/seviye, atölyenin siparişlerine de geçer).
- **Logo**: verilmezse dükkânının adı basılır; atölye/fabrika ekranındaki **LOGOYU DEĞİŞTİR** ile değişir (en fazla
  14 harf). Değişiklik bundan sonra sıraya verilen işlere geçer.
- İlk kendi saatini satınca **Kendi Saatim**, markanın ünü 100 olunca **Marka** rozeti açılır.
- Gün sonu fişinde "Saat ve parça alımları" satırına parça siparişleri, "Diğer" satırına işçilik yazılır; ayrıca
  o gün yapılan saat sayısı görünür. (Ayarlar: `Core/Crafting.cs`; kurallar `Core/ShopGame.Crafting.cs`.)

### Şehirden gelen işler: film seti, toplu sipariş, mezat salonu

Bazı sabahlar tezgâha müşteri değil iş gelir. Aynı sabah en fazla bir misafir olur; hepsi seyrektir.

- **Film seti (nadir, ~3-4 haftada bir, 14. günden sonra):** set sorumlusu birkaç günlüğüne saat kiralar. Panelde vitrindeki uygun
  saatler yan yana durur, her birinin **peşin kirası** yazar (günde değerinin %2'si; aradıkları tarzsa **TAM ARADIKLARI**
  etiketi ve %35 fazlası). Saat birkaç gün vitrinden eksilir. Çizilirse tazminat, çok nadiren kaybolursa değerinin
  %125'i ödenir. Yapım tutarsa saat **ünlü** olur: değeri kalıcı %15-30 artar, vitrin sayfasında altın **ÜNLÜ** etiketi çıkar.
- **Toplu sipariş (atölye açıldıktan en az 8 gün sonra, 2-4 haftada bir):** bir şirketin temsilcisi senin tasarımlarından
  birinden çok sayıda ister (personel hediyesi, yıl dönümü...). **Kapora (%25) hemen** gelir. Atölye ya da fabrikadaki
  **TOPLU SİPARİŞ** kartında kaç saatin hazır, kaçının sırada olduğu görünür: **ÜRET** eksikleri sıranın başına koyar,
  hepsi hazır olunca **TESLİM ET**. Haritada yapıldığı yerin tabelası "Teslim Et!" der. Yetişmezse kapora geri gider, itibar düşer.
- **Çınaraltı Mezat Salonu (haritada, her pazar):** Müzeyyen Hanım beş ekspertizli saat satar; sonuncusu **GÜNÜN YILDIZI**,
  hikâyesi olan ve değeri artmış bir parçadır. **SALONA GEÇ** ve pankart kaldır: rakipler önünde oturur, teklif veren
  ayağa kalkar, "satıyorum" lambaları yanar, tokmak iner. Saatler telefondakinden iyidir ama açılış da yüksektir ve
  salondakiler değerini bilir: ucuza kapmak zordur.
- **Kendi müzayeden:** itibarın **1200** olunca aynı salonda (iki haftada bir) kürsüye sen çıkarsın. Vitrininden 3-6 saat seç,
  sırala; salon artırır, **tokmağı ne zaman indireceğine sen karar verirsin**. **Hikâyesini anlat** salonu bir kez daha
  ısıtır. Çok beklersen öndeki alıcı vazgeçebilir; fiyatı beğenmezsen saati geri çekersin. Salon satışın **%20**'sini alır.

(Ayarlar: `Core/FilmSets.cs`, `Core/BulkOrders.cs`, `Core/AuctionHall.cs`; kurallar aynı adlı `Core/ShopGame.*.cs`; paneller
`Views/Screens/ShopScreen.Visitors.cs`, salon `Views/Screens/AuctionHallScreen.cs`; canlı mezat sahnesi `Core/Mini/MiniAuction.cs`.)

### Saat kulesi (belediye başkanının görevi)

**Nişantaşı'nda dükkânın ve açık fabrikan** olunca birkaç gün içinde Belediye Başkanı **Orhan Bey** dükkâna gelir ve meydana
bir saat kulesi yapmanı ister. "Sonra" dersen birkaç güne yine uğrar; görev kaçmaz, süre sınırı yoktur. Kule alanı haritada
açılır:

1. **Tasarla (1. gün):** tam ekran bir stüdyo. On bölüm var: gövde, renk (her gövdenin kendi beş rengi: taşta Ahlat, bazalt, yosun, ay taşı; tuğlada gül kurusu, Boğaz mavisi, safran,
   lavanta; mermerde Elazığ vişnesi, altın damarlı siyah, bal oniksi, yeşim; camda bakır, füme, şafak, vitray), boy, çatı, kadran, süsleme, cephe
   (begonvil, flama, ışık zinciri, çiçekli balkon), gece ışığı, meydan (süs havuzu, lale bahçesi, tramvay, çınar) ve melodi.
   Seçtiğin parça yukarıdan inip yerine oturur, kamera ona yaklaşır; kuledeki parçaya dokununca sekmesi açılır. Melodide
   "Kendi besten" seçilirse pirinç silindir açılır: 12 vuruşa 7 çandan pim çakıp kendi melodini yaparsın. Zar,
   kasana sığan rastgele bir kule kurar; güneş/ay düğmesi gece hâlini gösterir; tabelaya dokunup adını değiştirirsin. Masrafın
   yarısı belediyedendir; ekranda yazan senin payındır.
2. **Atölye (aynı gün, istediğin sırayla):**
   - **Çan dökümü:** basılı tutunca pota eğilir, bronz kalıba dolar; çan tepeye doğru daraldığı için metal sonda hızlanır.
     Tam dolunca bırakırsın, soğuyunca kalıbı çekiçle kırarsın, ilk vuruş da senindir.
   - **Kadran:** altı dilim sandıkta karışık durur. Dilimi çembere götürünce döner; rakamları düz duruyorsa yeri orasıdır.
     Sonra ibreleri göbeğe takarsın.
3. **Vinç (2. gün):** kaide, katlar, saat katı, kadran ve çatı kancada sallanır, dokununca iner. Biraz kaçarsa işçiler iter,
   çok kaçarsa vinççi geri çeker; parça kaybolmaz.
4. **Makine (vinçten hemen sonra):** kulenin içindesin. Beş çarktan dördünü millere dizersin, biri fazladır (büyüğü sığmaz,
   küçüğü değmez). Taş ağırlığı ipe asar, kolu çevirip yukarı kurarsın; sarkacı takıp iter, topuzunu kaydırarak saati ayarlarsın
   (yukarısı ileri, aşağısı geri gösterir). Sonunda ibreler yürür, kadran aydınlanır, çekiç çana vurur.
5. **Açılış (3. gün):** kule kırmızı örtünün altındadır. Bütün şehrin önünde ipi çekersin; örtü iner, ışıklar alttan üste yanar,
   çan çalar, havai fişekler atılır.

Her işten 1-3 yıldız alırsın; toplam 12 yıldız makinenin doğruluğunu ve açılıştaki itibarı belirler. Eski düzende yarım kalmış
kule kaldığı yerden sürer.

Biten kule haritada durur ve **telefonunun gerçek saatini** gösterir, akşam olunca ışıkları yanar; meydanda kuleye dokununca
çalar. Oyun açıkken saat başı seçtiğin melodiyi çalar. **Kuleyi süsle** ile renk, süsleme, cephe, gece ışığı, meydan ve melodi
sonradan da değişir; yalnız değişen parçanın parası ödenir, gövde, boy, çatı ve kadran kalır. Çalıştığın
dükkâna günde +2 müşteri, her pazar +3 itibar getirir. (Ayarlar: `Core/ClockTower.cs`; kurallar `Core/ShopGame.ClockTower.cs`;
kulenin çizimi `Core/Mini/TowerArt.cs`, meydan `TowerSquare.cs`, sahneler `MiniTower.cs`, `MiniTowerDesigner.cs`, `MiniCast.cs`,
`MiniDial.cs`, `MiniCrane.cs`, `MiniMachine.cs`, `MiniTune.cs` (beste silindiri); resimler `Tools/ArtGen/tower-art.js`; ekran `Views/Screens/TowerScreen.cs`.)

### Takvim, hava ve özel günler

Oyunun bir takvimi var: **bir ay 28 gün** (4 hafta, her ay pazartesi başlar), oyun **1 Şubat**'ta başlar. Sabah
başlığında tarih, gün ve hava yazar. Telefondaki **Takvim** uygulamasının üç sekmesi var:

- **Takvim**: mevsimin ve havanın manzarası (4 mevsim, karlı Galata'dan yaz güneşine 15 resim), 6 günlük hava
  tahmini ve ayın sayfası (ileri-geri 2 ay). Güne dokununca altında o günün işleri açılır.
- **Etkinlikler**: önce **senin işlerin** (kira günü, kredinin son günü, servis ve bayi teslimi, siparişler), altında
  resimli kartlarla yaklaşan etkinlikler (özel günler, fuar, bit pazarı, mezat salonu, Tamirciler Kupası, ustanın ziyareti, televizyon yayınları).
- **Haberler**: **Çarşı Postası** gazetesi. Son haber fotoğraflı manşettir; üst üste günlerde tekrarlanan haber tek
  haber olur ("18 gündür sürüyor").

- **Hava**: Güneşli, Bulutlu, Yağmurlu ya da Karlı. Yağmurda ~%28 daha az müşteri gelir ama gelenler kararlıdır
  (biraz daha cömert, daha sabırlı). Karda müşteri neredeyse yarıya düşer. Kış aylarında kar, sonbaharda yağmur sık.
- **Özel günler**: Sevgililer Günü, Kadınlar Günü, Ramazan Bayramı, Anneler Günü, Babalar Günü, Mezuniyet Sezonu,
  Kurban Bayramı, Okula Dönüş, Öğretmenler Günü, Efsane Cuma ve Yılbaşı. Özel günden önceki birkaç gün **hediye
  sezonu**dur: dükkân kalabalıklaşır, o güne uyan kategoriler (ör. Babalar Günü'nde kronograf ve pilot) daha pahalıya
  satılır, **HEDİYE ARIYOR** etiketli müşteri çoğalır. Efsane Cuma'da kalabalık çoktur ama herkes pazarlıkçıdır.
- **Hediye paketi**: Hediye arayan müşteriye saat satınca sonuç ekranında **HEDİYE PAKETİ** düğmesi çıkar. Bir kutu
  harcarsın, müşteri fiyatın ~%6'sı kadar (30 – 3.000 TL) fazladan öder. Kutular toptancının **atölye** bölümünde
  (5 kutu 100 TL).

### Hırsızlık, kasa, sigorta ve polis

Hırsıza karşı üç silahın var: dikkat (yankesicinin hareketleri), kasa ve sigorta.

- **Gece soygunu** (8. günden sonra): vitrinindeki saatler ne kadar değerliyse, semt ne kadar tehlikeliyse ve
  güvenlik seviyen ne kadar düşükse o kadar olası. Hırsız genelde en pahalı 1-2 saati götürür. Sabah haberlerde ve
  gün sonu fişinde ne çalındığı yazar.
- **Güvenlik kamerası kaydı:** soygunun ertesi sabahı dükkân ekranı açılınca kayıt kendiliğinden oynar. Gece kamerası
  görüntüsünde (yeşilimsi, karıncalı, REC ışığı, saat damgası, semt adı) maskeli hırsız içeri girer, feneriyle
  tezgâhtaki saatleri bulur, çaldıklarını tek tek alır (altyazıda adı ve değeri yazar), kasayı zorlar ama açamaz ve
  kaçar. Sonra özet çıkar: çalınan saatler ve değerleri, sigortanın ödediği, kasada kurtulan saatler, kayıtta görülen
  bir ipucu (ör. "Beyaz spor ayakkabısında kırmızı bir çizgi var.") ve ne yapman gerektiğine dair bir öneri (kamera,
  sigorta ya da kasa). Hırsız eli boş gittiyse de kayıt oynar. Güvenlik yoksa görüntü karşıdaki bakkalın kamerasından
  gelir ve daha bulanıktır. Kayıt **ATLA** ile geçilebilir, o gün sabah panelindeki **KAMERA KAYDINI İZLE** ile ya da
  özetteki **TEKRAR İZLE** ile yeniden izlenir.
- **Kasa** (Mobilyacı): her semtin mobilyacısı kendi kasasını satar ve her gece en değerli saatleri kilitler:
  mahallede **Çelik Kasa** (2 saat), çarşıda **Demir Kuşaklı Sandık** (3), Kadıköy'de duvara gömülü **Şifreli Duvar
  Kasası** (4), Bağdat'ta **Parmak İzli Kasa** (6), Nişantaşı'nda **Kombinasyonlu Büyük Kasa** (8). Kasadaki saat
  çalınamaz. Kasalar dükkânda görünür.
- **Sigorta** (Zaman Bank → Sigorta): saatlerini **tek tek seçip** ya da **hepsini birden** sigortalarsın. Prim, saatin piyasa
  değerinin **%10**'u, **bir kere** ödenir (en az 10 TL; her gün kesilmez). Sigortalı saat çalınırsa (gece hırsızı ya da
  yankesici) değerinin **%70**'i ödenir; sigortasız saate ödeme yok. Saat satılınca sigortası da biter. Eski kayıtta
  sigortan açıksa vitrindeki saatlerin sigortalı sayılır.
- **Mezatta çalıntı saat**: çalınan saat ~%45 olasılıkla birkaç gün sonra Canlı Mezat'a **SENDEN ÇALINAN SAAT!**
  etiketiyle düşer. Kazanırsan geri alırsın.
- **Yankesici** (4. günden sonra): bazı alıcılar "Deneyebilir miyim?" der ve saati bileğine takar. Ekranda
  hareketleri yazar (gözü kapıda, ceketi kalın, telaşlı...). Yankesicinin 2 şüpheli hareketi olur; dürüst müşteri
  de bazen tek bir şüpheli hareket yapar.
  - **BİR BAKAYIM**: saati geri alırsın. Yankesiciyse kaçar (**+2 itibar**); dürüstse biraz bozulur ama pazarlık sürer.
  - **DENESİN**: dürüst müşteri memnun olur (+1 tur sabır); yankesici saatle kaçar ve **kovalamaca** başlar.
- **Kapkaç kovalamacası**: yankesici saatle kaçınca gün batımında **İstanbul çatılarında** peşinden koşarsın.
  **Dokun**: zıpla (çatı arası boşluklar, bacalar, çanak anten, su deposu). **Aşağı kaydır**: çamaşır ipinin altından kay.
  Hırsız arkasına kutu atar; engele çarparsan açılır, **çay bardağı** toplarsan hızlanırsın. Yetişince **YAKALA!** çıkar:
  dokun, üstüne atla. Yakalarsan saat geri gelir ve **+3 itibar**; süre biterse kaçar (saat çalınmış sayılır, sigortan
  varsa öder). Dükkânda **güvenlik** varsa kovalayan **güvenlik görevlisidir**: onu sen yönetirsin ama daha hızlı koşar
  (her güvenlik seviyesi koşu hızını artırır). **PES ET** dersen hırsız kaçmış sayılır.
- **Kayıp mal ilanı**: satıcılar arada ucuza **çalıntı** saat getirir ("Faturası yok ama sağlam saat..."). Birkaç gün
  sonra polis o saatin seri numarasını ilan edebilir; vitrin dolabının üstünde **KAYIP MAL İLANI** kartı çıkar.
  **POLİSE VER** dersen saat gider ama **+6 itibar** kazanırsın. Saklarsan her sabah %18 olasılıkla **polis baskını**:
  saate el konur, değerinin %10'u ceza ve **-8 itibar**.

### Müşteri hafızası ve ünlü müşteriler

- Adil davrandığın müşteri bir gün **yine gelir** (**TANIDIK** etiketi): seni hatırlar, daha sabırlı ve cömerttir.
- **Kazıkladığın** müşteri (piyasa değerinin %45'inin altına aldıysan ya da 1,45 katının üstüne sattıysan) çevresine
  anlatır (**-1 itibar**); geri gelirse huysuzdur.
- **Ünlü müşteri** (itibar 60'tan sonra, arada bir; **ÜNLÜ** etiketi, isimler uydurmadır): adil fiyata satarsan
  fotoğraf çektirir, Saatgram'da **takipçi patlaması** ve +5 itibar. Kazık fiyata satarsan basına yansır: -8 itibar.

### Saat fuarı ve bit pazarı

- **Saat fuarı**: ayda bir hafta sonu (cumartesi-pazar, ayın 2. ya da 3. haftası). Fuar günü haritada **çadır**
  tabelası belirir. Stant stant gezersin: **İsviçre Pavyonu**, **Japon Standı**, **Vintage Köşesi**,
  **Koleksiyoner Masası** (her biri kendi tarzında 4 saat, fuar fiyatına) ve **Yedek Parça Standı** (atölye
  malzemesi %30 indirimli).
- **Bit pazarı**: ayın 7'si ve 28'i (pazar). Haritada **büyüteç** tabelası belirir. 3 tezgâhta 5'er eşya var;
  çoğu hurda, arada taklit, nadiren de kirli/bozuk ama **değerli** bir saat. Uzaktan sadece belirsiz tarif görünür
  ("eski, paslı bir kol saati..."). **YAKINDAN BAK** hakkın 5 (Hikmet Usta'nın Lupu ile 8): bakınca taklitse izini,
  değilse markasını ve hâlini görürsün. Pazarlık yok, fiyat tezgâhta yazar.

### Ustanın tezgâhı, Tamirciler Kupası ve televizyon

Ayda birer sabah, dükkân açılmadan. Günleri takvimde yazar; o sabah dükkân ekranındaki düğme seni oraya götürür.

- **Ustanın tezgâhı** (perşembe): **Hikmet Usta**'nın atölyesi. Duvardaki saatler cihazın saatini gösterir, rafta kazandığın
  hediyeler durur.
  - Önce teşhis: **"Nesi var bunun evlat?"** Saati dinle, ışığa tut, kayışını yokla (üçünden ikisi), sonra derdini söyle.
    Bilirsen tamirde 3 yıldız için süren uzar, bilemezsen usta acele ettirir.
  - Tamir 3 yıldızsa **çıraklık defterine mühür** basılır ve sıradaki hediye rafına konur: **Hikmet Usta'nın Lupu** (bit
    pazarında +3 yakından bakma), **Altın Tornavida** (kendi bakımlarında 3 yıldız için %25 daha çok süre), **Ustanın Çay
    Bardağı** (pazarlıkta +1 tur sabır), **Usta Mührü** (anlaşmalarda +1 itibar şansı +%8), **İsviçre Parça Seti**
    (premium/lüks için her türden 2'şer malzeme). 2 yıldız: +4 itibar.
  - Unvanın mühürle değişir: çırak, kalfa (1), usta (3), başusta (5).
- **Tamirciler Kupası** (çarşamba, fuar haftası dışında): sekiz ustalık **eleme ağacı**. Çeyrek final, yarı final, final:
  her turda bir rakiple aynı işe aynı anda başlarsın, puanı yüksek olan üst dala çıkar. Tamir sürerken rakibinin ne kadar
  ilerlediği üstteki şeritte görünür.
  - Yedi rakip hep aynıdır ve seni hatırlar: kibirli şampiyon **Cımbız Kenan**, yavaş ama kusursuz **Zemberek Hayri**, eli
    çabuk ama dikkatsiz genç **Arda**... Her birinin iyi olduğu bir bakım vardır; aranızdaki skor karşılaşma kartında yazar.
  - 1.: katılım ücretinin 6 katı, +15 itibar ve **kupa**; 2.: 2 katı, +6 itibar; yarı finalde elenen: +3 itibar. Sonunda
    kürsülü tören. Kupalar dükkânın **kupa rafında** durur, her biri anlaşmalarda +1 itibar şansını %5 artırır.
- **Kaç Para Eder?** (salı, Kadran TV): stüdyoya beş saat gelir, sen ve iki konuk fiyatını tahmin edersiniz. Fiyatı cetveli
  kaydırarak seçersin. En yakın olan puanı alır (son saatte iki), %5 içinde bilen bir puan daha. Bir kez **ustayı arayıp**
  fiyat aralığı sorabilirsin.
- **Hangi Marka?** (başka bir salı, aynı stüdyo): markası saklanmış beş saat, dört şık. Saat üç aşamada açılır: **karartı**
  (3 puan), **marka yazısı bantlı kadran** (2 puan), **modelin adı** (1 puan). Son saatte puanlar iki katıdır, yanlışa puan
  yoktur. Usta telefonda iki şıkkı eler.
- İki yayının ödülü aynıdır: birinciye para, takipçi, +8 itibar ve üç gün boyunca seni ekranda görüp gelen günde +2 müşteri.

(Kurallar `Core/Contests.cs`, `Tournament.cs`, `PriceShow.cs`, `BrandShow.cs`, akış `ShopGame.Contests.cs`; sahneler `Core/Mini/`
içinde `MiniBracket.cs`, `CupArt.cs`, `MiniMaster.cs`, `MiniStudio.cs`, `MiniShow.cs`, `MiniBrand.cs`; ekranlar `Views/Screens/`
içinde `ContestScreen.cs`, `MasterScreen.cs`, `ShowScreen.cs`, `BrandScreen.cs`.)

### Dükkânın içi ve döşeme

Dükkân artık derinliği olan bir **oda**: tavan, arka duvar, zemin ve gerçekten açılan bir kapı. Kapının camından semtin
kendi sokağı görünür, önünden insanlar geçer; yağmur ve kar da oradan belli olur. Müşteri gelince kapı açılıp kapanır, akşam
olunca sokak kararır ve odadaki lambalar yanar. Beş semtin dükkânı birbirinden farklıdır: mahallede çizgili duvar kâğıdı ve
ahşap kapı, Kapalıçarşı'da taş kemer, Kadıköy'de tuğla duvar ve demir kapı, Bağdat Caddesi'nde lambri ve çift kanatlı cam
kapı, Nişantaşı'nda lacivert ve altın.

Sabahları semt adının yanındaki **Döşe** düğmesiyle (ya da Mobilyacıdan **DÜKKÂNDA GÖR** ile) döşeme ekranı açılır:

- **YER, DUVAR, TAVAN, TEZGÂH:** eşyaya dokun, yerini parmağınla sürükleyerek seç. Sığmadığı yerde kırmızı olur, bırakınca en
  yakın boş yere oturur. Satın almadan önce rengini ve yerini kendi dükkânında denersin; **AL** deyince senin olur.
- **ÇEVİR** eşyanın yüzünü öbür yana döndürür. Duvar eşyalarının **BOYUT** düğmesi vardır (üç boy); büyük boy sığmıyorsa
  kendiliğinden küçülür, kapının üstü de kullanılır.
- **ODA:** duvar, zemin ve tezgâh. Bir seçenek bir kez ödenir, sonra istendiği kadar değiştirilir.
- **KÖŞELER:** birbirine yakışan eşyaları yan yana koyunca bir köşe kurulur ve bonusu gerçekten işler:

| Köşe | Ne ister | Bonusu |
|---|---|---|
| Çay Köşesi | sıcak bir içecek + oturacak yer | Pazarlıkta +1 tur sabır |
| Müzik Köşesi | müzik + oturacak yer | Pazarlıkta +1 tur sabır |
| Saat Duvarı | 3 saat | Alıcılar %3 daha cömert |
| Usta Köşesi | ustanın eşyası + ışık | Satıcılar %3 daha ucuz |
| Galeri | 3 resim | İtibar şansı +%10 |
| Yeşil Köşe | 2 bitki | İtibar şansı +%6 |
| Kedi Sefası | kedi + halı + bitki | Günde +1 müşteri |
| Vitrin Köşesi | camlı dolap + ışık + ayna | Zengin müşteri şansı +%4 |

Üstteki **ŞIKLIK** yıldızları yerleşimin güzelliğini gösterir; her dolu yıldız zengin müşteri şansına %1 ekler. Kapının önü
kapanırsa uyarı çıkar. Üstteki düğmeler: zar (hazır güzel bir düzen), güneş/ay (akşam nasıl görünür), müşteri çağır (gezip fikrini
söyler) ve topla (hepsini depoya kaldırır). Depoya kalkan eşya kaybolmaz.

**Görünüş seçenekleri** (`Core/Looks.cs`): her semtin kendine göre 4 duvarı ve 4 zemini, 5 tezgâh, 3 vitrin camı (düz, füme, kristal) ve
3 tabela (boyalı tahta, pirinç levha, altın harfli). Kaliteli seçenekler zengin müşterinin gözünü dükkâna çeker (her kalite puanı
+%2,5). Pahalı semtte daha pahalıdır; hazır gelen seçeneğe dönmek ücretsizdir.

Eski kayıtlardaki eşyalar kaybolmaz: hepsi yeni odada yerini alır. Kod: `Core/RoomGoods.cs` (eşyalar ve köşeler), `Core/RoomPlan.cs`
(yerleşim), `Core/Mini/MiniInterior.cs` (oda), `Core/Mini/MiniRoom.cs` (döşeme), `Views/ShopRoom.cs`, `Screens/RoomScreen.cs`.

### Başarımlar (rozet duvarı)

Ana menüdeki **Başarımlar** penceresinde ve telefondaki **Rozetler** uygulamasında 41 başarım var: ilk satış, 500 saat, 250.000 TL'lik tek satış, sahteci ve hırsız
yakalamak, polise çalıntı saat teslim etmek, bütün semtlerde dükkân, 1.000 takipçi, ünlüyle fotoğraf, ustanın
sınavında 3 yıldız, 5 mühür, kupada birincilik, Cımbız Kenan'ı yenmek, televizyonda birincilik, 10 hediye paketi, bit pazarında hazine, 10 takas, 5 tam takım satış,
5 bayi siparişi, koleksiyonda 3 set, 10 servis teslimi, dedenin saati, kendi saatini satmak, markanın ününü
100'e çıkarmak, 100. gün... Rozet açılınca bildirim
gelir; **ÖDÜLÜ AL** ile (ya da akşam fişinden hepsini birden) parası ve itibarı kasana eklenir. Kilitli rozetlerde ilerleme çubuğu ve "7 / 25" gibi sayaç
görünür (`AchievementDef.Progress` / `ProgressText`); hedefe en yakın kilitli rozet listenin üstündedir.

Telefondaki **Rozetler** bir madalya dolabıdır: üstte kaç rozetin olduğu (halka) ve hangi madenden kaç madalya aldığın, altında ödülü
bekleyenler (**AL** ya da **HEPSİNİ AL**), en az kalan üç rozet ve raflara asılı bütün madalyalar. Madalyaya dokununca büyür. Maden
ödülün büyüklüğüne göredir (`AchievementDef.Metal`): **bronz, gümüş, altın, elmas**; kazanılmamış olanlar karanlıktır.

### Telefon

Üçüncü sekme **Telefon**. Ana ekranı canlıdır:

- **Duvar kâğıdı** Galata ve Boğaz'dır; sabah, gündüz ve akşam değişir, dışarıda yağmur ya da kar varsa orada da yağar.
- Büyük **saat**, tarih ve hava; altında iki küçük pencere: takvimde **sırada** ne var ve **servetinin** son günlerdeki çizgisi.
- **Bildirimler** kaydırılır: önemliler (ödül, mesaj, çalınan saat...) beyaz, sıradanlar koyu cam. Dokununca ilgili sayfa açılır.
- Altı uygulama. **Takvim** simgesinde bugünün tarihi yazar, kırmızı sayı bekleyen işleri gösterir.

Uygulamalar:

- **Saatgram** (sosyal medya): günde bir kez vitrindeki bir saatin fotoğrafını paylaş. Gönderi gece boyunca beğeni
  toplar: **kaç beğeni aldığını ve kaç takipçi geldiğini ertesi gün telefonu açınca görürsün** (bildirim ve uygulama
  simgesinde kırmızı rozet; takipçiler o sabah eklenir). Beğeni ve takipçi gelir;
  pahalı ve temiz saatler daha çok beğenilir, kirli/çizik saatler az. **Her 200 takipçi dükkânına günde +1 müşteri**
  getirir (en fazla +4). Dört sekmesi var: **Akış**, **Paylaş**, **Mesajlar**, **Profil**.
  - **Paylaş:** bugünkü çekim yerleri ve vitrinindeki saatler (trenddekilerde **TREND** etiketi). Saate dokununca
    "Nerede çekelim?" penceresi açılır. Her gün **4 yer** sunulur: **bilek çekimi**
    her zaman var, gerisi günden gelir. Yağmurlu günde **yağmurlu pencere**, karlı günde **zirve** mutlaka çıkar.
    **Koleksiyon tepsisi** için vitrinde en az 3 saat gerekir; saat vitrindeki 3 saatle birlikte tepsiye dizilir.
    Pencerede her yerin saatle birlikte küçük fotoğrafı ve saate uyumu yazar: **çok yakışır +%35 beğeni**, olur,
    **pek uymaz −%25**. 17 yer var (gerçek saat fotoğrafçılığındaki çekim türlerinden):

    | Tür | Yerler | Kime yakışır |
    |---|---|---|
    | Bilekte (saat kolda, kayış kolun arkasında kalır) | Bilek çekimi, Takım elbiseyle, Direksiyonda, Zirvede, Dalışta | Dalgıç saat dalışta; pilot ve dijital saat zirvede; kronograf direksiyonda; deri kayışlı ve altın saat takım elbiseyle |
    | Manzara | Boğaz'da gün batımı, Kumsalda, Yağmurlu pencere | Altın ve deri kayışlı saat Boğaz'da; dalgıç saat kumsalda |
    | Masa (düz serim) | Çay ve simit, Kahve ve gazete, Düz serim, Vitrinde | Ucuz saatler çay-simitte; deri kayışlı saat kahve-gazetede; çelik bilezikli saat düz serimde |
    | Özel | Makro kadran, Gece fosforu, Kutu açılışı, Koleksiyon tepsisi, Saatçi tezgâhı | Makro: pahalı ve kusursuz saat (kusur yakında belli olur). Fosfor: dalgıç ve pilot saat (karanlıkta göstergeler parlar). Kutu açılışı: yalnız kutusu olan saat. Tepsi: her saate yakışır. **Tezgâh: kusurlu saat** ("restorasyon" gönderisi, kusur cezası yok) |

  - **Akış:** tepede yuvarlak hikâyeler (ilki senin: **+** ile paylaş), gece aldığın beğeniler ve gündem haberi. Altında başka saat meraklılarının bugünkü ve dünkü gönderileri. Her biri saatine yakışan bir yerde çekilmiş
    (dalgıç saat su altında, pilot saat dağda...). Arada başka saatçi dükkânlarının vitrin ve tepsi gönderileri,
    altında yorumlar, bazen patlayan bir gönderi var. Senin o günkü gönderin akışta onların arasında görünür.
    Beğendiğin gönderinin kalbine dokunabilirsin (yalnız süs).
  - **Profil:** kapakta dükkânının bugünkü hâli, takipçi hedefi ve gönderilerin; kare küçük fotoğraflar olarak dizilir (beğeni sayısıyla); dokununca büyür.
    (Ayarlar: yerler, uyum ve yazılar `Core/PostScenes.cs`; fotoğraf çizimleri `Tools/ArtGen/saatgram-art.js`;
    saatin fotoğraftaki yeri `Views/PostPhoto.cs`.)
  - **Mesajlar (alım satım):** paylaştığın bir saate haftada bir kadar talip çıkar, mesaj atar; pazarlık yazışarak yapılır (daha
    fazlasını iste, kabul et ya da vazgeç). Akışta da arada bir **SATILIK** etiketli gönderi görünür: **MESAJ AT**, sonra "Çalışıyor
    mu?", kadranın yakın fotoğrafı, seri numarası ve kutu/belge sor, fiyat öner. **Söylenen her zaman doğru değildir:** kimi satıcı
    kusuru saklar, kimi taklit satar (kadrandaki marka yazısını oku, seri numarasının kaydına bak, fazla ucuza şaşır). İkiden fazla
    soru satıcıyı sıkar. Anlaşınca kurye saati ertesi sabah getirir. Sahte saati mesajla satarsan alıcı geri yollayabilir.
    (Ayarlar: `Core/SocialTrade.cs`; kurallar `Core/ShopGame.SocialTrade.cs`; ekran `Views/Screens/PhoneScreen.Messages.cs`.)
- **Zaman Bank** (dört sekme: **Hesap** kart, servet grafiği, kumbara ve hesap hareketleri; **Döviz**; **Kredi**;
  **Sigorta**): kredi çek, borcunu öde; kumbaraya para yatır, çek. Kredi limiti itibarın ve dükkânlarınla
  büyür. Borca her gece %1 faiz işler, hesaba %0,2. Gün sonu fişinde banka hareketleri ve faizler görünür.
  **Kredi kuralları:** aynı anda **tek kredi** çekilir (borcun varken yeni kredi yok); kredi kapanınca **2 gün** yeni
  kredi çekilemez. Kredi **10 gün** içinde tamamen kapatılmalı (son 3 günde sabah uyarısı çıkar). Kapatmazsan 10. gün
  sabahı dükkâna bankanın **tahsilat görevlisi Necmi Bey** gelir: takım elbiseli, çantası tezgâhta; "borcunuzu
  ödemeniz lazım" der ve **2 gün süre** verir (panelden hemen **BORCU ÖDE** de diyebilirsin). Yine ödemezsen 2 gün
  sonraki sabah **haciz**: borç kadar saatine el konur (saat piyasa değerinin %80'inden sayılır, para üstü verilmez).
  Saatler borcu kapatmazsa kalan borç bitene kadar **her satışının yarısı** (müşteri, sipariş, takas, mezat) bankaya
  kesilir; satış ekranında ve gün sonu fişinde görünür. (Ayarlar: `Core/Phone.cs` → `Bank`; kurallar
  `Core/ShopGame.Loans.cs`; çanta çizimi `Shop/briefcase`.)
  **Saat sigortası** da buradan yapılır: saatlerin listelenir, her birinin yanında **SİGORTALA** düğmesi ve primi var.
  **Döviz kuru** da buradadır: frank, yen ve dolar; günlük değişim, 30 günlük grafik, kulis (bkz. Döviz kuru).
- **Canlı Mezat** (açık artırma):
  - *Saat al*: her gün birkaç saat mezata çıkar (çoğu bakım ister); her lot kadife perdeli kendi sahnesinde durur. **Mezata katıl**'a bas: rakipler açılış fiyatını
    verir, sen **Teklif ver** ile artırırsın. Ekranda canlı yayın vardır: sunucu kürsüde, saat dönen standda, kalpler ve
    yorumlar akar, teklif veren kalabalıkta belirir. Geri sayım yoktur; teklif durunca **SATIYORUM** lambaları sırayla
    yanar, sonuncusunda tokmak iner. Her yeni teklif lambaları söndürür.
    Rakiplerin gizli bir üst sınırı vardır, sabırlı ol!
  - **Canlı mezat:** her mezatta 3-5 rakip vardır ve **sen beklesen de kendi aralarında artırırlar**; fiyat sen
    dokunmadan da yükselir. Her rakibin bir tarzı var: **temkinli** adım adım artırır, **agresif** bazen 2-4 adım
    birden atlar, **son saniyeci** sessiz bekler ve süre bitmek üzereyken teklif atar (süre yenilenir). Üst sınırına
    yaklaşan rakip tereddüt eder ve çoğu zaman çekilir. Sahnede izleyici sayısı ve canlı yorumlar akar ("Bu fiyata
    kaçmaz!", "Son saniye!"); listede rakipler ve çekilenler, teklif geçmişinde **SON SANİYE!** ve **N ADIM ATLADI**
    etiketleri görünür. Kazanmak için yine en güçlü rakibin sınırını geçmen gerekir: canlılık fiyatı senin aleyhine
    şişirmez. (Ayarlar: `Core/Phone.cs` → `Auctions`.)
  - *Gizemli kutular*: çoğu gün listeye içi görünmeyen bir kutu düşer (bazen iki, farklı türde). Kutudan **yalnızca saatler
    ve tamir malzemeleri** çıkar; hurda ya da nakit yoktur. Beş tür kutu vardır, her birinin **riski** (5 noktalık
    gösterge) farklıdır:

    | Kutu | Risk | İçinde |
    |---|---|---|
    | Eski Saatçi Çekmecesi | ● | 2-4 yıpranmış saat (bir alt sınıf) ve bol tamir malzemesi; nadiren hasarlı iyi bir saat |
    | Kargo Paleti | ●● | 3-5 sıfır ya da çok iyi saat, çoğu aynı model; bazen ıslanmış (kirli) palet |
    | Koleksiyoner Sandığı | ●● | Tek markadan 2-3 saat; bazen o markanın amiral saati |
    | Miras Kutusu | ●●● | 1-3 saat, biri kutunun sınıfında; bazen bir üst sınıftan sürpriz |
    | Kilitli Kasa | ●●●●● | Çoğu zaman neredeyse boş ya da tek saat; nadiren üst sınıftan efsane bir saat |

    Listede kutunun riski, içeriğinin **genelde** düştüğü aralık (kutuların yarısı bu aralıkta) ve açılış fiyatı yazar.
    Rakipler kutuya ortalama değerinin altında kalan bir üst sınır koyar; yani sabırlı teklif verirsen kutular
    ortalamada kârlıdır, ama riskli kutular sık sık zararına çıkar. Kutudan saat çıkacağı için **teklif vermek için
    vitrinde en az bir boş yer** gerekir; kutu açılınca tüm saatler vitrine girer (vitrin taşabilir, o zaman yeni saat
    almadan önce satman gerekir). Malzemeler atölyeye gider; ödenen para saatlerin değerine göre maliyetlerine
    paylaştırılır.

    **Açılış:** kutuyu kazanınca içindekiler kapalı kartlar olarak dizilir. Kartlara dokundukça **en ucuzdan en
    değerliye** tek tek çevrilir. Kartın rengi nadirliğini gösterir: gri **SIRADAN**, yeşil **İYİ**, mavi **NADİR**, altın
    **EFSANE** (efsane kartın arkası parlar, fanfar çalar). **HEPSİNİ AÇ** hepsini birden çevirir. Hepsi açılınca
    içeriğin toplam değeri, ödediğin fiyat ve kâr/zarar yazar. (Ayarlar: `Core/MysteryBoxes.cs`; kutu değerlerini görmek
    için `dotnet run -c Release -- kutular`.)
  - *Saatini sat*: günde bir saatini mezata koy; teklifler canlı olarak gelir, en yüksek teklife satılır
    (%10 komisyon). Satılmayan ve sahte çıkan saatleri elden çıkarmanın yolu. **Bozuk saat mezata konamaz.**
- **Takvim**: mevsim manzarası, hava tahmini, ay sayfası, resimli etkinlikler ve Çarşı Postası (yukarıda).
- **Rozetler**: başarımlar ve ödülleri (yukarıda).
- **Sarı Site** (sarı ilan sitesi): dükkân kiralama/satın alma, ev sahibi, eleman ilanları ve **Vasıta** (araba) ilanları (aşağıda).

Telefondan çıkarsan süren mezat o anki en yüksek teklifle biter. Akşam (gün bitince) banka ve mezat kapalıdır.

### Sekmeler ve harita

Altta üç sekme var: **Dükkân**, **Harita** ve **Telefon**.

| Yer | Nasıl gidilir? | Ne işe yarar? |
|---|---|---|
| **Dükkân** | Dükkân sekmesi | Dükkânın içi: sabah hazırlığı, tezgâhta müşterilerle pazarlık, akşam gün sonu fişi |
| **Vitrin dolabı** | Dükkânda tezgâhın camına (ya da sağ üstteki **Vitrin** çipine) dokun | Saatlerin etiket fiyatları: bir saate dokun, − / + ile ayarla; **Etiketler** ile hepsini birden ayarla. Boş rafa dokunmak toptancıya, kilitli rafa dokunmak mobilyacıya götürür |
| **Harita** | Harita sekmesi | İstanbul haritası: semt raptiyesine dokun, dükkân aç ya da o gün hangi dükkânında çalışacağını seç. Mekân tabelasına dokun, oraya git |
| **Toptancı** (haritada) | Kamyon tabelası | Üç sekme: **SAATLER** (depo rafı: kutuya dokun, **RAFTAN AL**, kutu el arabana gelsin; her sabah yenilenir, pazarlıksız), **ATÖLYE** (raftan sepete bakım malzemesi, aletler), **BAYİ** (yetkili bayinin sayfası çevrilen dergisi) |
| **Mobilyacı** (haritada) | Koltuk tabelası | Gezilen mağaza: parmağınla kaydır, o semte özel eşyalara dokun (mahallede semaver ve tavla, çarşıda çini, Nişantaşı'nda piyano...), **DÜKKÂNDA GÖR** ile almadan önce kendi dükkânında dene. Her semtte satılan mobilyalar, duvar ve zemin, vitrin dolabı, cam ve tabela da sekmelerde |
| **Döşe** | Sabah dükkânda semt adının yanında | Eşyaların yerini parmağınla seç, çevir, boyunu değiştir, köşe kur; duvarı, zemini ve tezgâhı değiştir |
| **Reklam Ajansı** (haritada) | Megafon tabelası | Reklamlar dükkânının adıyla basılmış hâlde görünür: el ilanı, gazete, radyo, fenomen (sabahları, günde bir) ve mahalleye asılan kalıcı reklam (afiş, sosyal medya, tabela, otobüs, ışıklı pano: her gün +müşteri). Masadaki makette gelecek müşteriler yürür |
| **Güvenlik** (haritada) | Kalkan tabelası | Kontrol odası: ekranda dükkânının gece hâli, takılan cihazlar ve sıradaki paketin planı. **HIRSIZ DENEMESİ** o güvenlikle ne olacağını canlandırır. Premium ve Lüks saat müşterileri ancak güvenlikli dükkâna gelir (Ultra Lüks: 3. seviye) |
| **Saat Fuarı** (haritada, ayda bir hafta sonu) | Çadır tabelası | Stant stant gezip fuar fiyatına saat ve indirimli malzeme al |
| **Bit Pazarı** (haritada, ayın 7'si ve 28'i) | Büyüteç tabelası | Hurdaların arasında değerli saat ara |
| **Atölye** (haritada, Bağdat'ta dükkânın varsa) | İngiliz anahtarı tabelası | Saat sök, parçalardan kendi saatini yap (günde 1), logo, geliştirmeler |
| **Fabrika** (haritada, Nişantaşı'nda dükkânın varsa) | Dişli tabelası | Bant hattında toplu saat üretimi (günde 3+), toplu parça alımı, geliştirmeler |
| **Mezat Salonu** (haritada) | Tokmak tabelası | Pazar günleri beş seçme saat; itibarın yetince kendi müzayeden (yukarıda) |
| **Saat Kulesi** (haritada, görev başlayınca) | Saat tabelası, sonra kulenin kendisi | Tasarım, çan ve kadran, vinç, makine, açılış; bitince çalışan kule |
| **Ana menü** | Oyun açılınca; oyunda sol üstteki menü düğmesi ya da geri tuşu | Dükkâna gir, Başarımlar, Koleksiyon, Ayarlar (yukarıda) |
| **Koleksiyon** | Vitrin dolabının üstündeki **Koleksiyon** çipi ya da ana menüdeki **Koleksiyon** | Müze duvarı: sergilenen saatler, prestij, bilet geliri ve setler |
| **Telefon** | Telefon sekmesi | Saatgram, Zaman Bank, Canlı Mezat, Takvim, Rozetler, Sarı Site (yukarıda) |

Mekânlarda aldığın her şey o gün çalıştığın dükkâna gider. Pahalı semtlerde fiyatlar da yüksektir.

### Geliştirmeler (her dükkan için ayrı)

| Geliştirme | Nereden? | Etkisi |
|---|---|---|
| **Vitrin Dolabı** | Mobilyacı | Daha fazla saat sergileyebilirsin (başta 6, her seviye +1, en fazla 16) |
| **Kalıcı Reklam** | Reklam Ajansı | Her gün daha fazla müşteri gelir |
| **Güvenlik** | Güvenlik şirketi | Premium ve Lüks saat müşterileri ancak güvenlikli dükkana gelir; Ultra Lüks için 3. seviye (sadece Nişantaşı) |

### Reklam kampanyaları (sadece o gün)

Sabah, dükkânı açmadan önce reklam ajansından günde bir kampanya yapabilirsin. Sadece o gün, o dükkâna müşteri getirir.

| Kampanya | Fiyat (Mahalle) | Etkisi |
|---|---|---|
| El İlanı | 300 TL | Bugün +2 müşteri |
| Gazete İlanı | 900 TL | Bugün +4 müşteri |
| Radyo Reklamı | 2.500 TL | Bugün +7 müşteri |
| Fenomen Tanıtımı | 6.000 TL | Bugün +11 müşteri |

### Mobilyacının eşyaları (her semtin kendi eşyaları)

Eski "Dekorasyon" geliştirmesinin yerini aldı. Her semtin mobilyacısı **o semte özgü yedi eşya** satar (her etki
türünden bir tane): ilk dükkâna aldığın eşyalarla Nişantaşı'na alacakların bambaşkadır. Üst semtlerin eşyaları hem
daha pahalı hem daha güçlüdür. Her eşya bir kez alınır, dükkânın içinde istediğin yere konur ve kalıcı bir etki
verir (nereye koyduğun etkiyi değiştirmez, köşe kurdurur); eşyaların etkisi (müşteri, cömert alıcı, ucuz satıcı, zengin müşteri) tezgâhtarın işlettiği şubede de geçer. Eski kayıtlarda başka semtin eşyası olan dükkân onu korur (etkisi
sürer; mobilyacıda "Başka semtten gelenler" altında görünür).

Mağazanın **MOBİLYA** reyonunda bir de her semtte satılan **24 mobilya** vardır: berjer, kanepe, sehpa, halı, camlı dolap, ayaklı saat
(gerçek oyun saatini gösterir), usta çekmecesi, lambader, zeytin, istasyon saati, ayna, afiş, aplik, sarkıt lamba, pervane, sarmaşık,
yazarkasa, terazi, fanus saat, vazo... Her birinin **dört rengi** olur ve bir dükkâna aynısından üç tane konabilir. Tek başlarına etkileri
yoktur; dükkânı güzelleştirir ve köşeleri tamamlarlar. İlk dükkân dededen kalma bir sandalye ve bir afişle açılır.

Etkiler: **satış** (alıcılar daha cömert), **alış** (satıcılar daha ucuza verir), **müşteri** (günde +N),
**sabır** (pazarlıkta +N tur), **zengin müşteri** şansı, **itibar** (anlaşmalarda fazladan +1 itibar ihtimali),
**kasa** (gece en değerli N saat kilitli).

| Semt | Eşya | Fiyat | Etkisi |
|---|---|---|---|
| **Mahalle Arası** | Saksı Bitkisi | 500 TL | İtibar %15 |
| | Çay Semaveri | 900 TL | Satıcılar %5 daha ucuza verir |
| | Tavla Köşesi (hasır tabureler, açık tavla, çay) | 1.500 TL | +1 tur sabır |
| | Tekir'in Sepeti (dükkânın uyuyan kedisi) | 2.000 TL | Günde +2 müşteri |
| | Çelik Kasa | 2.500 TL | Gece 2 saat kasada |
| | Guguklu Saat (kapısından kuş çıkar) | 3.500 TL | Alıcılar %5 daha cömert |
| | Kanarya Kafesi | 4.500 TL | Zengin müşteri +%8 |
| **Kapalıçarşı** | Sedef Kakmalı Sehpa (Türk kahvesi ve lokum) | 3.500 TL | +1 tur sabır |
| | Ekspertiz Masası | 5.000 TL | Satıcılar %7 daha ucuza verir |
| | Demir Kuşaklı Sandık | 5.500 TL | Gece 3 saat kasada |
| | İznik Çini Pano | 6.000 TL | İtibar %20 |
| | Bakır Asma Tabela (cep saati biçiminde) | 6.500 TL | Günde +3 müşteri |
| | Mozaik Fenerler | 7.500 TL | Alıcılar %7 daha cömert |
| | El Dokuma Kilim | 9.000 TL | Zengin müşteri +%12 |
| **Kadıköy** | Gramofon | 10.000 TL | +2 tur sabır |
| | Espresso Makinesi | 12.000 TL | Satıcılar %8 daha ucuza verir |
| | Şifreli Duvar Kasası | 12.000 TL | Gece 4 saat kasada |
| | Işıklı Tabela | 14.000 TL | Günde +3 müşteri |
| | Sokak Sanatı Tuvali (eriyen saat, gözlüklü martı) | 15.000 TL | İtibar %25 |
| | Vapur Maketi | 18.000 TL | Alıcılar %9 daha cömert |
| | Bronz Boğa | 22.000 TL | Zengin müşteri +%16 |
| **Bağdat Caddesi** | Deri Koltuk | 22.000 TL | +2 tur sabır |
| | Makaron İkramlığı | 25.000 TL | Satıcılar %10 daha ucuza verir |
| | Parmak İzli Kasa | 28.000 TL | Gece 6 saat kasada |
| | Sertifika Duvarı | 30.000 TL | İtibar %30 |
| | Dış Vitrin | 35.000 TL | Günde +4 müşteri |
| | Manzara Tablosu | 40.000 TL | Alıcılar %11 daha cömert |
| | Akvaryum | 50.000 TL | Zengin müşteri +%20 |
| **Nişantaşı** | Kırmızı Halı ve Kordon | 45.000 TL | Günde +4 müşteri |
| | Kombinasyonlu Büyük Kasa | 50.000 TL | Gece 8 saat kasada |
| | Saat Kurma Dolabı | 55.000 TL | Satıcılar %12 daha ucuza verir |
| | Usta Büstü (göz lupalı mermer büst) | 60.000 TL | İtibar %35 |
| | Kuyruklu Piyano | 70.000 TL | +2 tur sabır |
| | Klasik Portre | 80.000 TL | Alıcılar %13 daha cömert |
| | Kristal Avize | 100.000 TL | Zengin müşteri +%25 |

Eski kayıtlar otomatik taşınır: Dekorasyon'a harcadığın para kasana geri eklenir.

### Günler ve olaylar

Her gün aynı sayıda müşteri gelmez. Müşteri sayısı ortalamanın ±%25'i kadar oynar; haftanın günü çarpanı vardır
(cumartesi en kalabalık, pazartesi en sakin) ve bazı günler bir olay olur. Olay, sabah duvardaki notta yazar:

| Olay | Etkisi |
|---|---|
| Sağanak yağmur | Daha az müşteri |
| Maaş günü | Alıcılar cömert, biraz daha kalabalık |
| Turist kafilesi | Çok kalabalık, zengin müşteri şansı yüksek |
| Durgun piyasa | Az ve pinti alıcı, satıcılar artar |
| Koleksiyoncu buluşması | Saatini satmak isteyen çok |
| Hediye sezonu | Kalabalık, alıcılar çoğalır |
| Derbi akşamı | Sokaklar boş |
| Sokak festivali | Dükkâna akın var |
| Elektrikler kesik | Nadir: dükkân karanlık, saatlere fenerle bakılır (aşağıda) |

### Elektrik kesintisi (nadir)

10. günden sonra yaklaşık **iki ayda bir** (60 günde bir) olur. Takvimde önceden görünmez, **o sabah öğrenirsin**: duvardaki notta
"ELEKTRİKLER KESİK!" yazar. O gün:

- Dükkân karanlıktır; tezgâhtaki gaz feneri çevresini aydınlatır.
- **İNCELE** penceresinde kadran ve makine karanlıkta kalır. Feneri parmağınla gezdirip yazıyı ve saniyeyi okursun.
  3 boyutlu incelemede de ışık parmağını izler.
- Müşteri biraz azdır (~%15). Çizik görünmediği için alıcılar cömerttir, ama sahte saat getiren satıcı **iki kat** olur.

Kesinti özel günlere (bayram, yılbaşı...) denk gelmez. (`Core/PowerCuts.cs`, fener: `Views/Lantern.cs`)

### Gece kapı çalıyor (nadir)

12. günden sonra yaklaşık **bir buçuk ayda bir** (38-57 günde bir), dükkânı kapatınca gün sonu fişinden önce kapı çalar. Camda bir gölge
vardır: yüzünü görmezsin, yalnızca **sesi, gölgesi ve elindeki saat** bellidir (kapüşon, valiz, baston, arkada ikinci bir
gölge...). Açmadan önce **tek soru** hakkın var:

- **"KİMSİN?"**: cevap verir, ama doğru söylediğinin garantisi yok.
- **"SAATİ GÖSTER"**: saati cama tutar; kadranındaki yazıyı ve saniyesini büyüteçle görürsün (taklidi yakalamak için).

Sonra **KAPIYI AÇ** ya da **AÇMA**. Kapıdaki şunlardan biri çıkar:

| Kim | Ne olur |
|---|---|
| Yolda kalan | Gerçek saati piyasanın yarısına satar |
| Eski koleksiyoncu | Kutulu, belgeli saati üçte birine bırakır (hayatının fırsatı) |
| Çalıntı satan | Çok ucuz, ama birkaç gün içinde kayıp ilanı çıkar |
| Sahteci | Taklit saat satmaya çalışır |
| Hırsız | İçeri dalar: alarm varsa çoğu zaman kaçar, yoksa bir saat (ya da kasadan biraz para) götürür |
| Saat bulan komşu | Yerde bulduğu saati sana bırakır |
| Dalgın Rıza | Saat kaç diye sorar |

Satıcıyla **PAZARLIK ET** diyebilirsin (dörtte üçünü teklif eder, bir kez): malı kendinin olmayan çabuk iner, dürüst olan
kırılıp gidebilir. Kapıyı açmadıysan sabah **Haberler**'de kimi kaçırdığını (ya da neyden kurtulduğunu) duyabilirsin.
Hırsızın aldığı saat, sigorta ve mezat kuralları gece soygunuyla aynıdır. (`Core/NightKnocks.cs`,
`Core/ShopGame.Surprises.cs`, sahne `Core/Mini/MiniKnock.cs`)

### Deli müşteriler

Yaklaşık **üç günde bir**, günün müşterilerine **ek olarak** bir tuhaf kişi uğrar: saat almaz, satmaz; bir şey sorar,
iki cevaptan birini verirsin, gider. **Dalgın Rıza** "Saat kaç?" diye sorup gider ve her gelişinde hikâyesi biraz ilerler
(5 ziyaret); ayrıca tost isteyen Aç Kemal, bugünün gününü soran Zaman Yolcusu, kuşu kaçan Telaşlı Şadi gibi 19 kişi daha
var. Kimsenin sırasını almazlar ve zararları yoktur; bazı cevaplar +1 ya da +2 itibar getirir. Aynı kişi 14 başka ziyaret
geçmeden yeniden gelmez. (`Core/Oddballs.cs`: yeni bir kişi eklemek için listeye bir satır eklemek yeter)

### Dükkân adı

Yeni oyuna başlayınca ilk sabah **"Dükkânına bir ad ver"** penceresi açılır: yazıp **Tabelaya yaz**'a basarsın ya da
**SAATÇİ kalsın** dersin (öğretici bundan sonra başlar). Sonradan değiştirmek için Mobilyacıdaki **Dükkânın adı**
kartını kullanırsın (yeni açtığın şubelerin adı da oradan, o şubedeyken verilir). Ad en çok
20 harf olur ve tabelada büyük harfle yazar. Boş bırakırsan tabela yine "SAATÇİ" olur. Ücretsizdir.
(`ShopGame.RenameShop`, `ShopNames`)

### Hurda

Vitrinde bir saate dokununca açılan sayfada kırmızı **HURDA** düğmesi var. Basınca "Emin misin hocam?" diye sorar;
**Evet, yolla** dersen saat gider, hurdacı gerçek değerinin %10'unu verir (taklitte taklit değerinin). Bozuk ya da sahte
çıkan saatten kurtulmak için. Müşteri varken olmaz. (`ShopGame.ScrapWatch`)

### Hileler

Ana menüde **Ayarlar**'ın altındaki **Hileler** bölümü her sürümde açıktır: +10 bin / +1 milyon / +100 milyon TL,
+100 / +1000 itibar, vitrine sıfır, kutulu ve belgeli ekonomik / premium / lüks / ultra lüks saat (vitrin doluysa gelmez), bütün
dükkânlardaki saatleri tamir et, her yeri temizle, bütün atölye aletleri, kredi borcunu sil; olayları hemen
görmek için **Elektriği kes**, **Gece kapı çalsın** (dükkânı kapatınca gelir) ve **Deli müşteri** (sıradaki müşteri olur).
Kaç kez hile kullanıldığı kayda yazılır ve orada görünür. (`Core/ShopGame.Cheats.cs`)

### Semtler ve şubeler

| Semt | Açılış bedeli | Gereken itibar | Müşteriler |
|---|---|---|---|
| Mahalle Arası | başlangıç | - | Markasız ve ekonomik saatler |
| Kapalıçarşı | 6.000 TL | 25 | Ekonomik ağırlıklı; markasız ve orta segment de var |
| Kadıköy | 75.000 TL | 120 | Orta segment, biraz premium |
| Bağdat Caddesi | 750.000 TL | 400 | Premium ağırlıklı, lüks başlıyor |
| Nişantaşı | 5.000.000 TL | 900 | Premium ve lüks; 3. seviye güvenlikle ultra lüks |

Bağdat Caddesi ve Nişantaşı dükkânları **hazır güvenlikle** açılır (Bağdat 1, Nişantaşı 2. seviye): bu semtlerin
zengin müşterileri ilk günden gelir, orta segmentte takılı kalmazsın.

Yeni bir semtte dükkan açınca eski dükkanın kapanmaz, **şube** olur. Her sabah hangi dükkanda çalışacağını
**Semtler** sekmesinden seçebilirsin.

**Her dükkânın kendi vitrini var.** Başka dükkâna geçince tezgâhtaki saatler seninle gelmez, o dükkânın vitrininde
kalır; gittiğin dükkânda da o dükkânın kendi saatlerini bulursun. Saatleri dükkânlar arasında **kuryeyle** taşırsın
(ücretsiz, müşteri yokken): vitrinde "Diğer dükkânlarının vitrinleri" kartındaki **KURYE** ya da Sarı Site'deki
**Kurye** düğmesi. Pencerede **Getir** (şubedeki saate dokun, tezgâhına gelir) ve **Gönder** (tezgâhtaki saate dokun,
şubeye gider) sekmeleri var; vitrin doluysa saat gitmez. Taşınırsan (eski dükkân kapanır) ya da bir şube kapanırsa
o dükkânın saatleri bugünkü dükkânına taşınır. Eski bir kayıt açılınca bütün saatler o gün çalıştığın dükkânda kalır,
şubelerin vitrini boş başlar (tezgâhtar toptancıdan ve gelen satıcılardan mal toplar ya da kuryeyle saat gönderirsin).

**Şubede tezgâhtar gerçekten çalışır** (sen başka dükkândayken, akşam hesaplanır; `Core/ShopGame.Branches.cs`):

- O semtin müşterisi gelir (semt, reklam, eşyalar, itibar, haftanın günü, hava ve kir hesaba katılır). Bazı günler
  şube çok kalabalık olur, bazı günler sokakta kazı vardır: her gün farklı geçer.
- **Alıcıya** vitrindeki, sınıfına ve cebine uyan saati satar; yıldızı yüksek tezgâhtar pazarlıkta daha iyi fiyat alır.
- **Saat getirene** değerini tahmin edip ucuza alabilirse alır (en fazla tahmininin %72'sine); sahteyi yıldızına göre
  fark eder. Tamir edemeyeceği bozuk saati almaz.
- **Tamire saat bırakan** müşteriden ücret alır; akşam vitrindeki kusurlu saatleri onarır (günde 1-3 kusur, makine
  tamirini 3 yıldız ve üstü yapar).
- Vitrin yarıdan çok boşalınca **toptancıdan** birkaç sıfır saat çeker.
- Tek bir saate en fazla kasanın %25'ini ve **limitini** verir (şubenin tipik saatinin 1,75-2,75 katı, yıldızla
  artar); limitin 1,5 katından pahalı saati sana sormadan satmaz. Daha büyük işler için seni **arar**. O akşam
  ödenecek kira ve maaşların parasına dokunmaz: kasada onlardan artan para yoksa mal almaz.
- Düşük yıldızlı tezgâhtar arada **çam devirir**: taklidi orijinal diye alır, pahalı saati yok pahasına satar,
  vitrini açık unutur (sigortalıysa sigorta öder) ya da müşteriyle kavga eder (itibar -1). Sahte olduğu anlaşılan saati
  vitrinde tutmaz, taklitçiye verir.
- Sarı Site'de şubenin sayfasında vitrin (saat sayısı ve değeri), ortalama günlük kâr, tezgâhtarın limiti ve
  **tezgâhtarın defteri** (dün ne sattı, ne aldı, ne onardı) görünür. Gün sonu fişinde her şubenin satış/alış sayısı ve
  kârı yazar. Tezgâhtarsız şube kapalıdır: saatleri öylece bekler.
Kiradaki dükkânların kirası her pazar ödenir (eleman maaşları her akşam). **İflas:** gün sonunda kira ve maaşlardan sonra
kasa eksiye düşerse önce bankadaki vadeli hesabından kendiliğinden çekilir; o da yetmezse **iflas edersin ve oyun biter**
(gün sonu fişinin üstünde kırmızı **İFLAS ETTİN** kartı, tek düğme **YENİ OYUNA BAŞLA**). Önceden uyarılırsın: o
akşamki ödemeye kasan ve hesabın yetmiyorsa sabah dükkânda kırmızı uyarı çıkar, üstteki kasa kırmızı görünür ve gün
içinde kasa bu tutarın altına inince bir kez mesaj gelir. Kurtulmak için gün bitmeden saat sat ya da bankadan kredi
çek. (Kural: `ShopGame.CloseDay`, `ShopGame.DueTonight`, `ShopGame.ShortTonight`.) Tablodaki
"açılış bedeli" satın alma fiyatının temelidir; kiralamak için bunun %60'ı kadar depozito yeter (bkz. Sarı Site).

### Sarı Site: dükkân kiralama, ev sahibi, elemanlar ve temizlik

Dükkânlar artık **Sarı Site**'den (telefon uygulaması ya da haritada semte dokununca) alınır:

Uygulamanın dört sekmesi (**Mülklerim, Emlak, Eleman, Vasıta**) fotoğraflı ilan kartlarından oluşur; karta dokununca ilanın
sayfası açılır, geri oku listede kaldığın yere döner:
- **Mülklerim**: sahip olduğun her şey burada: dükkânların, atölyen, fabrikan ve **vasıtaların** (araba, yat, helikopter; nerede
  durduğu yazar, dokununca park, parti, Cenevre ve satma düğmeleri açılır). Üstteki **Hepsi / Dükkân / Üretim / Vasıta** düğmeleri
  listeyi süzer. Her dükkân kendi semtindeki resmiyle görünür, tabelasında senin verdiğin ad yazar. Açıksa vitrini ışıklı
  (akşam olunca akşam resmi), tezgâhtarsız şubede kepenk iniktir. Sayfasında vitrin, kâr, kir, **ekip**, ev sahibi (zam
  isteği burada cevaplanır), tezgâhtarın defteri ve **Satın al / Kurye / Kapat** düğmeleri var.
- **Emlak**: boş dükkânın 3 fotoğrafı (dışarıdan, içeriden, akşam), günlük müşterisi, ev sahibi, fiyatları, **Kirala / Satın al**.
  Tutunca yeni dükkânının sayfası açılır; tezgâhtarı oradaki **Eleman bul** ile aranır. **Saat atölyesi** ve **saat
  fabrikası** da burada satılıktır (3 fotoğraf, fiyat, günlük üretim). Semtinde dükkânın varsa listenin en üstünde durur ve
  hemen alınır; yoksa en altta kilitli görünür ve ilan seni o semtin dükkânına götürür. Alınca **Mülklerim**'de kendi
  kartı olur (hazır ve sıradaki saatler, **Atölyeye git / Fabrikaya git**). Haritadaki tabelalarından da kurulabilir.
- **Eleman**: herkesin fotoğrafı var; arkasındaki yer yıldızına göre değişir (1 sokak tezgâhı ... 5 lüks butik). Sayfasında
  yetenek çubukları ve dükkânlarının her biri için maaşıyla **İşe al** (kendi elemanında **Gönder**, **İşten çıkar**).

Kurallar:

- **Kirala**: depozito peşin verilir (açılış bedelinin %60'ı, en az 14 günlük kira; dükkândan çıkarken geri gelir).
  Kira **haftalık** ve **her pazar akşamı** ödenir; her pazartesi %1,5-3,5 artar. Fiyatlar ilandan ilana ve haftadan
  haftaya biraz oynar. Oyuna Mahalle dükkânı haftalık 700 TL kirayla başlarsın.
- **Ev sahibi**: arada büyük **zam** ister (%20-35). Kabul edersin ya da reddedersin: reddedersen ya yumuşar (%5 zam)
  ya da **tahliye ihtarı** çeker (7 gün). Pazara kadar cevap vermezsen zam kabul sayılır. Birden fazla dükkânın varsa
  ev sahibi "dükkânı oğluma vereceğim" deyip seni çıkarabilir de. Çıkarılınca depozito ve eşyaların %40'ı geri gelir.
- **Satın al**: ilandan doğrudan ya da kiradaki dükkânı ev sahibinden (depozito düşülür) satın alırsın. Mülkte kira yok,
  zam yok, kimse çıkaramaz. Tahliye ihtarı gelmişse satın alınca iptal olur.
- **Dükkân kapatma**: o gün çalışmadığın her dükkânı kapatabilirsin. Haritada dükkâna dokunup **KAPAT** düğmesine bas
  (tapuluysa **SAT**); Sarı Site'de dükkânın kendi sayfasında da aynı düğme var. Günün her saatinde olur. Kiralık dükkânın
  kirası biter, depozito ve eşyaların %40'ı geri gelir. Tapulu dükkân ilan fiyatının %85'ine satılır. Düğmede ve onay
  penceresinde kasaya ne gireceği yazar. O dükkândaki geliştirmeler gider. Temizlikçi, temizlikçisi olmayan bugünkü
  dükkânına geçer; tezgâhtar boşta kalır (maaşı sürer, başka şubeye gönder ya da çıkar).
- **Taşınma**: başka dükkânında **BUGÜN BURADA ÇALIŞ**'a bastığında, şu anki dükkânında tezgâhtar yoksa (yani sen gidince
  boş kalıp kira ödeyecekse) oyun sorar: **Taşın, eskisi kapansın** (eski dükkân kapanır, parası geri gelir) ya da
  **Açık kalsın, sadece geç** (şube olarak durur). Taşınma sabah yapılır. Sarı Site'de kirası işleyip tezgâhtarı
  olmayan şube için "kirası işliyor" uyarısı çıkar.
- **Elemanlar**: senin olmadığın dükkân artık **elemansız çalışmaz**. Sarı Site'nin eleman ilanlarında her hafta
  5 **tezgâhtar** (1-5 yıldız) ve 2 **temizlikçi** var. Tezgâhtar pahalıdır (günlük maaşı şube gelirinin %35-75'i,
  yıldızla artar), temizlikçi ucuzdur. Tezgâhtar şubede gerçekten alıp satar ve tamir eder (bkz. Semtler ve şubeler);
  yıldızı yüksek tezgâhtar daha iyi pazarlık yapar, daha az hata yapar ve sahteyi daha iyi tanır. Düşük yıldızlı
  tezgâhtar arada **yanlış karar** verir: para kaybettirir, kavga ederse **ana itibarın düşer** (günde en çok -3).
- **Telefon araması**: büyük bir iş olunca tezgâhtar dükkânda çalışırken seni arar. **Alış**: şubeye pahalı bir saat
  geldi; saati (kusurlarıyla), istenen fiyatı ve kendi tahminini söyler. Alırsan para kasandan çıkar, saat **şubenin
  vitrinine** girer (sahte çıkarsa hemen anlaşılır). **Satış**: şube vitrinindeki en değerli saate alıcı çıktı; fiyatı,
  tahminini ve kaça almış olduğunuzu söyler, satarsan saat vitrinden çıkar, para kasaya girer. **Al/Sat**, **Reddet**
  ya da **Sen karar ver** (düşük yıldızlının tahmini şaşar). Müşteriyi çok kazıklamak ya da taklit satmak itibarı düşürür.
  Saat o arada kuryeyle getirildiyse iş olmaz; kasada para yoksa alamazsın. Açmadığın aramaya eleman kendi karar verir.
- **Kir ve temizlik**: her müşteri dükkânı biraz kirletir. Kirli dükkânda (%60+) müşteriler daha sabırsız ve daha az
  istekli olur, daha az müşteri gelir; çok pis dükkânda (%85+) şikâyet eder, itibar düşer. Sabah panelindeki
  **Temizle** ile iki bölümlü mini oyunu oyna ya da temizlikçi tut: her akşam sıfırlar.
  1. **Vitrin camı**: cam köpük içindedir. Çekçeği yukarıdan aşağı sonuna kadar çek; arkasından kendi saatlerin çıkar.
     Ortada bırakırsan iz kalır.
  2. **Yer**: elektrikli süpürgeyi gezdir, tozu da çöpü de yutsun. Dükkânın kedisi uyanırsa patilerini basa basa
     gezer; o izleri de al.
  İki bölüm de biterse dükkân neredeyse tertemiz olur; yarıda bırakırsan (**YETER, BIRAK**) o ana kadarki temizlik sayılır.

Ayarlar `Core/Property.cs`'te (şube işletme ayarları `Core/ShopGame.Branches.cs`'te), eylemler `Core/ShopGame.Staff.cs` ve `Core/ShopGame.Branches.cs`'te.
Ekranlar `Views/Screens/PhoneScreen.SariSite.cs` (sekmeler, Mülklerim), `.Estate.cs`, `.Staff.cs`, `.Cars.cs`; ortak kart ve sayfa
parçaları `.Ads.cs`. Resimler `Art/Site/`: `<semt>_open|closed|evening|empty|inside|night.jpg` ve `staff_t1..t5, c1, c2`
(arka plan + öndeki tezgâh; kişiyi oyun `CustomerAvatar` ile araya çizer). Hepsi `python3 Tools/CarStudio/sarisite.py` ile üretilir.

### Vasıta: araba, yat ve helikopter al, prestij kazan

Oyunun ilerisinde kasada biriken parayı harcayacak bir yer: Sarı Site'nin **Vasıta** sekmesinde on bir araba, bir yat ve bir helikopter satılık,
her birinden bir tane alabilirsin. Listede bir araca dokununca **ilan sayfası** açılır: parmakla kaydırılan 5 fotoğraf (dört
yandan ve içeriden), fiyat, prestij, itibar ve **Satın al** düğmesi oradadır. Aldığın aracın işleri (park, yat partisi, Cenevre)
ve **Sat** düğmesi de kendi ilanının içindedir. Telefonun geri oku ilandan listeye, kaldığın yere döner.

| Araba | Fiyat | Prestij | İlk alışta itibar |
|---|---:|---:|---:|
| Tofuş Şahin 1.6 (2001) | 15.000 TL | 3 | +6 |
| Renol Klio 1.0 TCe (2024) | 45.000 TL | 5 | +10 |
| Folksvagen Pasat (2019) | 90.000 TL | 7 | +14 |
| BMV 520i M Sport (2024) | 250.000 TL | 12 | +24 |
| Porşe Kayen Dizel (2016) | 400.000 TL | 14 | +28 |
| BMV Z4 sDrive20i (2025) | 650.000 TL | 16 | +32 |
| Reync Rovır Sport Dynamic SE (2023) | 1.200.000 TL | 22 | +44 |
| Avdi RS6 Avant (2023) | 2.000.000 TL | 26 | +52 |
| Ferari F12 Berlineta (2013) | 3.500.000 TL | 32 | +64 |
| Mersedis G 63 (2024) | 5.000.000 TL | 35 | +70 |
| Mersedis-Meybah S 680 (2025) | 9.000.000 TL | 42 | +84 |
| Sansiker 75 Flybridge Yat (2016) | 16.000.000 TL | 55 | +110 |
| Ağustos AV109 Helikopter (2008) | 25.000.000 TL | 65 | +130 |

- **Prestij**: garajdaki arabaların prestiji toplanır. Her prestij puanı, bütün dükkânlarına bir üst sınıftan müşteri gelme
  şansını %0,07 artırır (en çok %25; koleksiyonun prestijinden ayrı, onunla toplanır). Hepsi (on bir araba, yat ve helikopter) 334 prestij eder (%23,38). Vasıtaların başka işi olmadığı için prestijleri yüksek tutuldu.
- **İtibar**: bir arabayı ilk kez alınca prestijinin 2 katı itibar kazanırsın. Satıp yeniden alınca itibar tekrar gelmez.
- **Satmak**: ilanındaki **SAT** düğmesi alış fiyatının %75'ini geri verir; arabanın prestiji gider.
- Alış günlük raporda "yatırım", satış "diğer" satırına yazılır.

**Vasıtaların işleri** (`Core/Vehicles.cs`, `Core/ShopGame.Vehicles.cs`, pencereler `Views/VehicleModals.cs`):

- **Kapıya park et**: bir arabayı (yat ve helikopter olmaz) bir dükkânının kapısının önüne koyarsın. O dükkâna her prestij puanı
  için %0,15 zengin müşteri şansı gelir (Ferari %4,8, Meybah %6,3). Her dükkânın önünde bir araba durur; haritada şubenin
  raptiyesinin yanında görünür. Satılan araba kapıdan kalkar.
- **Müşteri yorumu**: kapıda araba varken müşterilerin %35'i ona laf atar ("Kapıdaki Ferari sizin mi?!"); kapıda araba yokken
  yat ya da helikopter sahibiysen %10'u onu konuşur. Ucuz arabaya takılırlar, lüks arabaya hayran kalırlar. Laf atan alıcı daha
  istekli olur (prestij × %0,15, en çok %8), satıcı ise "paran çok" diye biraz pahalı ister (prestij × %0,08, en çok %5).
- **Yat partisi**: haftada bir, 400.000 TL. İtibar +10; ertesi gün dükkâna +2 müşteri, zengin müşteri şansı +%20 ve bir ünlü gelir.
- **Yattaki vitrin (Bodrum)**: yata 4 saat koyabilirsin. Bodrum sezonunda (Haziran-Eylül) her akşam her saat %35 olasılıkla bir
  turiste piyasa değerinin %10-30 üstüne satılır (bozuk ve sahte saat satılmaz). Satış günlük rapora yazılır. Yatta saat varken
  yat satılmaz.
- **Cenevre fuarı (helikopter)**: cumartesileri 150.000 TL yakıtla Cenevre'ye uçarsın. Fuarda 4 lüks/ultra lüks saat piyasanın
  %78-90'ına (o günün kuruyla) satılır. Fuar o gün biter.

Ayarlar `Core/Cars.cs`'te, eylemler `Core/ShopGame.Cars.cs`'te, liste ve ilan sayfası `Views/Screens/PhoneScreen.Cars.cs`'te,
kaydırılan fotoğraflar `Views/PhotoStrip.cs`'te. Alınan araba "GARAJINDA", yat "MARİNADA", helikopter "HELİPATTA" yazar
(`CarDef.Kind`: Car, Boat, Heli).

Çizimler `Tools/CarStudio`'dan çıkar (`Art/Cars/`): her aracın gövdesi koddan kurulur, dört yönden oyunun çizim tarzında boyanır
ve kendi arka planına oturtulur; iç fotoğraflar elle çizilir. `<araç>_1..5.jpg` ilan fotoğrafları, `<araç>.png` haritada kapının
önünde duran küçük resimdir. Her aracın yeri farklıdır: Şahin mahallede, Klio tramvaylı caddede, Pasat Galata'da, 520i plazanın
önünde, Kayen karlı dağda, Z4 Bodrum'da, Reync Kapadokya'da, RS6 gece şehirde, F12 yarış pistinde, G 63 Boğaz'da, S 680 otelin
önünde, yat marinada, denizde ve koyda, helikopter gökdelen pistinde. Ölçüler gerçek ilan fotoğraflarından alındı; oyunda gerçek
fotoğraf ya da marka logosu yoktur (amblemler parodidir).

### İtibar

- Adil fiyata (piyasa değerinin en az %70'i) saat aldıkça ve saat sattıkça artar.
- Sabrı tükenip kızarak giden müşteri itibarı düşürür.
- Yüksek itibar daha çok müşteri getirir ve yeni semtlerin kilidini açar.

### Müzik ve sesler

**Her dükkânın kendi müziği var.** Parçaların hepsi bu oyun için yazıldı ve gerçek çalgı kayıtlarından çalınıyor:

| Nerede | Parça | Havası |
|---|---|---|
| Mahalle Arası | Dalgın Rıza | Yeşilçam komedisi: şaşkın klarnet, tuba, pizzicato, ksilofon, fagot |
| Kapalıçarşı | Çarşı Longası | Longa: keman ile klarnet aynı ezgide, santur, darbuka, tef |
| Kadıköy | Moda Funk | Anadolu rock: saz, elektro gitar, org solosu, funk davul ve bas |
| Bağdat Caddesi | Sahil Yolu | Bossa nova: flüt, naylon telli gitar, akordeon, vibrafon |
| Nişantaşı | Kristal Avize | Büyük salon: kuyruklu piyano, yaylı orkestrası, arp, çelesta, korno; viyolonsel ve keman solosu |
| Ana menü ve akşam | Dede Yadigârı | Vals: müzik kutusu, keman, çello, akordeon; tahta tıkırtısı ritmi sayar |
| Kapkaç kovalamacası | Yakalayın Şunu! | 9/8 roman havası: klarnet, keman, tuba, darbuka, cümbüş |

Hangi dükkândaysan onun müziği çalar; başka dükkâna geçince parçalar yumuşakça yer değiştirir ve geri dönünce
kaldığı yerden sürer. Akşam dükkân kapanınca ve ana menüde sakin vals çalar; kovalamaca hep baştan başlar. Parçalar
75-104 saniyelik kesintisiz döngülerdir ve hepsi aynı ses yüksekliğindedir. Ana menüdeki **Ayarlar**'da müzik ve
efektlerin ayrı ayrı aç/kapa düğmesi ve 10 basamaklı ses seviyesi var (cihazda saklanır).

- Dosyalar: `Assets/Resources/Music/*.ogg` (telefonda belleğe açılmaz, dosyadan akıtılır). Ses efektleri ise hâlâ
  kodla üretilir, dosyası yoktur (tek istisna: ultra lüks saatlerin gösterileri, `Resources/Show/`).
- Hangi semtte hangi parça: `Core/MusicTracks.cs`; ses seviyesi ve geçiş süresi: `Views/Music.cs`.
- Besteler `Tools/MusicGen/` altında birer Python dosyasıdır (notalar yazıyla: `D5:.5 Eb5:.5 ...`). Değiştirip yeniden
  üretmek için: `python3 Tools/MusicGen/uret.py cikti mahalle`, sonra `cikti/mahalle.ogg` dosyasını Music klasörüne koy.
  (Gerekenler `stage.py`'nin başında yazar.)
- Çalgı sesleri MuseScore_General ses bankasından gelir (MIT lisansı, ticari kullanım serbest; lisans metni
  `Assets/Resources/Music/LISANS.txt` olarak oyunla gider).

### Markalar hakkında

Oyundaki markalar (Kasi, Sekio, People, Lorien, Timeks, Dizel, Svoç, Hamilten, Psi, Tagg, Shortines, Mango,
Kissot, Versene, Cartir, Ad, Roler, Petek) gerçek
markalara gönderme yapan **oyun içi isimlerdir**; modeller de sevilen saatlerden esinlenip yeniden adlandırıldı.
Oyunu bir mağazada yayınlamayı düşünürsen gerçek markalara bu kadar yakın isimler hukuki sorun çıkarabilir;
yayından önce gözden geçir. Bütün isimler ve fiyatlar `Assets/Scripts/Core/Catalog.cs` içinde, istediğin gibi
değiştirebilirsin (eski kayıtlardaki saatler yeni modellere otomatik taşınır).

### Geliştirici tuşları

Editörde ve "Development Build" sürümlerinde ana menüdeki **Ayarlar** penceresinin en altında (**GELİŞTİRİCİ** bölümü)
test için **+10 bin TL**, **+1 milyon TL** ve **+100 itibar** tuşları görünür. Normal sürümde görünmezler.

Aynı yerdeki **MİNİ OYUN TESTİ** düğmesi, mini oyunları beklemeden denemek için ayrı bir pencere açar:

| Düğme | Ne yapar |
|---|---|
| Kapkaç: sen koş | Kovalamaca antrenmanı; hiçbir şey değişmez, sonunda **TEKRAR** ile yeniden oynarsın |
| Kapkaç: güvenlik koşsun | Aynı antrenman, koşan güvenlik görevlisi (daha hızlı) |
| Temizlik | Temizlik antrenmanı (vitrin camı + yer), kir değişmez |
| Gerçek kapkaç | Vitrindeki en ucuz saat gerçekten kaçırılır: yakalarsan geri gelir (+3 itibar), kaçarsa çalınmış sayılır |
| Dükkânı kirlet (%80) | Kir görünümünü ve sabah panelindeki gerçek **Temizle** düğmesini denemek için |

Bilgisayarda (Editor) kovalamaca klavyeyle de oynanır: **↑ / W / boşluk** zıpla (yetişince yakala), **↓ / S** kay.
Fareyle tıklamak ve sürüklemek de çalışır.

---

## 4. Proje yapısı

```
Assets/Scripts/
  Core/        Oyunun kuralları (saf C#, Unity'ye bağlı değil, test edilebilir)
    Catalog.cs       Saat modelleri, markalar, sınıflar, fiyatlar, durumlar
    Districts.cs     Semtler (kira, müşteri profili, açılış bedeli...)
    Upgrades.cs      Geliştirmeler ve maliyetleri
    ShopGame.cs      Oyunun beyni: gün döngüsü, müşteri üretimi, pazarlık, alım-satım
    ShopGame.Phone.cs Bakım (temizlik, tamir...), sosyal medya, banka, canlı mezat eylemleri
    Repairs.cs       Saat kusurları, bakım bedelleri, aletler ve atölye malzemesi
    MysteryBoxes.cs  Mezattaki gizemli kutular (5 tür, risk, nadirlik) ve içerikleri
    Trends.cs        Saat kategorileri ve Saatgram gündemi (trend fiyatları)
    PostScenes.cs    Saatgram çekim yerleri (bilek, manzara, masa, makro, fosfor...), saate uyumu, günlük seçenekler, yazılar
    Orders.cs        Koleksiyoner siparişleri
    Calendar.cs      Takvim: ay/gün, hava, özel günler, fuar/bit pazarı/kupa/usta/yayın günleri
    DayPage.cs       Dükkândaki yaprak takvim: günün olayları önem sırasıyla, dedenin öğütleri
    Security.cs      Hırsızlık: gece soygunu, kasa, sigorta, yankesici, çalıntı mal ve polis
    PowerCuts.cs, NightKnocks.cs, Oddballs.cs Sürprizler: elektrik kesintisi, gece kapıyı çalan, deli müşteriler
                     (ShopGame.Surprises.cs üçünü de yürütür)
    Regulars.cs      Müşteri hafızası (tanıdık müşteriler) ve ünlü müşteriler
    Markets.cs       Saat fuarı stantları ve bit pazarı tezgâhları
    Contests.cs      Ustanın tezgâhı (teşhis, unvanlar, hediyeler) ve kupanın ödülleri
    Tournament.cs    Tamirciler Kupası: rakipler ve eleme ağacı
    PriceShow.cs, BrandShow.cs Televizyondaki iki yarışma: konuklar, sorular, puanlar (ShopGame.Contests.cs hepsini yürütür)
    Looks.cs         Dükkânın görünüşü (duvar, zemin, tezgâh, vitrin camı, tabela)
    RoomGoods.cs     Dükkâna konan bütün eşyalar (boyları, renkleri, etiketleri) ve köşeler
    RoomPlan.cs      Eşyaların odadaki yeri: sığma, en yakın boş yer, köşeler, şıklık, kayda yazma
    Achievements.cs  Başarımlar (rozet duvarı)
    Property.cs      Sarı Site: dükkân ilanları, kira/depozito/satın alma, ev sahibi, eleman ilanları, kir
    ShopGame.Staff.cs Kirala/satın al/kapat/taşın, zam ve tahliye, eleman al/gönder/çıkar, temizlik
    ShopGame.Branches.cs Her dükkânın vitrini, kurye (gönder/getir), şube günü (tezgâhtar alır, satar, tamir eder), aramalar
    ShopGame.Loans.cs Kredi vadesi (10 gün), tahsilat görevlisi, haciz ve satışlardan kesinti, tek kredi kuralı
    ShopGame.Events.cs Yukarıdaki sistemlerin oyun içi eylemleri (takvim, hırsızlık, fuar, sınav, rozet...)
    Phone.cs         Telefon uygulamalarının kuralları (SocialMedia, Bank, Auctions)
    Trades.cs        Takas: takasçının sıklığı, saatlerin değer oranları, konuşmaları
    FullSet.cs       Kutu ve belge: değere etkisi, satıcının saatinde olma olasılığı, kayıp kutu fiyatı
    Dealer.cs        Yetkili bayi: fiyat, teslim süresi, sadakat, iptal kesintisi
    Collection.cs    Koleksiyon (müze duvarı): yerler, prestij, setler, bilet geliri
    ShopGame.Collection.cs Kutu bulma, bayi siparişleri ve koleksiyon eylemleri
    Services.cs      Servis tezgâhı: ücret ve tarife, raf, teslim günü, bahşiş, yeni saat önerisi, konuşmalar
    ShopGame.Service.cs Servis müşterisi (bırakma, alma, erteleme, teslim), şubelerde teslim, kapalı dükkân
    Fx.cs            Döviz kuru: dövizler, markaların dövizi, günlük adım, kulis ve şoklar, yazılar
    ShopGame.Fx.cs   Kur yolu (tohumdan hesaplanır), saat fiyatlarına etkisi, sabah kur haberleri
    Crafting.cs      Saat yapımı: parçalar ve payları, parça fiyatı, söküm kırılması, atölye/fabrika geliştirmeleri,
                     değer yüzdesi, kendi saat kimliği ("oz|...") ve modeli
    ShopGame.Crafting.cs Atölye/fabrika kurulumu, parça kutusu, söküm, iş emri ve iptal, gece üretimi, teslim, marka ünü
    WatchParts.cs    Saat parçası çizimlerinin bilgisi (WatchParts.Generated.cs çizim üreticisinden gelir)
    Heirloom.cs      Dedenin kayıp saati: adımlar, saatin kendisi, defter ve haber yazıları
    SocialTrade.cs, FilmSets.cs, BulkOrders.cs, AuctionHall.cs, ClockTower.cs Şehir işleri: ayarlar ve yazılar (kuralları aynı adlı ShopGame.*.cs)
    ShopGame.Heirloom.cs Görevin akışı (Rahmi Usta, Kerem, Rüştü Bey, mezat, geri satın alma, onarım, son sahne)
    MusicTracks.cs   Hangi dükkânda hangi müzik çalar
    Clips.cs         "Nasıl oynanır" filmleri (sahne, hareket, kısa yazılar)
    Onboarding.cs    İlk 5 günün görevleri ve harçlıkları (ShopGame.Guide.cs ile)
    StrapFit.cs      Kayış değişimi oyununun ölçüleri (kaç mm, pimin yeri)
    WatchShape.Straps.cs  3D kayış ve bilezikler
    WatchShape.cs    3D saatin şekli (kasa, çerçeve, kadran, kulplar, kayış, cam, yazılar), Unity'siz kurulur
    WatchShow.cs     Ultra lüks saatin 3D gösterisi: hareketler (WatchShape.Show.cs parçaları, WatchShowArt.cs çizimlerin yeri,
                     *.Generated.cs dosyaları betiklerden gelir)
    WatchFaces.cs    3D ölçüler; WatchFaces.Generated.cs çizim üreticisinden gelir (elle değiştirme)
    Negotiation.cs   Pazarlık durumu (teklif, sabır, sonuç)
    Dialogue.cs      Müşteri isimleri ve genel konuşmalar
    Personas.cs      Müşteri tipleri (öğrenci, emekli, turist...): bütçe, sabır, zevk, tipe özgü konuşmalar, tekrar önleme
    Stories.cs       Hikâyeli müşteriler (arkadaşının saatini kırmış, iş görüşmesi...) ve benzer saat hesabı
    Browsing.cs      Kararsız müşteri: ne kadar zor beğendiği, tepkiler, ikna şansı, konuşmaları
    ShopGame.Customers.cs Müşterinin konuşmasını seçme, tip/hikâye uygulama, saat gösterme ve ikna etme eylemleri
    CustomerStyle.cs Müşterinin görünüşü (renkler, saç, şapka, kıyafet, aksesuar), Unity'siz hesaplanır
    GameState.cs     Kaydedilen oyun durumu
    Money.cs, Rng.cs Para biçimi, tekrarlanabilir rastgele sayılar
  App/         Unity bağlantısı: oyunu başlatma, kaydetme/yükleme
  Views/       Arayüz (tamamen koddan kurulur, prefab yok)
    GameUI.cs        Üst çubuk, üç sekme, yerler arası geçiş, ana menü (menüde çubuklar gizli), geri tuşu, güvenli alan
    Prefs.cs         Oyunun adı (GameInfo) ve cihaz ayarları (ekran kararmasın, ses seviyeleri)
    AchievementCards.cs Menüdeki Başarımlar listesi (telefondaki madalya dolabı: PhoneScreen.Badges.cs)
    Theme.cs         Renkler, yazı boyutları
    UIKit.cs         Panel, yazı, buton, çip, alt sayfa, liste gibi yapı taşları
    Art.cs           Çizimleri Resources/Art'tan yükler
    ArtManifest.cs   Müşteri parçalarının yerleri (çizim üretici yazar, elle değiştirme)
    CustomerAvatar.cs Parçalardan müşteri kurar (görünüşü CustomerStyle'dan alır): 5 yüz ifadesi, göz kırpma
    WatchIcon.cs     Saat resmi (çizimi yoksa koddan çizer); kendi saatlerde parça katmanlarını üst üste koyar ve logoyu basar
    PostPhoto.cs     Saatgram fotoğrafı: sahne çizimi + saat (kolda, masada eğik ve gölgeli, makroda büyük, fosforda parlayan)
    Watch3D.cs, Watch3DViewer.cs 3D saat (WatchShape'ten ağ, malzeme, yazı) ve inceleme penceresi
    SoftEdgeImage.cs Kenarları yumuşak resim (3D incelemede saat çerçevede kesilmez)
    UIEffects.cs     Küçük animasyonlar: kayarak giriş, nabız, siyahtan açılış, kısa ekranda sahneyi küçültme
    RepairMinigame.cs, CleaningMinigame.cs, ChaseMinigame.cs Mini oyun pencereleri: açar, süreyi yürütür, sonucu işler
    StrapGame.cs     Kayış değişimi oyunu (RepairMinigame penceresinde)
    MinigameFrame.cs Mini oyun penceresinin çerçevesi (başlık, süre, ilerleme) ve yıldızlı sonuç kartı
    MiniHost.cs      Bir ekranın içinde yaşayan canlı sahne (kule, mezat); AuctionLive.cs: süren mezatın sahnesi ve zamanlaması;
                     SceneGame.cs: süresiz mini oyun penceresi (döküm, makine)
    MiniStage.cs, MiniMesh.cs Core/Mini oyunlarının çizim listesini ekrana basar, dokunmayı ve sesleri iletir
    Music.cs         Arka plan müziği: parçaları arka planda üretir, geçiş yapar, aç/kapa ve seviye ayarı
    KeyInput.cs      Editörde mini oyunlar için klavye (ok tuşları, WASD, boşluk; eski ve yeni Input System) ve geri tuşu
    RepairWorkshop.cs Atölye penceresi (servis saatleri ve dedenin saati: KENDİN YAP / USTAYA VER), dedenin saatinin
                     ipucu kartları ve son sahnesi
    Screens/         Dükkân, vitrin dolabı, harita, mekânlar (StoreScreen.cs: canlı sahneli dükkânların ortak düzeni;
                     RoomScreen.cs döşeme; FurnitureScreen.cs mobilyacı, SupplierScreen.cs toptancı, VenueScreens.cs reklam ajansı ve güvenlik;
                     sahneleri Core/Mini: MiniVenue.cs, MiniShowroom.cs, MiniFitting.cs, MiniDepot.cs, MiniMagazine.cs, MiniAgency.cs,
                     MiniGuard.cs; fuar ve bit pazarı: MarketScreens.cs), telefon (PhoneScreen.cs: gövde ve süren mezat; .Home.cs ana ekran, .Social.cs ve
                     .Messages.cs Saatgram, .Auction.cs mezat listeleri, .Badges.cs madalyalar; .Bank.cs, .Calendar.cs;
                     Sarı Site: .SariSite.cs, .Estate.cs, .Sites.cs, .Staff.cs, .Ads.cs);
                     MenuScreen.cs: ana menü (giriş ekranı: arkada dükkân, başlık, tezgâh, fiyat etiketi düğmeler),
                     MenuScreen.Pages.cs: Başarımlar/Ayarlar penceresi ve geliştirici tuşları;
                     PhoneScreen.Cars.cs: vasıta listesi ve ilan sayfası;
                     PhoneScreen.Calendar.cs (takvim, etkinlikler, gazete), PhoneScreen.Bank.cs (Zaman Bank),
                     PhoneScreen.Parts.cs (uygulamaların ortak parçaları: sekmeler, küçük düğmeler);
                     LineChart.cs, RingGauge.cs (Views/): çizgi grafik ve halka gösterge;
                     ShopScreen.Surprises.cs: karanlık dükkân ve fener, gece kapısı, deli müşterinin cevapları;
                     ShopScreen.Staff.cs: kir görünümü, Temizle düğmesi, şubeden gelen arama;
                     CourierModal.cs (Views/): dükkânlar arasında saat getir / gönder;
                     CollectionScreen.cs: müze duvarı; SupplierScreen.Dealer.cs: toptancıdaki bayi dergisi;
                     SupplierScreen.Workshop.cs: atölye rafı, sepet, aletler ve malzeme çizimleri;
                     CraftScreens.cs: saat atölyesi ve fabrika (tasarım stüdyosu, parça seçici, söküm, depo);
                     Tutorial.cs, ClipCard.cs, GuideStrip.cs (Views/): gösteren el, kısa film, görev şeridi
                     DayCalendar.cs (Views/): duvardaki yaprak takvim, kopan yaprak, günün olayları penceresi
  Editor/      İlk açılışta sahneyi ve ayarları kuran editör scripti, çizimlerin içe aktarma ayarı,
               GitHub'daki APK derlemesi (ApkBuild.cs; Unity'de çalışırken bir şey yapmaz)
Assets/Resources/Art/  Çizimler (PNG): WatchParts (saat parça katmanları), Shop, Furniture, Venues, Customer, Watches (+ kusur katmanları fx_*), Cabinet, Cars (ilan fotoğrafları), Site (dükkân ve eleman ilanları), Map, Phone, Icons, UI, Mini (mini oyunlar), Minigame (kayış aletleri, çöpler, kamera hırsızı), Watch3D (3D saat dokuları), Menu (menüdeki başlık yazısı)
Assets/Resources/Music/  Müzikler (OGG) ve ses bankasının lisansı
Assets/Resources/Show/   Ultra lüks saatlerin gösteri sesleri (OGG)
Assets/Resources/Materials/, Assets/Shaders/  3D saatin malzemeleri ve yazı gölgelendiricisi
Tools/ArtGen/          Çizim üretici: çizimler SVG olarak kodda tanımlı, PNG'ye çevrilip yukarıdaki klasöre yazılır
                       (preview3d/: 3D saatleri Unity olmadan görmek için önizleme)
Tools/CarStudio/       Sarı Site çizimleri: araç, dükkân ve eleman ilanları, haritadaki küçük araba (Python; kendi README'si var)
Tools/MusicGen/        Müziklerin besteleri ve kayıt scriptleri, ultra lüks gösteri sesleri (Python)
Tests/
  CoreTests/         Oyun kuralları testleri (yeni sistemler: EventTests.cs, TradeTests.cs, CraftTests.cs, UltraTests.cs, CarTests.cs, FeatureTests.cs:
                     kutu/belge, bayi, koleksiyon, müzik) + ekonomi simülasyonu
  UnityCompileCheck/ Unity olmadan tüm kodun derlendiğini kontrol eden araç
  ScreenPreview/     Unity olmadan oyunun gerçek ekranlarının fotoğrafını çeken araç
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
| Eşya mağazası: semtlere özel eşyalar, fiyatları, etkileri | `Core/Furniture.cs` (boyları ve etiketleri `Core/RoomGoods.cs`, hazır düzenler `Core/RoomPlan.cs`; çizimleri `Tools/ArtGen/furniture-art.js`) |
| Haftanın günleri ve günlük olaylar | `Core/DayEvents.cs` |
| Takvim, hava olasılıkları, özel günler, fuar/bit pazarı/kupa/yayın günleri | `Core/Calendar.cs` |
| Yaprak takvimdeki olayların sırası, kısa yazıları ve dedenin öğütleri | `Core/DayPage.cs` (resimler `Tools/CarStudio/gunler.py`) |
| Hırsızlık olasılıkları, sigorta primi, yankesici, polis | `Core/Security.cs` |
| Elektrik kesintisinin sıklığı ve etkisi | `Core/PowerCuts.cs` |
| Gece kapıyı çalanlar: sıklık, türler, fiyatlar, sözler | `Core/NightKnocks.cs` |
| Deli müşteriler: sıklık, kişiler, sorular ve cevaplar | `Core/Oddballs.cs` |
| Tanıdık ve ünlü müşteriler | `Core/Regulars.cs` |
| Fuar stantları ve bit pazarı | `Core/Markets.cs` |
| Usta sınavı, hediyeler, kupa ödülleri | `Core/Contests.cs` |
| Kupadaki rakipler (ustalık, lafları, iyi oldukları bakım) | `Core/Tournament.cs` |
| Televizyon yarışmaları: konuklar, ödüller, aşama puanları | `Core/PriceShow.cs`, `Core/BrandShow.cs` |
| Her semtte satılan mobilyalar ve köşe bonusları | `Core/RoomGoods.cs` (çizimleri `Tools/ArtGen/room-art.js`) |
| Dükkânın görünüşü (duvar, zemin, tezgâh, cam, tabela) | `Core/Looks.cs` |
| Başarımlar ve ödülleri | `Core/Achievements.cs` |
| Kira, depozito, satın alma fiyatı, zam/tahliye olasılığı, eleman maaşı ve yıldızları, arama, kir | `Core/Property.cs` |
| Şubede tezgâhtar: müşteri payı, alış/satış sınırları, limit, tamir, toptancıdan mal çekme | `Core/ShopGame.Branches.cs` (`Branches`) |
| Reklam kampanyaları | `Core/Campaigns.cs` |
| Takas: takasçının sıklığı, getirdiği saatin değeri, senin saatine saydığı fiyat, konuşmalar | `Core/Trades.cs` (takasçının saati ve pazarlık sınırları: `Core/ShopGame.cs`, `CreateTraderDeal`) |
| Kutu ve belgenin değere etkisi, olma olasılıkları, kayıp kutu fiyatı | `Core/FullSet.cs` |
| Bayi fiyat oranı, teslim süreleri, sadakat, açık sipariş sınırı, iptal kesintisi | `Core/Dealer.cs` |
| Koleksiyon yerleri, bilet geliri, prestij, setler ve ödülleri, taklidin fark edilme olasılığı | `Core/Collection.cs` |
| Servis tezgâhı: sıklık, ücret ve tarife, raf, teslim günü, gecikme cezaları, bahşiş, yeni saat önerisi, konuşmalar | `Core/Services.cs` |
| Döviz kuru: dövizler ve markaları, dalgalanma, şok ve kulis olasılığı, fiyata yansıma, yerli saate etkisi | `Core/Fx.cs` |
| Saat yapımı: kurulum bedelleri, günlük üretim, parça payları ve fiyatı, işçilik, söküm, geliştirmeler, değer yüzdesi | `Core/Crafting.cs` |
| Dedenin kayıp saati: adım günleri, mezat fiyatları, geri satın alma, ödüller, hikâye yazıları | `Core/Heirloom.cs` |
| Müzik (dükkânların parçaları) | `Core/MusicTracks.cs` (ses seviyesi ve geçiş: `Views/Music.cs`, besteler: `Tools/MusicGen/`) |
| Alet kilitleri (kaç bakımdan sonra açılır) | `Core/Repairs.cs` (`Repairs.Tools`) |
| Saat kusurları, bakım bedelleri, kusur olasılıkları, malzeme fiyatları | `Core/Repairs.cs` |
| Gizemli kutu türleri, riskleri, içerikleri ve nadirlik eşikleri | `Core/MysteryBoxes.cs` |
| Saatgram, banka faizleri ve kredi limiti, mezat kuralları | `Core/Phone.cs` |
| Saatgram'dan mesajla alım satım: sıklık, satıcı dürüstlüğü, konuşma yazıları | `Core/SocialTrade.cs` |
| Film seti, toplu sipariş, mezat salonu, kendi müzayeden: sıklık, pay, ödüller, kişiler | `Core/FilmSets.cs`, `Core/BulkOrders.cs`, `Core/AuctionHall.cs` |
| Saat kulesi: seçenekler ve bedelleri, işler, dökümün zorluğu, getirisi | `Core/ClockTower.cs` |
| Haritadaki mekânların yeri | `Views/Screens/DistrictsScreen.cs` |
| Başlangıç parası, pazarlık davranışı, itibar kuralları | `Core/ShopGame.cs` |
| Müşteri isimleri ve konuşmaları | `Core/Dialogue.cs` (genel), `Core/Personas.cs` (tipe özgü), `Core/Stories.cs` (hikâyeli) |
| Müşteri tipleri: semtlere göre sıklık, bütçe, sabır, pazarlık huyu, sevdiği saatler | `Core/Personas.cs` |
| Hikâyeli müşterilerin sıklığı, hikâyeleri, aradığı saate benzerlik | `Core/Stories.cs` |
| Kararsız müşterinin sıklığı, kaç saate baktığı, beğenme eşikleri, ikna şansı | `Core/Browsing.cs` |
| Müşteri tiplerinin kıyafeti, şapkası, aksesuarı | `Core/CustomerStyle.cs` (`Dress`), parçaların çizimi `Tools/ArtGen/art.js` |
| Renkler ve yazı boyutları | `Views/Theme.cs` |
| Çizimler (dükkân, müşteri parçaları, saatler, harita, ikonlar) | `Tools/ArtGen/art.js`, sonra çizimleri yeniden üret (aşağıda) |
| Mini oyun çizimleri (keçe çark, çarklar, çekçek, süpürge, kedi, çatılar, koşucular) | `Tools/ArtGen/mini-art.js`; çöpler ve kamera görüntüsündeki hırsız `minigame-art.js` |
| Saatlerin görünüşü (kasa, bezel, kadran deseni, rakamlar, akrep-yelkovan, kordon, marka amblemi) | Modelin özellik listesi `Core/Catalog.cs`, çizim `Tools/ArtGen/watch-art.js` (özelliklerin listesi `Catalog.cs` başında) |
| Kayış desenleri, kayış değişimi oyununun kayışları ve aletleri (`Art/StrapGame/`, `Art/Minigame/strap_*`) | `Tools/ArtGen/strap-art.js`; oyunun akışı `Views/StrapGame.cs` |
| 3D saat: kasa kalınlığı, kayış uzunluğu, malzemeler (metal/parlaklık), cam, arka kapak yazıları | `Core/WatchShape.cs`; ışıklar, kamera ve yansıma: `Views/Watch3DViewer.cs` (ölçüler çizimden gelir: `watch-art.js`, sonra çizimleri yeniden üret) |
| Ultra lüks gösteriler: düğme yazısı, hareket, renkler, kamera uzaklığı | `Core/WatchShow.cs`; sesler ve süreler `Tools/MusicGen/gosteri.py` |
| Mini oyunların süresi, zorluğu, puanı, yazıları | `Core/Mini/*.cs` (kovalamaca `MiniChase.cs`); görevli hızı ve itibar: `Core/Security.cs` |
| Ekranların düzeni | `Views/Screens/*.cs` |
| İlk günlerin görevleri, sırası, harçlığı | `Core/Onboarding.cs` |
| Kısa filmlerin sahnesi ve yazısı | `Core/Clips.cs`, mini oyunlarınki `Core/Clips.Mini.cs` |
| Öğretici: ipucu yazıları, elin hızı, hangi düğmenin ne zaman gösterileceği | `Views/Tutorial.cs`; `StrapGame.cs` ve `Watch3DViewer.cs` içindeki `Guide`; ekran adımları `Tutorial.Offer` satırları |
| Ana menü (giriş ekranı): renkler, etiket düğmeler, Ayarlar penceresi | `Views/Screens/MenuScreen.cs`, `MenuScreen.Pages.cs`; oyunun adı: `Views/Prefs.cs` |
| Menüdeki başlık yazısı (yazı tipi, boyut, renk) ve etiketlerin kâğıdı | `Tools/ArtGen/title-art.js` (yazı tipi dosyaları `Tools/ArtGen/fonts/`) |

Ekonomide değişiklik yaptıktan sonra simülasyonu çalıştırıp (bkz. Testler) oyunun hızını kontrol etmek iyi olur.

### Çizimleri yeniden üretmek

Çizimler elle değil koddan çizilir: `Tools/ArtGen/art.js` her şeyi SVG olarak tanımlar (saatler `watch-art.js`, semtlere özel mobilyalar `furniture-art.js`, dükkânların içi ve yeni mobilyalar `room-art.js`, mini oyunlar `mini-art.js` ve `minigame-art.js`, menüdeki başlık ve fiyat etiketleri `title-art.js`, Saatgram fotoğraf sahneleri `saatgram-art.js`), `build.js` bunları
tarayıcı motoruyla (Playwright/Chromium) PNG'ye çevirip `Assets/Resources/Art` klasörüne sprite ayarlı `.meta`
dosyalarıyla birlikte yazar. **Oyunu oynamak için gerekmez**; sadece bir çizimi değiştirdiğinde ya da kataloğa yeni
saat eklediğinde çalıştırılır. [Node.js 18+](https://nodejs.org) gerekir.

```bash
# Bir kerelik kurulum
cd Tools/ArtGen
npm install
npx playwright install chromium
cd ../..

# Kataloğa saat eklediysen önce saat listesini güncelle
dotnet run --project Tests/CoreTests -- catalog > Tools/ArtGen/catalog.json

# Çizimleri üret
node Tools/ArtGen/build.js

# Sadece birkaç çizimi üret (ör. yeni ikonlar): diğer dosyalara dokunmaz
ARTGEN_ONLY=Icons/gear,Icons/play node Tools/ArtGen/build.js

# Sadece menüdeki başlık yazısı ve fiyat etiketleri
ARTGEN_ONLY=Menu node Tools/ArtGen/build.js
```

Sadece değişen PNG'ler yeniden yazılır; Unity'ye döndüğünde kendiliğinden yüklenir. Aynı komut 3D saatin dokularını
(`Art/Watch3D`) ve ölçülerini (`Core/WatchFaces.Generated.cs`) de üretir; böylece 3D saat her zaman resmiyle aynı kalır.
Kendi yapılan saatler için parça katmanları da (`Art/WatchParts`, `Core/WatchParts.Generated.cs`) buradan çıkar
(`ARTGEN_ONLY=WatchParts`; `<model>_belt.png` tam boy kayıştır: solda tokalı üst, sağda delikli alt yarı); dosyaları küçültmek için Python 3 ve Pillow (`pip install pillow`) gerekir, yoksa
PNG'ler küçültülmeden yazılır.

---

## 6. Testler

Oyun kuralları Unity açmadan test edilebilir. Bunun için [.NET 8 SDK](https://dotnet.microsoft.com/download) gerekir.

```bash
# Tüm testler + kısa ekonomi özeti
dotnet run --project Tests/CoreTests

# Ayrıntılı ekonomi simülasyonu (otomatik oyuncu 40 oyun x 250 gün oynar)
dotnet run --project Tests/CoreTests -- sim

# Yalnızca adı verilen testler (simülasyonsuz, birkaç saniye)
dotnet run --project Tests/CoreTests -c Release -- test TestService TestFx TestHeirloom
```

Şu anki dengede otomatik oyuncu genellikle (medyan) Kapalıçarşı'yı ~16., Kadıköy'ü ~48., Bağdat Caddesi'ni ~81.,
Nişantaşı'nı ~101. günde açıyor (kiralayarak). Simülasyon yeni sistemleri de oynar (soygun, yankesici, fuar, bit pazarı,
sınav, kupa, televizyon yarışmaları, hediye paketi, rozetler, Sarı Site: eleman tutma, zam, aramalar, temizlik; takas, kayıp kutu, bayi
siparişi, koleksiyon; hikâyeli ve kararsız müşteriler; servis tezgâhı, döviz kuru, dedenin saati, atölye ve fabrika; gece kapısı ve deli müşteriler) ve sonunda her biri
için oyun başına ortalamaları yazar. (Ör. servis tezgâhı: oyun başına ~470 iş; dedenin saati 40 oyunun 40'ında,
medyan 45. günde bulunuyor.)

Pazarlık kuralları (kaydırma çubuğundaki fiyat aralığı dahil) de bu testlerin içindedir.

Unity kodunun (arayüz, kayıt, editör scripti) derlendiğini Unity olmadan kontrol etmek için:

```bash
Tests/UnityCompileCheck/check.sh
```

Bu araç NuGet'ten Unity'nin referans kütüphanelerini indirir (ilk seferde internet gerekir). Sonunda
`TAMAM: tüm kod derlendi.` yazmalıdır.

**Ekran fotoğrafları** (Unity gerekmez): `Tests/ScreenPreview` oyunun gerçek arayüz kodunu küçük bir uGUI taklidiyle
çalıştırır, oyunu gereken güne getirir, düğmelere "dokunur" ve ekranı PNG olarak yazar. Taşan yazı ve üst üste binen
parça burada hemen görünür. Yazı tipi ve kenar yumuşatma telefondakinden biraz farklıdır; 3D inceleme penceresinde saatin
yerine `preview3d/show.js --bare 1` ile çizilmiş bir resim durur (`GOSTERI_RESIM` klasörü).

```bash
cd Tests/ScreenPreview
dotnet run -c Release -- cikti                       # bütün sahneler
dotnet run -c Release -- cikti kule salon            # adı böyle başlayan sahneler
dotnet run -c Release -- cikti --ekran 1080x1920     # başka ekran boyu
```

---

## 7. Sorun giderme

- **Tıklamalar / dokunmalar çalışmıyor:** **Edit → Project Settings → Player → Other Settings → Active Input Handling**
  ayarını **Both** ya da **Input Manager (Old)** yap (Unity yeniden başlar). "Input System Package (New)" seçiliyse
  Package Manager'dan **Input System** paketini kurman gerekir.
- **Sahne yok ya da Play'e basınca boş ekran:** **Saat Oyunu → Projeyi Kur (Sahne + Ayarlar)** menüsünü çalıştır.
  Oyun aslında hangi sahnede olursan ol Play'e basınca kendini kurar.
- **"Invalid project path ... contains non-ASCII characters":** Proje Türkçe harf (ğ, ı, ş...) ya da boşluk içeren
  bir klasörde (çoğunlukla `C:\Users\<Türkçe kullanıcı adı>\Desktop`). Unity'yi kapat, klasörü `C:\Unity\Saat-oyunu`
  gibi bir yere taşı; Unity Hub'da eski kaydı **Remove from list** ile kaldırıp **Add → Add project from disk** ile
  yeni yeri ekle.
- **Android derlemesi "Gradle build failed" diyorsa ve kullanıcı adında Türkçe harf varsa:** Gradle önbelleği de
  kullanıcı klasöründedir. Windows'ta **Ortam değişkenleri** → **Kullanıcı değişkenleri** → **Yeni**: ad
  `GRADLE_USER_HOME`, değer `C:\gradle`. Unity'yi kapatıp açtıktan sonra yeniden derle.
- **Sıfırdan başlamak:** Oyunda **Ana menü → Ayarlar → YENİ OYUN**, ya da editörde **Saat Oyunu → Kayıt Dosyasını Sil**.
- **Kayıt dosyası nerede?** **Saat Oyunu → Kayıt Klasörünü Aç** menüsü klasörü açar (`save.json`).
- **Çizimler yerine boş/beyaz kutular ya da hiç resim yok:** `Assets/Resources/Art` klasörünün indirildiğinden emin ol
  (ZIP ile indirdiysen Assets klasörünü tamamen kopyala). Unity'de **Project** penceresinde bu klasöre sağ tıklayıp
  **Reimport** de. Console'daki "Görsel bulunamadı" uyarısı hangi dosyanın eksik olduğunu yazar.

---

## 8. Sonraki adımlar için fikirler

- Sahte saatler ve ekspertiz (alırken saatin orijinal olup olmadığını anlamak)
- Bakımın zaman alması (saati ustaya bırakıp ertesi gün teslim almak), usta çırak tutmak
- Tezgâhtar / çalışan tutma, şubelerin yönetimi
- Oyuncunun kendisinin başlattığı kampanyalar (indirim günü, ilan)
- Daha fazla animasyon (müşterinin kapıdan girişi, para sayma)
- Oyunun ileri aşamaları için yeni hedefler: yatırım, kendi saat markanı kurmak
- Koleksiyonu başka bir müzeye ödünç verip sergi geliri almak, koleksiyoncular arası takas
