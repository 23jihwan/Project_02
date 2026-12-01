using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ZS15
{
    /// <summary>
    /// Game 씬의 UI. HUD·줍기 버튼·일시정지·결과·거점 화면은 에디터 빌더가 씬에 미리 만들어 두고,
    /// 이 컴포넌트는 그 오브젝트들을 참조해서 값만 갱신합니다. (거점 카드와 떠오르는 글자만 실행 중 생성)
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        [Header("References (씬 빌더가 자동 연결)")]
        [SerializeField] GameManager gm;
        [SerializeField] Camera cam;
        [SerializeField] RectTransform root, fxRoot, arrowRoot, joyRoot, bannerRoot;
        [SerializeField] Image vignette, progBg, progFill;
        [SerializeField] RectTransform joyBase, joyKnob, joyHint;
        [SerializeField] Text bannerT, bannerS;

        [Header("HUD")]
        [SerializeField] RectTransform hud;
        [SerializeField] RectTransform clockBg, clockMask;
        [SerializeField] Text dayText;
        [SerializeField] Image clockIcon, muteIcon, hpBoxImg, huBoxImg, thBoxImg;
        [SerializeField] RectTransform huFill, thFill;
        [SerializeField] Button muteBtn, pauseBtn;
        [SerializeField] Image[] heartImgs = new Image[GD.MAX_HEARTS];
        [SerializeField] Image[] shieldImgs = new Image[3];
        [SerializeField] Text[] chipTexts = new Text[6];

        [Header("Pick button")]
        [SerializeField] RectTransform pickRT;
        [SerializeField] Image pickBg, pickIcon, pickProg;
        [SerializeField] Text pickLabel;

        [Header("Overlays")]
        [SerializeField] Ov pauseOv;

        public float Scale { get; private set; }
        readonly List<Ov> ovs = new List<Ov>();
        readonly List<Text> textPool = new List<Text>();
        readonly List<Image> arrowPool = new List<Image>();

        static readonly Color Sun = GD.C("#f5c542"), Moon = GD.C("#3b4b7a"), Busy = GD.C("#b8741f");
        static Color A(Color c, float a) { c.a = a; return c; }

        void Awake()
        {
            Art.Init();
            ovs.Clear();
            ovs.Add(pauseOv);
            Scale = 1f;
            FixEventSystem();
        }

        // 입력 방식 설정을 나중에 바꿔도 UI 클릭이 동작하도록 보정
        static void FixEventSystem()
        {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var es = EventSystem.current;
            if (es == null) return;
            var old = es.GetComponent<StandaloneInputModule>();
            if (old != null)
            {
                Destroy(old);
                es.gameObject.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            }
#endif
        }

        public void Tick()
        {
            float h = cam.pixelRect.height;
            Scale = h > 0 ? h / GD.REF_H : 1f;
        }

        Vector2 ToUI(Vector3 screen)
        {
            var r = cam.pixelRect;
            return new Vector2((screen.x - r.x) / Scale, (screen.y - r.y) / Scale);
        }

        // =================================================================
        // 에디터에서 씬을 만들 때 한 번 호출
        // =================================================================
        public void BuildInEditor(GameManager g, Camera c, Canvas canvas)
        {
            gm = g; cam = c;
            root = (RectTransform)canvas.transform;

            fxRoot = Kit.NewRT("World FX", root); Kit.Stretch(fxRoot);
            arrowRoot = Kit.NewRT("Threat Arrows", root); Kit.Stretch(arrowRoot);
            vignette = Kit.Img(root, "vignette", A(GD.Danger, 0), false, 1f, "Danger Vignette"); Kit.Stretch(vignette.rectTransform);
            vignette.enabled = false;

            progBg = Kit.Img(fxRoot, "ringThick", A(GD.Muted, .35f), false, 1f, "Pick Ring BG"); Kit.PlaceBL(progBg.rectTransform, new Vector2(68, 68));
            progFill = Kit.Img(fxRoot, "ringThick", GD.Accent, false, 1f, "Pick Ring"); Kit.PlaceBL(progFill.rectTransform, new Vector2(68, 68));
            progFill.type = Image.Type.Filled; progFill.fillMethod = Image.FillMethod.Radial360;
            progFill.fillOrigin = (int)Image.Origin360.Top; progFill.fillClockwise = true;
            progBg.enabled = progFill.enabled = false;

            // 가상 스틱
            joyRoot = Kit.NewRT("Virtual Stick", root); Kit.Stretch(joyRoot);
            float bs = (GD.JR + 8) * 2;
            joyBase = Kit.Img(joyRoot, "circle", new Color(.78f, .82f, .88f, .35f), false, 1f, "Base").rectTransform; Kit.PlaceBL(joyBase, new Vector2(bs, bs));
            Kit.Stretch(Kit.Img(joyBase, "ring", new Color(.47f, .53f, .63f, .5f), false, 1f, "Rim").rectTransform);
            joyKnob = Kit.Img(joyRoot, "circle", GD.Text, false, 1f, "Knob").rectTransform; Kit.PlaceBL(joyKnob, new Vector2(48, 48));
            Kit.Center(Kit.Img(joyKnob, "circle", GD.Ink, false, 1f, "Dot").rectTransform, Vector2.zero, new Vector2(18, 18));
            joyHint = Kit.Img(joyRoot, "ring", A(GD.Muted, .35f), false, 1f, "Hint").rectTransform; Kit.PlaceBL(joyHint, new Vector2(bs, bs));
            joyHint.anchoredPosition = new Vector2(110, 120);
            Kit.Stretch(Kit.T(joyHint, "이동", 12, A(GD.Muted, .8f), TextAnchor.MiddleCenter, Art.Bold).rectTransform);
            joyBase.gameObject.SetActive(false); joyKnob.gameObject.SetActive(false);

            // 배너
            bannerRoot = Kit.NewRT("Day Banner", root); Kit.Stretch(bannerRoot);
            bannerT = Kit.T(bannerRoot, "DAY 1", 68, GD.Text, TextAnchor.MiddleCenter, Art.Title);
            bannerT.horizontalOverflow = HorizontalWrapMode.Overflow;
            Kit.AddOutline(bannerT, 3);
            Kit.Center(bannerT.rectTransform, new Vector2(0, Kit.CS.y * .14f), new Vector2(Kit.CS.x, 88));
            bannerS = Kit.T(bannerRoot, "", 15, GD.Muted, TextAnchor.MiddleCenter, Art.Bold);
            Kit.AddOutline(bannerS, 2);
            Kit.Center(bannerS.rectTransform, new Vector2(0, Kit.CS.y * .14f - 54), new Vector2(Kit.CS.x - 24, 24));
            bannerRoot.gameObject.SetActive(false);

            BuildHud();
            BuildPickButton();
            BuildPause();
        }

        void BuildHud()
        {
            hud = Kit.NewRT("HUD", root);
            hud.anchorMin = hud.anchorMax = new Vector2(0, 1);
            hud.pivot = new Vector2(0, 1);
            float Wd = Kit.CS.x - 24;
            hud.anchoredPosition = new Vector2(12, -10);
            hud.sizeDelta = new Vector2(Wd, 120);

            dayText = Kit.T(hud, "DAY 1<size=13><color=#9aa3ad> / 15</color></size>", 26, GD.Text, TextAnchor.MiddleLeft, Art.Title);
            dayText.gameObject.name = "Day";
            dayText.horizontalOverflow = HorizontalWrapMode.Overflow;
            Kit.Place(dayText.rectTransform, 0, 0, 108, 38);

            pauseBtn = Kit.IconBtn(hud, "pause", out Image pi, gm.TogglePause, "Pause Button");
            Kit.Place((RectTransform)pauseBtn.transform, Wd - 38, 0, 38, 38);
            muteBtn = Kit.IconBtn(hud, "speaker", out muteIcon, gm.ToggleMute, "Mute Button");
            Kit.Place((RectTransform)muteBtn.transform, Wd - 84, 0, 38, 38);
            clockIcon = Kit.Img(hud, "sun", Color.white, false, 1f, "Sun Moon");
            Kit.Place(clockIcon.rectTransform, Wd - 84 - 30, 8, 22, 22);

            float bx = 112, bw = Wd - 84 - 30 - 8 - bx;
            clockBg = Kit.Img(hud, "ui_rr", GD.Line, true, 6f, "Day Clock").rectTransform;
            Kit.Place(clockBg, bx, 14, bw, 10);
            clockMask = Kit.NewRT("Progress", clockBg);
            clockMask.gameObject.AddComponent<RectMask2D>();
            clockMask.anchorMin = new Vector2(0, 0); clockMask.anchorMax = new Vector2(0, 1);
            clockMask.pivot = new Vector2(0, .5f);
            clockMask.anchoredPosition = Vector2.zero; clockMask.sizeDelta = new Vector2(0, 0);
            Kit.Place(Kit.Img(clockMask, "sq", Sun, false, 1f, "Day").rectTransform, 0, 0, bw * GD.NIGHT_AT, 10);
            Kit.Place(Kit.Img(clockMask, "sq", Moon, false, 1f, "Night").rectTransform, bw * GD.NIGHT_AT, 0, bw * (1 - GD.NIGHT_AT), 10);

            float rowY = 46, hpW = 8 + GD.MAX_HEARTS * 19 + 4 + 3 * 15 + 6;
            hpBoxImg = Kit.Box(hud, GD.Panel, 2f, true, "Hearts");
            Kit.Place(hpBoxImg.rectTransform, 0, rowY, hpW, 27);
            for (int i = 0; i < GD.MAX_HEARTS; i++)
            {
                heartImgs[i] = Kit.Img(hpBoxImg.transform, "heart", Color.white, false, 1f, "Heart");
                Kit.Place(heartImgs[i].rectTransform, 8 + i * 19, 5, 17, 17);
            }
            for (int i = 0; i < 3; i++)
            {
                shieldImgs[i] = Kit.Img(hpBoxImg.transform, "shield", Color.white, false, 1f, "Shield");
                Kit.Place(shieldImgs[i].rectTransform, 8 + GD.MAX_HEARTS * 19 + 4 + i * 15, 6, 14, 15);
                shieldImgs[i].enabled = false;
            }

            float barW = (Wd - hpW - 16) / 2f;
            huBoxImg = Kit.Box(hud, GD.Panel, 2f, true, "Hunger");
            Kit.Place(huBoxImg.rectTransform, hpW + 8, rowY, barW, 27);
            huFill = MakeBar(huBoxImg.rectTransform, "i_food", GD.Orange, barW);
            thBoxImg = Kit.Box(hud, GD.Panel, 2f, true, "Thirst");
            Kit.Place(thBoxImg.rectTransform, hpW + 16 + barW, rowY, barW, 27);
            thFill = MakeBar(thBoxImg.rectTransform, "i_water", GD.Accent, barW);

            string[] icons = { "i_food", "i_water", "i_med", "i_scrap", "i_ammo", "skull" };
            string[] names = { "Food", "Water", "Med", "Scrap", "Ammo", "Kills" };
            float chipW = Mathf.Min(62, (Wd - 5 * 6) / 6f);
            for (int i = 0; i < 6; i++)
            {
                var c = Kit.Box(hud, GD.Panel, 2f, true, "Bag " + names[i]).rectTransform;
                Kit.Place(c, i * (chipW + 6), 82, chipW, 25);
                Kit.Place(Kit.Img(c, icons[i], Color.white).rectTransform, 6, 5, 15, 15);
                chipTexts[i] = Kit.T(c, "0", 13, GD.Text, TextAnchor.MiddleLeft, Art.Bold);
                Kit.Place(chipTexts[i].rectTransform, 24, 0, 34, 25);
            }
            hud.gameObject.SetActive(false);
        }

        static RectTransform MakeBar(RectTransform box, string icon, Color col, float barW)
        {
            Kit.Place(Kit.Img(box, icon, Color.white).rectTransform, 7, 6, 15, 15);
            var track = Kit.Img(box, "ui_rr", GD.Line, true, 8f, "Track").rectTransform;
            Kit.Place(track, 28, 10, barW - 36, 7);
            var fill = Kit.Img(track, "ui_rr", col, true, 8f, "Fill").rectTransform;
            fill.anchorMin = Vector2.zero; fill.anchorMax = Vector2.one;
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            return fill;
        }

        void BuildPickButton()
        {
            pickBg = Kit.Img(root, "ui_rr", GD.Accent, true, .9f, "Pick Button");
            pickBg.raycastTarget = true;
            pickRT = pickBg.rectTransform;
            var btn = pickRT.gameObject.AddComponent<Button>();
            btn.targetGraphic = pickBg;
            Kit.Bind(btn, gm.PressPick);
            float s = 92;
            pickRT.anchorMin = pickRT.anchorMax = new Vector2(1, 0);
            pickRT.pivot = new Vector2(1, 0);
            pickRT.anchoredPosition = new Vector2(-20, 26);
            pickRT.sizeDelta = new Vector2(s, s);
            pickProg = Kit.Img(pickRT, "ui_rr", new Color(.08f, .1f, .17f, .45f), false, 1f, "Progress");
            Kit.Stretch(pickProg.rectTransform);
            pickProg.type = Image.Type.Filled; pickProg.fillMethod = Image.FillMethod.Radial360;
            pickProg.fillOrigin = (int)Image.Origin360.Top; pickProg.fillClockwise = true; pickProg.fillAmount = 0;
            pickIcon = Kit.Img(pickRT, "i_food", Color.white, false, 1f, "Icon");
            Kit.Center(pickIcon.rectTransform, new Vector2(0, s * .12f), new Vector2(s * .36f, s * .36f));
            pickLabel = Kit.T(pickRT, "줍기", 15, GD.OnAccent, TextAnchor.MiddleCenter, Art.Bold);
            Kit.Center(pickLabel.rectTransform, new Vector2(0, -s * .28f), new Vector2(s, 22));
            pickRT.gameObject.SetActive(false);
        }

        void BuildPause()
        {
            pauseOv = Kit.MakeOverlay(root, "Pause Overlay", 460);
            var p = pauseOv.panel;
            Kit.LE(Kit.T(p, "일시정지", 52, GD.Text, TextAnchor.MiddleCenter, Art.Title), 64);
            Kit.T(p, "줍는 중에 움직이거나 공격하거나 맞으면 줍기가 취소됩니다. 붉게 떨며 점선을 그리는 좀비는 곧 달려듭니다. 옆으로 피하세요.",
                14, GD.Muted, TextAnchor.MiddleCenter);
            var row = Kit.HRow(p, 54, 10, TextAnchor.MiddleCenter, true);
            Kit.Btn(row.transform, "계속하기", GD.Accent, GD.OnAccent, 17, gm.TogglePause, 54);
            Kit.Btn(row.transform, "처음으로", GD.Soft, GD.Text, 17, gm.QuitToTitle, 54);
        }

        // =================================================================
        // 화면 전환
        // =================================================================
        void ShowOnly(Ov ov)
        {
            foreach (var o in ovs) if (o != null && o.go != null) o.go.SetActive(o == ov);
            if (ov != null) ov.content.anchoredPosition = Vector2.zero;
        }

        public void HideOverlays() { ShowOnly(null); }
        public void ShowPause(bool on) { ShowOnly(on ? pauseOv : null); }

        public void SetHud(bool on)
        {
            hud.gameObject.SetActive(on);
            if (!on) pickRT.gameObject.SetActive(false);
        }

        public bool IsOverButton(Vector2 screen)
        {
            if (pickRT.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(pickRT, screen, cam)) return true;
            if (hud.gameObject.activeInHierarchy)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)muteBtn.transform, screen, cam)) return true;
                if (RectTransformUtility.RectangleContainsScreenPoint((RectTransform)pauseBtn.transform, screen, cam)) return true;
            }
            return false;
        }

        // =================================================================
        // 매 프레임
        // =================================================================
        void UpdateHud()
        {
            dayText.text = "DAY " + gm.day + "<size=13><color=#9aa3ad> / " + GD.DAYS + "</color></size>";
            float frac = Mathf.Clamp01(gm.t / GD.DAY_SEC);
            clockMask.sizeDelta = new Vector2(clockBg.rect.width * frac, 0);
            clockIcon.sprite = Art.Get(gm.IsNight ? "moon" : "sun");
            for (int i = 0; i < heartImgs.Length; i++) heartImgs[i].sprite = Art.Get(i < gm.hearts ? "heart" : "heart_empty");
            for (int i = 0; i < shieldImgs.Length; i++) shieldImgs[i].enabled = i < gm.armor;
            huFill.anchorMax = new Vector2(gm.hunger / 100f, 1); huFill.offsetMax = Vector2.zero;
            thFill.anchorMax = new Vector2(gm.thirst / 100f, 1); thFill.offsetMax = Vector2.zero;
            bool blink = ((int)(Time.time / .3f)) % 2 == 0;
            Color warn = GD.Warn;
            hpBoxImg.color = gm.hearts <= 1 && blink ? warn : GD.Panel;
            huBoxImg.color = gm.hunger < 20 && blink ? warn : GD.Panel;
            thBoxImg.color = gm.thirst < 20 && blink ? warn : GD.Panel;
            chipTexts[0].text = gm.inv[0].ToString();
            chipTexts[1].text = gm.inv[1].ToString();
            chipTexts[2].text = gm.inv[2].ToString();
            chipTexts[3].text = gm.inv[3].ToString();
            chipTexts[4].text = gm.ammo.ToString();
            chipTexts[5].text = gm.kills.ToString();
            muteIcon.sprite = Art.Get(gm.Muted ? "speaker_off" : "speaker");
        }

        Text PoolText(int i)
        {
            while (textPool.Count <= i)
            {
                var t = Kit.T(fxRoot, "", 15, Color.white, TextAnchor.MiddleCenter, Art.Bold);
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                Kit.PlaceBL(t.rectTransform, new Vector2(300, 30));
                Kit.AddOutline(t, 2);
                textPool.Add(t);
            }
            return textPool[i];
        }

        Image PoolArrow(int i)
        {
            while (arrowPool.Count <= i)
            {
                var a = Kit.Img(arrowRoot, "tri", GD.Danger);
                Kit.PlaceBL(a.rectTransform, new Vector2(20, 20));
                arrowPool.Add(a);
            }
            return arrowPool[i];
        }

        public void Frame()
        {
            bool inGame = gm.state == GState.Play || gm.state == GState.Paused;
            Vector2 cs = Kit.CS;
            if (hud.gameObject.activeSelf) UpdateHud();

            // 떠오르는 글자
            int n = 0;
            if (inGame)
            {
                foreach (var ft in gm.texts)
                {
                    var t = PoolText(n++);
                    t.rectTransform.anchoredPosition = ToUI(cam.WorldToScreenPoint(ft.pos));
                    t.text = ft.s; t.fontSize = ft.size;
                    t.color = A(ft.c, Mathf.Clamp01(ft.life));
                    t.enabled = true;
                }
            }
            for (int i = n; i < textPool.Count; i++) textPool[i].enabled = false;

            // 화면 밖 위협 화살표
            n = 0;
            if (inGame)
            {
                Vector2 center = cs / 2;
                foreach (var z in gm.Zombies)
                {
                    Vector2 sp = ToUI(cam.WorldToScreenPoint(z.pos));
                    if (sp.x > -10 && sp.y > -10 && sp.x < cs.x + 10 && sp.y < cs.y + 10) continue;
                    float d = Vector2.Distance(z.pos, gm.pPos);
                    if (d > 750) continue;
                    Vector2 dir = (sp - center).normalized;
                    const float m = 24;
                    float s = Mathf.Min((cs.x / 2 - m) / Mathf.Max(Mathf.Abs(dir.x), 1e-4f), (cs.y / 2 - m) / Mathf.Max(Mathf.Abs(dir.y), 1e-4f));
                    var a = PoolArrow(n++);
                    a.enabled = true;
                    a.rectTransform.anchoredPosition = center + dir * s;
                    a.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
                    a.color = A(GD.Danger, Mathf.Clamp(1.15f - d / 750f, .15f, 1f));
                }
            }
            for (int i = n; i < arrowPool.Count; i++) arrowPool[i].enabled = false;

            // 위험 비네트
            float k = 0;
            if (inGame)
                k = Mathf.Max(gm.hurt * 1.6f, Mathf.Max(gm.danger * .55f * (.6f + .4f * gm.pulse), gm.hearts == 1 ? .45f + .25f * gm.pulse : 0f));
            vignette.enabled = k > .02f;
            vignette.color = new Color(.78f, .12f, .16f, .55f * Mathf.Clamp01(k));

            // 가상 스틱
            var c = gm.Ctrl;
            bool joy = gm.state == GState.Play && c.joyActive;
            joyBase.gameObject.SetActive(joy);
            joyKnob.gameObject.SetActive(joy);
            joyHint.gameObject.SetActive(gm.state == GState.Play && !c.joyActive);
            if (joy)
            {
                joyBase.anchoredPosition = ToUI(c.joyBase);
                joyKnob.anchoredPosition = ToUI(c.joyKnob);
            }

            // 줍기 버튼
            bool show = gm.state == GState.Play && (gm.near != null || gm.picking != null);
            if (pickRT.gameObject.activeSelf != show) pickRT.gameObject.SetActive(show);
            if (show)
            {
                var it = gm.picking ?? gm.near;
                pickIcon.sprite = Art.Get(GD.ResIcon(it.type));
                pickLabel.text = gm.picking != null ? "줍는 중…" : "줍기";
                pickBg.color = gm.picking != null ? Busy : GD.Accent;
                pickProg.fillAmount = gm.picking != null ? Mathf.Clamp01(gm.pickT / gm.PickTime) : 0;
            }

            // 플레이어 주변 진행 링
            bool ring = inGame && gm.picking != null;
            progBg.enabled = progFill.enabled = ring;
            if (ring)
            {
                Vector2 pp = ToUI(cam.WorldToScreenPoint(gm.pPos));
                progBg.rectTransform.anchoredPosition = pp;
                progFill.rectTransform.anchoredPosition = pp;
                progFill.fillAmount = Mathf.Clamp01(gm.pickT / gm.PickTime);
            }

            // 배너
            var b = gm.banner;
            bool bon = inGame && b != null;
            if (bannerRoot.gameObject.activeSelf != bon) bannerRoot.gameObject.SetActive(bon);
            if (bon)
            {
                float al = Mathf.Clamp01(Mathf.Min(b.life, 3 - b.life) * 2.5f);
                bannerT.text = b.txt;
                bannerT.color = A(b.red ? GD.Danger : GD.Text, al);
                bannerS.text = b.sub;
                bannerS.color = A(GD.Muted, al);
            }
        }
    }
}
