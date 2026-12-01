using System.Collections.Generic;
using UnityEngine;

namespace ZS15
{
    public enum Res { Food = 0, Water = 1, Med = 2, Scrap = 3, Ammo = 4 }
    public enum Slot { Melee = 0, Gun = 1, Armor = 2, Glove = 3 }

    public class ItemDef { public Res type; public string name; public Color col; public float weight; public string icon; }
    public class ZType { public string id; public int hp; public float sp, r; public Color col; public bool lunge; }

    public class GearLevel
    {
        public string n, d;
        public int dmg, pts;
        public float range, t;
        public bool cleave, spread;
        public Dictionary<Res, int> cost;
    }

    public class GearSlot { public string label; public GearLevel[] list; }

    public class Offer { public Dictionary<Res, int> give, get; public bool done; }

    /// <summary>게임 전체에서 쓰는 수치와 표. 밸런스 조절은 여기서 하면 됩니다.</summary>
    public static class GD
    {
        // ---- 기본 규칙 ----
        public const int DAYS = 15;            // 생존해야 하는 날 수
        public const float DAY_SEC = 120f;     // 하루 길이(초)
        public const float NIGHT_AT = 0.6f;    // 하루의 이 비율이 지나면 밤
        public const float WORLD = 2400f;      // 맵 크기
        public const float PICK_R = 58f;       // 줍기 버튼이 뜨는 거리
        public const float NOISE_R = 540f;     // 줍는 소리가 들리는 거리
        public const float PSPEED = 205f;      // 플레이어 속도
        public const float JR = 58f;           // 가상 스틱 반경
        public const int MAX_HEARTS = 2;       // 하트(2대 맞으면 사망)
        public const float REF_W = 480f, REF_H = 854f; // 화면 비율(세로 480x854)

        // 씬 이름 (Build Settings에 등록된 이름과 같아야 함)
        public const string SCENE_TITLE = "Title", SCENE_GAME = "Game", SCENE_CAMP = "Camp",
            SCENE_GAMEOVER = "GameOver", SCENE_ENDING = "Ending";

        public static Color C(string hex) { Color c; ColorUtility.TryParseHtmlString(hex, out c); return c; }

        // ---- 색상 팔레트 (해 질 녘 폐허 도시) ----
        public static readonly Color
            Ground = C("#2f3338"),     // 카메라 배경, 떠오르는 글자 외곽선
            Grid = C("#3b4046"),
            Decor = C("#5c6168"),
            Road = C("#2a2d31"), RoadEdge = C("#4b5057"), RoadLine = C("#d9b44a"),
            Ink = C("#101317"),        // 캐릭터 외곽선
            Panel = new Color(.08f, .1f, .12f, .92f), PanelLine = C("#343b44"),
            Card = C("#1f252c"), Soft = C("#2a3139"),
            Text = C("#ece6d8"), Muted = C("#9aa3ad"),
            Accent = C("#f2a33a"), OnAccent = C("#1b1408"),
            Danger = C("#ef5350"), Line = C("#3a424b"),
            Stick = C("#9ccc65"), Tap = C("#b388ff"), Orange = C("#e8913a"),
            ArmorCol = C("#9fb0c8"), TradeBg = C("#2b2519"), Warn = C("#4a1f22");

        // 인덱스는 Res 순서와 같아야 합니다.
        public static readonly ItemDef[] Items =
        {
            new ItemDef { type = Res.Food,  name = "통조림", col = C("#e8913a"), weight = 30, icon = "i_food" },
            new ItemDef { type = Res.Water, name = "생수",   col = C("#4fb3e8"), weight = 30, icon = "i_water" },
            new ItemDef { type = Res.Med,   name = "구급약", col = C("#ef5350"), weight = 7,  icon = "i_med" },
            new ItemDef { type = Res.Scrap, name = "고철",   col = C("#b0b8c2"), weight = 28, icon = "i_scrap" },
            new ItemDef { type = Res.Ammo,  name = "탄약",   col = C("#d9b04f"), weight = 14, icon = "i_ammo" },
        };

        public static Res RandomItem()
        {
            float tot = 0; foreach (var d in Items) tot += d.weight;
            float r = Random.value * tot;
            foreach (var d in Items) { r -= d.weight; if (r <= 0) return d.type; }
            return Res.Food;
        }

        public static readonly ZType Walker = new ZType { id = "walker", hp = 2, sp = 52, r = 15, col = C("#5f8a3c"), lunge = true };
        public static readonly ZType Runner = new ZType { id = "runner", hp = 1, sp = 115, r = 13, col = C("#a8743f"), lunge = true };
        public static readonly ZType Tank = new ZType { id = "tank", hp = 7, sp = 36, r = 23, col = C("#56677d"), lunge = false };

