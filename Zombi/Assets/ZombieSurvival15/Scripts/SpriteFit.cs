using UnityEngine;

namespace ZS15
{
    /// <summary>
    /// 그림 해상도와 상관없이 오브젝트가 항상 정해진 월드 크기로 보이게 합니다.
    /// Sprites 폴더의 PNG를 크기가 다른 그림으로 바꿔도 게임 속 크기는 그대로 유지됩니다.
    /// 크기를 바꾸고 싶으면 인스펙터의 Size 값을 고치세요.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteFit : MonoBehaviour
    {
        [Tooltip("월드에서 보일 크기 (가로, 세로)")]
        public Vector2 size = new Vector2(32, 32);
        SpriteRenderer sr;
#pragma warning disable 0414
        Sprite last;
#pragma warning restore 0414

        void OnEnable() { Apply(); }
        void OnValidate() { Apply(); }

#if UNITY_EDITOR
        void Update()
        {
            // 에디터에서 그림을 바꾸면 바로 크기를 맞춤 (게임 실행 중에는 동작하지 않음)
            if (!Application.isPlaying && sr != null && sr.sprite != last) Apply();
        }
#endif

        public void Apply()
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null || sr.drawMode != SpriteDrawMode.Simple) return;
            last = sr.sprite;
            Kit.Size(sr, size);
        }
    }
}
