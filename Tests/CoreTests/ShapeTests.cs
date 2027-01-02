using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using SaatOyunu.Core;

namespace SaatOyunu.Tests
{
    public static partial class Program
    {
        /// <summary>3D saat şekli: her model kurulabilmeli, ağlar tutarlı olmalı, kadran bilgisi her saat için üretilmiş olmalı.</summary>
        private static void TestWatchShapes()
        {
            Check(WatchFaces.Count == Catalog.Models.Count,
                "Her saatin 3D kadran bilgisi olmalı (node Tools/ArtGen/build.js): " + WatchFaces.Count + " / " + Catalog.Models.Count);
            Check(WatchShape.StyleLike("CRATİR", "Cartir", "CARTİR") == "Cratir", "Taklit yazısı kadran biçiminde: " + WatchShape.StyleLike("CRATİR", "Cartir", "CARTİR"));
            Check(WatchShape.StyleLike("DİZLE", "DIZEL", "DİZEL") == "DIZLE", "Taklit yazısı noktasız: " + WatchShape.StyleLike("DİZLE", "DIZEL", "DİZEL"));
            Check(WatchShape.StyleLike("ROLRE", "ROLER", "ROLER") == "ROLRE", "Taklit yazısı aynen");
            var roler = Catalog.Models.First(x => x.Id == "t4_roler_gmt");
            var fakeShape = WatchShape.Build(roler, 0, 3, "ROLRE", "RO19-123456", true);
            Check(fakeShape.Labels.Any(l => l.Kind == ShapeLabelKind.Brand && l.Text == "ROLRE"), "Taklit saatte kadranda hatalı marka yazısı görünmeli");
            Check(fakeShape.Labels.Any(l => l.Back && l.Text == "SN RO19-123456"), "Arka kapakta seri numarası");
            Check(fakeShape.Mechanical && fakeShape.Pivots.Any(p => p.Name == WatchShape.RotorPivot), "Otomatik saatin camından rotor görünmeli");
            var pil = WatchShape.Build(roler, 0, 3, null, "X", true, false);
            Check(!pil.Mechanical && pil.CaliberTexture == null && pil.Pivots.All(p => p.Name != WatchShape.RotorPivot),
                "Pilli taklidin arka kapağı kapalı olmalı");
            int[] defectSets = { 0, 1 | 2 | 4 | 8 };
            foreach (var m in Catalog.Models)
            {
                Check(WatchFaces.Get(m.Id) != null, m.Id + ": kadran bilgisi yok");
                var fit = StrapFit.For(m);
                Check(fit != null && fit.StrapId == m.Id && fit.Mm % 2 == 0 && fit.Mm >= 16 && fit.Mm <= 26, m.Id + ": kayış ölçüsü tutarsız");
                Check(fit != null && fit.PinLeft < fit.X0 && fit.PinRight > fit.X1 && fit.PinY > 90f && fit.PinY < 236f, m.Id + ": pim ucu kayışın yanında olmalı");
                Check(fit != null && fit.GapLeft < 200f && fit.GapRight > 200f && fit.GapRight - fit.GapLeft >= 60f, m.Id + ": kulp aralığı");
                foreach (int defects in defectSets)
                {
                    WatchShape s;
                    try
                    {
                        s = WatchShape.Build(m, defects, 7, null, "SN-1234", null);
                    }
                    catch (Exception e)
                    {
                        Check(false, m.Id + ": 3D şekil kurulamadı: " + e.Message);
                        continue;
                    }
                    CheckShape(m, s, defects);
                }
            }
        }

