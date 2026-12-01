using System.Collections.Generic;
using UnityEngine;

namespace ZS15
{
    /// <summary>씬이 바뀌어도 유지되는 한 판의 진행 상태 (날짜, 하트, 배낭, 장비 등)</summary>
    public static class RunState
    {
        public static bool active;
        public static int day = 1, hearts, ammo, kills, got;
        public static float hunger, thirst;
        public static readonly int[] inv = new int[4];   // Food, Water, Med, Scrap
        public static readonly int[] gear = new int[4];  // Melee, Gun, Armor, Glove
        public static string cause = "zombie";
        public static bool diedAtNight;
        public static List<Offer> offers;
        public static int offersDay = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { active = false; offers = null; offersDay = -1; }

        public static void NewRun()
        {
            active = true;
            day = 1; hearts = GD.MAX_HEARTS; ammo = 6; hunger = 100; thirst = 100;
            inv[0] = 1; inv[1] = 1; inv[2] = 0; inv[3] = 0;
            for (int i = 0; i < 4; i++) gear[i] = 0;
            kills = got = 0; cause = "zombie"; diedAtNight = false;
            offers = null; offersDay = -1;
        }

        public static void EnsureActive() { if (!active) NewRun(); }

        public static int ArmorMax { get { return GD.Armors[gear[(int)Slot.Armor]].pts; } }
        public static bool Has(Res r, int n) { return (r == Res.Ammo ? ammo : inv[(int)r]) >= n; }
        public static void AddRes(Res r, int n) { if (r == Res.Ammo) ammo += n; else inv[(int)r] += n; }
        public static bool CanPay(Dictionary<Res, int> c) { foreach (var kv in c) if (!Has(kv.Key, kv.Value)) return false; return true; }
        public static void Pay(Dictionary<Res, int> c) { foreach (var kv in c) AddRes(kv.Key, -kv.Value); }

        public static int Best { get { return PlayerPrefs.GetInt("zs15_best", 0); } }
        public static void RecordBest(int days)
        {
            if (days > Best) { PlayerPrefs.SetInt("zs15_best", days); PlayerPrefs.Save(); }
        }
    }
}
