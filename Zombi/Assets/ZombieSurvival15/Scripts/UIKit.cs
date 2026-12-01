using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ZS15
{
    [Serializable]
    public class Ov
    {
        public GameObject go;
        public RectTransform rt, content, panel;
        public LayoutElement contentLE;
        public float maxW;
    }

    /// <summary>씬 생성(에디터)과 실행 중 UI 생성에 함께 쓰는 도우미</summary>
    public static class Kit
    {
        public static readonly Vector2 CS = new Vector2(GD.REF_W, GD.REF_H);
        public static readonly Color DimCol = new Color(.02f, .03f, .04f, .62f);

        public static Color A(Color c, float a) { c.a = a; return c; }

        // ---------- 월드 ----------
        public static SpriteRenderer SR(string spr, Color c, int order, Transform parent, Vector2 lp, Vector2 size, string name = null)
        {
            var go = new GameObject(name ?? spr);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = lp;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Get(spr);
            sr.color = c;
            sr.sortingOrder = order;
            if (Art.SpriteMat != null) sr.sharedMaterial = Art.SpriteMat;
            Size(sr, size);
            // 에디터에서 씬을 만들 때는 그림을 바꿔도 크기가 유지되도록 SpriteFit을 붙임
            if (!Application.isPlaying) go.AddComponent<SpriteFit>().size = size;
            return sr;
        }

        /// <summary>그림 해상도와 관계없이 월드 크기를 맞춤</summary>
        public static void Size(SpriteRenderer sr, Vector2 size)
        {
            Vector3 b = sr.sprite != null ? sr.sprite.bounds.size : Vector3.one;
            if (b.x <= 0) b.x = 1;
            if (b.y <= 0) b.y = 1;
            sr.transform.localScale = new Vector3(size.x / b.x, size.y / b.y, 1f);
        }
        public static void Size(SpriteRenderer sr, float s) { Size(sr, new Vector2(s, s)); }

        // ---------- 버튼 연결 ----------
        /// <summary>에디터에서는 인스펙터에 보이는 영구 이벤트로, 실행 중에는 일반 리스너로 연결</summary>
        public static void Bind(Button b, UnityAction a)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.Events.UnityEventTools.AddPersistentListener(b.onClick, a);
                return;
            }
#endif
            b.onClick.AddListener(a);
        }

        // ---------- 기본 UI ----------
        public static RectTransform NewRT(string n, Transform p)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(p, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        public static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(x, -y);
            rt.sizeDelta = new Vector2(w, h);
        }

        public static void PlaceBL(RectTransform rt, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = size;
        }

        public static void Center(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
            rt.pivot = new Vector2(.5f, .5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        public static Text T(Transform p, string s, int size, Color c, TextAnchor a, Font f = null)
        {
            var rt = NewRT("Text", p);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = f ?? Art.Regular;
            t.fontSize = size;
            t.color = c;
            t.alignment = a;
            t.text = s;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.lineSpacing = 1.1f;
            return t;
        }

        public static Image Img(Transform p, string sprite, Color c, bool sliced = false, float ppuMul = 1f, string name = "Img")
        {
            var rt = NewRT(name, p);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = Art.Get(sprite);
            img.color = c;
            img.raycastTarget = false;
            if (sliced) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = ppuMul; }
            return img;
        }

        public static Image Box(Transform p, Color c, float ppuMul = 2f, bool border = true, string name = "Box")
        {
            var img = Img(p, "ui_rr", c, true, ppuMul, name);
            if (border) { var o = img.gameObject.AddComponent<Outline>(); o.effectColor = GD.PanelLine; o.effectDistance = new Vector2(1, 1); }
            return img;
        }

        public static void AddOutline(Graphic g, float d)
        {
            var o = g.gameObject.AddComponent<Outline>();
            o.effectColor = GD.Ground; o.effectDistance = new Vector2(d, d);
        }

        public static LayoutElement LE(Component c, float prefH = -1, float prefW = -1, float flexH = -1, float flexW = -1)
        {
            var le = c.gameObject.GetComponent<LayoutElement>();
            if (le == null) le = c.gameObject.AddComponent<LayoutElement>();
            if (prefH >= 0) le.preferredHeight = prefH;
            if (prefW >= 0) le.preferredWidth = prefW;
            if (flexH >= 0) le.flexibleHeight = flexH;
            if (flexW >= 0) le.flexibleWidth = flexW;
            return le;
        }

        public static Button Btn(Transform p, string label, Color bg, Color fg, int size, UnityAction onClick, float h = 50)
        {
            var img = Img(p, "ui_rr", bg, true, 1.4f, "Button " + label);
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            if (onClick != null) Bind(b, onClick);
            var t = T(img.transform, label, size, fg, TextAnchor.MiddleCenter, Art.Bold);
            Stretch(t.rectTransform);
            LE(img, h);
            return b;
        }

        public static Button IconBtn(Transform p, string sprite, out Image icon, UnityAction onClick, string name)
        {
            var bg = Box(p, GD.Panel, 2.2f, true, name);
            bg.raycastTarget = true;
            var b = bg.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            Bind(b, onClick);
            icon = Img(bg.transform, sprite, GD.Text, false, 1f, "Icon");
            Center(icon.rectTransform, Vector2.zero, new Vector2(18, 18));
            return b;
        }

        public static HorizontalLayoutGroup HRow(Transform p, float h, float spacing, TextAnchor align = TextAnchor.MiddleCenter, bool expand = false)
        {
            var rt = NewRT("Row", p);
            var hl = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = spacing;
            hl.childAlignment = align;
            hl.childControlWidth = true; hl.childControlHeight = true;
            hl.childForceExpandWidth = expand; hl.childForceExpandHeight = false;
            if (h > 0) LE(rt, h);
            return hl;
        }

        public static VerticalLayoutGroup VGroup(GameObject go, int pad, float spacing, TextAnchor align = TextAnchor.UpperCenter)
        {
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(pad, pad, pad, pad);
            v.spacing = spacing;
            v.childAlignment = align;
            v.childControlWidth = true; v.childControlHeight = true;
            v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            return v;
        }

        // ---------- 캔버스/오버레이 ----------
        public static Canvas MakeCanvas(Camera cam, string name = "Canvas")
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 5f;
            canvas.sortingOrder = 500;
            var sc = go.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = CS;
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            sc.matchWidthOrHeight = .5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static void MakeEventSystem()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        /// <summary>화면 전체를 덮는 스크롤 가능한 패널 (패널은 가운데 정렬)</summary>
        public static Ov MakeOverlay(Transform root, string name, float maxW)
        {
            var ov = new Ov { maxW = maxW };
            var rt = NewRT(name, root); Stretch(rt);
            ov.go = rt.gameObject; ov.rt = rt;
            var dim = rt.gameObject.AddComponent<Image>();
            dim.color = DimCol; dim.raycastTarget = true;
            var sr = rt.gameObject.AddComponent<ScrollRect>();
            sr.horizontal = false; sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 30;
            var vp = NewRT("Viewport", rt); Stretch(vp);
            vp.gameObject.AddComponent<RectMask2D>();
            var content = NewRT("Content", vp);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(.5f, 1);
            content.sizeDelta = Vector2.zero; content.anchoredPosition = Vector2.zero;
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.childAlignment = TextAnchor.MiddleCenter;
            vl.childControlWidth = false; vl.childControlHeight = true;
            vl.childForceExpandWidth = false; vl.childForceExpandHeight = false;
            vl.padding = new RectOffset(12, 12, 16, 16);
            var csf = content.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ov.contentLE = content.gameObject.AddComponent<LayoutElement>();
            ov.contentLE.minHeight = CS.y;
            sr.viewport = vp; sr.content = content;
            ov.content = content;

            var panelImg = Img(content, "ui_rr", GD.Panel, true, .8f, "Panel");
            panelImg.raycastTarget = true;
            ov.panel = panelImg.rectTransform;
            ov.panel.sizeDelta = new Vector2(Mathf.Min(CS.x - 24, maxW), 0);
            var pv = VGroup(ov.panel.gameObject, 22, 10);
            pv.padding = new RectOffset(22, 22, 24, 24);
            ov.go.SetActive(false);
            return ov;
        }

        public static RectTransform CtrlCard(Transform p, string title, Color tc, string desc, Action<RectTransform> art)
        {
            var bg = Box(p, GD.Soft, 1.6f, false, "Card " + title);
            var v = VGroup(bg.gameObject, 8, 4);
            v.padding = new RectOffset(6, 6, 10, 10);
            var artRT = NewRT("Art", bg.transform); LE(artRT, 52);
            art(artRT);
            T(bg.transform, title, 15, tc, TextAnchor.MiddleCenter, Art.Bold);
            T(bg.transform, desc, 12, GD.Muted, TextAnchor.UpperCenter);
            return bg.rectTransform;
        }

        public static string BestStr(int b)
        {
            if (b <= 0) return "";
            return "최고 기록: " + (b >= GD.DAYS ? "15일 생존 (구조 성공)" : b + "일 생존");
        }
    }
}