        private static void CheckShape(WatchModel m, WatchShape s, int defects)
        {
            string id = m.Id + "/" + defects;
            int tris = 0;
            bool ok = true;
            string why = "";
            foreach (var mesh in s.Meshes)
            {
                if (!s.Materials.ContainsKey(mesh.Material)) { ok = false; why = mesh.Name + " malzemesi yok: " + mesh.Material; break; }
                if (mesh.Normals.Count != mesh.Positions.Count || mesh.Uv.Count != mesh.Positions.Count * 2) { ok = false; why = mesh.Name + " köşe dizileri uyumsuz"; break; }
                if (mesh.Triangles.Count % 3 != 0) { ok = false; why = mesh.Name + " üçgen sayısı"; break; }
                foreach (int t in mesh.Triangles)
                    if (t < 0 || t >= mesh.Positions.Count) { ok = false; why = mesh.Name + " üçgen dizini dışarıda"; break; }
                foreach (var n in mesh.Normals)
                    if (Math.Abs(n.Length - 1f) > 0.02f) { ok = false; why = mesh.Name + " normal birim değil: " + n; break; }
                foreach (var p in mesh.Positions)
                    if (float.IsNaN(p.X + p.Y + p.Z) || Math.Abs(p.X) > 6f || Math.Abs(p.Y) > 6f || Math.Abs(p.Z) > 6f) { ok = false; why = mesh.Name + " köşe yeri hatalı: " + p; break; }
                foreach (float u in mesh.Uv)
                    if (float.IsNaN(u) || Math.Abs(u) > 400f) { ok = false; why = mesh.Name + " doku koordinatı hatalı"; break; }
                if (!string.IsNullOrEmpty(mesh.Pivot) && s.Pivots.All(p => p.Name != mesh.Pivot)) { ok = false; why = mesh.Name + " dönme noktası yok"; break; }
                if (!ok) break;
                tris += mesh.Triangles.Count / 3;
            }
            Check(ok, id + ": " + why);
            Check(tris > 500 && tris < 120_000, id + ": üçgen sayısı " + tris);
            Check(s.Extent > 1f && s.Extent < 6f, id + ": boyut " + s.Extent);
            if (!string.IsNullOrEmpty(m.Brand))
                Check(s.Labels.Any(l => l.Kind == ShapeLabelKind.Brand && !l.Back && !string.IsNullOrEmpty(l.Text)), id + ": kadranda marka yazısı yok");
            Check(s.Labels.Any(l => l.Back), id + ": arka kapakta yazı yok");
            // Ön yazılar kadranın/çerçevenin üstünde, camın altında; arka yazılar kapağın altında.
            foreach (var l in s.Labels)
            {
                if (l.Back) Check(l.Position.Y < -0.26f, id + ": arka yazı kapağın dışında değil");
                else Check(l.Position.Y >= s.DialY && l.Position.Y < s.CrystalY + 0.06f, id + ": " + l.Kind + " yazısı yüksekliği " + l.Position.Y);
            }
            bool digital = m.Style.Digital;
            // Arka cam yalnızca otomatik saatte; pillinin, dijitalin ve dalgıcın kapağı kapalı
            bool glass = Fakes.IsAutomatic(m) && !Trends.Matches(m, WatchCategory.Dalgic);
            Check(glass == (s.CaliberTexture != null), id + ": cam arka kapak");
            Check((glass && !Fakes.IsHandWound(m)) == s.Pivots.Any(p => p.Name == WatchShape.RotorPivot), id + ": rotor yalnızca camlı kapakta, kurmalıda yok");
            foreach (var l in s.Labels.Where(x => x.Back)) Check(l.Glyphs != null && l.Glyphs.Count > 0, id + ": arka halka yazısı");
            // Akrep: dijitalde yok; saati küçük bir yan kadranda gösteren Opera'da o kadranın üstünde döner
            var face = WatchFaces.Get(m.Id);
            bool hasHands = !digital && (face == null || face.Hands || m.Id == WatchShow.Opera);
            Check(hasHands == s.Pivots.Any(p => p.Name == WatchShape.HourPivot), id + ": akrep");
            Check(!digital || s.Labels.Any(l => l.Kind == ShapeLabelKind.Lcd), id + ": dijital ekran yazısı");
        }

