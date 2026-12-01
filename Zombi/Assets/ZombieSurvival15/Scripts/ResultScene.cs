using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ZS15
{
    /// <summary>GameOver / Ending 씬. 기록을 보여주고 다시 하기·처음으로 버튼을 제공합니다.</summary>
    public class ResultScene : MonoBehaviour
    {
        public bool isEnding;
        public Text storyText, daysText, killsText, itemsText, bestText;

        void Start()
        {
            Art.Init();
            int days = isEnding ? GD.DAYS : Mathf.Max(0, RunState.day - 1);
            if (!isEnding)
                storyText.text = "DAY " + RunState.day + (RunState.diedAtNight ? " 밤" : " 낮") + ", 당신의 생존은 여기서 끝났다. " +
                    (RunState.cause == "starve" ? "먹을 것과 마실 것이 부족했다." : "좀비의 손이 닿았다.");
            daysText.text = days.ToString();
            killsText.text = RunState.kills.ToString();
            itemsText.text = RunState.got.ToString();
            bestText.text = Kit.BestStr(RunState.Best);
        }

        public void Retry()
        {
            RunState.NewRun();
            SceneManager.LoadScene(GD.SCENE_GAME);
        }

        public void ToTitle()
        {
            RunState.active = false;
            SceneManager.LoadScene(GD.SCENE_TITLE);
        }

        /// <summary>에디터 빌더가 GameOver / Ending 씬을 만들 때 호출</summary>
        public void BuildInEditor(Canvas canvas, bool ending)
        {
            isEnding = ending;
            var ov = Kit.MakeOverlay(canvas.transform, ending ? "Ending Panel" : "GameOver Panel", 460);
            var p = ov.panel;
            Kit.LE(Kit.T(p, ending ? "구조 성공" : "사망", 56, ending ? GD.Text : GD.Danger, TextAnchor.MiddleCenter, Art.Title), 66);
            storyText = Kit.T(p, ending
                ? "열다섯 번째 밤이 지나고, 멀리서 헬기 소리가 들려온다. 당신은 끝까지 살아남았다."
                : "당신의 생존은 여기서 끝났다.", 15, GD.Text, TextAnchor.MiddleCenter);
            storyText.gameObject.name = "Story";
            var row = Kit.HRow(p, 74, 10, TextAnchor.MiddleCenter, true);
            row.gameObject.name = "Stats";
            daysText = Box(row.transform, "생존 일수");
            killsText = Box(row.transform, "처치한 좀비");
            itemsText = Box(row.transform, "주운 물자");
            var row2 = Kit.HRow(p, 54, 10, TextAnchor.MiddleCenter, true);
            Kit.Btn(row2.transform, "다시 하기", GD.Accent, GD.OnAccent, 18, Retry, 54);
            Kit.Btn(row2.transform, "처음으로", GD.Soft, GD.Text, 18, ToTitle, 54);
            bestText = Kit.T(p, "", 13, GD.Muted, TextAnchor.MiddleCenter);
            ov.go.SetActive(true);
        }

        static Text Box(Transform p, string label)
        {
            var bg = Kit.Box(p, GD.Soft, 1.6f, false, label);
            Kit.VGroup(bg.gameObject, 8, 0);
            var num = Kit.T(bg.transform, "0", 30, GD.Text, TextAnchor.MiddleCenter, Art.Title); Kit.LE(num, 38);
            Kit.T(bg.transform, label, 12, GD.Muted, TextAnchor.MiddleCenter);
            return num;
        }
    }
}