        static Dictionary<Res, int> Cost(int scrap = 0, int food = 0, int water = 0, int ammo = 0, int med = 0)
        {
            var d = new Dictionary<Res, int>();
            if (scrap > 0) d[Res.Scrap] = scrap;
            if (food > 0) d[Res.Food] = food;
            if (water > 0) d[Res.Water] = water;
            if (med > 0) d[Res.Med] = med;
            if (ammo > 0) d[Res.Ammo] = ammo;
            return d;
        }

        public static readonly GearLevel[] Melees =
        {
            new GearLevel { n = "주방 칼",     dmg = 1, range = 72,  d = "근접 피해 1" },
            new GearLevel { n = "쇠파이프",    dmg = 2, range = 88,  d = "근접 피해 2, 사거리 증가", cost = Cost(scrap: 3, food: 1) },
            new GearLevel { n = "소방 도끼",   dmg = 3, range = 98,  d = "근접 피해 3, 걷는 좀비를 한 방에", cost = Cost(scrap: 6, water: 2) },
            new GearLevel { n = "개조 마체테", dmg = 3, range = 112, cleave = true, d = "근접 피해 3, 앞쪽 좀비를 한꺼번에 벤다", cost = Cost(scrap: 10, food: 2, water: 2) },
        };
        public static readonly GearLevel[] Guns =
        {
            new GearLevel { n = "낡은 권총",   dmg = 2, range = 320, d = "사격 피해 2" },
            new GearLevel { n = "정비한 권총", dmg = 3, range = 380, d = "사격 피해 3, 사거리 증가", cost = Cost(scrap: 4, water: 1) },
            new GearLevel { n = "산탄총",      dmg = 3, range = 300, spread = true, d = "맞은 좀비 주변까지 함께 피해", cost = Cost(scrap: 8, food: 2) },
            new GearLevel { n = "저격 소총",   dmg = 6, range = 500, d = "사격 피해 6, 아주 긴 사거리", cost = Cost(scrap: 12, food: 2, water: 3) },
        };
        public static readonly GearLevel[] Armors =
        {
            new GearLevel { n = "없음",      pts = 0, d = "맞으면 바로 하트가 깎인다" },
            new GearLevel { n = "가죽 재킷", pts = 1, d = "하루에 공격 1번을 막는다", cost = Cost(scrap: 3, water: 1) },
            new GearLevel { n = "방검 조끼", pts = 2, d = "하루에 공격 2번을 막는다", cost = Cost(scrap: 7, food: 2) },
            new GearLevel { n = "진압복",    pts = 3, d = "하루에 공격 3번을 막는다", cost = Cost(scrap: 12, food: 3, water: 2) },
        };
        public static readonly GearLevel[] Gloves =
        {
            new GearLevel { n = "맨손",      t = 2f,   d = "줍는 데 2초" },
            new GearLevel { n = "작업 장갑", t = 1.4f, d = "줍는 데 1.4초", cost = Cost(scrap: 3) },
            new GearLevel { n = "전술 장갑", t = .9f,  d = "줍는 데 0.9초", cost = Cost(scrap: 6, water: 1) },
        };
        public static readonly GearSlot[] Gear =
        {
            new GearSlot { label = "근접 무기", list = Melees },
            new GearSlot { label = "총",        list = Guns },
            new GearSlot { label = "방어구",    list = Armors },
            new GearSlot { label = "장갑",      list = Gloves },
        };

        public static List<Offer> OfferPool()
        {
            return new List<Offer>
            {
                new Offer { give = Cost(food: 2),          get = Cost(ammo: 6) },
                new Offer { give = Cost(water: 2),         get = Cost(ammo: 6) },
                new Offer { give = Cost(scrap: 3),         get = Cost(med: 1) },
                new Offer { give = Cost(food: 3),          get = Cost(med: 1) },
                new Offer { give = Cost(ammo: 8),          get = Cost(scrap: 3) },
                new Offer { give = Cost(water: 2),         get = Cost(food: 2) },
                new Offer { give = Cost(food: 2),          get = Cost(water: 2) },
                new Offer { give = Cost(scrap: 2),         get = Cost(food: 1, water: 1) },
                new Offer { give = Cost(food: 1, water: 1), get = Cost(scrap: 3) },
            };
        }

        public static string Sub(int d)
        {
            if (d == 1) return "물자를 모으고 밤에 대비하세요";
            if (d == 3) return "빠른 좀비와 밤의 무리가 나타나기 시작했다";
            if (d == 6) return "거대한 좀비가 나타났다";
            if (d == 10) return "좀비가 더 단단해졌다";
            if (d == DAYS) return "마지막 날 — 끝까지 버텨라";
            return "구조까지 " + (DAYS - d + 1) + "일";
        }

        public static string ResName(Res r) { return Items[(int)r].name; }
        public static string ResIcon(Res r) { return Items[(int)r].icon; }
    }
}
