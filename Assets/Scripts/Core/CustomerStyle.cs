using System;
using System.Collections.Generic;

namespace SaatOyunu.Core
{
    /// <summary>
    /// Bir müşterinin görünüşü (renkler 0xRRGGBB): ten, saç, kıyafet, şapka, aksesuar. Görünüş tohumundan her seferinde
    /// aynı sonuç çıkar. Sıradan müşteri eski kurallarla giyinir (ünlüler, tahsildar, usta gibi özel yüzler değişmesin);
    /// tipi olan müşteri tipine göre giyinir: öğrenci kapüşonlu ve kulaklıklı, emekli hırkalı ve kasketli, teyze başörtülü,
    /// turist çiçekli gömlekli ve fotoğraf makineli, doktor önlüklü...
    /// </summary>
    public sealed class CustomerStyle
    {
        private static readonly uint[] Skins = { 0xF1C8A5, 0xE8B992, 0xD9A47A, 0xC68A5E, 0x9C6644, 0x7A4A2E };
        private static readonly uint[] Hairs = { 0x1E1A18, 0x3B2A20, 0x5A3A26, 0x8A5A2B, 0xA0522D, 0xC9A45C };
        private static readonly uint[] Grays = { 0x8A8A8A, 0xC8C8C8 };
        private static readonly uint[] Cloths = { 0x3A4A6B, 0xB0485A, 0x5E6B3A, 0x2E7D8C, 0x2B2B33, 0x3F6E3F, 0x7A4A8C, 0x8C5A3C, 0xA83A32, 0x4A6FA5, 0x6B6B70 };
        private static readonly uint[] Suits = { 0x3A4A6B, 0x2B2B33, 0x6B6B70, 0x3F4F3A, 0x5A3E2E, 0x2E3A55 };
        private static readonly uint[] ShirtColors = { 0xF2EFE8, 0xE8DCC8, 0xCFE0F2, 0xF5E6E8 };
        private static readonly uint[] Ties = { 0x7A1F2B, 0x1F3A6B, 0x2E5E3A, 0x5E2B6B, 0xB03A2E, 0x333333 };
        private static readonly uint[] Caps = { 0xC0392B, 0x2E4A7A, 0x3F6E3F, 0x222222, 0xD9A21F };

        // Tiplere özel renkler
        private static readonly uint[] Blonds = { 0xE6C27A, 0xF0E0B0, 0xD9B26A };
        private static readonly uint[] Dyes = { 0xB0302A, 0x2E3A7A, 0x7A2E6B, 0xF0E0B0, 0x1E1A18 };
        private static readonly uint[] Sporty = { 0xC0392B, 0x2E4A7A, 0x1F7A7A, 0x2B2B33, 0xE67E22, 0x3F6E3F, 0x6B6B70 };
        private static readonly uint[] Hawaii = { 0x2E86AB, 0xE76F51, 0xF4A261, 0x2A9D8F, 0xD95D8C };
        private static readonly uint[] Leathers = { 0x2B2B2B, 0x3B2A20, 0x4A2E2A };
        private static readonly uint[] Arty = { 0x1E1E22, 0x5E2B3A, 0xC9A227, 0x2E4A3A, 0x7A4A2E };
        private static readonly uint[] Knits = { 0x8C5A3C, 0x6B6B70, 0x5E6B3A, 0x7A3A3A, 0x3A4A6B, 0xA0896B };
        private static readonly uint[] Scarves = { 0x7A3A5A, 0x3A5A7A, 0xB05A3A, 0x5E6B3A, 0xC9A45C, 0x8A4A8C, 0x2E7D8C };
        private static readonly uint[] Berets = { 0x2B2B2B, 0x8A1F2B, 0x1F3A6B };
        private static readonly uint[] SunHats = { 0xE8D7A9, 0xF2EFE8, 0xC9A45C };
        private static readonly uint[] FlatCaps = { 0x5A4A3A, 0x4A4A50, 0x3B3328, 0x6B5A44 };
        private static readonly uint[] Accents = { 0xB03A2E, 0xD9A21F, 0x2E5E3A, 0x1F3A6B, 0x7A1F2B, 0x2E7D8C };
        private const uint LabCoat = 0xF4F4F2;

