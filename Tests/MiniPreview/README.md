# Mini oyun önizlemesi

Mini oyunların kuralları ve çizimi `Assets/Scripts/Core/Mini` altındadır ve Unity'ye bağlı değildir: her karede bir çizim
listesi (`MiniDraw`) üretirler, oyunda onu `Views/MiniStage.cs` ekrana basar. `render.js` aynı listeyi tarayıcı motoruyla
PNG'ye çizer; böylece bir değişikliği Unity açmadan görebilirsin. Oyunu testlerdeki otomatik oyuncu oynar
(`Tests/CoreTests/MiniTests.cs`).

```bash
dotnet build Tests/CoreTests -c Release
NODE_PATH=$(npm root -g) node Tests/MiniPreview/render.js cikti.png "repair:1771:1,4,8:--seed 3 --model t4_roler_gunluk"
```

Biçim: `oyun:alan yüksekliği:saniyeler[:seçenekler]`. Oyunlar: `clean`, `polish`, `repair`, `shop`, `chase`. Bir komutta
birden çok tarif verilebilir; `--ham` pencere çerçevesini çizmez.
