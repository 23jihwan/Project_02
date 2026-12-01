using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ZS15
{
    public enum GState { Title, Play, Paused, Camp, Over, Win }

    public class Zombie
    {
        public GameObject go;
        public Transform tr, bodyT;
        public SpriteRenderer outline, body, eyeL, eyeR, warnRing, warnLine, hpBg, hpFg;
        public ZType type;
        public Vector2 pos, dashDir;
        public int hp, maxhp;
        public float sp, r, flash, wob, wind, dash, lcd, atk;
        public bool dead;
    }

    public class Pickup
    {
        public GameObject go;
        public Transform tr, cardT;
        public SpriteRenderer ring;
        public Res type;
        public Vector2 pos;
        public float bob;
    }

    public class FloatText { public string s; public Vector2 pos; public Color c; public float life; public int size; }
    public class Banner { public string txt, sub; public float life; public bool red; }

    class Particle { public SpriteRenderer sr; public Vector2 p, v; public float life, max; public Color c; }
    class Shot { public SpriteRenderer sr; public float life; }
    class Ripple { public GameObject go; public SpriteRenderer[] rings; public float life; }
    class NoiseRing { public SpriteRenderer sr; public float life; }

    /// <summary>게임의 핵심 로직. Game 씬의 GameManager 오브젝트에 붙어 있습니다.</summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Inst;

        [Header("Scene (씬 빌더가 자동 연결)")]
        public Camera cam;
        public GameUI ui;
        public SoundFX sfx;
        public Transform dynamicRoot;
        public Transform pT, pArrowT, pSwingT;
        public SpriteRenderer pBody, pArmor, pLetter, pSwing, night;

        [Header("Supplies")]
        [Tooltip("하루가 시작될 때 맵에 놓여 있는 물자들 (씬에서 직접 배치)")]
        public Transform suppliesRoot;
        [Tooltip("물자가 다시 생겨나는 위치들")]
        public Transform[] supplyPoints = new Transform[0];

        [Header("Prefabs")]
        public ZombieView walkerPrefab;
        public ZombieView runnerPrefab;
        public ZombieView tankPrefab;
        public ItemView[] itemPrefabs = new ItemView[5]; // Food, Water, Med, Scrap, Ammo 순서

        [HideInInspector] public GState state = GState.Title;
        readonly GameInput ctrl = new GameInput();

        // ---- 진행 상태 ----
        [System.NonSerialized] public int day;
        [System.NonSerialized] public float t;
        [System.NonSerialized] public Vector2 pPos, pFace = Vector2.right;
        [System.NonSerialized] public int hearts, armor, ammo, kills, got;
        [System.NonSerialized] public float hunger, thirst, hurt;
        float invuln, swing, starve;
        public int[] inv { get { return RunState.inv; } }    // Food, Water, Med, Scrap
        public int[] gear { get { return RunState.gear; } }  // Melee, Gun, Armor, Glove
        string cause = "zombie";
        readonly List<Zombie> zs = new List<Zombie>();
        readonly List<Pickup> items = new List<Pickup>();
        public Pickup near, picking;
        [System.NonSerialized] public float pickT;
        float pickTick, pickRing;
        float spawnT, itemT, beatT, shake;
        [System.NonSerialized] public float pulse, danger;
        bool hordeChecked; int hordeLeft; float hordeAng, hordeT;
        public Banner banner;
        public readonly List<FloatText> texts = new List<FloatText>();
        readonly List<Particle> parts = new List<Particle>();
        readonly List<Shot> shots = new List<Shot>();
        readonly List<Ripple> ripples = new List<Ripple>();
        readonly List<NoiseRing> noise = new List<NoiseRing>();
        readonly List<Particle> decals = new List<Particle>();
        [System.NonSerialized] public int best;

        float viewW = GD.REF_W, viewH = GD.REF_H;

        public Camera Cam { get { return cam; } }
        public GameInput Ctrl { get { return ctrl; } }
        public IList<Zombie> Zombies { get { return zs; } }
        public bool Muted { get { return sfx != null && sfx.muted; } }
        public bool IsNight { get { return t / GD.DAY_SEC > GD.NIGHT_AT; } }
        public float PickTime { get { return GD.Gloves[gear[(int)Slot.Glove]].t; } }
        public int ArmorMax { get { return RunState.ArmorMax; } }

        static readonly Color
            EyeAngry = GD.C("#ff3b3b"), ShotCol = GD.C("#ffc83c"), BloodA = GD.C("#7fae4a"), BloodB = GD.C("#6c9a3a"),
            NightCol = new Color(.02f, .03f, .07f, 1f), HitTint = new Color(1f, .55f, .55f, 1f), DashTint = new Color(1f, .4f, .4f, 1f);

        void Awake()
        {
            Inst = this;
            Application.targetFrameRate = 60;
#if !(ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER)
            Input.simulateMouseWithTouches = false;
            Input.multiTouchEnabled = true;
#endif
            Art.Init();
            if (cam == null) cam = Camera.main;
            if (sfx != null) sfx.muted = PlayerPrefs.GetInt("zs15_mute", 0) == 1;
            best = PlayerPrefs.GetInt("zs15_best", 0);
            ctrl.isOverUI = p => ui.IsOverButton(p);
            ctrl.canStartJoy = p =>
            {
                var r = cam.pixelRect;
                return (p.x - r.x) / r.width < .45f && (p.y - r.y) / r.height < .5f && ZombieAt(ScreenToWorld(p), 20) == null;
            };
        }

        void Start() { BeginDay(); }

        void OnApplicationPause(bool paused) { if (paused && state == GState.Play) TogglePause(); }

        Vector2 ScreenToWorld(Vector2 s) { return cam.ScreenToWorldPoint(new Vector3(s.x, s.y, 10f)); }

        void Update()
        {
            ui.Tick();
            cam.orthographicSize = GD.REF_H / 2f;
            viewH = cam.orthographicSize * 2f;
            viewW = viewH * cam.aspect;
            ctrl.uiScale = ui.Scale;
            ctrl.area = cam.pixelRect;

            bool playing = state == GState.Play;
            ctrl.Update(playing);
            if (ctrl.escPressed && (state == GState.Play || state == GState.Paused)) TogglePause();
            if (state == GState.Play)
            {
                foreach (var tp in ctrl.taps) Tap(ScreenToWorld(tp));
                if (ctrl.pickPressed) PressPick();
                Step(Mathf.Min(Time.deltaTime, .05f));
            }
            Render();
            ui.Frame();
        }

        // =================================================================
        // 게임 흐름
        // =================================================================
        /// <summary>Game 씬이 열릴 때마다 하루를 시작 (RunState에서 상태를 불러옴)</summary>
        void BeginDay()
        {
            RunState.EnsureActive();
            day = RunState.day; hearts = RunState.hearts; ammo = RunState.ammo;
            hunger = RunState.hunger; thirst = RunState.thirst;
            kills = RunState.kills; got = RunState.got;
            armor = RunState.ArmorMax;
            t = 0;
            pPos = pT.localPosition; pFace = Vector2.right;
            hurt = invuln = swing = starve = 0;
            cause = "zombie";
            near = null; picking = null;
            spawnT = 3; itemT = 0; beatT = 0; shake = 0; pulse = 0; danger = 0;
            hordeChecked = false; hordeLeft = 0;
            banner = new Banner { txt = "DAY " + day, sub = GD.Sub(day), life = 3 };
            AdoptSupplies();
            ctrl.Reset();
            state = GState.Play;
            ui.HideOverlays();
            ui.SetHud(true);
        }

        // 씬에 배치된 물자를 등록. 날이 갈수록 일부만 남겨 물자를 귀하게 만듦
        void AdoptSupplies()
        {
            if (suppliesRoot == null) return;
            var views = new List<ItemView>(suppliesRoot.GetComponentsInChildren<ItemView>());
            for (int i = views.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); var tmp = views[i]; views[i] = views[j]; views[j] = tmp; }
            int keep = Mathf.RoundToInt(Mathf.Max(14, 40 - (day - 1) * 1.6f));
            int kept = 0;
            foreach (var v in views)
            {
                Vector2 pos = v.transform.position;
                bool nearStart = Vector2.Distance(pos, pPos) < 320;
                if (!nearStart && kept >= keep) { Destroy(v.gameObject); continue; }
                kept++;
                v.ring.enabled = false;
                items.Add(new Pickup { type = v.type, pos = pos, bob = Random.Range(0f, 6f), go = v.gameObject, tr = v.transform, cardT = v.cardT, ring = v.ring });
            }
        }

        void SaveRun()
        {
            RunState.day = day; RunState.hearts = hearts; RunState.ammo = ammo;
            RunState.hunger = hunger; RunState.thirst = thirst;
            RunState.kills = kills; RunState.got = got;
            RunState.cause = cause; RunState.diedAtNight = IsNight;
        }

        public void TogglePause()
        {
            if (state == GState.Play) { state = GState.Paused; ui.ShowPause(true); }
            else if (state == GState.Paused) { state = GState.Play; ui.ShowPause(false); }
            ctrl.Reset();
        }

        public void QuitToTitle()
        {
            state = GState.Title;
            RunState.active = false;
            SceneManager.LoadScene(GD.SCENE_TITLE);
        }

        public void ToggleMute()
        {
            sfx.muted = !sfx.muted;
            PlayerPrefs.SetInt("zs15_mute", sfx.muted ? 1 : 0);
            PlayerPrefs.Save();
            if (!sfx.muted) sfx.Play("click");
        }

        void EndGame(bool win)
        {
            state = win ? GState.Win : GState.Over;
            picking = null;
            SaveRun();
            RunState.RecordBest(win ? GD.DAYS : day - 1);
            ctrl.Reset();
            ui.SetHud(false);
            sfx.Play(win ? "buy" : "hurt");
            StartCoroutine(LoadAfter(win ? GD.SCENE_ENDING : GD.SCENE_GAMEOVER, win ? .6f : 1.3f));
        }

        void GoToCamp()
        {
            state = GState.Camp;
            picking = null; shake = 0;
            SaveRun();
            ctrl.Reset();
            ui.SetHud(false);
            sfx.Play("got");
            StartCoroutine(LoadAfter(GD.SCENE_CAMP, .4f));
        }

        System.Collections.IEnumerator LoadAfter(string scene, float delay)
        {
            yield return new WaitForSeconds(delay);
            SceneManager.LoadScene(scene);
        }

        // =================================================================
        // 월드 생성
        // =================================================================
        SpriteRenderer SR(string spr, Color c, int order, Transform parent, Vector2 lp, Vector2 size, string name = null)
        {
            return Kit.SR(spr, c, order, parent, lp, size, name);
        }

        static Color A(Color c, float a) { c.a = a; return c; }

        void SpawnItem(bool anywhere)
        {
            float x, y; int tries = 0;
            do
            {
                if (supplyPoints != null && supplyPoints.Length > 0)
                {
                    var sp = supplyPoints[Random.Range(0, supplyPoints.Length)];
                    Vector2 b = sp != null ? (Vector2)sp.position : new Vector2(GD.WORLD / 2, GD.WORLD / 2);
                    x = Mathf.Clamp(b.x + Random.Range(-24f, 24f), 30, GD.WORLD - 30);
                    y = Mathf.Clamp(b.y + Random.Range(-24f, 24f), 30, GD.WORLD - 30);
                }
                else { x = Random.Range(60f, GD.WORLD - 60); y = Random.Range(60f, GD.WORLD - 60); }
                tries++;
            }
            while (!anywhere && Mathf.Abs(x - pPos.x) < viewW * .55f && Mathf.Abs(y - pPos.y) < viewH * .55f && tries < 25);
            AddItem(new Vector2(x, y), GD.RandomItem());
        }

        Pickup AddItem(Vector2 pos, Res type)
        {
            var v = Instantiate(itemPrefabs[(int)type], dynamicRoot);
            v.transform.localPosition = pos;
            v.ring.enabled = false;
            var it = new Pickup { type = type, pos = pos, bob = Random.Range(0f, 6f), go = v.gameObject, tr = v.transform, cardT = v.cardT, ring = v.ring };
            items.Add(it);
            return it;
        }

        void RemoveItem(Pickup it) { items.Remove(it); if (it.go != null) Destroy(it.go); }

        void SpawnZombie(float angle, bool useAngle)
        {
            float a = useAngle ? angle + Random.Range(-.35f, .35f) : Random.Range(0f, Mathf.PI * 2f);
            float R = Mathf.Sqrt(viewW * viewW + viewH * viewH) * .55f + Random.Range(30f, 140f);
            var pos = new Vector2(Mathf.Clamp(pPos.x + Mathf.Cos(a) * R, 10, GD.WORLD - 10), Mathf.Clamp(pPos.y + Mathf.Sin(a) * R, 10, GD.WORLD - 10));
            if (Vector2.Distance(pos, pPos) < 240) return;

            float rv = Random.value;
            ZType ty = GD.Walker;
            if (day >= 6 && rv < .10f + day * .008f) ty = GD.Tank;
            else if (day >= 3 && rv < .38f) ty = GD.Runner;
            float mul = 1f + (day - 1) * .045f;
            int hp = ty.hp + (day >= 10 && ty != GD.Runner ? 1 : 0);

            var z = new Zombie
            {
                type = ty, pos = pos, hp = hp, maxhp = hp, r = ty.r,
                sp = ty.sp * mul * Random.Range(.9f, 1.1f) * (IsNight ? 1.12f : 1f),
                lcd = Random.Range(.5f, 2f), wob = Random.Range(0f, 6f)
            };
            var prefab = ty == GD.Tank ? tankPrefab : ty == GD.Runner ? runnerPrefab : walkerPrefab;
            var v = Instantiate(prefab, dynamicRoot);
            v.transform.localPosition = pos;
            z.go = v.gameObject; z.tr = v.transform; z.bodyT = v.bodyT;
            z.outline = v.outline; z.body = v.body; z.eyeL = v.eyeL; z.eyeR = v.eyeR;
            z.warnRing = v.warnRing; z.warnLine = v.warnLine; z.hpBg = v.hpBg; z.hpFg = v.hpFg;
            z.warnRing.enabled = z.warnLine.enabled = false;
            z.hpBg.enabled = z.hpFg.enabled = false;
            zs.Add(z);
        }

        // =================================================================
        // 효과
        // =================================================================
        void Txt(string s, Vector2 pos, Color c, int size = 15)
        {
            if (string.IsNullOrEmpty(s)) return;
            texts.Add(new FloatText { s = s, pos = pos, c = c, life = 1f, size = size });
        }

        void Burst(Vector2 p, Color c, int n, float sp = 180f)
        {
            for (int i = 0; i < n; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f), v = Random.Range(40f, sp), sz = Random.Range(4f, 9f);
                var sr = SR("circle", c, 40, dynamicRoot, p, new Vector2(sz, sz), "fx");
                float life = Random.Range(.3f, .6f);
                parts.Add(new Particle { sr = sr, p = p, v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * v, life = life, max = .6f, c = c });
            }
        }

        void AddShot(Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            var sr = SR("sq", ShotCol, 41, dynamicRoot, (a + b) / 2, new Vector2(d.magnitude, 3), "shot");
            sr.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            shots.Add(new Shot { sr = sr, life = .12f });
            var mz = SR("muzzle", Color.white, 42, dynamicRoot, a, new Vector2(22, 22), "muzzle");
            mz.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(0f, 90f));
            parts.Add(new Particle { sr = mz, p = a, v = Vector2.zero, life = .07f, max = .07f, c = Color.white });
        }

        void AddRipple(Vector2 p)
        {
            var go = new GameObject("ripple");
            go.transform.SetParent(dynamicRoot, false);
            go.transform.localPosition = p;
            var rs = new SpriteRenderer[3];
            for (int i = 0; i < 3; i++) rs[i] = SR("ring", GD.Accent, 42, go.transform, Vector2.zero, Vector2.one);
            ripples.Add(new Ripple { go = go, rings = rs, life = .45f });
        }

        void AddNoise(Vector2 p)
        {
            var sr = SR("ring", A(GD.Danger, .35f), 8, dynamicRoot, p, Vector2.one * 60, "noise");
            noise.Add(new NoiseRing { sr = sr, life = 1f });
        }

        // =================================================================
        // 행동
        // =================================================================
        Zombie ZombieAt(Vector2 w, float pad)
        {
            Zombie bz = null; float bd = 1e9f;
            foreach (var z in zs)
            {
                float d = Vector2.Distance(w, z.pos);
                if (d < z.r + pad && d < bd) { bd = d; bz = z; }
            }
            return bz;
        }

        void CancelPick(string msg)
        {
            if (picking == null) return;
            picking = null;
            sfx.Play("cancel");
            if (msg != null) Txt(msg, pPos + Vector2.up * 38, GD.Danger, 13);
        }

        public void PressPick()
        {
            if (state != GState.Play) return;
            if (picking != null) { CancelPick("줍기 취소"); return; }
            if (near != null) { picking = near; pickT = 0; pickTick = 0; pickRing = 0; }
        }

        void Tap(Vector2 w)
        {
            AddRipple(w);
            var z = ZombieAt(w, 26);
            if (z == null) return;
            CancelPick("줍기 취소");
            Vector2 dv = z.pos - pPos;
            float d = dv.magnitude;
            Vector2 u = d > .001f ? dv / d : Vector2.right;
            pFace = u;
            var ml = GD.Melees[gear[(int)Slot.Melee]];
            var gn = GD.Guns[gear[(int)Slot.Gun]];
            if (d <= ml.range + z.r)
            {
                swing = .2f; sfx.Play("swing");
                Hit(z, ml.dmg);
                if (ml.cleave)
                    foreach (var o in zs)
                        if (o != z && !o.dead && Vector2.Distance(o.pos, pPos) <= ml.range + o.r && Vector2.Dot(o.pos - pPos, u) > 0) Hit(o, ml.dmg);
            }
            else if (d <= gn.range)
            {
                if (ammo > 0)
                {
                    ammo--; sfx.Play("shot");
                    AddShot(pPos + u * 18, z.pos);
                    Hit(z, gn.dmg);
                    if (gn.spread)
                        foreach (var o in zs)
                            if (o != z && !o.dead && Vector2.Distance(o.pos, z.pos) < 75) { AddShot(pPos + u * 18, o.pos); Hit(o, gn.dmg - 1); }
                }
                else Txt("탄약 없음 — 가까이서 공격", pPos + Vector2.up * 34, GD.Danger, 13);
            }
            else Txt("너무 멀어요", w + Vector2.up * 22, GD.Muted);
            CleanDead();
        }

        void Hit(Zombie z, int dmg)
        {
            if (z.dead) return;
            Vector2 dv = z.pos - pPos;
            float d = Mathf.Max(dv.magnitude, .001f);
            z.hp -= dmg; z.flash = .12f; z.wind = 0; z.dash = 0; z.lcd = Mathf.Max(z.lcd, .8f);
            float kb = z.type == GD.Tank ? 8 : 30;
            z.pos += dv / d * kb;
            Burst(z.pos, BloodA, 6, 140);
            if (z.hp <= 0)
            {
                z.dead = true; kills++;
                sfx.Play("kill");
                Burst(z.pos, BloodB, 16, 220);
                // 바닥에 남는 핏자국 (잠시 뒤 사라짐)
                var bl = SR("blood", Color.white, -44, dynamicRoot, z.pos, Vector2.one * (z.r * 3.2f), "blood");
                bl.transform.localRotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
                decals.Add(new Particle { sr = bl, life = 25f, max = 5f, c = Color.white });
                if (decals.Count > 40) { Destroy(decals[0].sr.gameObject); decals.RemoveAt(0); }
                Burst(z.pos, GD.Ink, 5, 120);
                float drop = z.type == GD.Tank ? .7f : .14f;
                if (Random.value < drop) AddItem(z.pos, Random.value < .55f ? Res.Scrap : GD.RandomItem());
            }
        }

        void CleanDead()
        {
            for (int i = zs.Count - 1; i >= 0; i--)
                if (zs[i].dead) { Destroy(zs[i].go); zs.RemoveAt(i); }
        }

        void HurtPlayer()
        {
            CancelPick(null);
            if (armor > 0)
            {
                armor--; invuln = 1.1f; shake = .22f;
                sfx.Play("block");
                Txt(armor > 0 ? "방어구가 막았다" : "방어구가 부서졌다", pPos + Vector2.up * 40, GD.C("#7c8da6"), 14);
                Burst(pPos, GD.ArmorCol, 12, 180);
            }
            else
            {
                hearts--; invuln = 1.3f; hurt = .6f; shake = .4f; cause = "zombie";
                sfx.Play("hurt");
                if (hearts > 0) Txt("한 번 더 맞으면 끝", pPos + Vector2.up * 40, GD.Danger, 14);
                Burst(pPos, GD.Danger, 14, 200);
            }
            foreach (var o in zs)
            {
                Vector2 dv = o.pos - pPos; float d = Mathf.Max(dv.magnitude, .001f);
                if (d < 110) { o.pos += dv / d * 70; o.wind = 0; o.dash = 0; o.lcd = 1.2f; }
            }
            if (hearts <= 0) EndGame(false);
        }

        void Collect(Pickup it)
        {
            var def = GD.Items[(int)it.type];
            got++;
            if (it.type == Res.Ammo) ammo += 5; else inv[(int)it.type]++;
            sfx.Play("got");
            Txt("+" + def.name + (it.type == Res.Ammo ? " 5발" : ""), it.pos + Vector2.up * 20, def.col);
            Burst(it.pos, def.col, 10, 150);
        }

        // =================================================================
        // 매 프레임 갱신
        // =================================================================
        void Step(float dt)
        {
            t += dt;
            if (t >= GD.DAY_SEC)
            {
                t = GD.DAY_SEC;
                if (day >= GD.DAYS) EndGame(true); else GoToCamp();
                return;
            }

            bool nightNow = IsNight;
            if (nightNow && !hordeChecked)
            {
                hordeChecked = true;
                if (day >= 3 && (day % 5 == 0 || Random.value < .5f))
                {
                    hordeLeft = 5 + day / 2; hordeAng = Random.Range(0f, Mathf.PI * 2f); hordeT = 0;
                    banner = new Banner { txt = "무리가 온다", sub = "화면 가장자리의 붉은 화살표를 보세요", life = 3, red = true };
                    sfx.Play("horde");
                }
            }
            if (hordeLeft > 0)
            {
                hordeT -= dt;
                if (hordeT <= 0) { SpawnZombie(hordeAng, true); hordeLeft--; hordeT = .28f; }
            }

            // 이동
            Vector2 mv = ctrl.joyActive ? ctrl.joyVec : ctrl.keyVec;
            float m = mv.magnitude;
            if (m > 1) { mv /= m; m = 1; }
            if (picking != null && m > .15f) CancelPick("움직여서 줍기 취소");
            if (m > .05f && swing <= 0) pFace = mv / m;
            pPos += mv * GD.PSPEED * dt;
            pPos.x = Mathf.Clamp(pPos.x, 18, GD.WORLD - 18);
            pPos.y = Mathf.Clamp(pPos.y, 18, GD.WORLD - 18);

            // 가장 가까운 물자
            near = null;
            float nd = GD.PICK_R;
            foreach (var it in items)
            {
                float d = Vector2.Distance(it.pos, pPos);
                if (d < nd) { nd = d; near = it; }
            }

            // 줍는 중
            if (picking != null)
            {
                if (!items.Contains(picking) || Vector2.Distance(picking.pos, pPos) > GD.PICK_R + 10) CancelPick(null);
                else
                {
                    pickT += dt; pickTick -= dt; pickRing -= dt;
                    if (pickTick <= 0) { sfx.Play("tick"); pickTick = .25f; }
                    if (pickRing <= 0) { AddNoise(pPos); pickRing = .6f; }
                    if (pickT >= PickTime)
                    {
                        var it = picking; picking = null;
                        Collect(it); RemoveItem(it);
                        if (near == it) near = null;
                    }
                }
            }

            // 배고픔/갈증
            hunger = Mathf.Max(0, hunger - dt * .6f);
            thirst = Mathf.Max(0, thirst - dt * .75f);
            if (hunger < 30 && inv[0] > 0) { inv[0]--; hunger = Mathf.Min(100, hunger + 45); Txt("배낭의 통조림을 먹었다", pPos + Vector2.up * 44, GD.Orange, 13); }
            if (thirst < 30 && inv[1] > 0) { inv[1]--; thirst = Mathf.Min(100, thirst + 50); Txt("배낭의 생수를 마셨다", pPos + Vector2.up * 44, GD.Accent, 13); }
            if (hunger <= 0 || thirst <= 0)
            {
                starve += dt;
                if (starve >= 10)
                {
                    starve = 0; hearts--; hurt = .6f; shake = .25f; cause = "starve";
                    sfx.Play("hurt");
                    Txt(hunger <= 0 ? "굶주림" : "탈수", pPos + Vector2.up * 40, GD.Danger, 15);
                    if (hearts <= 0) { EndGame(false); return; }
                }
            }
            else starve = 0;

            // 좀비 생성
            int cap = 10 + day * 3 + (nightNow ? 12 : 0);
            spawnT -= dt;
            if (spawnT <= 0)
            {
                if (zs.Count < cap)
                {
                    SpawnZombie(0, false);
                    if (nightNow && day >= 4 && Random.value < .45f) SpawnZombie(0, false);
                }
                spawnT = Mathf.Max(.45f, 2.6f - day * .13f) * (nightNow ? .42f : 1f);
            }

            // 좀비 이동/공격
            bool pk = picking != null;
            float closest = 1e9f;
            for (int i = 0; i < zs.Count; i++)
            {
                var z = zs[i];
                Vector2 dv = pPos - z.pos;
                float d = Mathf.Max(dv.magnitude, .001f);
                closest = Mathf.Min(closest, d - z.r);
                z.wob += dt * 7; z.lcd -= dt; z.atk -= dt;
                float minD = z.r + 15;
                float sp = z.sp * (pk && d < GD.NOISE_R ? 1.4f : 1f);
                if (z.wind > 0)
                {
                    z.wind -= dt;
                    if (z.wind <= 0) { z.dash = .32f; z.dashDir = dv / d; }
                }
                else if (z.dash > 0)
                {
                    z.dash -= dt;
                    z.pos += z.dashDir * sp * 3.4f * dt;
                    if (z.dash <= 0) z.lcd = Random.Range(2f, 3.2f);
                }
                else
                {
                    if (z.type.lunge && z.lcd <= 0 && d < 140 && d > minD + 10) { z.wind = .45f; sfx.Play("windup", .8f); }
                    else if (d > minD) { float step = Mathf.Min(sp * dt, d - minD); z.pos += dv / d * step; }
                }
                if (Vector2.Distance(z.pos, pPos) < minD + 3 && invuln <= 0 && z.atk <= 0)
                {
                    z.atk = 1.2f;
                    HurtPlayer();
                    if (state != GState.Play) return;
                }
                z.flash = Mathf.Max(0, z.flash - dt);
            }
            for (int i = 0; i < zs.Count; i++)
                for (int j = i + 1; j < zs.Count; j++)
                {
                    var a = zs[i]; var b = zs[j];
                    Vector2 dv = b.pos - a.pos;
                    float d = Mathf.Max(dv.magnitude, .01f), o = a.r + b.r - d;
                    if (o > 0) { Vector2 push = dv / d * o / 2; a.pos -= push; b.pos += push; }
                }

            // 심장 박동
            danger = Mathf.Max(Mathf.Clamp01(1 - closest / 320f), hearts == 1 ? .35f : 0f);
            beatT -= dt;
            if (danger > 0 && beatT <= 0) { sfx.Play("beat", .35f + .65f * danger); beatT = 1.15f - danger * .6f; pulse = 1; }
            pulse = Mathf.Max(0, pulse - dt * 2.5f);

            // 물자 보충
            float target = Mathf.Max(14, 38 - day * 1.4f);
            itemT -= dt;
            if (items.Count < target && itemT <= 0) { SpawnItem(false); itemT = 1.1f; }

            // 효과 수명
            float damp = Mathf.Pow(.9f, dt * 60f);
            for (int i = parts.Count - 1; i >= 0; i--)
            {
                var q = parts[i];
                q.p += q.v * dt; q.v *= damp; q.life -= dt;
                if (q.life <= 0) { Destroy(q.sr.gameObject); parts.RemoveAt(i); }
            }
            for (int i = decals.Count - 1; i >= 0; i--)
            {
                var q = decals[i];
                q.life -= dt;
                if (q.life <= 0) { Destroy(q.sr.gameObject); decals.RemoveAt(i); }
                else if (q.life < q.max) q.sr.color = A(Color.white, q.life / q.max);
            }
            for (int i = texts.Count - 1; i >= 0; i--)
            {
                texts[i].pos.y += 28 * dt; texts[i].life -= dt * .9f;
                if (texts[i].life <= 0) texts.RemoveAt(i);
            }
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                shots[i].life -= dt;
                if (shots[i].life <= 0) { Destroy(shots[i].sr.gameObject); shots.RemoveAt(i); }
            }
            for (int i = ripples.Count - 1; i >= 0; i--)
            {
                ripples[i].life -= dt;
                if (ripples[i].life <= 0) { Destroy(ripples[i].go); ripples.RemoveAt(i); }
            }
            for (int i = noise.Count - 1; i >= 0; i--)
            {
                noise[i].life -= dt * 1.1f;
                if (noise[i].life <= 0) { Destroy(noise[i].sr.gameObject); noise.RemoveAt(i); }
            }
            if (banner != null) { banner.life -= dt; if (banner.life <= 0) banner = null; }
            hurt = Mathf.Max(0, hurt - dt);
            swing = Mathf.Max(0, swing - dt);
            invuln = Mathf.Max(0, invuln - dt);
            shake = Mathf.Max(0, shake - dt);
        }

        // =================================================================
        // 그리기 (스프라이트 갱신)
        // =================================================================
        void Render()
        {
            float now = Time.time;

            // 카메라
            float hw = viewW / 2, hh = viewH / 2;
            float cx = GD.WORLD <= viewW ? GD.WORLD / 2 : Mathf.Clamp(pPos.x, hw, GD.WORLD - hw);
            float cy = GD.WORLD <= viewH ? GD.WORLD / 2 : Mathf.Clamp(pPos.y, hh, GD.WORLD - hh);
            Vector2 sh = (shake > 0 && state == GState.Play) ? Random.insideUnitCircle * shake * 22f : Vector2.zero;
            cam.transform.position = new Vector3(cx + sh.x, cy + sh.y, -10);

            // 플레이어
            pT.localPosition = pPos;
            bool blink = invuln > 0 && ((int)(now / .08f)) % 2 == 1;
            bool red = hurt > 0 && ((int)(now / .06f)) % 2 == 1;
            float pa = blink ? .4f : 1f;
            pBody.color = red ? new Color(1f, .45f, .45f, pa) : new Color(1f, 1f, 1f, pa);
            pLetter.color = A(GD.Accent, .55f * pa);
            pArmor.enabled = armor > 0;
            float fa = Mathf.Atan2(pFace.y, pFace.x);
            pArrowT.localRotation = Quaternion.Euler(0, 0, fa * Mathf.Rad2Deg);
            if (swing > 0)
            {
                pSwing.enabled = true;
                float prog = 1 - swing / .2f;
                pSwingT.localRotation = Quaternion.Euler(0, 0, (fa - .4f + .7f * prog) * Mathf.Rad2Deg);
                float R = GD.Melees[gear[(int)Slot.Melee]].range * .75f;
                Kit.Size(pSwing, 2f * R / .91f);
            }
            else pSwing.enabled = false;

            // 물자
            foreach (var it in items)
            {
                it.cardT.localPosition = new Vector3(0, Mathf.Sin(now / .32f + it.bob) * 3f, 0);
                bool isNear = it == near || it == picking;
                it.ring.enabled = isNear;
                if (isNear)
                {
                    float rr = 2f * (25f + Mathf.Sin(now / .16f) * 3f);
                    Kit.Size(it.ring, rr);
                    it.ring.color = A(GD.Items[(int)it.type].col, .75f);
                }
            }

            // 좀비
            foreach (var z in zs)
            {
                z.tr.localPosition = z.pos;
                Vector2 dv = pPos - z.pos;
                float a = Mathf.Atan2(dv.y, dv.x);
                // 좀비는 플레이어를 바라보고, 비틀거리며 몸을 흔듦
                float sway = z.wind > 0 ? Random.Range(-6f, 6f) : Mathf.Sin(z.wob) * 9f;
                z.bodyT.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg + sway);
                z.bodyT.localPosition = z.wind > 0 ? (Vector3)(Random.insideUnitCircle * 2f) : Vector3.zero;
                z.body.color = z.flash > 0 ? HitTint : (z.dash > 0 ? DashTint : Color.white);
                bool angry = z.wind > 0 || z.dash > 0;
                z.eyeL.enabled = z.eyeR.enabled = angry;
                if (angry) { z.eyeL.color = EyeAngry; z.eyeR.color = EyeAngry; }

                bool warn = z.wind > 0;
                z.warnRing.enabled = warn; z.warnLine.enabled = warn;
                if (warn)
                {
                    float k = 1 - z.wind / .45f;
                    float rs = 2f * (z.r + 6 + k * 6);
                    Kit.Size(z.warnRing, rs);
                    z.warnRing.color = A(GD.Danger, .5f + .5f * k);
                    Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    z.warnLine.transform.localPosition = dir * 65f;
                    z.warnLine.transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg);
                    z.warnLine.color = A(GD.Danger, .5f + .5f * k);
                }

                bool showHp = z.maxhp > 1 && z.hp < z.maxhp;
                z.hpBg.enabled = z.hpFg.enabled = showHp;
                if (showHp)
                {
                    float frac = Mathf.Clamp01(z.hp / (float)z.maxhp), full = z.r * 2;
                    Kit.Size(z.hpFg, new Vector2(Mathf.Max(.01f, full * frac), 4));
                    z.hpFg.transform.localPosition = new Vector3(-z.r + full * frac / 2, z.r + 9, 0);
                }
            }

            // 효과
            foreach (var q in parts)
            {
                q.sr.transform.localPosition = q.p;
                q.sr.color = A(q.c, Mathf.Clamp01(q.life / q.max));
            }
            foreach (var s in shots) s.sr.color = A(ShotCol, Mathf.Clamp01(s.life / .12f));
            foreach (var rp in ripples)
            {
                float k = 1 - rp.life / .45f;
                for (int i = 0; i < 3; i++)
                {
                    float rad = 2f * (6 + k * 30 + i * 8);
                    Kit.Size(rp.rings[i], rad);
                    rp.rings[i].color = A(GD.Accent, 1 - k);
                }
            }
            foreach (var n in noise)
            {
                float k = 1 - n.life;
                float rad = 2f * (30 + k * (GD.NOISE_R - 30));
                Kit.Size(n.sr, rad);
                n.sr.color = A(GD.Danger, .35f * n.life);
            }

            // 밤
            float ph = t / GD.DAY_SEC, dark = 0;
            if (ph > GD.NIGHT_AT - .06f) dark = Mathf.Clamp01((ph - (GD.NIGHT_AT - .06f)) / .08f);
            if (ph > .96f) dark = Mathf.Min(dark, (1 - ph) / .04f);
            night.enabled = dark > 0;
            if (dark > 0)
            {
                night.transform.localPosition = pPos;
                night.transform.localRotation = Quaternion.Euler(0, 0, fa * Mathf.Rad2Deg); // 손전등이 바라보는 방향
                Kit.Size(night, 2.2f * Mathf.Max(viewW, viewH));
                night.color = A(NightCol, dark);
            }
        }
    }
}