        public uint Skin, Hair, Cloth, Shirt, TieColor, CapColor;
        /// <summary>short, sidepart, curly, bald, long, bun, cap, ponytail, afro, buzz, wavy, spiky, messy, none (başörtüsü altında)</summary>
        public string HairStyle;
        /// <summary>none, mustache, beard, stubble, goatee, longbeard</summary>
        public string Facial;
        /// <summary>jacket, shirt, sweater, blouse, tshirt, hoodie, tracksuit, leather, vest, turtleneck, polo, labcoat, cardigan, hawaii</summary>
        public string Outfit;
        /// <summary>none, headscarf, beanie, flatcap, beret, sunhat, headband</summary>
        public string Hat = "none";
        /// <summary>Tişört baskısı: none, bolt, code</summary>
        public string Print = "none";
        public bool Tie, Glasses, Earrings, Necklace;
        public bool RoundGlasses, Sunglasses, Wrinkles, Freckles, Headphones, Stethoscope, Camera, Scarf, Bowtie, Piercing;

        private uint _state;

        public static CustomerStyle For(Customer c) => For(c.Look, c.Female, (int)c.Tier, c.Persona);

        /// <summary>Oyuncunun kendi yüzü: kovalamacadaki usta (bıyık, beyaz gömlek, kahverengi yelek).</summary>
        public const int PlayerLook = -620;

        public static CustomerStyle For(int seed, bool female, int tier, Persona persona = Persona.Siradan)
        {
            if (seed == PlayerLook)
            {
                var me = For(620, false, 1, Persona.Esnaf);
                me.Cloth = 0x7A4E2C;
                me.Shirt = 0xF2EFE8;
                me.Hair = me.FacialHair = 0x33231A;
                return me;
            }
            var l = Base(seed, female, tier);
            if (persona != Persona.Siradan) l.Dress(persona, seed, female, tier);
            l.Tidy(seed, female);
            return l;
        }

        /// <summary>
        /// Son rötuş: isimle yüz çelişmesin. Kısa saç çizimi erkek yüzü gibi durduğu için kadınlarda dalgalı, topuz ya da
        /// atkuyruğu olur ve küpe takarlar; uzun saçlı erkeğin en azından kirli sakalı vardır; saçını boyayanın bıyığı
        /// doğal renkte kalır. (Zar atılmaz: aynı tohum her zaman aynı yüzü verir.)
        /// </summary>
        private void Tidy(int seed, bool female)
        {
            uint h = Personas.Hash(seed, 313);
            if (female)
            {
                if (HairStyle == "short" || HairStyle == "spiky")
                    HairStyle = Hat == "headband" ? "ponytail" : new[] { "wavy", "bun", "ponytail", "long" }[h % 4];
                if (HairStyle != "none") Earrings = true;
            }
            else if ((HairStyle == "long" || HairStyle == "ponytail") && Facial == "none") Facial = "stubble";
            FacialHair = Array.IndexOf(BrightDyes, Hair) >= 0 ? Hairs[h % 3] : Hair;
        }

        /// <summary>Sakal ve bıyığın rengi (boyalı saçta doğal renk).</summary>
        public uint FacialHair;

        private static readonly uint[] BrightDyes = { 0xB0302A, 0x2E3A7A, 0x7A2E6B };