        /// <summary>
        /// 3D şekli JSON olarak verir (önizleme için):
        ///   dotnet run --project Tests/CoreTests -- shape3d [modelId ...] [--defects N] [--poses 0,1.5,-1] [--piece 1]
        /// poses: ultra lüks gösterinin bu saniyelerdeki duruşu (eksi: sondan).
        /// </summary>
        private static string ShapeJson(IEnumerable<string> ids, int defects, float[] times = null, int piece = 0)
        {
            var ci = CultureInfo.InvariantCulture;
            string F(float v) => Math.Round(v, 4).ToString("0.####", ci);
            string S(string t) => "\"" + (t ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
            string A(Vec3 v) => "[" + F(v.X) + "," + F(v.Y) + "," + F(v.Z) + "]";
            string H(uint c) => "\"#" + c.ToString("X6", ci) + "\"";
            var sb = new StringBuilder();
            sb.Append('[');
            bool firstModel = true;
            foreach (var id in ids)
            {
                var m = Catalog.Models.FirstOrDefault(x => x.Id == id);
                if (m == null) continue;
                var s = WatchShape.Build(m, defects, 7, null, "19-204815", null);
                if (!firstModel) sb.Append(',');
                firstModel = false;
                sb.Append("{\"id\":").Append(S(m.Id)).Append(",\"name\":").Append(S(m.Brand + " " + m.Name));
                sb.Append(",\"face\":").Append(S(s.FaceTexture)).Append(",\"hands\":").Append(S(s.HandsTexture)).Append(",\"strap\":").Append(S(s.StrapTexture))
                    .Append(",\"marks\":").Append(S(s.MarksTexture)).Append(",\"show\":").Append(S(s.ShowTexture)).Append(",\"caliber\":").Append(S(s.CaliberTexture));
                sb.Append(",\"extent\":").Append(F(s.Extent)).Append(",\"crystalY\":").Append(F(s.CrystalY));
                sb.Append(",\"materials\":{");
                bool first = true;
                foreach (var kv in s.Materials)
                {
                    var mm = kv.Value;
                    if (!first) sb.Append(',');
                    first = false;
                    sb.Append(S(kv.Key)).Append(":{\"color\":").Append(H(mm.Color)).Append(",\"alpha\":").Append(F(mm.Alpha))
                        .Append(",\"metallic\":").Append(F(mm.Metallic)).Append(",\"smoothness\":").Append(F(mm.Smoothness))
                        .Append(",\"texture\":").Append(S(mm.Texture.ToString())).Append(",\"blend\":").Append(S(mm.Blend.ToString())).Append('}');
                }
                sb.Append("},\"pivots\":{");
                first = true;
                foreach (var p in s.Pivots)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    sb.Append(S(p.Name)).Append(":{\"p\":").Append(A(p.Position)).Append(",\"parent\":").Append(S(p.Parent)).Append(",\"scale\":").Append(A(p.Scale))
                        .Append(",\"light\":").Append(p.Light ? "true" : "false").Append(",\"color\":").Append(H(p.Color)).Append('}');
                }
                sb.Append("},\"meshes\":[");
                first = true;
                foreach (var mesh in s.Meshes)
                {
                    if (mesh.Triangles.Count == 0) continue;
                    if (!first) sb.Append(',');
                    first = false;
                    sb.Append("{\"name\":").Append(S(mesh.Name)).Append(",\"material\":").Append(S(mesh.Material)).Append(",\"pivot\":").Append(S(mesh.Pivot))
                        .Append(",\"shadow\":").Append(mesh.CastShadows ? "true" : "false");
                    sb.Append(",\"p\":[").Append(string.Join(",", mesh.Positions.Select(v => F(v.X) + "," + F(v.Y) + "," + F(v.Z)))).Append(']');
                    sb.Append(",\"n\":[").Append(string.Join(",", mesh.Normals.Select(v => F(v.X) + "," + F(v.Y) + "," + F(v.Z)))).Append(']');
                    sb.Append(",\"uv\":[").Append(string.Join(",", mesh.Uv.Select(F))).Append(']');
                    sb.Append(",\"t\":[").Append(string.Join(",", mesh.Triangles)).Append("]}");
                }
                sb.Append("],\"labels\":[");
                first = true;
                foreach (var l in s.Labels)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    sb.Append("{\"kind\":").Append(S(l.Kind.ToString())).Append(",\"text\":").Append(S(l.Text)).Append(",\"pos\":[")
                        .Append(F(l.Position.X)).Append(',').Append(F(l.Position.Y)).Append(',').Append(F(l.Position.Z)).Append("],\"height\":").Append(F(l.Height))
                        .Append(",\"color\":").Append(H(l.Color)).Append(",\"bold\":").Append(l.Bold ? "true" : "false").Append(",\"italic\":").Append(l.Italic ? "true" : "false")
                        .Append(",\"back\":").Append(l.Back ? "true" : "false").Append(",\"pivot\":").Append(S(l.Pivot));
                    if (l.Glyphs != null)
                        sb.Append(",\"glyphs\":[").Append(string.Join(",", l.Glyphs.Select(g => "[" + S(g.Text) + "," + F(g.Position.X) + "," + F(g.Position.Y) + "," + F(g.Position.Z) + "," + F(g.Deg) + "]"))).Append(']');
                    sb.Append('}');
                }
                sb.Append(']');
                var show = WatchShow.For(m);
                if (show != null)
                {
                    for (int i = 0; i <= piece; i++) show.Begin(5);
                    sb.Append(",\"sound\":").Append(S(show.Sound)).Append(",\"length\":").Append(F(show.Length)).Append(",\"dist\":").Append(F(show.Distance)).Append(",\"title\":").Append(S(show.Title));
                }
                if (show != null && times != null)
                {
                    sb.Append(",\"poses\":[");
                    first = true;
                    foreach (float time in times)
                    {
                        var pose = show.At(time < 0f ? show.Length + time : time);
                        if (!first) sb.Append(',');
                        first = false;
                        sb.Append("{\"light\":").Append(F(pose.Light)).Append(",\"halo\":").Append(H(pose.Halo)).Append(",\"power\":").Append(F(pose.HaloPower)).Append(",\"hour\":").Append(F(pose.HourTurn))
                            .Append(",\"minute\":").Append(F(pose.MinuteTurn)).Append(",\"shake\":[").Append(F(pose.ShakeX)).Append(',').Append(F(pose.ShakeZ)).Append("],\"pulse\":").Append(F(pose.Pulse))
                            .Append(",\"caption\":").Append(S(pose.Caption)).Append(",\"moves\":{");
                        sb.Append(string.Join(",", pose.Moves.Select(k => S(k.Key) + ":[" + A(k.Value.Offset) + "," + A(k.Value.Scale) + "," + F(k.Value.Yaw) + "," + F(k.Value.Pitch) + "," + F(k.Value.Roll) + ","
                            + F(k.Value.Glow) + "," + (k.Value.Color == 0 ? "null" : H(k.Value.Color)) + "]"))).Append("}}");
                    }
                    sb.Append(']');
                }
                sb.Append('}');
            }
            sb.Append(']');
            return sb.ToString();
        }
    }
}
