using System.Collections.Generic;
using UnityEngine;

namespace ZS15
{
    /// <summary>에디터에서 생성한 스프라이트 에셋 목록. Sprites 폴더의 PNG를 바꾸면 게임 그래픽이 바뀝니다.</summary>
    public class SpriteLibrary : ScriptableObject
    {
        public List<string> keys = new List<string>();
        public List<Sprite> sprites = new List<Sprite>();
        public Material spriteMat;
    }
}
