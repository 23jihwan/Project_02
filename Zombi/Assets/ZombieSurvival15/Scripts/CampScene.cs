using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ZS15
{
    [Serializable]
    public class ChipSlot
    {
        public GameObject go;
        public Image icon;
        public Text label;
    }

    [Serializable]
    public class CardRefs
    {
        public Text kind, title, desc, subLabel;
        public ChipSlot[] cost = new ChipSlot[0];
        public ChipSlot[] get = new ChipSlot[0];
        public Button button;
        public Image buttonBg;
        public Text buttonLabel;
    }

    /// <summary>
    /// Camp 씬(거점·상인). 모든 카드와 버튼은 씬에 미리 배치되어 있고,
    /// 이 스크립트는 현재 배낭/장비 상태에 맞춰 글자와 버튼 상태만 바꿉니다.
    /// </summary>
    public class CampScene : MonoBehaviour
    {
        [Header("상태")]
        public Text titleText;
        public Image[] hearts = new Image[GD.MAX_HEARTS];
        public GameObject armorChip;
        public Text armorText, hungerText, thirstText;
        public Text[] invTexts = new Text[5];

        [Header("카드")]
        public CardRefs[] care = new CardRefs[3];
        public CardRefs[] gear = new CardRefs[4];
        public CardRefs[] trade = new CardRefs[3];

        [Header("다음 날")]
        public Text nextLabel;
        public SoundFX sfx;

        static readonly Color TradeBtn = GD.Orange;

        void Start()
        {
            Art.Init();
            RunState.EnsureActive();
            if (sfx != null) sfx.muted = PlayerPrefs.GetInt("zs15_mute", 0) == 1;
            if (RunState.offersDay != RunState.day || RunState.offers == null)
            {
                var pool = GD.OfferPool();
                RunState.offers = new List<Offer>();
                for (int i = 0; i < 3 && pool.Count > 0; i++)
                {
                    int k = UnityEngine.Random.Range(0, pool.Count);
                    RunState.offers.Add(pool[k]); pool.RemoveAt(k);
                }
                RunState.offersDay = RunState.day;
            }
            Refresh();
        }

        // ---------- 버튼 (인스펙터 OnClick에 연결됨) ----------
        public void Eat() { if (RunState.inv[0] < 1 || RunState.hunger >= 100) return; RunState.inv[0]--; RunState.hunger = Mathf.Min(100, RunState.hunger + 45); Done(); }
        public void Drink() { if (RunState.inv[1] < 1 || RunState.thirst >= 100) return; RunState.inv[1]--; RunState.thirst = Mathf.Min(100, RunState.thirst + 50); Done(); }
        public void Heal() { if (RunState.inv[2] < 1 || RunState.hearts >= GD.MAX_HEARTS) return; RunState.inv[2]--; RunState.hearts++; Done(); }
        public void UpgradeMelee() { Upgrade(Slot.Melee); }
        public void UpgradeGun() { Upgrade(Slot.Gun); }
        public void UpgradeArmor() { Upgrade(Slot.Armor); }
        public void UpgradeGlove() { Upgrade(Slot.Glove); }
        public void Trade0() { Trade(0); }
        public void Trade1() { Trade(1); }
        public void Trade2() { Trade(2); }

        public void NextDay()
        {
            RunState.day++;
            SceneManager.LoadScene(GD.SCENE_GAME);
        }

        public void ToTitle()
        {
            RunState.active = false;
            SceneManager.LoadScene(GD.SCENE_TITLE);
        }

        void Upgrade(Slot s)
        {
            var list = GD.Gear[(int)s].list;
            int lv = RunState.gear[(int)s];
            if (lv + 1 >= list.Length) return;
            var nx = list[lv + 1];
            if (!RunState.CanPay(nx.cost)) return;
            RunState.Pay(nx.cost);
            RunState.gear[(int)s]++;
            Done();
        }

        void Trade(int i)
        {
            if (RunState.offers == null || i >= RunState.offers.Count) return;
            var o = RunState.offers[i];
            if (o.done || !RunState.CanPay(o.give)) return;
            RunState.Pay(o.give);
            foreach (var kv in o.get) RunState.AddRes(kv.Key, kv.Value);
            o.done = true;
            Done();
        }

        void Done()
        {
            if (sfx != null) sfx.Play("buy");
            Refresh();
        }

        // ---------- 화면 갱신 ----------
        public void Refresh()
        {
            titleText.text = "DAY " + RunState.day + " 생존";
            for (int i = 0; i < hearts.Length; i++) hearts[i].sprite = Art.Get(i < RunState.hearts ? "heart" : "heart_empty");
            armorChip.SetActive(RunState.ArmorMax > 0);
            armorText.text = "방어 " + RunState.ArmorMax;
            hungerText.text = "배고픔 " + Mathf.RoundToInt(RunState.hunger) + "%";
            hungerText.color = RunState.hunger < 30 ? GD.Danger : GD.Text;
            thirstText.text = "갈증 " + Mathf.RoundToInt(RunState.thirst) + "%";
            thirstText.color = RunState.thirst < 30 ? GD.Danger : GD.Text;
            for (int i = 0; i < 4; i++) invTexts[i].text = RunState.inv[i].ToString();
            invTexts[4].text = RunState.ammo.ToString();

            SetCare(care[0], Res.Food, RunState.inv[0] >= 1 && RunState.hunger < 100, "먹기");
            SetCare(care[1], Res.Water, RunState.inv[1] >= 1 && RunState.thirst < 100, "마시기");
            SetCare(care[2], Res.Med, RunState.inv[2] >= 1 && RunState.hearts < GD.MAX_HEARTS, RunState.hearts >= GD.MAX_HEARTS ? "하트 가득" : "치료하기");

            for (int s = 0; s < 4; s++)
            {
                var c = gear[s];
                var slot = GD.Gear[s];
                int lv = RunState.gear[s];
                var cur = slot.list[lv];
                if (lv + 1 >= slot.list.Length)
                {
                    c.kind.text = slot.label;
                    c.title.text = cur.n;
                    c.desc.text = cur.d;
                    SetChips(c.cost, null, false);
                    SetButton(c, false, "최고 등급", GD.Accent);
                    continue;
                }
                var nx = slot.list[lv + 1];
                c.kind.text = slot.label + ": " + cur.n + " →";
                c.title.text = nx.n;
                c.desc.text = nx.d;
                SetChips(c.cost, nx.cost, true);
                SetButton(c, RunState.CanPay(nx.cost), "교환하기", GD.Accent);
            }

            for (int i = 0; i < trade.Length; i++)
            {
                var c = trade[i];
                bool has = RunState.offers != null && i < RunState.offers.Count;
                c.button.transform.parent.gameObject.SetActive(has);
                if (!has) continue;
                var o = RunState.offers[i];
                SetChips(c.cost, o.give, true);
                SetChips(c.get, o.get, false);
                SetButton(c, !o.done && RunState.CanPay(o.give), o.done ? "교환 완료" : "교환하기", TradeBtn);
            }

            nextLabel.text = "다음 날 시작 (DAY " + (RunState.day + 1) + ")";
        }

        void SetCare(CardRefs c, Res r, bool ok, string label)
        {
            var d = new Dictionary<Res, int>(); d[r] = 1;
            SetChips(c.cost, d, true);
            SetButton(c, ok, label, GD.Accent);
        }

        static void SetButton(CardRefs c, bool ok, string label, Color okCol)
        {
            c.button.interactable = ok;
            c.buttonBg.color = ok ? okCol : GD.Line;
            c.buttonLabel.text = label;
            c.buttonLabel.color = ok ? GD.OnAccent : GD.Muted;
        }

        static void SetChips(ChipSlot[] slots, Dictionary<Res, int> d, bool checkHave)
        {
            int i = 0;
            if (d != null)
                foreach (var kv in d)
                {
                    if (i >= slots.Length) break;
                    var s = slots[i++];
                    s.go.SetActive(true);
                    s.icon.sprite = Art.Get(GD.ResIcon(kv.Key));
                    s.label.text = GD.ResName(kv.Key) + " " + kv.Value;
                    s.label.color = checkHave && !RunState.Has(kv.Key, kv.Value) ? GD.Danger : GD.Text;
                }
            for (; i < slots.Length; i++) slots[i].go.SetActive(false);
        }

        // =================================================================
        // 에디터 빌더가 Camp 씬을 만들 때 호출
        // =================================================================
        public void BuildInEditor(Canvas canvas)
        {
            var ov = Kit.MakeOverlay(canvas.transform, "Camp Panel", 460);
            var p = ov.panel;
            titleText = Kit.T(p, "DAY 1 생존", 40, GD.Text, TextAnchor.MiddleLeft, Art.Title); Kit.LE(titleText, 48);
            titleText.gameObject.name = "Title";
            Kit.T(p, "밤을 넘겼다. 거점에서 상처를 돌보고, 떠돌이 상인에게 물자를 내주고 장비를 손볼 시간이다.", 14, GD.Muted, TextAnchor.UpperLeft);

            var r1 = Kit.HRow(p, 30, 6, TextAnchor.MiddleLeft);
            r1.gameObject.name = "Status";
            var hc = StatChip(r1.transform, "Hearts");
            for (int i = 0; i < GD.MAX_HEARTS; i++) { hearts[i] = Kit.Img(hc, "heart", Color.white, false, 1f, "Heart"); Kit.LE(hearts[i], 16, 16); }
            var ac = StatChip(r1.transform, "Armor");
            Kit.LE(Kit.Img(ac, "shield", Color.white), 15, 14);
            armorText = Kit.T(ac, "방어 0", 13, GD.Text, TextAnchor.MiddleLeft, Art.Bold); Kit.LE(armorText, 20);
            armorChip = ac.gameObject;
            hungerText = Kit.T(StatChip(r1.transform, "Hunger"), "배고픔 100%", 13, GD.Text, TextAnchor.MiddleLeft, Art.Bold); Kit.LE(hungerText, 20);
            thirstText = Kit.T(StatChip(r1.transform, "Thirst"), "갈증 100%", 13, GD.Text, TextAnchor.MiddleLeft, Art.Bold); Kit.LE(thirstText, 20);

            var r2 = Kit.HRow(p, 30, 6, TextAnchor.MiddleLeft);
            r2.gameObject.name = "Backpack";
            for (int i = 0; i < 5; i++)
            {
                var c = StatChip(r2.transform, GD.ResName((Res)i));
                Kit.LE(Kit.Img(c, GD.ResIcon((Res)i), Color.white), 15, 15);
                invTexts[i] = Kit.T(c, "0", 13, GD.Text, TextAnchor.MiddleLeft, Art.Bold); Kit.LE(invTexts[i], 20);
            }

            Section(p, "정비", "배낭의 물자를 바로 사용");
            var g1 = Grid(p, "Care Cards");
            care[0] = InfoCard(g1, "통조림 먹기", "", "통조림 먹기", "배고픔 +45", 1, Eat);
            care[1] = InfoCard(g1, "생수 마시기", "", "생수 마시기", "갈증 +50", 1, Drink);
            care[2] = InfoCard(g1, "상처 치료", "", "상처 치료", "하트 1칸 회복. 구급약은 거점에서만 쓸 수 있다", 1, Heal);

            Section(p, "상인의 장비", "고철과 물자로 한 단계씩 강화");
            var g2 = Grid(p, "Gear Cards");
            UnityAction[] ups = { UpgradeMelee, UpgradeGun, UpgradeArmor, UpgradeGlove };
            for (int s = 0; s < 4; s++)
            {
                var nx = GD.Gear[s].list[1];
                gear[s] = InfoCard(g2, GD.Gear[s].label, GD.Gear[s].label + ": " + GD.Gear[s].list[0].n + " →", nx.n, nx.d, 3, ups[s]);
            }

            Section(p, "오늘의 물물교환", "하루에 한 번씩, 매일 바뀜");
            var g3 = Grid(p, "Trade Cards");
            UnityAction[] trades = { Trade0, Trade1, Trade2 };
            for (int i = 0; i < 3; i++) trade[i] = TradeCard(g3, "Trade " + (i + 1), trades[i]);

            Kit.LE(Kit.NewRT("Gap", p), 6);
            var nb = Kit.Btn(p, "다음 날 시작 (DAY 2)", GD.Accent, GD.OnAccent, 18, NextDay, 54);
            nextLabel = nb.GetComponentInChildren<Text>();
            Kit.Btn(p, "포기하고 처음으로", GD.Soft, GD.Muted, 14, ToTitle, 40);
            ov.go.SetActive(true);
        }

        static RectTransform StatChip(Transform p, string name)
        {
            var bg = Kit.Box(p, GD.Card, 2f, true, name);
            var hl = bg.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.padding = new RectOffset(9, 9, 5, 5); hl.spacing = 4;
            hl.childAlignment = TextAnchor.MiddleLeft;
            hl.childControlWidth = true; hl.childControlHeight = true;
            hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
            return bg.rectTransform;
        }

        static void Section(Transform p, string title, string sub)
        {
            Kit.LE(Kit.NewRT("Gap", p), 6);
            var t = Kit.T(p, "<b>" + title + "</b>  <size=12><color=#9aa3ad>" + sub + "</color></size>", 17, GD.Text, TextAnchor.MiddleLeft, Art.Bold);
            t.gameObject.name = "Section " + title;
        }

        static RectTransform Grid(Transform p, string name)
        {
            var rt = Kit.NewRT(name, p);
            var g = rt.gameObject.AddComponent<GridLayoutGroup>();
            g.spacing = new Vector2(8, 8);
            g.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            g.constraintCount = 2;
            float inner = Kit.CS.x - 24 - 44;
            g.cellSize = new Vector2((inner - 8) / 2f, 188);
            g.startAxis = GridLayoutGroup.Axis.Horizontal;
            g.childAlignment = TextAnchor.UpperLeft;
            return rt;
        }

        static RectTransform Card(Transform grid, Color bg, string name)
        {
            var img = Kit.Box(grid, bg, 1.6f, true, name);
            var v = Kit.VGroup(img.gameObject, 10, 4);
            v.padding = new RectOffset(11, 11, 10, 10);
            return img.rectTransform;
        }

        static ChipSlot[] Chips(Transform p, int n, string name)
        {
            var row = Kit.HRow(p, 20, 9, TextAnchor.MiddleLeft);
            row.gameObject.name = name;
            var slots = new ChipSlot[n];
            for (int i = 0; i < n; i++)
            {
                var chip = Kit.NewRT("Chip", row.transform);
                var hl = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
                hl.spacing = 3; hl.childAlignment = TextAnchor.MiddleLeft;
                hl.childControlWidth = true; hl.childControlHeight = true;
                hl.childForceExpandWidth = false; hl.childForceExpandHeight = false;
                var icon = Kit.Img(chip, "i_scrap", Color.white, false, 1f, "Icon"); Kit.LE(icon, 14, 14);
                var label = Kit.T(chip, "고철 0", 13, GD.Text, TextAnchor.MiddleLeft, Art.Bold); Kit.LE(label, 18);
                slots[i] = new ChipSlot { go = chip.gameObject, icon = icon, label = label };
            }
            return slots;
        }

        static void Finish(CardRefs c, RectTransform card, string btn, Color col, UnityAction act)
        {
            Kit.LE(Kit.NewRT("Spacer", card), 0, -1, 1);
            c.button = Kit.Btn(card, btn, col, GD.OnAccent, 13, act, 36);
            c.buttonBg = (Image)c.button.targetGraphic;
            c.buttonLabel = c.button.GetComponentInChildren<Text>();
        }

        static CardRefs InfoCard(Transform grid, string name, string kind, string title, string desc, int chips, UnityAction act)
        {
            var c = new CardRefs();
            var card = Card(grid, GD.Card, name);
            c.kind = Kit.T(card, kind, 12, GD.Muted, TextAnchor.UpperLeft, Art.Bold);
            c.kind.gameObject.SetActive(kind.Length > 0 || chips > 1);
            c.title = Kit.T(card, title, 16, GD.Text, TextAnchor.UpperLeft, Art.Bold);
            c.desc = Kit.T(card, desc, 12, GD.Muted, TextAnchor.UpperLeft);
            c.cost = Chips(card, chips, "Cost");
            Finish(c, card, "교환하기", GD.Accent, act);
            return c;
        }

        static CardRefs TradeCard(Transform grid, string name, UnityAction act)
        {
            var c = new CardRefs();
            var card = Card(grid, GD.TradeBg, name);
            c.kind = Kit.T(card, "내주는 것", 12, GD.Muted, TextAnchor.UpperLeft, Art.Bold);
            c.cost = Chips(card, 2, "Give");
            c.subLabel = Kit.T(card, "받는 것", 12, GD.Muted, TextAnchor.UpperLeft, Art.Bold);
            c.get = Chips(card, 2, "Get");
            Finish(c, card, "교환하기", TradeBtn, act);
            return c;
        }
    }
}
