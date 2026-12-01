using UnityEngine;

namespace ZS15
{
    /// <summary>어떤 화면에서도 480x854(세로) 비율을 유지합니다. 남는 부분은 레터박스로 채웁니다.</summary>
    [RequireComponent(typeof(Camera))]
    public class AspectKeeper : MonoBehaviour
    {
        public float width = GD.REF_W, height = GD.REF_H;
        Camera cam;
        int lw = -1, lh = -1;

        void OnEnable() { cam = GetComponent<Camera>(); Apply(); }

        void Update() { if (Screen.width != lw || Screen.height != lh) Apply(); }

        void Apply()
        {
            if (cam == null) cam = GetComponent<Camera>();
            lw = Screen.width; lh = Screen.height;
            if (lw <= 0 || lh <= 0) return;
            float target = width / height, sa = (float)lw / lh;
            if (sa > target) { float w = target / sa; cam.rect = new Rect((1 - w) / 2f, 0, w, 1); }
            else { float h = sa / target; cam.rect = new Rect(0, (1 - h) / 2f, 1, h); }
        }
    }
}
