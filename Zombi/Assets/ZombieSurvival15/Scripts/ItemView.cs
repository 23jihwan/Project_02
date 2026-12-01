using UnityEngine;

namespace ZS15
{
    /// <summary>물자 프리팹의 부품 참조. Prefabs 폴더의 Item_*.prefab 에 붙어 있습니다.</summary>
    public class ItemView : MonoBehaviour
    {
        public Res type;
        public Transform cardT;
        public SpriteRenderer ring;
    }
}