        /// <summary>Eski (tipsiz) görünüş: sıra ve olasılıklar değişmemeli, özel yüzler bu tohumlara göre seçildi.</summary>
        private static CustomerStyle Base(int seed, bool female, int tier)
        {
            var l = new CustomerStyle();
            l._state = unchecked((uint)seed * 2654435761u + 0x9E3779B9u);
            if (l._state == 0) l._state = 1;

            l.Skin = Skins[l.Next(Skins.Length)];
            bool gray = l.Chance(female ? 10 : 18);
            l.Hair = gray ? Grays[l.Next(Grays.Length)] : Hairs[l.Next(Hairs.Length)];
            bool formal = l.Chance(female ? 10 + tier * 12 : 15 + tier * 17);

            if (female)
            {
                l.HairStyle = l.Pick(new[] { "long", "bun", "curly", "short" }, new[] { 45, 30, 15, 10 });
                l.Facial = "none";
                l.Earrings = l.Chance(55);
                l.Outfit = formal ? "jacket" : l.Pick(new[] { "blouse", "sweater", "tshirt" }, new[] { 60, 20, 20 });
                l.Tie = false;
                l.Necklace = l.Outfit == "blouse" && l.Chance(50);
            }
            else
            {
                l.HairStyle = l.Pick(new[] { "short", "sidepart", "curly", "bald", "cap" },
                    new[] { 26, 24, 16, gray ? 30 : 12, formal ? 0 : 10 });
                l.Facial = l.Pick(new[] { "none", "mustache", "beard", "stubble" }, new[] { 40, 25, 20, 15 });
                l.Earrings = false;
                l.Outfit = formal ? "jacket" : l.Pick(new[] { "shirt", "sweater", "tshirt" }, new[] { 40, 30, 30 });
                l.Tie = formal && l.Chance(70);
                l.Necklace = false;
            }
            l.Glasses = l.Chance(25);
            l.Cloth = l.Outfit == "jacket" ? Suits[l.Next(Suits.Length)] : Cloths[l.Next(Cloths.Length)];
            l.Shirt = ShirtColors[l.Next(ShirtColors.Length)];
            l.TieColor = Ties[l.Next(Ties.Length)];
            l.CapColor = Caps[l.Next(Caps.Length)];
            return l;
        }

