using UnityEngine;

namespace ZS15
{
    /// <summary>물자가 다시 생겨나는 위치. Game 씬의 "Supply Spawn Points" 아래에 있으며 자유롭게 옮기거나 추가할 수 있습니다.</summary>
    public class SupplyPoint : MonoBehaviour
    {
        void OnDrawGizmos()
        {
            Gizmos.color = new Color(.91f, .64f, .24f, .8f);
            Gizmos.DrawWireSphere(transform.position, 16f);
        }
    }
}
