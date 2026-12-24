using System;

namespace SaatOyunu.Core
{
    /// <summary>
    /// "Hangi Marka?": sehpadaki saat önce karartı, sonra kadranındaki marka yazısı bantlı, en son modelinin adıyla görünür.
    /// Konuklar cevabını yazınca tahtalarında "YAZDI" çıkar; doğrusu açılınca bant uçar.
    /// </summary>
    public sealed class MiniBrand : MiniStudio
    {
        private BrandRound _round;
        private BrandTurn _turn;
        private int _stage;
        private float _open = 9f;    // aşama açılalı geçen süre
        private float _off = -1f;    // bandın sökülüşü

        public MiniBrand(ShowGuest[] guests, int seed) : base(guests, seed)
        {
        }

        public void SetRound(BrandRound round, int index, int stage, int[] points, bool animate)
        {
            Bring(round.Model, index, points, animate);
            _round = round;
            _turn = null;
            _stage = stage;
            _open = 9f;
            _off = -1f;
        }

        /// <summary>Bir sonraki aşama açılır.</summary>
        public void Open(int stage)
        {
            _stage = stage;
            _open = 0f;
            Play(MiniSfx.Whoosh, 1.2f, 0.7f);
            string wrote = null;
            for (int i = 0; i < 2; i++) if (_round.Stages[i] == stage) wrote = wrote == null ? Names[i + 1] : "İkisi de";
            Say(wrote != null ? wrote + " yazdı bile!" : stage == 1 ? "İşte kadranı! Markası bantlı." : "Son ipucu: modelin adı!");
        }

        public void Reveal(BrandTurn turn)
        {
            _turn = turn;
            Close();
        }

        // ------------------------------------------------------------------
        //  Stüdyo

        protected override string Title => "HANGİ MARKA?";
        protected override bool Good(int who) => _turn.Right[who];
        protected override int Gain(int who) => _turn.Points[who];
        protected override string Badge(int who) => _turn.Points[who] > 0 ? "+" + _turn.Points[who] + " puan" : null;

        protected override string Verdict()
        {
            int n = (Good(0) ? 1 : 0) + (Good(1) ? 1 : 0) + (Good(2) ? 1 : 0);
            if (n == 0) return "Kimse bilemedi! Olur böyle.";
            if (Good(0)) return _turn.Stages[0] == 0 ? "Karartıdan bildin, inanılmaz!" : n == 1 ? "Yalnız sen bildin!" : "Doğru bildin, tebrikler!";
            return n == 2 ? "İkisi de bildi, bu tur onların!" : Names[Good(1) ? 1 : 2] + " bildi!";
        }

        protected override string Board(out uint color)
        {
            color = C(0xF4C04C);
            if (_round == null) return "? ? ?";
            if (_turn == null || Rev < 1.3f)
            {
                if (_stage < 2) return "? ? ?";
                color = C(0xFFFFFF);
                return "\u201C" + _round.Model.Name + "\u201D";
            }
            if (Rev < 2.55f) return Shout(_round.Choices[(int)(Rev * 14f) % _round.Choices.Length]);
            color = C(0x7CE09D);
            return Shout(_turn.Brand);
        }

        private static string Shout(string s) => Crafting.UpperTr(s);

        protected override string Desk(int who, bool open, out uint color)
        {
            color = C(0x7F8AC8);
            if (_round == null) return "?";
            if (_turn != null && open)
            {
                color = C(!Shown ? 0xFFFFFF : _turn.Right[who] ? 0x7CE09D : 0xFF8E84);
                return Shout(_turn.Picks[who]);
            }
            if (who == 0) return "?";
            if (_turn != null || _round.Stages[who - 1] <= _stage && _open > 0.35f)
            {
                color = C(0xF4C04C);
                return "YAZDI";
            }
            return new string('.', 1 + (int)(Clock * 2.5f + who) % 3);
        }

        protected override void Tick(float dt)
        {
            base.Tick(dt);
            _open += dt;
            if (_turn == null || Rev < 2.55f) return;
            if (_off < 0f)
            {
                _off = 0f;
                Play(MiniSfx.Whoosh, 0.9f, 0.7f);
            }
            _off += dt;
        }