        /// <summary>Tipe göre giydir (ayrı bir zar akışıyla; ten rengi ve yüz hatları aynı kalır).</summary>
        private void Dress(Persona p, int seed, bool female, int tier)
        {
            _state = unchecked((uint)seed * 0x85EBCA6Bu + 0xC2B2AE35u + (uint)p * 977u);
            if (_state == 0) _state = 7;
            for (int i = 0; i < 3; i++) Next(2);

            bool male = !female;
            Tie = false;
            Necklace = false;
            switch (p)
            {
                case Persona.Ogrenci:
                    Young();
                    HairStyle = male ? Pick(new[] { "messy", "short", "curly", "buzz", "spiky" }, new[] { 35, 20, 15, 15, 15 })
                        : Pick(new[] { "ponytail", "long", "wavy", "bun", "short", "afro" }, new[] { 32, 22, 18, 10, 8, 10 });
                    Facial = male ? Pick(new[] { "none", "stubble", "goatee" }, new[] { 55, 33, 12 }) : "none";
                    Outfit = Pick(new[] { "hoodie", "tshirt", "sweater", "polo", "tracksuit" }, new[] { 40, 25, 15, 10, 10 });
                    Cloth = Sporty[Next(Sporty.Length)];
                    if (Chance(25)) Hat = "beanie";
                    Headphones = Chance(35);
                    Freckles = Chance(25);
                    if (Outfit == "tshirt" && Chance(40)) Print = Chance(50) ? "bolt" : "code";
                    break;

                case Persona.Emekli:
                    Old(85);
                    HairStyle = male ? Pick(new[] { "bald", "sidepart", "short" }, new[] { 40, 35, 25 })
                        : Pick(new[] { "bun", "short", "wavy" }, new[] { 50, 30, 20 });
                    Facial = male ? Pick(new[] { "mustache", "none", "beard", "longbeard" }, new[] { 50, 25, 15, 10 }) : "none";
                    Outfit = Pick(new[] { "cardigan", "vest", "sweater", "jacket" }, new[] { 35, 25, 20, 20 });
                    Cloth = Outfit == "jacket" ? Suits[Next(Suits.Length)] : Knits[Next(Knits.Length)];
                    Tie = Outfit == "jacket" && Chance(50);
                    if (male && Chance(40)) { Hat = "flatcap"; CapColor = FlatCaps[Next(FlatCaps.Length)]; }
                    EyeWear(30, 45, 0);
                    break;

                case Persona.IsInsani:
                    HairStyle = male ? Pick(new[] { "sidepart", "short", "buzz", "bald" }, new[] { 50, 30, 10, 10 })
                        : Pick(new[] { "bun", "long", "short" }, new[] { 40, 30, 30 });
                    Facial = male ? Pick(new[] { "none", "stubble", "beard" }, new[] { 60, 25, 15 }) : "none";
                    Outfit = Chance(80) ? "jacket" : "vest";
                    Cloth = Suits[Next(Suits.Length)];
                    Tie = male && Chance(85);
                    if (female) Earrings = Chance(70);
                    EyeWear(0, 30, 0);
                    break;

                case Persona.Sanatci:
                    HairStyle = male ? Pick(new[] { "curly", "messy", "long", "ponytail", "short" }, new[] { 25, 25, 20, 15, 15 })
                        : Pick(new[] { "wavy", "bun", "short", "curly", "afro" }, new[] { 25, 20, 20, 15, 20 });
                    Facial = male ? Pick(new[] { "goatee", "beard", "stubble", "none" }, new[] { 35, 25, 20, 20 }) : "none";
                    Outfit = Pick(new[] { "turtleneck", "shirt", "cardigan", "leather", "tshirt" }, new[] { 35, 20, 15, 15, 15 });
                    Cloth = Outfit == "leather" ? Leathers[Next(Leathers.Length)] : Arty[Next(Arty.Length)];
                    if (Chance(15)) Hair = Dyes[Next(Dyes.Length)];
                    if (Chance(45)) { Hat = "beret"; CapColor = Berets[Next(Berets.Length)]; }
                    Scarf = Outfit != "turtleneck" && Chance(35);
                    TieColor = Accents[Next(Accents.Length)];
                    EyeWear(35, 10, 0);
                    break;

                case Persona.Sporcu:
                    Young();
                    HairStyle = male ? Pick(new[] { "buzz", "short", "spiky", "curly", "afro" }, new[] { 35, 25, 15, 10, 15 })
                        : Pick(new[] { "ponytail", "bun", "short" }, new[] { 70, 20, 10 });
                    Facial = male ? Pick(new[] { "none", "stubble" }, new[] { 60, 40 }) : "none";
                    Outfit = Pick(new[] { "tracksuit", "tshirt", "polo" }, new[] { 55, 25, 20 });
                    Cloth = Sporty[Next(Sporty.Length)];
                    if (Chance(35)) Hat = "headband";
                    Glasses = false;
                    break;

                case Persona.Turist:
                    HairStyle = male ? Pick(new[] { "short", "bald", "curly", "messy" }, new[] { 35, 20, 20, 25 })
                        : Pick(new[] { "long", "ponytail", "wavy", "short" }, new[] { 30, 30, 25, 15 });
                    if (Chance(40)) Hair = Blonds[Next(Blonds.Length)];
                    Facial = male ? Pick(new[] { "none", "beard", "stubble" }, new[] { 50, 25, 25 }) : "none";
                    Outfit = Pick(new[] { "hawaii", "tshirt", "polo" }, new[] { 45, 30, 25 });
                    Cloth = Outfit == "hawaii" ? Hawaii[Next(Hawaii.Length)] : Sporty[Next(Sporty.Length)];
                    if (Chance(45)) { Hat = "sunhat"; CapColor = SunHats[Next(SunHats.Length)]; }
                    else if (male && Chance(25)) HairStyle = "cap";
                    Camera = Chance(60);
                    EyeWear(0, 10, 35);
                    break;

                case Persona.Esnaf:
                    HairStyle = male ? Pick(new[] { "short", "sidepart", "bald", "curly" }, new[] { 40, 25, 20, 15 })
                        : Pick(new[] { "bun", "short", "long" }, new[] { 40, 30, 30 });
                    Facial = male ? Pick(new[] { "mustache", "beard", "none" }, new[] { 70, 15, 15 }) : "none";
                    Outfit = female ? Pick(new[] { "cardigan", "blouse", "vest" }, new[] { 40, 40, 20 })
                        : Pick(new[] { "vest", "shirt", "sweater" }, new[] { 45, 30, 25 });
                    Cloth = Knits[Next(Knits.Length)];
                    if (male && Chance(30)) { Hat = "flatcap"; CapColor = FlatCaps[Next(FlatCaps.Length)]; }
                    if (female && Chance(25)) Headscarf();
                    EyeWear(0, 20, 0);
                    break;

                case Persona.Teyze:
                    Old(50);
                    HairStyle = Pick(new[] { "bun", "short", "curly" }, new[] { 40, 35, 25 });
                    Facial = "none";
                    Wrinkles = Chance(80);
                    Outfit = Chance(60) ? "cardigan" : "blouse";
                    Cloth = Knits[Next(Knits.Length)];
                    Necklace = Outfit == "blouse" && Chance(50);
                    Earrings = Chance(50);
                    if (Chance(65)) Headscarf();
                    EyeWear(15, 40, 0);
                    break;

                case Persona.Rockci:
                    Young();
                    HairStyle = male ? Pick(new[] { "long", "spiky", "buzz", "messy", "afro" }, new[] { 30, 25, 15, 20, 10 })
                        : Pick(new[] { "long", "wavy", "short", "spiky" }, new[] { 35, 25, 20, 20 });
                    if (Chance(40)) Hair = Dyes[Next(Dyes.Length)];
                    Facial = male ? Pick(new[] { "goatee", "stubble", "longbeard", "beard" }, new[] { 30, 30, 15, 25 }) : "none";
                    Outfit = Chance(50) ? "leather" : "tshirt";
                    Cloth = Outfit == "leather" ? Leathers[Next(Leathers.Length)] : 0x1E1E22;
                    Shirt = 0x2B2B33;
                    if (Outfit == "tshirt" && Chance(70)) Print = "bolt";
                    Piercing = Chance(60);
                    if (Chance(20)) { Hat = "beanie"; CapColor = 0x222222; }
                    EyeWear(0, 0, 20);
                    break;

                case Persona.Doktor:
                    HairStyle = male ? Pick(new[] { "short", "sidepart", "bald", "buzz" }, new[] { 35, 35, 15, 15 })
                        : Pick(new[] { "bun", "ponytail", "short" }, new[] { 45, 30, 25 });
                    Facial = male ? Pick(new[] { "none", "beard", "mustache", "stubble" }, new[] { 60, 20, 10, 10 }) : "none";
                    Outfit = Chance(75) ? "labcoat" : "jacket";
                    Cloth = Outfit == "labcoat" ? LabCoat : Suits[Next(Suits.Length)];
                    Tie = male && Chance(50);
                    Stethoscope = Outfit == "labcoat" && Chance(80);
                    EyeWear(10, 45, 0);
                    break;

                case Persona.Merakli:
                    if (Chance(35)) Hair = Grays[Next(Grays.Length)];
                    HairStyle = male ? Pick(new[] { "sidepart", "bald", "short", "curly" }, new[] { 40, 20, 25, 15 })
                        : Pick(new[] { "bun", "short", "long" }, new[] { 40, 30, 30 });
                    Facial = male ? Pick(new[] { "mustache", "beard", "goatee", "none" }, new[] { 35, 30, 15, 20 }) : "none";
                    Outfit = Pick(new[] { "vest", "jacket", "cardigan", "shirt" }, new[] { 30, 30, 20, 20 });
                    Cloth = Outfit == "jacket" ? Suits[Next(Suits.Length)] : Knits[Next(Knits.Length)];
                    Bowtie = Outfit != "cardigan" && Chance(35);
                    Tie = !Bowtie && male && (Outfit == "jacket" || Outfit == "vest") && Chance(50);
                    TieColor = Accents[Next(Accents.Length)];
                    EyeWear(45, 25, 0);
                    break;

                case Persona.Yazilimci:
                    Young();
                    HairStyle = male ? Pick(new[] { "messy", "short", "buzz", "curly", "ponytail" }, new[] { 30, 25, 20, 15, 10 })
                        : Pick(new[] { "ponytail", "long", "short", "bun" }, new[] { 35, 25, 25, 15 });
                    Facial = male ? Pick(new[] { "beard", "stubble", "none" }, new[] { 35, 30, 35 }) : "none";
                    Outfit = Pick(new[] { "hoodie", "tshirt", "polo" }, new[] { 45, 35, 20 });
                    Cloth = Sporty[Next(Sporty.Length)];
                    if (Outfit == "tshirt" && Chance(50)) Print = "code";
                    Headphones = Chance(50);
                    EyeWear(10, 50, 0);
                    break;
            }

            if (female && Outfit == "vest") Outfit = "cardigan";
            if (Hat != "none" && HairStyle == "cap") HairStyle = "short";
            if (HairStyle == "afro" && Hat != "headband") Hat = "none";
            if (Hat == "headband" || Hat == "beanie") CapColor = Chance(50) ? CapColor : Sporty[Next(Sporty.Length)];
        }

