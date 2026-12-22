using System;
using System.Text;

namespace SaatOyunu.Core
{
    /// <summary>Sahte saati ele veren izler (bir sahtede bir ya da birkaçı olur).</summary>
    [Flags]
    public enum FakeTell
    {
        None = 0,
        Dial = 1,      // kadran yazısında harf hatası (büyüteçle görülür)
        Movement = 2,  // otomatik olması gereken saatte pilli makine: saniye tik tak atlar
        Serial = 4,    // seri numarası marka kayıtlarında yok
    }

    /// <summary>Saati incelerken yapılabilen kontroller.</summary>
    public enum FakeCheck
    {
        Dial = 0,      // büyüteçle kadran yazısı
        Movement = 1,  // arka kapak: makine / saniyenin hareketi
        Serial = 2,    // seri numarası sorgusu
    }

    /// <summary>
    /// Taklit saatler: bazı satıcılar markalı (orta segment ve üstü) saatlerin çok iyi taklitlerini getirir. Oyuncu
    /// büyüteçle kadran yazısına, arka kapaktan saniyenin hareketine (otomatik: akıcı süzülür, pilli: tik tak atlar)
    /// ve seri numarası kaydına bakarak sahteyi yakalamalıdır. Yakalayamazsa saat elinde kalır: alıcı sahteyi anlar
    /// (itibar kaybı), mezattaki ekspertiz ortaya çıkarır ve saat ancak taklit fiyatına satılır.
    /// </summary>
    public static class Fakes
    {
        /// <summary>Satıcının sahte saat getirme olasılığı (saat sınıfına göre; markasız ve ekonomik saatte hiç).</summary>
        private static readonly double[] ChanceByTier = { 0, 0, 0.17, 0.21, 0.25, 0.25 };

        /// <summary>Bir taklidin gerçek değeri: modelin sıfır fiyatının bu oranı.</summary>
        public const double FakeValueRate = 0.04;

        /// <summary>Ekspertiz (sertifika) bedeli: saatin görünen değerinin bu oranı.</summary>
        public const double AppraisalRate = 0.02;
        public const long MinAppraisal = 50;

        public const int CatchReputation = 2;   // sahteciyi yakalayınca
        public const int FalseAccuseReputation = 2; // orijinale sahte deyince
        public const int SoldFakeReputation = 3; // alıcı vitrinde sahteyi fark edince

        public static double Chance(WatchTier tier)
        {
            int i = (int)tier;
            return i >= 0 && i < ChanceByTier.Length ? ChanceByTier[i] : 0;
        }

        public static bool CanBeFaked(WatchModel model) =>
            model != null && !string.IsNullOrEmpty(model.Brand) && Chance(model.Tier) > 0;

        /// <summary>Taklidin gerçek (piyasa) değeri.</summary>
        public static long FakeValue(WatchModel model) => Math.Max(50, Money.RoundNice(model.BasePrice * FakeValueRate));

        public static long AppraisalCost(WatchItem watch) =>
            Math.Max(MinAppraisal, Money.RoundNice(watch.MarketValue * AppraisalRate));

        /// <summary>Sahtede hangi izler var: en az bir tane; çok iyi taklitlerde yalnızca bir.</summary>
        public static int RollTells(Rng rng)
        {
            double r = rng.NextDouble();
            int count = r < 0.45 ? 1 : r < 0.8 ? 2 : 3;
            int[] all = { (int)FakeTell.Dial, (int)FakeTell.Movement, (int)FakeTell.Serial };
            // Karıştır, ilk 'count' tanesini al
            for (int i = all.Length - 1; i > 0; i--)
            {
                int j = rng.NextInt(0, i + 1);
                int t = all[i];
                all[i] = all[j];
                all[j] = t;
            }
            int mask = 0;
            for (int i = 0; i < count; i++) mask |= all[i];
            return mask;
        }

        public static bool Has(int tells, FakeTell tell) => (tells & (int)tell) != 0;

        // ------------------------------------------------------------------
        //  Kontrollerin sonuçları (oyuncunun gördüğü)
        // ------------------------------------------------------------------

        /// <summary>Modelin makinesi otomatik (mekanik) mi? Otomatikte saniye akıcı süzülür, pillide tik tak atlar.</summary>
        public static bool IsAutomatic(WatchModel model)
        {
            if (model == null || model.Style.Digital) return false;
            if (model.Tier >= WatchTier.OrtaSegment) return true;
            return model.Brand == "Lorien" || model.Brand == "Sekio" || IsHandWound(model);
        }

        /// <summary>
        /// Elle kurulan mekanik saatler (rotoru yok): saniyesi otomatik gibi akıcı süzülür, her gün tepesinden kurulur.
        /// </summary>
        public static bool IsHandWound(WatchModel model) =>
            model != null && (model.Id == "t1_timeks_marlin" || model.Id == "t2_hamilten_haki");

        public static string MovementName(WatchModel model) =>
            IsHandWound(model) ? "Kurmalı (mekanik)" : IsAutomatic(model) ? "Otomatik (mekanik)" : "Pilli (quartz)";

        /// <summary>Kadrandaki ve arka kapaktaki küçük makine yazısı.</summary>
        public static string MovementMark(WatchModel model) =>
            IsHandWound(model) ? "KURMALI" : IsAutomatic(model) ? "OTOMATİK" : "QUARTZ";

