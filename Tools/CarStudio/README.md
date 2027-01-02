# Sarı Site çizimleri (araçlar, dükkânlar, elemanlar)

İlan fotoğrafları ve haritada kapının önünde duran küçük resimler buradan çıkar. **Oyunu oynamak için gerekmez.**

Her aracın gövdesi koddan üç boyutlu kurulur, dört yönden katmanları (renk, maske, yön) çekilir, sonra bu katmanlar
oyunun çizim tarzında birkaç düz tonla boyanır. Arka planlar ve iç fotoğraflar SVG olarak çizilir.

| Dosya | İş |
|---|---|
| `cars/<araç>.py` | Aracın gövdesi, camları, farları, jantı, plakası (ölçüler santimetre) |
| `car.py`, `geo.py`, `parts.py`, `kit.py`, `scene.py`, `build.py` | Gövde kurma araçları ve ortak parçalar |
| `toon.py` | Katmanları çeker (Blender'ın Python modülü `bpy`) |
| `paint.py` | Katmanları boyar: araç renkleri `PAL`, gece görünüşü `GECE` |
| `manzara.py`, `sokak.py`, `bogaz.py` | Arka planlar: her araca ayrı bir yer |
| `ici.py`, `ic.py` | İçeriden fotoğraflar (gösterge paneli, kaptan köprüsü, kokpit) |
| `kare.py` | Aracı kendi arka planına oturtur |
| `aktar.py` | `Assets/Resources/Art/Cars` klasörüne yazar: `<araç>_1..5.jpg` (960×720) ve `<araç>.png` (960×400) |
| `dukkan.py` | Beş semtin dükkânı: açık, kepenk inik, kiralık, akşam ve içeriden (tabelayı oyun yazar) |
| `atolye.py` | Atölye ve fabrika: satılık, çalışırken, akşam ve içeriden |
| `kisi.py` | Eleman fotoğraflarının arkası ve öndeki tezgâh (kişiyi oyun çizer) |
| `sarisite.py` | Dükkân, atölye, fabrika ve eleman resimlerini `Assets/Resources/Art/Site` klasörüne yazar |
| `takvim.py` | Takvim resimleri: mevsim ve hava manzaraları, özel günler, fuar, bit pazarı, mezat, kupa, usta, televizyon yarışmaları |
| `gunler.py` | Yaprak takvimin günlük resimleri: turist kafilesi, maaş günü, derbi, sipariş, servis, hırsız, dedenin defteri... |
| `banka.py` | Zaman Bank kartı, kumbara, kasa, döviz bayrakları ve gazetenin başlığı |
| `duvar.py` | Telefonun duvar kâğıtları (vakit ve hava), uygulama simgeleri, madalyalar, mezat sahneleri, gündem resimleri |
| `telefon.py` | Takvim, banka ve telefon resimlerini `Assets/Resources/Art/Calendar`, `Art/Bank` ve `Art/Phone` klasörlerine yazar |

```bash
pip install bpy numpy scipy scikit-image numba pillow resvg_py   # Python 3.13
bash Tools/CarStudio/uret.sh                     # bütün araçlar
bash Tools/CarStudio/uret.sh ferari_f12          # tek araç
K=.75 H=1.2 bash Tools/CarStudio/uret.sh bmv_z4  # hızlı deneme
python3 Tools/CarStudio/sarisite.py                # dükkânlar ve elemanlar (sadece pillow ve resvg_py ister)
python3 Tools/CarStudio/sarisite.py carsi t5       # tek semt, tek eleman resmi
python3 Tools/CarStudio/telefon.py                 # hepsi (sadece biri: hava, ozel, gun, banka, duvar, simge)
```

Ara dosyalar `Tools/CarStudio/gecici` klasöründe kalır, repoya girmez. Gerçek ilan fotoğrafları sadece ölçü almak için
kullanıldı; oyunda ve bu klasörde gerçek fotoğraf ya da marka logosu yoktur (amblemler ve isimler parodidir).