        /// <summary>Saat: karartı aşamasında kapkara, sonra kadranı bantlı, cevapta açık.</summary>
        protected override void Exhibit(float x, float y, float w, float rot)
        {
            float dark = _off >= 0f ? 0f : _stage == 0 ? 1f : 1f - Smooth(_open / 0.5f);
            if (dark < 1f) Watch.Full(D, x, y, w, rot);
            if (dark < 1f) Tape(x, y, w, rot);
            if (dark > 0.01f)
            {
                Watch.Shade(D, x, y, w, rot, 0x070C1CFF, dark);
                D.Text("?", x, y, (int)(w * 0.42f), C(0x5AC8E8, dark * (0.75f + 0.2f * MathF.Sin(Clock * 3f))), 0, false);
            }
        }

        private void Tape(float x, float y, float w, float rot)
        {
            var label = WatchFaces.Get(_round.Model.Id)?.Brand;
            if (label == null || _off > 0.8f) return;
            float u = w / 400f, fly = _off < 0f ? 0f : _off;
            float bw = MathF.Max(74f, label.Text.Length * label.Size * 0.82f + 30f) * u, bh = MathF.Max(30f, label.Size * 1.75f) * u;
            D.Save();
            D.Translate(x, y);
            D.Rotate(rot);
            D.Translate((label.X - WatchFace.CenterX) * u + fly * 190f, (label.Y - label.Size * 0.36f - WatchFace.CenterY) * u - fly * 260f + fly * fly * 300f);
            D.Rotate(-0.05f + fly * 3.2f);
            D.Alpha *= Clamp01(1.6f - fly * 2f);
            D.Box(-bw / 2f + 1.5f, -bh / 2f + 2.5f, bw, bh, 2f, C(0x000000, 0.35f));
            D.Rect(-bw / 2f, -bh / 2f, bw, bh, C(0xF4C04C), C(0xE0A62E));
            for (float q = -bw / 2f + bh * 0.2f; q < bw / 2f - bh * 0.7f; q += bh * 0.9f)
                D.Poly(C(0x23252B, 0.85f), q, bh / 2f, q + bh * 0.4f, bh / 2f, q + bh * 0.8f, -bh / 2f, q + bh * 0.4f, -bh / 2f);
            D.Restore();
        }

        // ------------------------------------------------------------------
        //  Aşamalar: 3, 2, 1 puan

        protected override void Strip()
        {
            float w = 312f, h = 104f, y = Lane - h / 2f + 4f;
            for (int i = 0; i < BrandShow.Stages; i++)
            {
                float x = (i - 1) * 332f;
                bool now = i == _stage, past = i < _stage;
                float a = past ? 0.4f : 1f;
                if (now && Active) D.Glow(x, y + h / 2f, 60f, 190f, C(0xF4C04C, 0.22f + 0.08f * MathF.Sin(Clock * 4f)));
                D.Box(x - w / 2f, y, w, h, 18f, C(now ? 0xF4C04C : 0x3A4A78, a));
                D.Box(x - w / 2f + 5f, y + 5f, w - 10f, h - 10f, 14f, C(now ? 0x5A3A10 : 0x18264C, a));
                Sign(i, x - w / 2f + 56f, y + h / 2f, a);
                D.Text(BrandShow.StageNames[i], x - w / 2f + 102f, y + 34f, 28, C(now ? 0xFFF1C4 : 0xB9C6E8, a), -1, false, w - 116f);
                D.Text(BrandShow.PointsAt(Index, i) + " puan", x - w / 2f + 102f, y + 70f, 33, C(now ? 0xF4C04C : 0xFFFFFF, a), -1, false, w - 116f);
            }
        }

        private void Sign(int stage, float x, float y, float a)
        {
            D.Box(x - 13f, y - 38f, 26f, 76f, 6f, C(stage == 0 ? 0x05080F : 0x8A5A34, a));
            D.Disc(x, y, 27f, C(stage == 0 ? 0x05080F : 0xC9A23B, a));
            if (stage == 0)
            {
                D.Text("?", x, y, 30, C(0x5AC8E8, a), 0, false);
                return;
            }
            D.Disc(x, y, 21f, C(0xFFFDF4, a));
            D.Zig(3f, C(0x2A1D15, a), x, y, x, y - 13f);
            D.Zig(3f, C(0x2A1D15, a), x, y, x + 9f, y + 4f);
            if (stage == 1) D.Rect(x - 15f, y - 15f, 30f, 11f, C(0xF4C04C, a));
            else
            {
                D.Box(x - 28f, y + 14f, 56f, 22f, 6f, C(0xFFFFFF, a));
                D.Text("ad", x, y + 25f, 18, C(0x23252B, a), 0, false);
            }
        }
    }
}
