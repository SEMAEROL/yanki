using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace Yanki.EditorTools
{
    /// <summary>
    /// Ninenin haritasını köyün kendi verisinden çizer: arazi yüksekliği, sokaklar, evler, duvarlar, ağaçlar.
    /// Köyde bir şeyin yeri değişirse harita da değişir. İki resim çıkar: bu gece (mürekkep) ve 1971 (sulu boya).
    /// </summary>
    public static class MapGen
    {
        /// <summary>Kâğıdın kapladığı alan (x, z), metre.</summary>
        public static readonly Rect Area = new(-72, -114, 144, 236);
        const int Px = 8;                               // metre başına nokta
        static int W => (int)Area.width * Px;
        static int H => (int)Area.height * Px;

        static readonly Color Ink = new(0.17f, 0.11f, 0.07f), Pencil = new(0.72f, 0.13f, 0.08f);
        static Color[] sheet;
        static bool past;

        public static Material Build()
        {
            const string mat = Mats.Art + "Ui/Harita.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(mat);
            if (!m) { m = new Material(Shader.Find("Yanki/Harita")); AssetDatabase.CreateAsset(m, mat); }
            m.SetTexture("_MainTex", Draw("harita_simdi", false));
            m.SetTexture("_PastTex", Draw("harita_1971", true));
            m.SetVector("_Area", new Vector4(Area.x, Area.y, Area.width, Area.height));
            EditorUtility.SetDirty(m);
            return m;
        }

        static Texture2D Draw(string name, bool inPast)
        {
            past = inPast; sheet = new Color[W * H];
            Paper(); Land(); Water(); Streets(); Trees(); Walls(); Houses(); Tower(); Frame();
            if (!past) Notes();
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false); t.SetPixels(sheet);
            string p = Mats.Art + "Ui/" + name + ".png"; File.WriteAllBytes(p, t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(p);
            var ti = (TextureImporter)AssetImporter.GetAtPath(p);
            ti.npotScale = TextureImporterNPOTScale.None; ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = true; ti.streamingMipmaps = false; ti.alphaIsTransparency = true; ti.maxTextureSize = 2048; ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }

        // ------------------------------------------------------------------ fırça

        static float N(float x, float z, float f, float seed) => Mathf.PerlinNoise(x * f + seed + 300f, z * f + seed * 1.3f + 300f);
        static Vector2 V(float x, float z) => new(x, z);
        /// <summary>El titremesi: çizilen her şey aynı alanla hafifçe eğrilir.</summary>
        static Vector2 Hand(Vector2 p) => p + new Vector2(N(p.x, p.y, 0.35f, 5) - 0.5f, N(p.x, p.y, 0.35f, 9) - 0.5f) * 0.9f + new Vector2(N(p.x, p.y, 1.6f, 15) - 0.5f, N(p.x, p.y, 1.6f, 19) - 0.5f) * 0.22f;

        /// <summary>Boya kâğıdın üstüne binmez, onu koyulaştırır; doku alttan görünür.</summary>
        static void Stain(int i, Color c, float k)
        {
            if (k <= 0f) return;
            var b = sheet[i]; k = Mathf.Clamp01(k) * c.a;
            sheet[i] = new Color(b.r * Mathf.Lerp(1, c.r, k), b.g * Mathf.Lerp(1, c.g, k), b.b * Mathf.Lerp(1, c.b, k), b.a);
        }

        static void Each(float x0, float z0, float x1, float z1, Action<int, Vector2> paint)
        {
            int a = Mathf.Max(0, (int)((x0 - Area.xMin) * Px)), b = Mathf.Min(W - 1, (int)((x1 - Area.xMin) * Px)), c = Mathf.Max(0, (int)((z0 - Area.yMin) * Px)), d = Mathf.Min(H - 1, (int)((z1 - Area.yMin) * Px));
            Parallel.For(c, d + 1, j => { for (int i = a; i <= b; i++) paint(j * W + i, V(Area.xMin + (i + 0.5f) / Px, Area.yMin + (j + 0.5f) / Px)); });      // her satır ayrı çekirdekte
        }

        static void Bounds(Vector2[] pts, float pad, Action<int, Vector2> paint)
        {
            Vector2 a = pts[0], b = pts[0]; foreach (var p in pts) { a = Vector2.Min(a, p); b = Vector2.Max(b, p); }
            Each(a.x - pad, a.y - pad, b.x + pad, b.y + pad, paint);
        }

        static float ToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-5f, ab.sqrMagnitude)); return Vector2.Distance(p, a + ab * t);
        }

        static float ToLine(Vector2 p, Vector2[] pts, bool closed = false)
        {
            float d = float.MaxValue; for (int i = 1; i < pts.Length; i++) d = Mathf.Min(d, ToSegment(p, pts[i - 1], pts[i]));
            return closed ? Mathf.Min(d, ToSegment(p, pts[^1], pts[0])) : d;
        }

        /// <summary>Çokgene işaretli uzaklık; içerisi negatif.</summary>
        static float ToPoly(Vector2 p, Vector2[] v)
        {
            bool inside = false;
            for (int i = 0, j = v.Length - 1; i < v.Length; j = i++) if (v[i].y > p.y != v[j].y > p.y && p.x < (v[j].x - v[i].x) * (p.y - v[i].y) / (v[j].y - v[i].y) + v[i].x) inside = !inside;
            return ToLine(p, v, true) * (inside ? -1 : 1);
        }

        static float Cover(float d) => Mathf.Clamp01(0.5f - d * Px);

        static void Pen(Color c, float width, bool closed, params Vector2[] pts) => Bounds(pts, width + 1.5f, (i, p) =>
        {
            float w = width * (0.7f + 0.6f * N(p.x, p.y, 0.8f, 23));                              // kalem bastıkça kalınlaşır
            Stain(i, c, Cover(ToLine(Hand(p), pts, closed) - w * 0.5f) * (0.8f + 0.2f * N(p.x, p.y, 5, 27)));
        });

        static void Dashes(Color c, float width, float dash, params Vector2[] pts)
        {
            float gone = 0f;
            for (int i = 1; i < pts.Length; i++)
            {
                float len = Vector2.Distance(pts[i - 1], pts[i]); Vector2 dir = (pts[i] - pts[i - 1]) / len;
                for (float s = -(gone % (dash * 2)); s < len; s += dash * 2) { float a = Mathf.Max(0, s), b = Mathf.Min(len, s + dash); if (b > a) Pen(c, width, false, pts[i - 1] + dir * a, pts[i - 1] + dir * b); }
                gone += len;
            }
        }

        /// <summary>Sulu boya: ortası açık, kenarında boya birikir.</summary>
        static void Wash(Color c, params Vector2[] poly) => Bounds(poly, 1.5f, (i, p) =>
        {
            float d = ToPoly(Hand(p), poly);
            Stain(i, c, Cover(d) * (0.62f + 0.3f * N(p.x, p.y, 0.5f, 31) + 0.3f * Mathf.Exp(d * 2.6f)));
        });

        static void Hatch(Color c, float gap, float width, float angle, params Vector2[] poly)
        {
            float ca = Mathf.Cos(angle * Mathf.Deg2Rad), sa = Mathf.Sin(angle * Mathf.Deg2Rad);
            Bounds(poly, 1f, (i, p) =>
            {
                var q = Hand(p); if (ToPoly(q, poly) > -0.1f) return;
                float s = q.x * ca + q.y * sa; Stain(i, c, Cover(Mathf.Abs(Mathf.Repeat(s, gap) - gap * 0.5f) - width * 0.5f) * 0.8f);
            });
        }

        static Vector2[] Box(float x, float z, float w, float d, float yaw = 0)
        {
            Vector2 P(float a, float b) { var v = Quaternion.Euler(0, yaw, 0) * new Vector3(a, 0, b); return V(x + v.x, z + v.z); }
            return new[] { P(-w / 2, -d / 2), P(w / 2, -d / 2), P(w / 2, d / 2), P(-w / 2, d / 2) };
        }

        static Vector2[] Round(float x, float z, float r, int n = 20)
        {
            var v = new Vector2[n]; for (int i = 0; i < n; i++) v[i] = V(x + r * Mathf.Cos(i * Mathf.PI * 2 / n), z + r * Mathf.Sin(i * Mathf.PI * 2 / n)); return v;
        }

        // ------------------------------------------------------------------ kâğıt ve arazi

        static void Paper() => Each(Area.xMin, Area.yMin, Area.xMax, Area.yMax, (i, p) =>
        {
            float grain = 0.93f + 0.07f * N(p.x, p.y, 6f, 41) + 0.05f * N(p.x, p.y, 0.09f, 43), age = N(p.x, p.y, 0.035f, 47) * 0.6f + N(p.x, p.y, 0.13f, 49) * 0.4f;
            var c = Color.Lerp(new Color(0.93f, 0.87f, 0.73f), new Color(0.80f, 0.69f, 0.51f), Mathf.Clamp01(age * 1.5f - 0.35f)) * grain;
            float edge = Mathf.Min(Mathf.Min(p.x - Area.xMin, Area.xMax - p.x), Mathf.Min(p.y - Area.yMin, Area.yMax - p.y));
            c *= Mathf.Lerp(0.72f, 1f, Mathf.Clamp01(edge / 7f + 0.25f * N(p.x, p.y, 0.3f, 53)));
            // Yıllardır aynı yerden katlanmış
            foreach (float fold in new[] { Area.yMin + Area.height / 3, Area.yMin + Area.height * 2 / 3 }) c *= Fold(p.y - fold);
            c *= Fold(p.x - Area.center.x - 24f); c *= Fold(p.x - Area.center.x + 24f);
            c.a = Mathf.Clamp01((edge - 0.5f - 1.3f * N(p.x, p.y, 0.55f, 57) - 0.5f * N(p.x, p.y, 2.2f, 59)) * Px);
            sheet[i] = c;
        });

        static float Fold(float d) => 1f - 0.13f * Mathf.Exp(-d * d * 6f) + 0.07f * Mathf.Exp(-(d - 0.6f) * (d - 0.6f) * 5f);

        static void Land()
        {
            // Yükseklik yarım metrede bir ölçülür, arası düzgün doldurulur.
            int gw = (int)Area.width * 2 + 2, gh = (int)Area.height * 2 + 2; var g = new float[gw * gh];
            for (int j = 0; j < gh; j++) for (int i = 0; i < gw; i++) g[j * gw + i] = TerrainGen.Height(Area.xMin + i * 0.5f, Area.yMin + j * 0.5f);
            float Y(Vector2 p)
            {
                float u = Mathf.Clamp((p.x - Area.xMin) * 2, 0, gw - 1.01f), v = Mathf.Clamp((p.y - Area.yMin) * 2, 0, gh - 1.01f); int i = (int)u, j = (int)v; u -= i; v -= j;
                return Mathf.Lerp(Mathf.Lerp(g[j * gw + i], g[j * gw + i + 1], u), Mathf.Lerp(g[(j + 1) * gw + i], g[(j + 1) * gw + i + 1], u), v);
            }
            Color meadow = new(0.60f, 0.74f, 0.40f), field = new(0.86f, 0.76f, 0.38f), rock = new(0.62f, 0.50f, 0.38f), mud = new(0.74f, 0.66f, 0.56f);
            Each(Area.xMin, Area.yMin, Area.xMax, Area.yMax, (i, p) =>
            {
                float y = Y(p), dx = Y(p + V(0.8f, 0)) - Y(p - V(0.8f, 0)), dz = Y(p + V(0, 0.8f)) - Y(p - V(0, 0.8f)), slope = Mathf.Sqrt(dx * dx + dz * dz) / 1.6f;
                float hill = Mathf.Clamp01((Mathf.Abs(p.x) - 58f) / 6f + (p.y > 112f ? (p.y - 112f) / 5f : 0f)), light = (dx - dz) / (1.6f * (1f + slope));   // ışık sol üstten gelir
                if (past)
                {
                    float patch = N(p.x, p.y, 0.05f, 61);
                    Stain(i, Color.Lerp(meadow, field, Mathf.Clamp01(patch * 3f - 1.4f)), (0.75f + 0.25f * N(p.x, p.y, 0.6f, 63)) * (1f - hill));
                    Stain(i, rock, hill * 0.6f);
                }
                else
                {
                    Stain(i, mud, 0.55f * Mathf.Clamp01(1.3f - y * 0.4f) * (1f - hill));
                    if (y < 0.5f) Stain(i, Ink, 0.35f * Cover(Mathf.Abs(N(p.x, p.y, 0.55f, 67) - 0.5f) * 1.6f - 0.03f) * Mathf.Clamp01(0.6f - y) * (1f - hill));   // çatlamış çamur
                    Stain(i, rock, hill * 0.35f);
                }
                Stain(i, Ink, Mathf.Clamp01(light * 0.9f) * 0.5f * Mathf.Clamp01(slope * 2.5f));
                // Eş yükselti çizgileri: üç metrede bir
                float level = y / 3f, line = Mathf.Abs(level - Mathf.Round(level)) * 3f / Mathf.Max(0.05f, slope);
                Stain(i, Ink, Cover(line - 0.09f) * 0.42f * Mathf.Clamp01(slope * 3f));
            });
        }

        static void Water()
        {
            Color blue = past ? new Color(0.50f, 0.74f, 0.86f) : new Color(0.62f, 0.72f, 0.75f);
            // Göl: kıyıdan uzaklaştıkça seyrelen su çizgileri
            Each(Area.xMin, Area.yMin, Area.xMax, -78f, (i, p) =>
            {
                var q = Hand(p); float depth = TerrainGen.LakeLevel - TerrainGen.Height(q.x, q.y); if (depth < -0.05f) return;
                Bare(i, Cover(-depth)); Stain(i, blue, Mathf.Clamp01(0.7f + 0.5f * Mathf.Exp(-depth * 4f)));
                float s = Mathf.Sqrt(Mathf.Max(0f, depth)) * 3.4f; Stain(i, Ink, Cover((Mathf.Abs(s - Mathf.Round(s)) - 0.055f) * 0.8f) * 0.55f * Mathf.Exp(-depth * 0.35f));
            });
            // Dere
            var mid = new List<Vector2>(); for (float x = -70; x <= 70; x += 2) mid.Add(V(x, TerrainGen.StreamZ(x))); var line = mid.ToArray();
            Each(-70, -40, 70, -24, (i, p) =>
            {
                if (Mathf.Abs(p.x) < 1.75f && (past || Mathf.Abs(p.y + 32f) > Landmarks.GapHalf)) return;      // köprünün altı
                float d = ToLine(Hand(p), line) - 3.1f; Bare(i, Cover(d)); Stain(i, blue, Cover(d) * (0.8f + 0.5f * Mathf.Exp(d * 1.8f))); Stain(i, Ink, Cover(Mathf.Abs(d) - 0.1f) * 0.8f);
                Stain(i, Ink, Cover(Mathf.Abs(d + 2.2f) - 0.05f) * 0.6f * Mathf.Round(N(p.x, p.y * 0.2f, 0.4f, 71)));
            });
        }

        static void Streets()
        {
            Each(-62, -24, 62, 100, (i, p) =>
            {
                var q = Hand(p); float d = Vector2.Distance(q, V(0, 5)) - 12.5f; foreach (var (l, w) in TerrainGen.Streets) d = Mathf.Min(d, ToLine(q, l) - w * 0.5f);
                if (d > 1f) return;
                if (past) { var b = sheet[i]; float k = Cover(d) * 0.8f; sheet[i] = Color.Lerp(b, new Color(0.93f, 0.86f, 0.70f, b.a), k); } else Stain(i, new Color(0.80f, 0.74f, 0.66f), Cover(d) * 0.6f);
                Stain(i, Ink, Cover(Mathf.Abs(d) - 0.09f) * (past ? 0.8f : 0.65f * Mathf.Clamp01(N(p.x, p.y, 0.5f, 73) * 4f - 1f)));
                float stone = Mathf.Max(Mathf.Abs(Mathf.Repeat(q.x, 1.5f) - 0.75f), Mathf.Abs(Mathf.Repeat(q.y + Mathf.Floor(q.x / 1.5f) * 0.7f, 1.5f) - 0.75f)); if (d < -0.3f) Stain(i, Ink, Cover(0.69f - stone) * 0.22f);
            });
        }

        static void Trees()
        {
            foreach (var t in LevelWorld.Trees) Tree(t, 2.1f); Tree(V(0.6f, 6.4f), 4.4f);
        }

        static void Tree(Vector2 at, float r)
        {
            if (past)
            {
                var c = new List<Vector2>(); for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12, k = r * (0.86f + 0.16f * Mathf.Abs(Mathf.Sin(a * 3.5f + at.x))); c.Add(at + V(Mathf.Cos(a), Mathf.Sin(a)) * k); }
                Wash(new Color(0.36f, 0.56f, 0.24f), c.ToArray()); Pen(Ink, 0.16f, true, c.ToArray()); Pen(Ink, 0.13f, false, at + V(-r * 0.35f, -r * 0.1f), at + V(0, -r * 0.35f), at + V(r * 0.4f, -r * 0.15f));
            }
            else for (int i = 0; i < 6; i++)                        // yapraksız: yalnız dallar
            {
                float a = i * 1.05f + at.x; Vector2 d = V(Mathf.Cos(a), Mathf.Sin(a)) * r * 0.85f, s = V(-d.y, d.x) * 0.3f;
                Pen(Ink, 0.17f, false, at, at + d); Pen(Ink, 0.11f, false, at + d * 0.55f, at + d * 0.9f + s);
            }
        }

        // ------------------------------------------------------------------ yapılar

        static void Walls()
        {
            void Wall(Vector2 a, Vector2 b) { Vector2 n = (b - a).normalized; n = V(-n.y, n.x) * 0.45f; var p = new[] { a - n, b - n, b + n, a + n }; Wash(new Color(0.62f, 0.55f, 0.47f), p); Hatch(Ink, 1.1f, 0.1f, 20, p); Pen(Ink, 0.16f, true, p); }
            Wall(V(-66, 36.3f), V(4, 36.3f)); Wall(V(8, 36.3f), V(66, 36.3f));
            Wall(V(-34, 3), V(-34, 10.9f)); Wall(V(-34, 13.1f), V(-34, 29)); Wall(V(-34, 29), V(-58, 29)); Wall(V(-34, 3), V(-58, 3)); Wall(V(-58, 3), V(-58, 29));
            // İskele
            var pier = Box(0, -95.4f, 3f, 20); Clear(pier); Wash(new Color(0.72f, 0.55f, 0.36f), pier); Hatch(Ink, 0.9f, 0.1f, 90, pier); Pen(Ink, 0.18f, true, pier);
            // Taş köprü: 1971'de sağlam, bu gece ortası çökük
            void Deck(float z0, float z1) { var b = Box(0, (z0 + z1) / 2, 4f, z1 - z0); Clear(b); Wash(new Color(0.80f, 0.72f, 0.60f), b); Hatch(Ink, 1.3f, 0.08f, 90, b); foreach (float x in new[] { -2f, 2f }) Pen(Ink, 0.3f, false, V(x, z0), V(x, z1)); }
            if (past) Deck(Landmarks.BridgeA, Landmarks.BridgeB);
            else { Deck(Landmarks.BridgeA, Landmarks.BridgeMid - Landmarks.GapHalf); Deck(Landmarks.BridgeMid + Landmarks.GapHalf, Landmarks.BridgeB); for (int i = 0; i < 9; i++) Pen(Ink, 0.2f, true, Round(Mathf.Sin(i * 2.4f) * 1.9f, Landmarks.BridgeMid + Mathf.Cos(i * 1.7f) * 3f, 0.45f, 5)); }
        }

        static void Houses()
        {
            foreach (var h in LevelWorld.AllHouses)
            {
                var b = Box(h.x, h.z, h.w, h.d, h.yaw); Vector2 left = (b[0] + b[3]) / 2, right = (b[1] + b[2]) / 2; bool school = h.name == "Yanki Ilkokulu"; Clear(b);
                Wash(past ? school ? new Color(0.93f, 0.70f, 0.30f) : new Color(0.84f, 0.42f, 0.27f) : new Color(0.66f, 0.60f, 0.54f), b);
                if (past || h.ruin < 0.5f)
                {
                    Wash(past ? new Color(0.80f, 0.66f, 0.56f) : new Color(0.78f, 0.74f, 0.70f), b[0], b[1], right, left);      // çatının gölgeli yüzü
                    Hatch(Ink, 0.75f, 0.07f, -h.yaw, b); Pen(Ink, 0.2f, false, left, right); Pen(Ink, 0.28f, true, b);
                }
                else { Hatch(Ink, 0.9f, 0.08f, 45, b); Dashes(Ink, 0.28f, 1.5f, b[0], b[1], b[2], b[3], b[0]); }                    // çatısı uçmuş
            }
        }

        /// <summary>Kule, eski haritalardaki gibi karşıdan görünüşüyle çizilir.</summary>
        static void Tower()
        {
            float x = LevelWorld.TowerAt.x, z = LevelWorld.TowerAt.z - 3; var wall = new[] { V(x - 2.6f, z), V(x + 2.6f, z), V(x + 2.3f, z + 12), V(x - 2.3f, z + 12) }; var roof = new[] { V(x - 3.1f, z + 12), V(x + 3.1f, z + 12), V(x, z + 16.5f) };
            Clear(new[] { wall[0], wall[1], roof[1], roof[2], roof[0] });
            Wash(past ? new Color(0.88f, 0.78f, 0.60f) : new Color(0.76f, 0.71f, 0.64f), wall); Wash(new Color(0.70f, 0.62f, 0.55f), V(x + 0.8f, z), V(x + 2.6f, z), V(x + 2.3f, z + 12), V(x + 0.8f, z + 12)); Wash(past ? new Color(0.80f, 0.36f, 0.22f) : new Color(0.52f, 0.47f, 0.43f), roof);
            Pen(Ink, 0.3f, true, wall); Pen(Ink, 0.3f, true, roof); Pen(Ink, 0.22f, true, Round(x, z + 9.3f, 1.35f)); Pen(Ink, 0.16f, false, V(x, z + 9.3f), V(x + 0.85f, z + 9.1f)); Pen(Ink, 0.16f, false, V(x, z + 9.3f), V(x + 0.6f, z + 8.75f));      // 03.17
            Pen(Ink, 0.2f, false, V(x - 0.7f, z), V(x - 0.7f, z + 2), V(x, z + 2.8f), V(x + 0.7f, z + 2), V(x + 0.7f, z)); foreach (float w in new[] { 4.4f, 6.4f }) Pen(Ink, 0.22f, false, V(x, z + w), V(x, z + w + 1));
        }

        /// <summary>Altında kalan çizimi kâğıt rengiyle örter.</summary>
        static void Clear(Vector2[] poly) => Bounds(poly, 1f, (i, p) => Bare(i, Cover(ToPoly(Hand(p), poly))));
        static void Bare(int i, float k) { var b = sheet[i]; sheet[i] = Color.Lerp(b, new Color(0.88f, 0.81f, 0.67f, b.a), k * 0.9f); }

        static void Frame()
        {
            foreach (var (m, w) in new[] { (3.6f, 0.3f), (4.5f, 0.12f) }) Pen(Ink, w, true, V(Area.xMin + m, Area.yMin + m), V(Area.xMax - m, Area.yMin + m), V(Area.xMax - m, Area.yMax - m), V(Area.xMin + m, Area.yMax - m));
            // Pusula gülü: gölün boş köşesinde
            Vector2 c = V(-52, -99); Clear(Round(c.x, c.y, 7.6f)); Pen(Ink, 0.16f, true, Round(c.x, c.y, 6.2f, 40)); Pen(Ink, 0.1f, true, Round(c.x, c.y, 5.6f, 40));
            for (int i = 7; i >= 0; i--)
            {
                bool main = i % 2 == 0; float a = i * Mathf.PI / 4, r = main ? 6.8f : 4f; Vector2 d = V(Mathf.Sin(a), Mathf.Cos(a)), n = V(d.y, -d.x), tip = c + d * r, side = (d + n).normalized * 1.3f, other = (d - n).normalized * 1.3f;
                Clear(new[] { c, c + side, tip, c + other }); Wash(i == 0 ? Pencil : Ink, c, c + side, tip); Pen(Ink, 0.12f, true, c, c + side, tip, c + other);
            }
            // Ölçek: 20 metre
            for (int i = 0; i < 4; i++) { var b = Box(41.5f + i * 5, -106.5f, 5, 1); Clear(b); if (i % 2 == 0) Wash(Ink, b); Pen(Ink, 0.14f, true, b); }
        }

        /// <summary>Defne'nin bu gece kırmızı kalemle eklediği notlar: kamp, jeneratöre giden kablo, ninesinin evi.</summary>
        static void Notes()
        {
            foreach (var (x, z) in new[] { (53f, 17f), (54f, 27.5f), (40.5f, 29f) }) { Pen(Pencil, 0.3f, true, V(x - 2.4f, z - 1.6f), V(x + 2.4f, z - 1.6f), V(x, z + 2.4f)); Pen(Pencil, 0.2f, false, V(x, z + 2.4f), V(x, z - 1.6f)); }
            Dashes(Pencil, 0.3f, 1.1f, LevelGameplay.Cable);
            Pen(Pencil, 0.3f, true, Box(50.5f, 30f, 2.4f, 1.8f, 20)); Pen(Pencil, 0.34f, false, V(4.2f, 34.9f), V(7.8f, 37.7f)); Pen(Pencil, 0.34f, false, V(4.2f, 37.7f), V(7.8f, 34.9f));
            var n = LevelWorld.House("Ninenin Evi"); var ring = new List<Vector2>(); for (int i = 0; i <= 26; i++) { float a = i * 0.26f + 0.5f, r = 1f + i * 0.004f; ring.Add(V(n.x + Mathf.Cos(a) * 7.6f * r, n.z + Mathf.Sin(a) * 7f * r)); }
            Pen(Pencil, 0.36f, false, ring.ToArray());
        }
    }
}
