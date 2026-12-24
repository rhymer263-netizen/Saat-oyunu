using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>Deli müşteriye verilebilecek bir cevap ve onun karşılığı.</summary>
    public sealed class OddReply
    {
        public readonly string Label;   // düğmedeki yazı
        public readonly string Line;    // müşterinin karşılığı
        public readonly string Result;  // ne oldu
        public readonly string Mood;    // giderken yüzü (CustomerStyle ifadesi)
        public readonly int Reputation;
        public readonly long Tip;

        public OddReply(string label, string line, string result, string mood = "happy", int reputation = 0, long tip = 0)
        {
            Label = label;
            Line = line;
            Result = result;
            Mood = mood;
            Reputation = reputation;
            Tip = tip;
        }
    }

    /// <summary>
    /// Deli müşteri: saat almaya da satmaya da gelmemiştir. Bir şey sorar, cevabını alır, gider.
    /// </summary>
    public sealed class Oddball
    {
        public readonly string Id;
        public readonly string Name;
        public readonly string Title;    // isminin altındaki kısa tanım
        public readonly bool Female;
        public readonly Persona Persona; // görünüşü
        public readonly int Look;
        public readonly string Mood;     // gelirkenki yüzü
        public readonly string Line;
        public readonly OddReply[] Replies;
        /// <summary>Bu ziyaretten önce yaşanmış olması gereken ziyaret (Rıza'nın hikâyesi sırayla gider).</summary>
        public readonly string After;

        public Oddball(string id, string name, string title, bool female, Persona persona, int look, string mood, string line,
            OddReply first, OddReply second, string after = null)
        {
            Id = id;
            Name = name;
            Title = title;
            Female = female;
            Persona = persona;
            Look = look;
            Mood = mood;
            Line = line;
            Replies = new[] { first, second };
            After = after;
        }
    }

    /// <summary>
    /// Deli müşteriler. Arada bir, günün müşterilerine ek olarak gelirler: kimsenin yerini almazlar, zararları yoktur.
    /// Yazılardaki {saat}, {gun}, {semt} o anki değerle doldurulur.
    /// </summary>
    public static class Oddballs
    {
        public const int FirstDay = 2;
        /// <summary>Bir günde deli müşteri gelme olasılığı.</summary>
        public const double Chance = 0.3;
        /// <summary>Aynı müşteri bu kadar başka ziyaret geçmeden yeniden gelmez.</summary>
        public const int Memory = 14;

        public const string RizaName = "Dalgın Rıza";
        public const int RizaLook = 1221;

        private static Oddball Riza(int visit, string mood, string line, OddReply a, OddReply b) =>
            new Oddball("riza" + visit, RizaName, "Hep saati sorar", false, Persona.Emekli, RizaLook, mood, line, a, b,
                visit > 1 ? "riza" + (visit - 1) : null);

        public static readonly IReadOnlyList<Oddball> All = new List<Oddball>
        {
            Riza(1, "neutral", "Pardon ustam, saat kaç?",
                new OddReply("SAATİ SÖYLE", "{saat} mi? Eyvallah. Dedim bir de saatçiye sorayım, o bilir.", "Saati öğrendi, gitti."),
                new OddReply("SAAT SATAYIM?", "Yok ustam, bana söylesen yeter. Neyse, kahveye sorarım.", "Saat almadı. Saati de öğrenemedi.", "neutral")),
            Riza(2, "happy", "Yine ben ustam. Saat kaç oldu?",
                new OddReply("SAATİ SÖYLE", "{saat} ha? Vay be, geçen geldiğimden beri epey ilerlemiş.", "Şaşırarak gitti. Yine gelecek gibi."),
                new OddReply("KOLUNDAKİ NE?", "Bu mu? Bu durmuş. Takıyorum ki saatim var sansınlar.", "Kolundaki saati sana gösterip gururla çıktı.")),
            Riza(3, "happy", "Geçen söylediğin saat doğru çıktı, sana güvenim arttı. Şimdi kaç?",
                new OddReply("SAATİ SÖYLE", "{saat}! Bak yine şak diye bildin. Meslek bu işte.", "Kahvede seni anlatacakmış.", "bigsmile", 1),
                new OddReply("SIRADA MÜŞTERİ VAR", "Haklısın. Ben kapıda bekleyeyim, on dakika sonra yine sorarım.", "On dakika sonra gerçekten yine sordu.", "neutral")),
            Riza(4, "happy", "Bu sefer saati sormayacağım. Kaçta kapatıyorsun?",
                new OddReply("YEDİDE", "Güzel. Peki yediye ne kadar var?", "Bir yolunu bulup yine saati sordu."),
                new OddReply("SEN GELİNCE", "Alındım... ama hak verdim. Yarın yine gelirim.", "Alınmış gibi yaptı, kapıdan el salladı.")),
            Riza(5, "bigsmile", "Ustam sana simit getirdim. Hep ben soruyorum, bu sefer sen sor.",
                new OddReply("SAAT KAÇ?", "Bilmem ki. Bende saat yok.", "Simit sıcacıktı. Rıza seni bütün mahalleye övüyor.", "bigsmile", 2),
                new OddReply("EYVALLAH RIZA ABİ", "Afiyet olsun ustam. Bu arada... saat kaç?", "Simit sıcacıktı. Rıza seni bütün mahalleye övüyor.", "bigsmile", 2)),

            new Oddball("tost", "Aç Kemal", "Yanlış dükkâna girdi", false, Persona.Sporcu, 5521, "happy", "Abi bir karışık tost, yanına da ayran.",
                new OddReply("BURASI SAATÇİ", "Ha! Ben de menüde neden hepsi on'u on geçiyor diyordum.", "Karnı aç, aklı karışık gitti.", "bigsmile"),
                new OddReply("TOST BİTTİ", "Olsun, yarına bir tane ayır. Kaşarı bol olsun.", "Yarına tost siparişi verdi. Dükkânında tost makinesi yok.")),
            new Oddball("yolcu", "Zaman Yolcusu", "Üstü başı dumanlı", false, Persona.Merakli, 7714, "annoyed", "Çabuk söyle: bugün günlerden ne?",
                new OddReply("BUGÜNÜ SÖYLE", "Demek {gun}. Olamaz! İki gün erken inmişim!", "Koşarak çıktı. Köşeyi dönünce bir ışık çaktı.", "annoyed"),
                new OddReply("HANGİ YILDANSIN?", "2087. Merak etme, dükkânın hâlâ duruyor. Yalnız vitrini bir sil.", "Göz kırptı ve gitti. Vitrine baktın, haklı olabilir.", "bigsmile")),
            new Oddball("hangisi", "Şüpheci Nermin", "Bütün saatleri tek tek okudu", true, Persona.Teyze, 3308, "annoyed", "Vitrindeki saatlerin hepsi başka bir şey gösteriyor. Hangisi doğru?",
                new OddReply("ORTALAMASINI AL", "Aldım, buçuk çıktı. Tamam, içim rahatladı.", "Kendi saatini buçuğa kurup gitti."),
                new OddReply("HİÇBİRİ", "Dürüst esnaf! Bunu herkese anlatacağım.", "Doğru söylediğin için seni övecekmiş.", "bigsmile", 1)),
            new Oddball("ekmek", "Hacer Teyze", "Fileyle geldi", true, Persona.Teyze, 9127, "annoyed", "Dün buradan bir ekmek aldım, dişim kırılacaktı!",
                new OddReply("BURASI SAATÇİ", "Saat mi aldım ben? E, ondan tıkırdıyordu demek.", "Eve dönüp ekmeği kulağına dayayacakmış.", "neutral"),
                new OddReply("DEĞİŞTİRELİM", "Yok yavrum, çorbaya doğradım, yumuşadı.", "Şikâyetini geri aldı, bir de hayır dua etti.")),
            new Oddball("wifi", "Şarjsız Berk", "Yüzde iki şarjı kalmış", false, Persona.Ogrenci, 6143, "neutral", "Reis Wi-Fi şifresi neydi?",
                new OddReply("SAATKAÇ123", "Bağlandım! Yok, çekmiyor. Neyse ben kaçtım.", "Dükkânda Wi-Fi yok. Komşununkine bağlanmış."),
                new OddReply("WI-FI YOK", "Wi-Fi'sız dükkân mı olur? Müze mi burası?", "Müzeye bilet almadan çıktı.", "annoyed")),
            new Oddball("guguk", "Telaşlı Şadi", "Elinde boş kafes var", false, Persona.Esnaf, 2875, "annoyed", "Guguklu saatimin kuşu kaçtı! Buraya geldi mi?",
                new OddReply("ŞU TARAFA UÇTU", "Allah razı olsun! Guguk! Dön oğlum, yemin hazır!", "Guguk diye bağırarak sokağı koştu.", "bigsmile"),
                new OddReply("SAAT BAŞI DÖNER", "Doğru ya! Her saat başı gelirdi zaten.", "Kafesin kapısını açık bırakıp beklemeye gitti.")),
            new Oddball("mesai", "Uykulu Selim", "Pijamasının üstüne ceket giymiş", false, Persona.Yazilimci, 8432, "neutral", "Bütün saatleri iki saat ileri alsan mesai biter mi?",
                new OddReply("BİTER", "Süper! Patrona senin söylediğini söyleyeceğim.", "Umarız patronu seni aramaz.", "bigsmile"),
                new OddReply("PATRONA SOR", "Patron benim. Kendime izin vermiyorum.", "Kendine kızarak işe döndü.", "annoyed")),
            new Oddball("ajan", "Gizemli Adam", "Gazetesinde iki delik var", false, Persona.IsInsani, 1025, "neutral", "Şşt. Beni görmedin. Normal davran, saatçiymiş gibi yap.",
                new OddReply("ZATEN SAATÇİYİM", "Mükemmel. Kılığın çok inandırıcı.", "Gazetesini açıp geri geri çıktı."),
                new OddReply("KİM PEŞİNDE?", "Kayınvalidem. İki sokak arkada.", "Arka kapıyı sordu. Arka kapı yok.", "annoyed")),
            new Oddball("adres", "Kayıp Tuğrul", "Haritası ters", false, Persona.Turist, 1377, "neutral", "Kardeş, {semt} nerede acaba?",
                new OddReply("TAM BURASI", "Hadi ya! Üç saattir buradaymışım o zaman.", "Bulunduğu yeri bulmanın mutluluğuyla gitti.", "bigsmile"),
                new OddReply("DÜZ GİT, SAĞA DÖN", "Sağ ol, bulurum artık!", "On dakika sonra vitrinin önünden yine geçti. El salladı.")),
            new Oddball("otobus", "Nuri Bey", "Ayakta durmaktan yorulmuş", false, Persona.Emekli, 5190, "neutral", "Ben müşteri değilim, otobüs bekliyorum. Şöyle bir oturayım mı?",
                new OddReply("BUYUR OTUR", "Allah razı olsun evladım. Aa, otobüs geldi!", "Durakta seni övmüş: \"Orada esnaflık ölmemiş.\"", "bigsmile", 1),
                new OddReply("DURAK KARŞIDA", "Biliyorum ama orada sohbet yok.", "Durağa gitti, durakla konuşmaya başladı.", "neutral")),
            new Oddball("soprano", "Soprano Feride", "Boğazında kalın bir atkı var", true, Persona.Sanatci, 6660, "bigsmile", "Laaaaa! Pardon, akustiğe bakıyordum.",
                new OddReply("ALKIŞLA", "Teşekkürler! Konserim saat sekizde. Saatin varsa tabii.", "Kapıdan çıkarken bir nota daha bıraktı.", "bigsmile"),
                new OddReply("CAMLARA DİKKAT", "Merak etme, kırılırsa pesten söylerim.", "Vitrin titredi ama dayandı.")),
            new Oddball("loto", "Şanslı Yaşar", "Cebinden kuponlar taşıyor", false, Persona.Esnaf, 1023, "happy", "Saatçi zamandan anlar. Yarınki loto kaç çıkacak?",
                new OddReply("3, 7, 12...", "Yaz yaz! Çıkarsa yarısı senin.", "Kuponu yatırmaya koştu. Çıkmadı.", "bigsmile"),
                new OddReply("SAAT ŞİMDİYİ GÖSTERİR", "E o zaman ne işe yarıyor bu saat?", "Kuponunu tersten okuyarak çıktı.", "annoyed")),
            new Oddball("cay", "Çaycı Cemal", "Tepsisiyle girdi", false, Persona.Esnaf, 3491, "happy", "Bu saatler su geçirmiyor diyorsun. Peki çay geçirir mi?",
                new OddReply("DEMLİ GEÇİRMEZ", "Ben açık satıyorum, olmadı bu.", "Tepsiyi alıp demi koyulaştırmaya gitti.", "neutral"),
                new OddReply("SAKIN DENEME", "Denedim zaten, üç tane. Ondan soruyorum.", "Bir çay bırakıp gitti. Bardağın dibinde kol düğmesi vardı.")),
            new Oddball("kum", "Kumcu Melahat", "Kum saatini kucaklamış", true, Persona.Teyze, 1010, "annoyed", "Kum saatimin pili bitti. Değişir mi?",
                new OddReply("TERS ÇEVİR", "Aaa çalıştı! Eline sağlık, al şunu, çay içersin.", "Zorla cebine para sıkıştırdı.", "bigsmile", 0, 50),
                new OddReply("ONUN PİLİ YOK", "Belliydi zaten, hiç tıkırdamıyordu. Kandırmışlar beni.", "Satıcıyı aramaya gitti.", "annoyed")),
            new Oddball("fenomen", "Fenomen Ece", "Telefonu elinden düşmüyor", true, Persona.Ogrenci, 2266, "bigsmile", "Bir şey almayacağım, sadece bir saatle fotoğraf çekip çıkacağım.",
                new OddReply("ÇEK BAKALIM", "Etiketledim seni! Altına \"yeni saatim\" yazdım.", "Fotoğrafı beğeni yağdırıyor. Saat hâlâ sende.", "bigsmile", 1),
                new OddReply("VİTRİNDEN ÇEK", "Camda kendi yansımam çıktı. Bu daha iyi!", "Saat değil kendini paylaştı.", "happy")),
            new Oddball("filozof", "Filozof Orhan", "Uzaklara bakıyor", false, Persona.Merakli, 5005, "neutral", "Sence zaman bir nehir mi, yoksa bir tekerlek mi?",
                new OddReply("NEHİR", "Güzel. O zaman sen saatçi değil balıkçısın.", "Derin derin iç çekip gitti."),
                new OddReply("TEKERLEK", "Demek ondan başım dönüyor.", "Tutuna tutuna çıktı.")),
            new Oddball("gec", "Geç Kalan Tülay", "Nefes nefese", true, Persona.IsInsani, 1912, "annoyed", "Beş dakikalığına zamanı durdurabilir misin? Toplantıya geç kaldım!",
                new OddReply("DURDURDUM", "Harikasın, koşuyorum!", "Zaman durmadı ama Tülay da durmadı.", "bigsmile"),
                new OddReply("ELİMDEN GELMEZ", "Koskoca saatçisin, bir düğmesi yok mu bunun?", "Kronometreyi görünce umutlandı, sonra vazgeçti.", "annoyed")),
            new Oddball("sikayet", "Titiz Behiç", "Elinde dilekçe var", false, Persona.IsInsani, 4711, "annoyed", "Saatim çok iyi, şikâyetim zamandan. Hafta sonu çok hızlı geçiyor.",
                new OddReply("HERKESTE ÖYLE", "Demek seri arıza. Tamam, topluca başvururuz.", "Dilekçesine senin adını da yazdı.", "neutral"),
                new OddReply("PAZARTESİ YAVAŞLAR", "Aynen! Onu hiç düşünmemiştim.", "Teselli buldu, dilekçeyi yırttı.", "happy")),
            new Oddball("geri", "Dede Hulusi", "Bastonunu tezgâha dayadı", false, Persona.Emekli, 6789, "happy", "Evladım, bu saat geri de gidiyor mu? Yirmi yaşıma uğrayacağım.",
                new OddReply("KEŞKE DEDE", "Olsun. Sorması bedava, hayali daha da bedava.", "Bastonunu çevirerek gitti. Gençleşmiş gibiydi.", "bigsmile", 1),
                new OddReply("GERİ GİTMEZ", "Eh, ben de geri gitmem. Yokuş aşağı zaten.", "Yokuştan aşağı sallana sallana indi.")),
        };

        public static Oddball Get(string id)
        {
            foreach (var o in All) if (o.Id == id) return o;
            return null;
        }

        /// <summary>Sıradaki deli müşteri: yakında gelmemiş ve hikâyesinin sırası gelmiş olanlardan biri.</summary>
        public static Oddball Roll(Rng rng, List<string> seen)
        {
            var pool = new List<Oddball>();
            int recent = Math.Max(0, seen.Count - Memory);
            foreach (var o in All)
            {
                int last = seen.LastIndexOf(o.Id);
                if (o.Id.StartsWith("riza", StringComparison.Ordinal))
                {
                    // Rıza'nın hikâyesi bir kez, sırayla anlatılır; iki ziyareti arasında başka biri de uğrar.
                    if (last >= 0 || o.After != null && !seen.Contains(o.After)) continue;
                    if (seen.Count > 0 && o.After != null && seen[seen.Count - 1] == o.After) continue;
                    pool.Add(o);
                    pool.Add(o); // Rıza biraz daha sık uğrar
                    pool.Add(o);
                }
                else if (last < recent) pool.Add(o);
            }
            return rng.Pick(pool);
        }

        /// <summary>Müşterinin geldiği saat: dükkân 09.30'da açılır, 19.00'da kapanır.</summary>
        public static string ClockText(int slot, int total, int spread)
        {
            int minute = 9 * 60 + 30 + (int)((slot + 0.5) * (9 * 60 + 15) / Math.Max(1, total)) + spread % 7;
            return minute / 60 + ":" + (minute % 60).ToString("00");
        }
    }
}
