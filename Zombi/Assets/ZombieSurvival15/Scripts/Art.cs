using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZS15
{
    /// <summary>
    /// 기본 그래픽을 코드로 생성합니다. 에디터의 씬 생성기가 이 그림을 Sprites 폴더에 PNG로 저장하고,
    /// 게임은 그 PNG 에셋을 사용합니다. PNG를 같은 이름의 다른 그림으로 덮어쓰면 그대로 교체됩니다.
    /// </summary>
    public static class Art
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Sprite> libMap = new Dictionary<string, Sprite>();
        public static Font Regular, Bold, Title;
        public static Material SpriteMat;
        static bool inited;

        public static void Init()
        {
            if (inited) return;
            inited = true;
            Regular = Resources.Load<Font>("Fonts/NanumGothic-Regular");
            Bold = Resources.Load<Font>("Fonts/NanumGothic-Bold");
            Title = Resources.Load<Font>("Fonts/BlackHanSans-Regular");
            if (Regular == null || Bold == null || Title == null)
            {
                Font os = null;
                try
                {
                    os = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "AppleSDGothicNeo-Regular",
                        "Noto Sans CJK KR", "NotoSansCJK-Regular", "NanumGothic", "Arial" }, 16);
                }
                catch (Exception) { os = null; }
                if (os == null) os = LegacyFont();
                if (Regular == null) Regular = os;
                if (Bold == null) Bold = Regular;
                if (Title == null) Title = Bold;
            }
            var lib = Resources.Load<SpriteLibrary>("ZS15SpriteLibrary");
            if (lib != null) UseLibrary(lib);
            else
            {
                var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (sh != null) SpriteMat = new Material(sh);
            }
        }

        /// <summary>Sprites 폴더의 스프라이트 에셋을 사용하도록 설정</summary>
        public static void UseLibrary(SpriteLibrary lib)
        {
            libMap.Clear();
            for (int i = 0; i < lib.keys.Count && i < lib.sprites.Count; i++)
                if (lib.sprites[i] != null) libMap[lib.keys[i]] = lib.sprites[i];
            SpriteMat = lib.spriteMat;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { ResetCache(); }

        public static void ResetCache() { cache.Clear(); libMap.Clear(); inited = false; SpriteMat = null; }

        static Font LegacyFont()
        {
            Font f = null;
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch (Exception) { }
            if (f == null) { try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch (Exception) { } }
            return f;
        }

        /// <summary>생성되는 모든 스프라이트 이름 (Sprites 폴더의 PNG 파일 이름과 같음)</summary>
        public static readonly string[] Keys =
        {
            // 기본 도형 (효과·UI용)
            "sq", "circle", "ring", "ring2", "ringThick", "rrect", "shadow", "tri", "arc", "dash", "ui_rr", "vignette", "night",
            // 맵
            "ground", "grass", "puddle", "tree", "car", "crate", "barrel", "debris", "blood",
            // 캐릭터
            "player", "z_walker", "z_runner", "z_tank",
            // 물자와 효과
            "i_food", "i_water", "i_med", "i_scrap", "i_ammo", "loot", "muzzle",
            // UI 아이콘
            "heart", "heart_empty", "shield", "skull", "sun", "moon", "pause", "speaker", "speaker_off",
        };

        public static void Preload() { foreach (var k in Keys) Get(k); }

        public static Sprite Get(string key)
        {
            Sprite s;
            if (libMap.TryGetValue(key, out s) && s != null) return s;
            if (cache.TryGetValue(key, out s) && s != null) return s;
            var sp = Spec(key);
            s = Sprite.Create(sp.tex, new Rect(0, 0, sp.tex.width, sp.tex.height), new Vector2(.5f, .5f), sp.ppu, 0, SpriteMeshType.FullRect, sp.border);
            cache[key] = s;
            return s;
        }

        // =================================================================
        // 도우미
        // =================================================================
        static float Len(float x, float y) { return Mathf.Sqrt(x * x + y * y); }
        static float SStep(float e0, float e1, float x) { float t = Mathf.Clamp01((x - e0) / (e1 - e0)); return t * t * (3 - 2 * t); }
        static float RBox(float u, float v, float bx, float by, float r)
        {
            float qx = Mathf.Abs(u) - (bx - r), qy = Mathf.Abs(v) - (by - r);
            return Len(Mathf.Max(qx, 0), Mathf.Max(qy, 0)) + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
        }
        // 타원 내부 정도 (1 이하이면 안쪽)
        static float Ell(float u, float v, float cx, float cy, float rx, float ry)
        {
            float x = (u - cx) / rx, y = (v - cy) / ry;
            return x * x + y * y;
        }
        static readonly Color Clear = new Color(0, 0, 0, 0);
        static Color W(bool inside) { return inside ? Color.white : Clear; }
        static Color H(string hex) { return GD.C(hex); }
        static Color Mul(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, c.a); }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 2147483647;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0xffffff) / (float)0xffffff;
            }
        }
        // 주기적인 값 노이즈 (타일이 이어지도록)
        static float VNoise(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int ax = ((x0 % period) + period) % period, ay = ((y0 % period) + period) % period;
            int bx = (ax + 1) % period, by = (ay + 1) % period;
            float a = Hash(ax, ay, seed), b = Hash(bx, ay, seed), c = Hash(ax, by, seed), d = Hash(bx, by, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static Texture2D Tex(int w, int h, Func<float, float, Color> f, int ss, TextureWrapMode wrap = TextureWrapMode.Clamp)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = wrap;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color[w * h];
            float inv = 1f / (ss * ss);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float r = 0, g = 0, b = 0, a = 0;
                    for (int sy = 0; sy < ss; sy++)
                        for (int sx = 0; sx < ss; sx++)
                        {
                            float u = ((x + (sx + .5f) / ss) / w) * 2f - 1f;
                            float v = ((y + (sy + .5f) / ss) / h) * 2f - 1f;
                            Color c = f(u, v);
                            r += c.r * c.a; g += c.g * c.a; b += c.b * c.a; a += c.a;
                        }
                    px[y * w + x] = a > 0 ? new Color(r / a, g / a, b / a, a * inv) : Clear;
                }
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        public struct SpriteSpec { public Texture2D tex; public float ppu; public Vector4 border; public bool repeat; }

        // 가로 크기 = 1 월드 단위인 스프라이트
        static SpriteSpec Unit(int size, Func<float, float, Color> f, int ss = 3)
        {
            return new SpriteSpec { tex = Tex(size, size, f, ss), ppu = size, border = Vector4.zero };
        }
        static SpriteSpec UnitWH(int w, int h, Func<float, float, Color> f, int ss = 3)
        {
            return new SpriteSpec { tex = Tex(w, h, f, ss), ppu = w, border = Vector4.zero };
        }

        // 여러 도형을 겹쳐 그리고 바깥에 외곽선을 두르는 도우미
        delegate Color Shape(float u, float v);
        static Func<float, float, Color> Outlined(Shape inner, Func<float, float, bool> silhouette, Color ink, float t)
        {
            return (u, v) =>
            {
                var c = inner(u, v);
                if (c.a > 0) return c;
                // 주변 8방향 중 하나라도 실루엣 안이면 외곽선
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f;
                    if (silhouette(u + Mathf.Cos(a) * t, v + Mathf.Sin(a) * t)) return ink;
                }
                return Clear;
            };
        }

        // =================================================================
        // 스프라이트 정의
        // =================================================================
        /// <summary>스프라이트 원본 텍스처를 생성. 에디터 빌더가 PNG로 저장할 때도 사용합니다.</summary>
        public static SpriteSpec Spec(string k)
        {
            Color ink = H("#101317");
            switch (k)
            {
                // ---------- 기본 도형 ----------
                case "sq": return Unit(8, (u, v) => Color.white, 1);
                case "circle": return Unit(128, (u, v) => W(Len(u, v) <= .98f));
                case "ring": return Unit(256, (u, v) => { float r = Len(u, v); return W(r <= .99f && r >= .93f); });
                case "ring2": return Unit(256, (u, v) => { float r = Len(u, v); return W(r <= .99f && r >= .86f); });
                case "ringThick": return Unit(128, (u, v) => { float r = Len(u, v); return W(r <= .98f && r >= .78f); });
                case "rrect": return Unit(64, (u, v) => W(RBox(u, v, .98f, .98f, .34f) <= 0));
                case "shadow": return Unit(64, (u, v) => new Color(1, 1, 1, SStep(1f, .45f, Len(u, v))), 1);
                case "tri": return Unit(64, (u, v) => W(u > -.7f && Mathf.Abs(v) < .8f * (.9f - u) / 1.6f));
                case "arc":
                    return Unit(256, (u, v) =>
                    {
                        float r = Len(u, v), a = Mathf.Atan2(v, u);
                        if (r > .99f || r < .84f || Mathf.Abs(a) > .62f) return Clear;
                        return new Color(1, 1, 1, SStep(.62f, .4f, Mathf.Abs(a)));
                    });
                case "dash": return UnitWH(64, 8, (u, v) => W(Mathf.Abs(u) < .8f), 1);
                case "ui_rr":
                    {
                        var t = Tex(64, 64, (u, v) => W(RBox(u, v, 1f, 1f, .5f) <= 0), 3);
                        return new SpriteSpec { tex = t, ppu = 100, border = new Vector4(20, 20, 20, 20) };
                    }
                case "vignette":
                    return Unit(128, (u, v) => new Color(1, 1, 1, SStep(.45f, 1.3f, Len(u, v))), 1);
                case "night":
                    // 플레이어 주변의 작은 빛 + 오른쪽(+x)으로 뻗는 손전등 원뿔
                    return Unit(512, (u, v) =>
                    {
                        float r = Len(u, v), ang = Mathf.Abs(Mathf.Atan2(v, u));
                        float around = 1 - SStep(.07f, .16f, r);
                        float cone = (1 - SStep(.26f, .42f, ang)) * (1 - SStep(.3f, .58f, r)) * SStep(.0f, .05f, r);
                        float light = Mathf.Max(around, cone * .92f);
                        return new Color(1, 1, 1, Mathf.Clamp01(.92f - light * .92f));
                    }, 1);

                // ---------- 맵 ----------
                case "ground":
                    {
                        const int N = 256;
                        Color baseC = H("#3b4046"), dark = H("#2f3338"), light = H("#474c52");
                        var t = Tex(N, N, (u, v) =>
                        {
                            float x = (u + 1) * .5f * N, y = (v + 1) * .5f * N;
                            float n = VNoise(x / 32f, y / 32f, N / 32, 3) * .6f + VNoise(x / 8f, y / 8f, N / 8, 7) * .4f;
                            Color c = Color.Lerp(dark, light, n);
                            float sp = Hash((int)x, (int)y, 11);
                            if (sp > .985f) c = Mul(c, 1.25f);
                            else if (sp < .02f) c = Mul(c, .8f);
                            // 갈라진 틈
                            float crack = Mathf.Abs(VNoise(x / 16f, y / 16f, N / 16, 21) - .5f);
                            if (crack < .007f && VNoise(x / 64f, y / 64f, N / 64, 5) > .66f) c = Mul(c, .75f);
                            return Color.Lerp(baseC, c, .85f);
                        }, 1, TextureWrapMode.Repeat);
                        return new SpriteSpec { tex = t, ppu = 1, border = Vector4.zero, repeat = true };
                    }
                case "grass":
                    return Unit(128, (u, v) =>
                    {
                        float a = Mathf.Atan2(v, u), r = Len(u, v);
                        float edge = .78f + .12f * Mathf.Sin(a * 5 + 1.3f) + .06f * Mathf.Sin(a * 11);
                        if (r > edge) return Clear;
                        float n = VNoise((u + 1) * 10, (v + 1) * 10, 1000, 4);
                        Color c = Color.Lerp(H("#34452c"), H("#4b6139"), n);
                        if (Hash((int)((u + 1) * 60), (int)((v + 1) * 60), 9) > .93f) c = H("#5a7444");
                        c.a = SStep(edge, edge - .08f, r);
                        return c;
                    }, 2);
                case "puddle":
                    return Unit(96, (u, v) =>
                    {
                        float a = Mathf.Atan2(v, u), r = Len(u, v);
                        float edge = .8f + .12f * Mathf.Sin(a * 3 + .5f) + .05f * Mathf.Sin(a * 7);
                        if (r > edge) return Clear;
                        Color c = H("#28323c");
                        if (Ell(u, v, -.25f, .25f, .3f, .1f) < 1) c = H("#3c4a58");
                        c.a = .85f * SStep(edge, edge - .1f, r);
                        return c;
                    }, 2);
                case "blood":
                    return Unit(96, (u, v) =>
                    {
                        float a = Mathf.Atan2(v, u), r = Len(u, v);
                        float edge = .5f + .15f * Mathf.Sin(a * 6 + 2) + .08f * Mathf.Sin(a * 13);
                        bool drop = false;
                        for (int i = 0; i < 7; i++)
                        {
                            float da = i * 0.9f + .3f, dr = .62f + (i % 3) * .1f;
                            if (Len(u - Mathf.Cos(da) * dr, v - Mathf.Sin(da) * dr) < .07f + (i % 2) * .04f) drop = true;
                        }
                        if (r > edge && !drop) return Clear;
                        return new Color(.42f, .07f, .07f, .78f);
                    }, 2);
                case "tree":
                    return Unit(128, (u, v) =>
                    {
                        float[] cx = { 0, .38f, -.38f, .2f, -.22f, .05f }, cy = { 0, .2f, .15f, -.4f, -.38f, .45f }, rr = { .55f, .42f, .44f, .4f, .4f, .38f };
                        bool inside = false; float shade = 0;
                        for (int i = 0; i < cx.Length; i++)
                        {
                            float d = Len(u - cx[i], v - cy[i]);
                            if (d < rr[i]) { inside = true; shade = Mathf.Max(shade, 1 - d / rr[i]); }
                        }
                        if (!inside) return Clear;
                        float lightDir = Mathf.Clamp01((-u + v) * .5f + .5f);
                        Color c = Color.Lerp(H("#223a20"), H("#4a6d38"), lightDir * .7f + shade * .3f);
                        if (Hash((int)((u + 1) * 40), (int)((v + 1) * 40), 13) > .9f) c = Mul(c, 1.15f);
                        c.a = .97f;
                        return c;
                    }, 2);
                case "car":
                    return UnitWH(128, 64, (u, v) =>
                    {
                        // u: 앞(+)/뒤(-), v: 좌우. 흰색 차체는 SpriteRenderer 색으로 칠해짐
                        if (RBox(u, v, .96f, .86f, .32f) > 0)
                            return RBox(u, v, 1f, .93f, .36f) <= 0 ? ink : Clear;
                        if (u > .74f && Mathf.Abs(v) > .45f && Mathf.Abs(v) < .75f) return H("#ffe8a0");
                        if (u < -.82f && Mathf.Abs(v) > .45f && Mathf.Abs(v) < .75f) return H("#d6453b");
                        if (u > .16f && u < .44f && Mathf.Abs(v) < .7f) return H("#1d2530");
                        if (u > -.66f && u < -.46f && Mathf.Abs(v) < .66f) return H("#1d2530");
                        if (u >= -.46f && u <= .16f && Mathf.Abs(v) < .7f) return Mul(Color.white, .9f);
                        return Mul(Color.white, .78f);
                    }, 2);
                case "crate":
                    return Unit(64, (u, v) =>
                    {
                        if (RBox(u, v, .9f, .9f, .08f) > 0) return RBox(u, v, .98f, .98f, .12f) <= 0 ? ink : Clear;
                        bool frame = Mathf.Abs(u) > .72f || Mathf.Abs(v) > .72f;
                        bool diag = Mathf.Abs(u - v) < .12f;
                        Color wood = H("#8a6a3f");
                        if (frame || diag) return H("#6b4f2c");
                        float plank = Mathf.Repeat((v + 1) * 4, 1);
                        return plank < .08f ? Mul(wood, .8f) : wood;
                    }, 2);
                case "barrel":
                    return Unit(64, (u, v) =>
                    {
                        float r = Len(u, v);
                        if (r > .86f) return r <= .96f ? ink : Clear;
                        Color c = H("#8a4a2a");
                        if (Mathf.Abs(r - .62f) < .05f || Mathf.Abs(r - .3f) < .04f) c = H("#5e311b");
                        if (Ell(u, v, -.3f, .3f, .2f, .12f) < 1) c = H("#b06a40");
                        return c;
                    }, 2);
                case "debris":
                    return Unit(64, (u, v) =>
                    {
                        float[] cx = { -.4f, .2f, .45f, -.1f, .05f }, cy = { .1f, .35f, -.25f, -.4f, .02f }, rr = { .32f, .26f, .28f, .22f, .3f };
                        for (int i = 0; i < cx.Length; i++)
                        {
                            float d = RBox(u - cx[i], v - cy[i], rr[i], rr[i] * .8f, .08f);
                            if (d <= 0) return Color.Lerp(H("#5c6168"), H("#7a8088"), Hash(i, 0, 3));
                            if (d <= .06f) return ink;
                        }
                        return Clear;
                    }, 2);

                // ---------- 캐릭터 (모두 +x 방향을 바라봄) ----------
                case "player":
                    {
                        Color jacket = H("#3d7fd9"), jacketD = H("#2c5ea6"), pack = H("#c98a2b"), packD = H("#9a6720"),
                            skin = H("#e8b98f"), hair = H("#3a2a20");
                        Func<float, float, bool> sil = (u, v) =>
                            RBox(u + .45f, v, .24f, .42f, .1f) <= 0 || Ell(u, v, 0, 0, .44f, .64f) <= 1 ||
                            Ell(u, v, .38f, .48f, .3f, .15f) <= 1 || Ell(u, v, .38f, -.48f, .3f, .15f) <= 1 || Len(u - .06f, v) <= .31f;
                        return Unit(64, Outlined((u, v) =>
                        {
                            if (Len(u - .06f, v) <= .31f) return u < .0f ? hair : (Len(u - .14f, v - .08f) < .08f ? H("#f3cfa9") : skin);
                            if (Ell(u, v, .38f, .48f, .3f, .15f) <= 1 || Ell(u, v, .38f, -.48f, .3f, .15f) <= 1)
                                return u > .58f ? skin : jacketD;
                            if (Ell(u, v, 0, 0, .44f, .64f) <= 1) return v > .25f ? Mul(jacket, 1.1f) : (v < -.3f ? jacketD : jacket);
                            if (RBox(u + .45f, v, .24f, .42f, .1f) <= 0) return Mathf.Abs(v) < .06f ? packD : pack;
                            return Clear;
                        }, sil, ink, .07f));
                    }
                case "z_walker": return Unit(64, Zombie(H("#6b5a3e"), H("#7da35a"), H("#8db865"), .38f, .6f, .27f, .45f, .12f, ink));
                case "z_runner": return Unit(64, Zombie(H("#8a3b3b"), H("#a9bd8f"), H("#b7c9a0"), .32f, .5f, .24f, .52f, .1f, ink));
                case "z_tank": return Unit(64, Zombie(H("#3e4a57"), H("#5f7d48"), H("#6f8f55"), .52f, .8f, .26f, .4f, .19f, ink));

                // ---------- 물자 ----------
                case "i_food":
                    {
                        Func<float, float, bool> sil = (u, v) => RBox(u, v, .6f, .82f, .2f) <= 0;
                        return Unit(64, Outlined((u, v) =>
                        {
                            if (!sil(u, v)) return Clear;
                            if (v > .58f) return Ell(u, v, 0, .7f, .5f, .1f) < 1 ? H("#dfe3e8") : H("#9aa3ad");
                            if (Mathf.Abs(v + .05f) < .36f) return Mathf.Abs(v + .05f) < .1f ? H("#f2d16b") : H("#c0392b");
                            return u < -.3f ? H("#9aa3ad") : H("#c9ced6");
                        }, sil, ink, .08f));
                    }
                case "i_water":
                    {
                        Func<float, float, bool> sil = (u, v) => RBox(u, v + .1f, .42f, .72f, .2f) <= 0 || (Mathf.Abs(u) < .2f && v > .5f && v < .92f);
                        return Unit(64, Outlined((u, v) =>
                        {
                            if (!sil(u, v)) return Clear;
                            if (v > .72f) return H("#2f7dbf");
                            if (v > .55f) return H("#8fd0f3");
                            if (Mathf.Abs(v + .05f) < .2f) return H("#f2f5f8");
                            return u < -.15f ? H("#8fd0f3") : H("#5ab6ea");
                        }, sil, ink, .08f));
                    }
                case "i_med":
                    {
                        Func<float, float, bool> sil = (u, v) => RBox(u, v, .82f, .66f, .18f) <= 0 || (RBox(u, v - .72f, .3f, .14f, .06f) <= 0);
                        return Unit(64, Outlined((u, v) =>
                        {
                            if (!sil(u, v)) return Clear;
                            if (v > .66f) return H("#9aa3ad");
                            bool cross = (Mathf.Abs(u) < .14f && Mathf.Abs(v) < .44f) || (Mathf.Abs(v) < .14f && Mathf.Abs(u) < .44f);
                            if (cross) return H("#e53935");
                            return v < -.45f ? H("#d6d9de") : H("#f5f6f8");
                        }, sil, ink, .08f));
                    }
                case "i_ammo":
                    {
                        Func<float, float, bool> bullet = (u, v) =>
                        {
                            for (int i = -1; i <= 1; i++)
                            {
                                float cx = i * .36f;
                                if (Mathf.Abs(u - cx) < .12f && v > 0 && v < .55f) return true;
                                if (v >= .55f && Ell(u, v, cx, .55f, .12f, .28f) <= 1) return true;
                            }
                            return false;
                        };
                        Func<float, float, bool> sil = (u, v) => RBox(u, v + .3f, .78f, .52f, .12f) <= 0 || bullet(u, v);
                        return Unit(64, Outlined((u, v) =>
                        {
                            if (RBox(u, v + .3f, .78f, .52f, .12f) <= 0) return Mathf.Abs(v + .3f) < .1f ? H("#c9a24a") : H("#5f6b34");
                            if (bullet(u, v)) return v > .55f ? H("#a8743a") : H("#d9b04f");
                            return Clear;
                        }, sil, ink, .08f));
                    }
                case "i_scrap":
                    {
                        Func<float, float, bool> sil = (u, v) =>
                        {
                            float r = Len(u, v), a = Mathf.Atan2(v, u);
                            float tooth = Mathf.Repeat(a / (Mathf.PI * 2) * 8, 1) < .5f ? .86f : .66f;
                            return r < tooth && r > .24f;
                        };
                        return Unit(64, Outlined((u, v) =>
                        {
                            if (!sil(u, v)) return Clear;
                            float r = Len(u, v);
                            Color c = r < .45f ? H("#7a838e") : H("#a7b0ba");
                            if (Ell(u, v, -.25f, .35f, .2f, .12f) < 1) c = H("#c9d0d8");
                            return c;
                        }, sil, ink, .08f));
                    }
                case "loot":
                    return Unit(64, (u, v) => new Color(1, 1, 1, .9f * SStep(1f, .1f, Len(u, v))), 1);
                case "muzzle":
                    return Unit(64, (u, v) =>
                    {
                        float r = Len(u, v), a = Mathf.Atan2(v, u);
                        float spike = .35f + .6f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 4)), 6);
                        if (r > spike) return Clear;
                        return Color.Lerp(H("#fff3c4"), H("#ffb02e"), r / spike);
                    }, 2);

                // ---------- UI 아이콘 ----------
                case "heart":
                case "heart_empty":
                    {
                        Color col = k == "heart" ? H("#ef5350") : H("#59616b");
                        return Unit(64, (u, v) =>
                        {
                            float x = u * 1.25f, y = v * 1.25f + .2f;
                            float a = x * x + y * y - 1;
                            if ((a * a * a - x * x * y * y * y) > 0) return Clear;
                            return (k == "heart" && Ell(u, v, -.35f, .25f, .14f, .1f) < 1) ? H("#ff9a98") : col;
                        });
                    }
                case "shield":
                    return Unit(64, (u, v) =>
                    {
                        const float top = .8f, bot = -.92f;
                        if (v > top || v < bot) return Clear;
                        float w = v > -.12f ? .74f : .74f * (v - bot) / (-.12f - bot);
                        if (Mathf.Abs(u) > w) return Clear;
                        bool inner = Mathf.Abs(u) < w - .16f && v < top - .16f && v > bot + .26f;
                        return inner ? H("#c7d2e0") : H("#7c8da6");
                    });
                case "skull":
                    return Unit(64, (u, v) =>
                    {
                        bool head = Len(u, v - .15f) < .66f || (Mathf.Abs(u) < .4f && v > -.8f && v < -.1f);
                        bool eye = Len(Mathf.Abs(u) - .26f, v - .1f) < .18f;
                        bool nose = Mathf.Abs(u) < .07f && v > -.32f && v < -.14f;
                        return (head && !eye && !nose) ? H("#e6dfd0") : Clear;
                    });
                case "sun":
                    return Unit(64, (u, v) =>
                    {
                        float r = Len(u, v);
                        if (r < .5f) return H("#f5c542");
                        float a = Mathf.Atan2(v, u) / (Mathf.PI * 2f) * 8f;
                        float fr = a - Mathf.Floor(a);
                        return (r > .64f && r < .95f && fr < .38f) ? H("#f5c542") : Clear;
                    });
                case "moon":
                    return Unit(64, (u, v) => (Len(u, v) < .78f && Len(u - .38f, v - .28f) > .62f) ? H("#b8c4e8") : Clear);
                case "pause":
                    return Unit(64, (u, v) => W(Mathf.Abs(v) < .6f && ((u > -.5f && u < -.12f) || (u > .12f && u < .5f))));
                case "speaker":
                case "speaker_off":
                    {
                        bool off = k == "speaker_off";
                        return Unit(64, (u, v) =>
                        {
                            bool box = u > -.75f && u < -.35f && Mathf.Abs(v) < .25f;
                            bool cone = u >= -.4f && u < .1f && Mathf.Abs(v) < .25f + (u + .4f) * 1.1f;
                            bool wave = !off && u > .2f && Len(u + .1f, v) > .45f && Len(u + .1f, v) < .62f && Mathf.Abs(v) < .45f;
                            bool x = off && u > .25f && u < .85f && (Mathf.Abs((u - .55f) - v) < .1f || Mathf.Abs((u - .55f) + v) < .1f) && Mathf.Abs(v) < .3f;
                            return W(box || cone || wave || x);
                        });
                    }
                default:
                    Debug.LogWarning("Unknown sprite: " + k);
                    return Unit(8, (u, v) => Color.magenta, 1);
            }
        }

        // 좀비: 몸통(옷) + 앞으로 뻗은 두 팔 + 머리. +x 방향을 바라봄
        static Func<float, float, Color> Zombie(Color shirt, Color arm, Color skin, float bx, float by, float hr, float armLen, float armW, Color ink)
        {
            Color shirtD = Mul(shirt, .72f), blood = GD.C("#5a1414"), eye = GD.C("#ffe14d");
            Func<float, float, bool> armF = (u, v) =>
                Ell(u, v, .1f + armLen * .62f, by * .6f, armLen * .72f, armW) <= 1 ||
                Ell(u, v, .1f + armLen * .62f, -by * .6f, armLen * .72f, armW) <= 1;
            Func<float, float, bool> sil = (u, v) =>
                Ell(u, v, -.05f, 0, bx, by) <= 1 || armF(u, v) || Len(u - .1f, v) <= hr;
            return Outlined((u, v) =>
            {
                if (Len(u - .1f, v) <= hr)
                {
                    if (Len(u - .1f - hr * .6f, Mathf.Abs(v) - hr * .38f) < hr * .17f) return eye;
                    return u < .02f ? Mul(skin, .82f) : skin;
                }
                if (armF(u, v)) return u > .1f + armLen * 1.1f ? Mul(arm, 1.12f) : arm;
                if (Ell(u, v, -.05f, 0, bx, by) <= 1)
                {
                    float n = VNoise((u + 1) * 3.2f, (v + 1) * 3.2f, 1000, 17);
                    if (n > .74f) return blood;
                    if (n < .3f) return shirtD;
                    return v > by * .4f ? Mul(shirt, 1.1f) : shirt;
                }
                return Clear;
            }, sil, ink, .07f);
        }
    }
}