        /// <summary>İncelemede saniye akıcı mı ilerliyor?</summary>
        public static bool Sweeps(WatchItem watch)
        {
            bool automatic = IsAutomatic(watch.Model);
            if (watch.fake && Has(watch.fakeTells, FakeTell.Movement)) return false; // taklitte ucuz pilli makine
            return automatic;
        }

        /// <summary>Kadranda yazan marka (sahtede harf hatası olabilir).</summary>
        public static string DialText(WatchItem watch)
        {
            var model = watch.Model;
            string brand = Upper(string.IsNullOrEmpty(model.Brand) ? "" : model.Brand);
            if (!watch.fake || !Has(watch.fakeTells, FakeTell.Dial) || brand.Length < 3) return brand;
            return Typo(brand, Hash(SerialOf(watch)));
        }

        /// <summary>Seri numarası marka kayıtlarında var mı?</summary>
        public static bool SerialRegistered(WatchItem watch) => !(watch.fake && Has(watch.fakeTells, FakeTell.Serial));

        /// <summary>Arka kapaktaki seri numarası.</summary>
        public static string SerialOf(WatchItem watch)
        {
            if (!string.IsNullOrEmpty(watch.serial)) return watch.serial;
            return MakeSerial(watch.Model, Hash(watch.modelId) ^ (watch.id * 7919 + 17));
        }

        public static string MakeSerial(WatchModel model, int seed)
        {
            string brand = model != null && !string.IsNullOrEmpty(model.Brand) ? Upper(model.Brand) : "SA";
            string prefix = brand.Length >= 2 ? brand.Substring(0, 2) : brand + "X";
            uint x = (uint)seed * 2654435761u + 12345u;
            x ^= x >> 13;
            x *= 1274126177u;
            x ^= x >> 16;
            int year = 2008 + (int)(x % 17);
            int number = (int)((x >> 5) % 900000) + 100000;
            return prefix + (year % 100).ToString("00") + "-" + number;
        }

        public static string MakeSerial(WatchModel model, Rng rng) => MakeSerial(model, rng.NextInt(1, int.MaxValue));

        /// <summary>Kayıt sorgusunun yazısı.</summary>
        public static string RegistryText(WatchItem watch)
        {
            if (string.IsNullOrEmpty(watch.Model.Brand)) return "Markasız saat: numarasının kaydı tutulmaz.";
            if (!SerialRegistered(watch)) return "Kayıt bulunamadı! Bu seri numarası " + watch.Model.Brand + " kayıtlarında yok.";
            string s = SerialOf(watch);
            int dash = s.IndexOf('-');
            string year = dash >= 2 ? "20" + s.Substring(dash - 2, 2) : "?";
            return "Kayıtlı: " + watch.Model.Brand + ", " + year + " üretimi.";
        }

        // ------------------------------------------------------------------
        //  Yardımcılar
        // ------------------------------------------------------------------

        /// <summary>Marka adında küçük, gözden kaçabilecek bir hata: harf tekrarı, yer değişimi, O→0 gibi.</summary>
        public static string Typo(string brand, int seed)
        {
            var rnd = new Random(seed);
            for (int attempt = 0; attempt < 8; attempt++)
            {
                string t = TypoOnce(brand, rnd);
                if (t != brand) return t;
            }
            return brand + brand[brand.Length - 1];
        }

        private static string TypoOnce(string s, Random rnd)
        {
            int kind = rnd.Next(5);
            int i = rnd.Next(1, s.Length); // ilk harfe dokunma (daha zor fark edilsin)
            var b = new StringBuilder(s);
            switch (kind)
            {
                case 0: // harf tekrarı
                    b.Insert(i, s[i]);
                    break;
                case 1: // yan yana iki harf yer değiştirir
                {
                    int j = Math.Min(i, s.Length - 2);
                    if (j < 1) break;
                    char c = b[j];
                    b[j] = b[j + 1];
                    b[j + 1] = c;
                    break;
                }
                case 2: // benzer görünen karakter
                    for (int k = 1; k < s.Length; k++)
                    {
                        int j = (i + k - 1) % (s.Length - 1) + 1;
                        char r = Lookalike(s[j]);
                        if (r != s[j])
                        {
                            b[j] = r;
                            break;
                        }
                    }
                    break;
                case 3: // bir harf eksik
                    if (s.Length > 3) b.Remove(i, 1);
                    break;
                default: // komşu harf
                    b[i] = Neighbor(s[i]);
                    break;
            }
            return b.ToString();
        }

        private static char Lookalike(char c)
        {
            switch (c)
            {
                case 'O': return '0';
                case 'I': return '1';
                case 'İ': return 'I';
                case 'S': return '5';
                case 'E': return 'F';
                case 'G': return 'C';
                case 'U': return 'V';
                case 'K': return 'X';
                case 'R': return 'P';
                case 'N': return 'M';
                default: return c;
            }
        }

        private static char Neighbor(char c)
        {
            const string row = "QWERTYUIOPASDFGHJKLZXCVBNM";
            int i = row.IndexOf(c);
            if (i < 0) return c == 'Ş' ? 'S' : c == 'Ğ' ? 'G' : c;
            return row[i + 1 < row.Length ? i + 1 : i - 1];
        }

        private static string Upper(string s) => s.Replace('i', 'İ').Replace('ı', 'I').ToUpperInvariant();

        private static int Hash(string s)
        {
            unchecked
            {
                int h = 23;
                foreach (char c in s ?? "") h = h * 31 + c;
                return h;
            }
        }
    }
}
