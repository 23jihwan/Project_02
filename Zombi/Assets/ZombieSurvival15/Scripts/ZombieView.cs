using UnityEngine;

namespace ZS15
{
    /// <summary>좀비 프리팹의 부품 참조. Prefabs 폴더의 Zombie_*.prefab 에 붙어 있습니다.</summary>
    public class ZombieView : MonoBehaviour
    {
        public string typeId = "walker";
        public Transform bodyT;
        public SpriteRenderer outline, body, eyeL, eyeR, warnRing, warnLine, hpBg, hpFg;
    }
}