        private void Young()
        {
            if (Hair == Grays[0] || Hair == Grays[1]) Hair = Hairs[Next(Hairs.Length)];
            Wrinkles = false;
        }

        private void Old(int grayPercent)
        {
            if (Chance(grayPercent)) Hair = Grays[Next(Grays.Length)];
            Wrinkles = true;
            Freckles = false;
        }

        private void Headscarf()
        {
            Hat = "headscarf";
            HairStyle = "none";
            Earrings = false;
            CapColor = Scarves[Next(Scarves.Length)];
        }

        /// <summary>Yuvarlak gözlük, normal gözlük ve güneş gözlüğü olasılıkları (yüzde).</summary>
        private void EyeWear(int round, int normal, int sun)
        {
            Glasses = false;
            RoundGlasses = false;
            Sunglasses = false;
            int r = Next(100);
            if (r < round) RoundGlasses = true;
            else if (r < round + normal) Glasses = true;
            else if (r < round + normal + sun) Sunglasses = true;
        }

        private int Next(int n)
        {
            // xorshift32: hızlı ve her platformda aynı sonuç
            _state ^= _state << 13;
            _state ^= _state >> 17;
            _state ^= _state << 5;
            return (int)(_state % (uint)n);
        }

        private bool Chance(int percent) => Next(100) < percent;

