using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ZS15.EditorTools
{
    /// <summary>
    /// 프로젝트를 처음 열면 자동으로 실행되어 다음을 만듭니다.
    ///  - Sprites/*.png (게임 그래픽), Resources/ZS15SpriteLibrary.asset
    ///  - Prefabs/Zombie_*.prefab, Prefabs/Item_*.prefab
    ///  - Scenes/Title.unity, Scenes/Game.unity (Build Settings에 등록)
    ///  - 세로 480x854 화면 설정
    /// 메뉴 ZS15 > 씬 다시 만들기 로 언제든 다시 만들 수 있습니다.
    /// </summary>
    [InitializeOnLoad]
    public static class ZS15Builder
    {
        // 폴더를 어디에 넣어도 동작하도록, 이 스크립트의 위치에서 루트 폴더를 찾음
        static string root;
        static string Root
        {
            get
            {
                if (root == null)
                {
                    root = "Assets/ZombieSurvival15";
                    foreach (var g in AssetDatabase.FindAssets("ZS15Builder t:MonoScript"))
                    {
                        var path = AssetDatabase.GUIDToAssetPath(g).Replace('\\', '/');
                        if (!path.EndsWith("/Editor/ZS15Builder.cs")) continue;
                        root = path.Substring(0, path.Length - "/Editor/ZS15Builder.cs".Length);
                        break;
                    }
                }
                return root;
            }
        }
        static string SpriteDir { get { return Root + "/Sprites"; } }
        static string PrefabDir { get { return Root + "/Prefabs"; } }
        static string SceneDir { get { return Root + "/Scenes"; } }
        static string MatDir { get { return Root + "/Materials"; } }
        static string LibPath { get { return Root + "/Resources/ZS15SpriteLibrary.asset"; } }
        static string TitlePath { get { return SceneDir + "/Title.unity"; } }
        static string GamePath { get { return SceneDir + "/Game.unity"; } }
        static string CampPath { get { return SceneDir + "/Camp.unity"; } }
        static string OverPath { get { return SceneDir + "/GameOver.unity"; } }
        static string EndPath { get { return SceneDir + "/Ending.unity"; } }
        static string[] AllScenes { get { return new[] { TitlePath, GamePath, CampPath, OverPath, EndPath }; } }

        class Prefabs { public ZombieView walker, runner, tank; public ItemView[] items = new ItemView[5]; }

        // 새 씬을 열면 Unity가 사용하지 않는 에셋을 메모리에서 내리므로,
        // 씬마다 스프라이트·폰트·프리팹을 디스크에서 다시 불러온다.
        static UnityEngine.SceneManagement.Scene FreshScene(out Prefabs pf)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Art.ResetCache();
            Art.Init();
            var lib = AssetDatabase.LoadAssetAtPath<SpriteLibrary>(LibPath);
            if (lib != null) Art.UseLibrary(lib);
            pf = new Prefabs();
            pf.walker = LoadPrefab<ZombieView>("Zombie_walker");
            pf.runner = LoadPrefab<ZombieView>("Zombie_runner");
            pf.tank = LoadPrefab<ZombieView>("Zombie_tank");
            for (int i = 0; i < 5; i++) pf.items[i] = LoadPrefab<ItemView>("Item_" + (Res)i);
            return scene;
        }

        static T LoadPrefab<T>(string name) where T : Component
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabDir + "/" + name + ".prefab");
            if (go == null) throw new Exception("프리팹을 찾을 수 없습니다: " + PrefabDir + "/" + name + ".prefab");
            return go.GetComponent<T>();
        }

        static ZS15Builder() { EditorApplication.delayCall += AutoBuild; }

        static void AutoBuild()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            bool all = true;
            foreach (var sc in AllScenes) if (!File.Exists(sc)) all = false;
            if (all) return;
            if (SessionState.GetBool("zs15_autobuilt", false)) return;
            SessionState.SetBool("zs15_autobuilt", true);
            Build(false);
        }

        [MenuItem("ZS15/씬 다시 만들기 (Rebuild Scenes)", false, 1)]
        static void RebuildMenu()
        {
            if (EditorUtility.DisplayDialog("15일 — 씬 다시 만들기",
                "Title / Game / Camp / GameOver / Ending 씬과 프리팹, 스프라이트를 처음 상태로 다시 만듭니다.\n씬에서 직접 수정한 내용은 사라집니다. 계속할까요?", "다시 만들기", "취소"))
                Build(true);
        }

        [MenuItem("ZS15/Game 뷰를 480x854로 맞추기", false, 2)]
        static void GameViewMenu() { SetGameViewSize(); }

        [MenuItem("ZS15/Title 씬 열기", false, 20)]
        static void OpenTitle() { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(TitlePath); }

        [MenuItem("ZS15/Game 씬 열기", false, 21)]
        static void OpenGame() { Open(GamePath); }
        [MenuItem("ZS15/Camp 씬 열기", false, 22)]
        static void OpenCamp() { Open(CampPath); }
        [MenuItem("ZS15/GameOver 씬 열기", false, 23)]
        static void OpenOver() { Open(OverPath); }
        [MenuItem("ZS15/Ending 씬 열기", false, 24)]
        static void OpenEnd() { Open(EndPath); }
        static void Open(string path) { if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(path); }

        // =================================================================
        static void Build(bool interactive)
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                EditorUtility.DisplayProgressBar("15일", "스프라이트 만드는 중", .1f);
                foreach (var d in new[] { SpriteDir, PrefabDir, SceneDir, MatDir, Root + "/Resources" })
                    if (!Directory.Exists(d)) Directory.CreateDirectory(d);

                Art.ResetCache();
                Art.Init();
                var lib = BuildSprites();
                Art.UseLibrary(lib);

                EditorUtility.DisplayProgressBar("15일", "프리팹 만드는 중", .45f);
                MakeZombiePrefab(GD.Walker);
                MakeZombiePrefab(GD.Runner);
                MakeZombiePrefab(GD.Tank);
                for (int i = 0; i < 5; i++) MakeItemPrefab((Res)i);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                EditorUtility.DisplayProgressBar("15일", "Game 씬 만드는 중", .65f);
                BuildGameScene();
                EditorUtility.DisplayProgressBar("15일", "Title 씬 만드는 중", .75f);
                BuildTitleScene();
                EditorUtility.DisplayProgressBar("15일", "Camp 씬 만드는 중", .82f);
                BuildCampScene();
                EditorUtility.DisplayProgressBar("15일", "GameOver / Ending 씬 만드는 중", .9f);
                BuildResultScene(false);
                BuildResultScene(true);

                var list = new List<EditorBuildSettingsScene>();
                foreach (var sc in AllScenes) list.Add(new EditorBuildSettingsScene(sc, true));
                EditorBuildSettings.scenes = list.ToArray();
                ApplyPlayerSettings();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
            finally { EditorUtility.ClearProgressBar(); }

            EditorSceneManager.OpenScene(TitlePath);
            SetGameViewSize();
            EditorUtility.DisplayDialog("15일 — 준비 완료",
                "Scenes 폴더에 Title / Game / Camp / GameOver / Ending 씬을 만들었습니다.\n\nTitle 씬이 열린 상태에서 Play를 누르세요.\nGame 뷰는 480x854로 맞춰 두었습니다.", "확인");
        }

        static void ApplyPlayerSettings()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;
            PlayerSettings.defaultScreenWidth = (int)GD.REF_W;
            PlayerSettings.defaultScreenHeight = (int)GD.REF_H;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
        }

        // =================================================================
        // 스프라이트 → PNG 에셋
        // =================================================================
        static SpriteLibrary BuildSprites()
        {
            var specs = new Dictionary<string, Art.SpriteSpec>();
            foreach (var key in Art.Keys)
            {
                var sp = Art.Spec(key);
                File.WriteAllBytes(SpriteDir + "/" + key + ".png", sp.tex.EncodeToPNG());
                specs[key] = sp;
            }
            AssetDatabase.Refresh();

            var lib = ScriptableObject.CreateInstance<SpriteLibrary>();
            foreach (var key in Art.Keys)
            {
                string path = SpriteDir + "/" + key + ".png";
                var sp = specs[key];
                var imp = (TextureImporter)AssetImporter.GetAtPath(path);
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = sp.ppu;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.filterMode = FilterMode.Bilinear;
                imp.wrapMode = sp.repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                imp.spriteBorder = sp.border;
                var st = new TextureImporterSettings();
                imp.ReadTextureSettings(st);
                st.spriteMeshType = SpriteMeshType.FullRect;
                st.spriteAlignment = (int)SpriteAlignment.Center;
                st.spriteBorder = sp.border;
                imp.SetTextureSettings(st);
                imp.SaveAndReimport();
                lib.keys.Add(key);
                lib.sprites.Add(AssetDatabase.LoadAssetAtPath<Sprite>(path));
                UnityEngine.Object.DestroyImmediate(sp.tex);
            }

            var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (sh != null)
            {
                string mp = MatDir + "/ZS15_SpriteUnlit.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
                if (mat == null) { mat = new Material(sh); AssetDatabase.CreateAsset(mat, mp); }
                lib.spriteMat = mat;
            }

            if (AssetDatabase.LoadAssetAtPath<SpriteLibrary>(LibPath) != null) AssetDatabase.DeleteAsset(LibPath);
            AssetDatabase.CreateAsset(lib, LibPath);
            AssetDatabase.SaveAssets();
            return lib;
        }

        // =================================================================
        // 프리팹
        // =================================================================
        static ZombieView MakeZombiePrefab(ZType ty)
        {
            var go = new GameObject("Zombie_" + ty.id);
            var v = go.AddComponent<ZombieView>();
            v.typeId = ty.id;
            float r = ty.r;
            var t = go.transform;
            v.outline = Kit.SR("shadow", new Color(0, 0, 0, .38f), 15, t, new Vector2(0, -r * .35f), new Vector2(r * 2.4f, r * 1.3f), "Shadow");
            v.warnRing = Kit.SR("ring2", GD.Danger, 19, t, Vector2.zero, Vector2.one * (r * 2 + 12), "Warn Ring");
            v.warnLine = Kit.SR("dash", GD.Danger, 19, t, Vector2.zero, new Vector2(130, 3), "Warn Line");
            v.warnRing.enabled = v.warnLine.enabled = false;
            v.bodyT = new GameObject("Body (플레이어 쪽으로 회전)").transform;
            v.bodyT.SetParent(t, false);
            v.body = Kit.SR("z_" + ty.id, Color.white, 22, v.bodyT, Vector2.zero, Vector2.one * (r * 2.8f), "Sprite");
            var eye = GD.C("#ff3b3b");
            v.eyeL = Kit.SR("circle", eye, 23, v.bodyT, new Vector2(r * .4f, r * .16f), Vector2.one * (r * .26f), "Angry Eye L");
            v.eyeR = Kit.SR("circle", eye, 23, v.bodyT, new Vector2(r * .4f, -r * .16f), Vector2.one * (r * .26f), "Angry Eye R");
            v.eyeL.enabled = v.eyeR.enabled = false;
            v.hpBg = Kit.SR("sq", GD.Ink, 24, t, new Vector2(0, r + 12), new Vector2(r * 2, 4), "HP BG");
            v.hpFg = Kit.SR("sq", GD.Danger, 25, t, new Vector2(0, r + 12), new Vector2(r * 2, 4), "HP");
            v.hpBg.enabled = v.hpFg.enabled = false;
            var pf = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/" + go.name + ".prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return pf.GetComponent<ZombieView>();
        }

        static ItemView MakeItemPrefab(Res type)
        {
            var def = GD.Items[(int)type];
            var go = new GameObject("Item_" + type);
            var v = go.AddComponent<ItemView>();
            v.type = type;
            var t = go.transform;
            Kit.SR("shadow", new Color(0, 0, 0, .35f), 9, t, new Vector2(0, -13), new Vector2(26, 10), "Shadow");
            v.cardT = new GameObject("Floating (위아래로 흔들림)").transform;
            v.cardT.SetParent(t, false);
            Kit.SR("loot", Kit.A(def.col, .4f), 10, v.cardT, Vector2.zero, new Vector2(54, 54), "Glow");
            Kit.SR(def.icon, Color.white, 13, v.cardT, Vector2.zero, new Vector2(28, 28), "Icon");
            v.ring = Kit.SR("ring2", def.col, 11, v.cardT, Vector2.zero, new Vector2(50, 50), "Near Ring");
            v.ring.enabled = false;
            var pf = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/" + go.name + ".prefab");
            UnityEngine.Object.DestroyImmediate(go);
            return pf.GetComponent<ItemView>();
        }

        // =================================================================
        // 씬 공통
        // =================================================================
        static Camera MakeCameras(Vector2 pos)
        {
            var barsGO = new GameObject("Letterbox Camera");
            var bars = barsGO.AddComponent<Camera>();
            bars.clearFlags = CameraClearFlags.SolidColor;
            bars.backgroundColor = GD.C("#0c111b");
            bars.cullingMask = 0;
            bars.depth = -100;
            bars.orthographic = true;

            var camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            var cam = camGO.AddComponent<Camera>();
            camGO.AddComponent<AudioListener>();
            camGO.AddComponent<AspectKeeper>();
            cam.orthographic = true;
            cam.orthographicSize = GD.REF_H / 2f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = GD.Ground;
            cam.nearClipPlane = .1f; cam.farClipPlane = 100f;
            cam.depth = 0;
            cam.transform.position = new Vector3(pos.x, pos.y, -10);
            return cam;
        }

        static readonly float[] RoadY = { 420, 1250, 2020 };
        static readonly float[] RoadX = { 640, 1560 };
        const float RoadW = 150;

        static bool NearRoad(float x, float y, float margin)
        {
            foreach (var ry in RoadY) if (Mathf.Abs(y - ry) < RoadW / 2 + 12 + margin) return true;
            foreach (var rx in RoadX) if (Mathf.Abs(x - rx) < RoadW / 2 + 12 + margin) return true;
            return false;
        }

        static void Road(Transform parent, Vector2 c, float len, bool vertical)
        {
            var r = new GameObject(vertical ? "Road (남북)" : "Road (동서)").transform;
            r.SetParent(parent, false);
            r.localPosition = c;
            if (vertical) r.localRotation = Quaternion.Euler(0, 0, 90);
            Kit.SR("sq", GD.RoadEdge, -93, r, Vector2.zero, new Vector2(len, RoadW + 24), "Sidewalk");
            Kit.SR("sq", GD.Road, -92, r, Vector2.zero, new Vector2(len, RoadW), "Asphalt");
            var lines = new GameObject("Lane Marks").transform; lines.SetParent(r, false);
            for (float x = -len / 2 + 30; x < len / 2; x += 72)
                Kit.SR("dash", Kit.A(GD.RoadLine, .75f), -91, lines, new Vector2(x, 0), new Vector2(36, 4), "Mark");
        }

        static Transform MakeWorld(out Transform decorRoot)
        {
            float W = GD.WORLD;
            var world = new GameObject("World").transform;
            var ground = Kit.SR("ground", Color.white, -100, world, new Vector2(W / 2, W / 2), Vector2.one, "Ground (타일 반복)");
            UnityEngine.Object.DestroyImmediate(ground.GetComponent<SpriteFit>());
            ground.transform.localScale = Vector3.one;
            ground.drawMode = SpriteDrawMode.Tiled;
            ground.size = new Vector2(W, W);

            var roads = new GameObject("Roads").transform; roads.SetParent(world, false);
            foreach (var y in RoadY) Road(roads, new Vector2(W / 2, y), W, false);
            foreach (var x in RoadX) Road(roads, new Vector2(x, W / 2), W, true);

            var border = new GameObject("Map Border").transform; border.SetParent(world, false);
            var bc = Kit.A(GD.Ink, .7f);
            Kit.SR("sq", bc, -80, border, new Vector2(0, W / 2), new Vector2(10, W + 10), "West");
            Kit.SR("sq", bc, -80, border, new Vector2(W, W / 2), new Vector2(10, W + 10), "East");
            Kit.SR("sq", bc, -80, border, new Vector2(W / 2, 0), new Vector2(W + 10, 10), "South");
            Kit.SR("sq", bc, -80, border, new Vector2(W / 2, W), new Vector2(W + 10, 10), "North");

            var decor = new GameObject("Decor (자유롭게 옮기거나 지워도 됩니다)").transform;
            decor.SetParent(world, false);
            decorRoot = decor;
            var rng = new System.Random(15);
            Func<float, float, float> R = (a, b) => a + (float)rng.NextDouble() * (b - a);
            Func<float, Vector2> OffRoad = margin =>
            {
                for (int k = 0; k < 40; k++)
                {
                    var p = new Vector2(R(60, W - 60), R(60, W - 60));
                    if (!NearRoad(p.x, p.y, margin)) return p;
                }
                return new Vector2(R(60, W - 60), R(60, W - 60));
            };
            Func<string, Transform> Group = n => { var g = new GameObject(n).transform; g.SetParent(decor, false); return g; };

            var grass = Group("Grass");
            for (int i = 0; i < 26; i++)
            {
                float sz = R(140, 320);
                var g = Kit.SR("grass", Color.white, -85, grass, OffRoad(sz * .4f), new Vector2(sz, sz * R(.7f, 1f)), "Grass");
                g.transform.localRotation = Quaternion.Euler(0, 0, R(0, 360));
            }
            var puddles = Group("Puddles");
            for (int i = 0; i < 14; i++)
            {
                float sz = R(50, 110);
                var g = Kit.SR("puddle", Color.white, -84, puddles, new Vector2(R(60, W - 60), R(60, W - 60)), new Vector2(sz, sz * .7f), "Puddle");
                g.transform.localRotation = Quaternion.Euler(0, 0, R(0, 360));
            }
            var stains = Group("Old Blood");
            for (int i = 0; i < 10; i++)
            {
                float sz = R(40, 80);
                var g = Kit.SR("blood", Kit.A(Color.white, .6f), -83, stains, new Vector2(R(60, W - 60), R(60, W - 60)), Vector2.one * sz, "Stain");
                g.transform.localRotation = Quaternion.Euler(0, 0, R(0, 360));
            }

            Color[] carCols = { GD.C("#8c3b32"), GD.C("#3f5f7f"), GD.C("#9aa0a6"), GD.C("#6b6f3a"), GD.C("#c9b27a"), GD.C("#3a3d40") };
            var cars = Group("Cars");
            for (int i = 0; i < 30; i++)
            {
                bool vertical = rng.NextDouble() < .4;
                float lane = (rng.NextDouble() < .5 ? -1 : 1) * R(25, 45);
                Vector2 p = vertical ? new Vector2(RoadX[rng.Next(RoadX.Length)] + lane, R(80, W - 80))
                                     : new Vector2(R(80, W - 80), RoadY[rng.Next(RoadY.Length)] + lane);
                float rot = (vertical ? 90 : 0) + (rng.NextDouble() < .5 ? 0 : 180) + R(-14, 14);
                var car = new GameObject("Car").transform;
                car.SetParent(cars, false);
                car.localPosition = p;
                car.localRotation = Quaternion.Euler(0, 0, rot);
                Kit.SR("shadow", new Color(0, 0, 0, .4f), -61, car, new Vector2(-3, -4), new Vector2(98, 54), "Shadow");
                Kit.SR("car", carCols[rng.Next(carCols.Length)], -60, car, Vector2.zero, new Vector2(88, 44), "Body");
            }

            var props = Group("Props");
            string[] kinds = { "crate", "barrel", "debris" };
            for (int i = 0; i < 56; i++)
            {
                string k = kinds[i % 3];
                float sz = k == "crate" ? R(26, 34) : k == "barrel" ? R(22, 26) : R(28, 44);
                var p = OffRoad(20);
                var o = new GameObject(k).transform;
                o.SetParent(props, false);
                o.localPosition = p;
                o.localRotation = Quaternion.Euler(0, 0, R(0, 360));
                Kit.SR("shadow", new Color(0, 0, 0, .35f), -56, o, new Vector2(-3, -4), Vector2.one * (sz * 1.2f), "Shadow");
                Kit.SR(k, Color.white, -55, o, Vector2.zero, Vector2.one * sz, "Sprite");
            }

            // 나무는 캐릭터 위에 그려져 그늘처럼 가림
            var trees = Group("Trees (캐릭터 위에 그려짐)");
            for (int i = 0; i < 34; i++)
            {
                float sz = R(90, 150);
                var p = OffRoad(sz * .35f);
                var o = new GameObject("Tree").transform;
                o.SetParent(trees, false);
                o.localPosition = p;
                Kit.SR("shadow", new Color(0, 0, 0, .35f), -54, o, new Vector2(-10, -12), Vector2.one * sz, "Shadow");
                var c = Kit.SR("tree", new Color(1, 1, 1, .82f), 60, o, Vector2.zero, Vector2.one * sz, "Canopy");
                c.transform.localRotation = Quaternion.Euler(0, 0, R(0, 360));
            }
            return world;
        }

        // =================================================================
        // Game 씬
        // =================================================================
        static void BuildGameScene()
        {
            Prefabs pf;
            var scene = FreshScene(out pf);
            var walker = pf.walker; var runner = pf.runner; var tank = pf.tank; var items = pf.items;
            var center = new Vector2(GD.WORLD / 2, GD.WORLD / 2);
            var cam = MakeCameras(center);
            Transform decor;
            var world = MakeWorld(out decor);

            // 플레이어
            var pT = new GameObject("Player").transform;
            pT.SetParent(world, false);
            pT.localPosition = center;
            Kit.SR("shadow", new Color(0, 0, 0, .4f), 26, pT, new Vector2(0, -6), new Vector2(34, 22), "Shadow");
            var pLetter = Kit.SR("ring", Kit.A(GD.Accent, .55f), 27, pT, Vector2.zero, new Vector2(42, 42), "Marker Ring");
            var pArmor = Kit.SR("ring2", GD.ArmorCol, 28, pT, Vector2.zero, new Vector2(50, 50), "Armor Ring");
            pArmor.enabled = false;
            var pBody = Kit.SR("player", Color.white, 30, pT, Vector2.zero, new Vector2(42, 42), "Sprite (이동 방향으로 회전)");
            var pArrowT = pBody.transform;
            var pSwing = Kit.SR("arc", Kit.A(GD.Accent, .85f), 32, pT, Vector2.zero, Vector2.one, "Melee Swing");
            pSwing.enabled = false;

            var dyn = new GameObject("Dynamic (좀비·효과가 실행 중 여기에 생성됨)").transform;
            dyn.SetParent(world, false);

            // 맵에 미리 놓인 물자 (프리팹 인스턴스 — 자유롭게 옮기거나 추가/삭제 가능)
            var supplies = new GameObject("Supplies (하루 시작 시 놓여 있는 물자)").transform;
            supplies.SetParent(world, false);
            var rng = new System.Random(150);
            Func<float, float, float> R = (a, b) => a + (float)rng.NextDouble() * (b - a);
            for (int i = 0; i < 6; i++)
            {
                float a = R(0, Mathf.PI * 2), d = R(110, 280);
                var v = ((GameObject)PrefabUtility.InstantiatePrefab(items[i % 2 == 1 ? (int)Res.Water : (int)Res.Food].gameObject, supplies)).transform;
                v.localPosition = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
            }
            Res[] pool = { Res.Food, Res.Food, Res.Food, Res.Water, Res.Water, Res.Water, Res.Scrap, Res.Scrap, Res.Scrap, Res.Ammo, Res.Ammo, Res.Med };
            for (int i = 0; i < 40; i++)
            {
                var type = pool[rng.Next(pool.Length)];
                var v = ((GameObject)PrefabUtility.InstantiatePrefab(items[(int)type].gameObject, supplies)).transform;
                v.localPosition = new Vector2(R(80, GD.WORLD - 80), R(80, GD.WORLD - 80));
            }

            // 물자가 다시 생기는 위치
            var pointsRoot = new GameObject("Supply Spawn Points").transform;
            pointsRoot.SetParent(world, false);
            var points = new List<Transform>();
            for (int i = 0; i < 60; i++)
            {
                var pt = new GameObject("Spawn Point " + (i + 1)).transform;
                pt.SetParent(pointsRoot, false);
                pt.localPosition = new Vector2(R(80, GD.WORLD - 80), R(80, GD.WORLD - 80));
                pt.gameObject.AddComponent<SupplyPoint>();
                points.Add(pt);
            }
            var night = Kit.SR("night", new Color(.02f, .03f, .07f, 1f), 100, world, center, Vector2.one * 2000, "Night Overlay (손전등)");
            night.enabled = false;

            // 매니저
            var gmGO = new GameObject("GameManager");
            var gm = gmGO.AddComponent<GameManager>();
            gmGO.AddComponent<AudioSource>().playOnAwake = false;
            var sfx = gmGO.AddComponent<SoundFX>();
            var ui = gmGO.AddComponent<GameUI>();
            gm.cam = cam; gm.ui = ui; gm.sfx = sfx; gm.dynamicRoot = dyn;
            gm.pT = pT; gm.pArrowT = pArrowT; gm.pSwingT = pSwing.transform;
            gm.pBody = pBody; gm.pArmor = pArmor; gm.pLetter = pLetter; gm.pSwing = pSwing; gm.night = night;
            gm.walkerPrefab = walker; gm.runnerPrefab = runner; gm.tankPrefab = tank;
            gm.itemPrefabs = items;
            gm.suppliesRoot = supplies;
            gm.supplyPoints = points.ToArray();

            Kit.MakeEventSystem();
            var canvas = Kit.MakeCanvas(cam);
            ui.BuildInEditor(gm, cam, canvas);

            EditorUtility.SetDirty(gm);
            EditorUtility.SetDirty(ui);
            EditorSceneManager.SaveScene(scene, GamePath);
        }

        // =================================================================
        // Title 씬
        // =================================================================
        static void BuildTitleScene()
        {
            Prefabs pf;
            var scene = FreshScene(out pf);
            var walker = pf.walker; var runner = pf.runner; var items = pf.items;
            var center = new Vector2(GD.WORLD / 2, GD.WORLD / 2);
            var cam = MakeCameras(center);
            Transform decor;
            var world = MakeWorld(out decor);

            // 배경 장식용 좀비/물자
            var bg = new GameObject("Backdrop").transform; bg.SetParent(world, false);
            Place(walker.gameObject, bg, center + new Vector2(-150, 300));
            Place(runner.gameObject, bg, center + new Vector2(170, 340));
            Place(walker.gameObject, bg, center + new Vector2(140, -320));
            Place(items[0].gameObject, bg, center + new Vector2(-170, -280));
            Place(items[1].gameObject, bg, center + new Vector2(-120, -330));
            Place(items[3].gameObject, bg, center + new Vector2(190, 260));

            var menuGO = new GameObject("TitleMenu");
            var menu = menuGO.AddComponent<TitleMenu>();
            Kit.MakeEventSystem();
            var canvas = Kit.MakeCanvas(cam);
            menu.BuildInEditor(canvas);
            EditorUtility.SetDirty(menu);
            EditorSceneManager.SaveScene(scene, TitlePath);
        }

        // =================================================================
        // Camp 씬
        // =================================================================
        static void BuildCampScene()
        {
            Prefabs pf;
            var scene = FreshScene(out pf);
            var items = pf.items;
            var center = new Vector2(GD.WORLD / 2, GD.WORLD / 2);
            var cam = MakeCameras(center);
            Transform decor;
            var world = MakeWorld(out decor);

            // 모닥불과 배낭이 있는 거점 장식
            var camp = new GameObject("Camp Site").transform; camp.SetParent(world, false);
            camp.localPosition = center;
            Kit.SR("grass", GD.C("#c7b08a"), -40, camp, Vector2.zero, new Vector2(300, 260), "Ground Patch");
            Kit.SR("circle", GD.C("#5b4636"), -30, camp, Vector2.zero, new Vector2(56, 56), "Fire Pit");
            Kit.SR("circle", GD.C("#f5a623"), -29, camp, Vector2.zero, new Vector2(34, 34), "Fire");
            Kit.SR("circle", GD.C("#ffe14d"), -28, camp, Vector2.zero, new Vector2(16, 16), "Fire Core");
            var sitter = Kit.SR("player", Color.white, -27, camp, new Vector2(-70, -40), new Vector2(38, 38), "Player");
            sitter.transform.localRotation = Quaternion.Euler(0, 0, 30);
            Place(items[(int)Res.Scrap].gameObject, camp, new Vector2(80, 30));
            Place(items[(int)Res.Ammo].gameObject, camp, new Vector2(110, -20));

            var go = new GameObject("CampScene");
            var cs = go.AddComponent<CampScene>();
            go.AddComponent<AudioSource>().playOnAwake = false;
            cs.sfx = go.AddComponent<SoundFX>();
            Kit.MakeEventSystem();
            var canvas = Kit.MakeCanvas(cam);
            cs.BuildInEditor(canvas);
            EditorUtility.SetDirty(cs);
            EditorSceneManager.SaveScene(scene, CampPath);
        }

        // =================================================================
        // GameOver / Ending 씬
        // =================================================================
        static void BuildResultScene(bool ending)
        {
            Prefabs pf;
            var scene = FreshScene(out pf);
            var walker = pf.walker; var runner = pf.runner; var tank = pf.tank;
            var center = new Vector2(GD.WORLD / 2, GD.WORLD / 2);
            var cam = MakeCameras(center);
            if (!ending) cam.backgroundColor = GD.C("#e9dede");
            Transform decor;
            var world = MakeWorld(out decor);
            var bg = new GameObject("Backdrop").transform; bg.SetParent(world, false);
            if (ending)
            {
                // 착륙장과 헬기 표시
                Kit.SR("circle", GD.C("#c7d2e0"), -40, bg, center + new Vector2(0, 260), new Vector2(170, 170), "Helipad");
                Kit.SR("ring2", Color.white, -39, bg, center + new Vector2(0, 260), new Vector2(140, 140), "Helipad Ring");
                Kit.SR("rrect", GD.Ink, -38, bg, center + new Vector2(0, 260), new Vector2(90, 40), "Helicopter");
                Kit.SR("sq", GD.Ink, -38, bg, center + new Vector2(0, 260), new Vector2(170, 4), "Rotor");
                var pl = Kit.SR("player", Color.white, -27, bg, center + new Vector2(0, -300), new Vector2(38, 38), "Player");
                pl.transform.localRotation = Quaternion.Euler(0, 0, 90);
            }
            else
            {
                Place(walker.gameObject, bg, center + new Vector2(-60, 330));
                Place(runner.gameObject, bg, center + new Vector2(40, 360));
                Place(tank.gameObject, bg, center + new Vector2(150, 300));
                Place(walker.gameObject, bg, center + new Vector2(-150, -330));
                Place(walker.gameObject, bg, center + new Vector2(120, -350));
            }

            var go = new GameObject(ending ? "EndingScene" : "GameOverScene");
            var rs = go.AddComponent<ResultScene>();
            Kit.MakeEventSystem();
            var canvas = Kit.MakeCanvas(cam);
            rs.BuildInEditor(canvas, ending);
            EditorUtility.SetDirty(rs);
            EditorSceneManager.SaveScene(scene, ending ? EndPath : OverPath);
        }

        static void Place(GameObject prefab, Transform parent, Vector2 pos)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localPosition = pos;
            var zv = go.GetComponent<ZombieView>();
            if (zv != null)
            {
                Vector2 d = new Vector2(GD.WORLD / 2, GD.WORLD / 2) - pos;
                zv.bodyT.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            }
        }

        // =================================================================
        // Game 뷰 해상도 480x854 (Unity 내부 API를 사용하므로 실패해도 무시)
        // =================================================================
        static void SetGameViewSize()
        {
            try
            {
                var asm = typeof(Editor).Assembly;
                var sizesType = asm.GetType("UnityEditor.GameViewSizes");
                var singleType = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
                var instance = singleType.GetProperty("instance").GetValue(null, null);
                var groupTypeProp = sizesType.GetProperty("currentGroupType", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance);
                object groupType = groupTypeProp.GetValue(instance, null);
                var group = sizesType.GetMethod("GetGroup").Invoke(instance, new object[] { (int)groupType });
                var groupT = group.GetType();
                int total = (int)groupT.GetMethod("GetTotalCount").Invoke(group, null);
                var getSize = groupT.GetMethod("GetGameViewSize");
                int found = -1;
                for (int i = 0; i < total; i++)
                {
                    var sz = getSize.Invoke(group, new object[] { i });
                    var st = sz.GetType();
                    int w = (int)st.GetProperty("width").GetValue(sz, null);
                    int h = (int)st.GetProperty("height").GetValue(sz, null);
                    int type = Convert.ToInt32(st.GetProperty("sizeType").GetValue(sz, null));
                    if (w == (int)GD.REF_W && h == (int)GD.REF_H && type == 1) { found = i; break; }
                }
                if (found < 0)
                {
                    var sizeT = asm.GetType("UnityEditor.GameViewSize");
                    var enumT = asm.GetType("UnityEditor.GameViewSizeType");
                    var ctor = sizeT.GetConstructor(new[] { enumT, typeof(int), typeof(int), typeof(string) });
                    var newSize = ctor.Invoke(new object[] { Enum.ToObject(enumT, 1), (int)GD.REF_W, (int)GD.REF_H, "15일 480x854" });
                    groupT.GetMethod("AddCustomSize").Invoke(group, new[] { newSize });
                    found = total;
                }
                var gvType = asm.GetType("UnityEditor.GameView");
                var gv = EditorWindow.GetWindow(gvType, false, null, false);
                var sel = gvType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (sel != null) sel.SetValue(gv, found, null);
                else
                {
                    var m = gvType.GetMethod("SizeSelectionCallback", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                    if (m != null) m.Invoke(gv, new object[] { found, null });
                }
            }
            catch (Exception e)
            {
                Debug.Log("[15일] Game 뷰 해상도를 자동으로 바꾸지 못했습니다. Game 뷰 상단의 해상도 메뉴에서 480x854를 직접 추가해 주세요. (" + e.Message + ")");
            }
        }
    }
}
