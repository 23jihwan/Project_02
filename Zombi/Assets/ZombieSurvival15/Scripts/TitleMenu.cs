using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ZS15
{
    /// <summary>Title 씬. "생존 시작"을 누르면 Game 씬을 불러옵니다.</summary>
    public class TitleMenu : MonoBehaviour
    {
        public string gameScene = "Game";
        public Text bestText;
        public GameObject panel;

        void Start()
        {
            Art.Init();
            if (panel != null) panel.SetActive(true);
            if (bestText != null) bestText.text = Kit.BestStr(PlayerPrefs.GetInt("zs15_best", 0));
        }

        public void StartGame()
        {
            RunState.NewRun();
            SceneManager.LoadScene(gameScene);
        }

        /// <summary>에디터 빌더가 Title 씬의 UI를 만들 때 호출</summary>
        public void BuildInEditor(Canvas canvas)
        {
            var ov = Kit.MakeOverlay(canvas.transform, "Title Overlay", 460);
            panel = ov.go;
            var p = ov.panel;
            var title = Kit.T(p, "15일", 88, GD.Accent, TextAnchor.MiddleCenter, Art.Title); Kit.LE(title, 96);
            Kit.T(p, "좀비 도시에서 살아남기", 17, GD.Muted, TextAnchor.MiddleCenter, Art.Bold);
            Kit.T(p, "하루는 2분입니다. 낮에 물자를 모아 배낭에 담고, 밤을 넘기면 거점에서 떠돌이 상인과 교환해 무기와 방어구를 강화하세요. 15일을 버티면 구조 헬기가 옵니다. <color=#e5484d><b>좀비에게 두 번 맞으면 죽습니다.</b></color>",
                14, GD.Muted, TextAnchor.MiddleCenter);
            var row = Kit.HRow(p, 158, 8, TextAnchor.MiddleCenter, true);
            Kit.CtrlCard(row.transform, "가상 스틱", GD.Stick, "왼쪽 아래를 누른 채\n끌어서 이동\nPC는 WASD", a =>
            {
                Kit.Center(Kit.Img(a, "ring", Kit.A(GD.Muted, .4f)).rectTransform, new Vector2(-10, 0), new Vector2(46, 46));
                Kit.Center(Kit.Img(a, "circle", GD.Text).rectTransform, new Vector2(-3, 6), new Vector2(22, 22));
                Kit.Center(Kit.Img(a, "circle", GD.Ink).rectTransform, new Vector2(-3, 6), new Vector2(8, 8));
                Kit.Center(Kit.Img(a, "player", Color.white).rectTransform, new Vector2(36, 0), new Vector2(22, 22));
            });
            Kit.CtrlCard(row.transform, "줍기 버튼", GD.Accent, "물자 가까이 가면 등장\n누르면 2초간 줍기\nPC는 E키", a =>
            {
                Kit.Center(Kit.Img(a, "i_food", Color.white).rectTransform, new Vector2(-28, 0), new Vector2(22, 22));
                Kit.Center(Kit.Img(a, "rrect", GD.Accent).rectTransform, new Vector2(16, 0), new Vector2(40, 40));
                var tri = Kit.Img(a, "tri", GD.OnAccent).rectTransform;
                Kit.Center(tri, new Vector2(16, 0), new Vector2(16, 16));
                tri.localRotation = Quaternion.Euler(0, 0, -90);
            });
            Kit.CtrlCard(row.transform, "탭", GD.Tap, "좀비를 탭해 공격\n멀면 사격\n(탄약 소모)", a =>
            {
                Kit.Center(Kit.Img(a, "ring", Kit.A(GD.Accent, .45f)).rectTransform, new Vector2(16, 0), new Vector2(44, 44));
                Kit.Center(Kit.Img(a, "ring", Kit.A(GD.Accent, .7f)).rectTransform, new Vector2(16, 0), new Vector2(28, 28));
                Kit.Center(Kit.Img(a, "z_walker", Color.white).rectTransform, new Vector2(16, 0), new Vector2(24, 24));
                Kit.Center(Kit.Img(a, "player", Color.white).rectTransform, new Vector2(-30, -10), new Vector2(22, 22));
            });
            Kit.Btn(p, "생존 시작", GD.Accent, GD.OnAccent, 18, StartGame, 54);
            bestText = Kit.T(p, "", 13, GD.Muted, TextAnchor.MiddleCenter);
            ov.go.SetActive(true);
        }
    }
}