        private string Pick(string[] options, int[] weights)
        {
            int total = 0;
            foreach (int w in weights) total += w;
            int r = Next(total);
            for (int i = 0; i < options.Length; i++)
            {
                if (r < weights[i]) return options[i];
                r -= weights[i];
            }
            return options[options.Length - 1];
        }

        /// <summary>Boya kanalının rengi (kanal numaraları Views.TintChannel ile aynı; 0 = boyasız).</summary>
        public uint ColorOf(int channel)
        {
            switch (channel)
            {
                case 1: return Skin;
                case 2: return Hair;
                case 3: return Cloth;
                case 4: return Shirt;
                case 5: return TieColor;
                case 6: return CapColor;
                default: return 0xFFFFFF;
            }
        }

        private static readonly HashSet<string> BackHair = new HashSet<string> { "long", "bun", "ponytail", "afro", "wavy" };

        /// <summary>Çizim katmanları, arkadan öne. ifade: bigsmile, happy, neutral, annoyed, angry.</summary>
        public List<string> Layers(string ex)
        {
            var a = new List<string>(32);
            if (BackHair.Contains(HairStyle))
            {
                a.Add("hairback_" + HairStyle);
                if (HairStyle == "bun") a.Add("hairback_bun_shine");
            }
            a.Add("body");
            if (Outfit == "hawaii") a.Add("hawaii_print");
            a.Add("neck");
            switch (Outfit)
            {
                case "jacket":
                case "labcoat":
                    a.Add("jacket_shirt");
                    if (Tie) a.Add("jacket_tie");
                    a.Add("jacket_collar");
                    a.Add(Outfit == "labcoat" ? "labcoat_lapels" : "jacket_lapels");
                    if (Outfit == "labcoat") a.Add("labcoat_pocket");
                    break;
                case "vest":
                    a.Add("vest_sleeves");
                    a.Add("jacket_shirt");
                    if (Tie) a.Add("jacket_tie");
                    a.Add("jacket_collar");
                    a.Add("vest_front");
                    break;
                case "shirt":
                case "hawaii":
                    a.Add("shirt_collar");
                    break;
                case "sweater":
                    a.Add("sweater_neck");
                    break;
                case "blouse":
                    a.Add("blouse_neck");
                    a.Add("blouse_trim");
                    if (Necklace) a.Add("necklace");
                    break;
                case "hoodie":
                    a.Add("hoodie_pocket");
                    a.Add("hoodie_hood");
                    a.Add("hoodie_strings");
                    break;
                case "tracksuit":
                    a.Add("tracksuit_stripes");
                    a.Add("tracksuit_collar");
                    break;
                case "leather":
                    a.Add("leather_inner");
                    if (Print != "none") a.Add("print_" + Print);
                    a.Add("leather_lapels");
                    a.Add("leather_shine");
                    break;
                case "turtleneck":
                    a.Add("turtleneck");
                    break;
                case "polo":
                    a.Add("polo_collar");
                    break;
                case "cardigan":
                    a.Add("cardigan_inner");
                    if (Necklace) a.Add("necklace");
                    a.Add("cardigan_trim");
                    break;
                default:
                    a.Add("tshirt_neck");
                    if (Print != "none") a.Add("print_" + Print);
                    break;
            }
            if (Bowtie) a.Add("bowtie");
            if (Scarf) a.Add("scarf");
            if (Stethoscope) a.Add("stethoscope");
            if (Headphones) a.Add("headphones");
            if (Camera) a.Add("camera");

            a.Add("ears");
            if (Earrings) a.Add("earrings");
            if (Piercing) a.Add("piercing");
            a.Add("head");
            if (Wrinkles) a.Add("wrinkles");
            if (Freckles) a.Add("freckles");
            if (ex == "happy" || ex == "bigsmile") a.Add("blush");
            // Gözler: göz kırpma için açık ve kapalı hâli birlikte eklenir (avatar biri görünür yapar).
            a.Add("eyes_open");
            a.Add("eyes_closed");
            if (ex == "annoyed") a.Add("lids_annoyed");
            if (ex == "angry") a.Add("lids_angry");
            a.Add("brows_" + ex);
            a.Add("nose");
            switch (Facial)
            {
                case "beard": a.Add("beard"); a.Add("mustache"); break;
                case "longbeard": a.Add("longbeard"); a.Add("mustache"); break;
                case "goatee": a.Add("goatee"); a.Add("mustache"); break;
                case "stubble": a.Add("stubble"); break;
                case "mustache": a.Add("mustache"); break;
            }
            a.Add("mouth_" + ex);
            if (HairStyle == "cap")
            {
                a.Add("hair_cap");
                a.Add("cap");
                a.Add("cap_shine");
            }
            else if (HairStyle != "none")
            {
                a.Add("hair_" + HairStyle);
                a.Add("hair_" + HairStyle + "_shine");
            }
            if (Hat != "none")
            {
                a.Add(Hat);
                if (Hat == "headscarf") a.Add("headscarf_dots");
                if (Hat == "sunhat") a.Add("sunhat_band");
            }
            if (Glasses) a.Add("glasses");
            if (RoundGlasses) a.Add("roundglasses");
            if (Sunglasses) a.Add("sunglasses");
            return a;
        }
    }
}
