using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace ZS15
{
    /// <summary>
    /// 터치·마우스·키보드 입력. 화면 왼쪽 아래에서 시작한 터치는 가상 스틱,
    /// 나머지 짧은 터치는 탭으로 처리합니다. 구 Input Manager와 새 Input System 모두 지원합니다.
    /// </summary>
    public class GameInput
    {
        class Ptr { public Vector2 start, last; public float t0, len; public bool joy, ignore; }
        struct Raw { public int id; public Vector2 pos; }

        readonly Dictionary<int, Ptr> ptrs = new Dictionary<int, Ptr>();
        readonly List<Raw> raws = new List<Raw>();
        readonly HashSet<int> seen = new HashSet<int>();
        readonly List<int> ended = new List<int>();

        public bool joyActive;
        int joyId;
        public Vector2 joyBase, joyKnob, joyVec, keyVec;
        public readonly List<Vector2> taps = new List<Vector2>();
        public bool pickPressed, escPressed;
        public float uiScale = 1f;
        public Rect area = new Rect(0, 0, 99999, 99999); // 게임 화면(카메라) 영역, 픽셀 단위
        public Func<Vector2, bool> isOverUI = p => false;
        public Func<Vector2, bool> canStartJoy = p => false;

        public void Reset()
        {
            // 현재 눌려 있는 손가락은 무시 상태로 남겨 둬서, 떼는 순간 탭으로 잘못 인식되지 않게 함
            foreach (var kv in ptrs) { kv.Value.ignore = true; kv.Value.joy = false; }
            joyActive = false; joyVec = Vector2.zero;
            taps.Clear();
        }

        void ReadPointers()
        {
            raws.Clear();
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            bool anyTouch = false;
            var ts = Touchscreen.current;
            if (ts != null)
            {
                foreach (var t in ts.touches)
                {
                    if (!t.press.isPressed) continue;
                    anyTouch = true;
                    raws.Add(new Raw { id = t.touchId.ReadValue(), pos = t.position.ReadValue() });
                }
            }
            var m = Mouse.current;
            if (!anyTouch && m != null && m.leftButton.isPressed) raws.Add(new Raw { id = -1, pos = m.position.ReadValue() });
#else
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                raws.Add(new Raw { id = t.fingerId, pos = t.position });
            }
            if (Input.touchCount == 0 && Input.GetMouseButton(0)) raws.Add(new Raw { id = -1, pos = Input.mousePosition });
#endif
        }

        void ReadKeys()
        {
            Vector2 v = Vector2.zero;
            pickPressed = false; escPressed = false;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1;
                if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1;
                pickPressed = k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame;
                escPressed = k.escapeKey.wasPressedThisFrame;
            }
#else
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) v.x -= 1;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) v.x += 1;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) v.y += 1;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) v.y -= 1;
            pickPressed = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space);
            escPressed = Input.GetKeyDown(KeyCode.Escape); // 안드로이드 뒤로가기 버튼 포함
#endif
            keyVec = v.sqrMagnitude > 1f ? v.normalized : v;
        }

        public void Update(bool active)
        {
            taps.Clear();
            ReadKeys();
            ReadPointers();
            float now = Time.unscaledTime;
            seen.Clear();

            foreach (var r in raws)
            {
                seen.Add(r.id);
                Ptr p;
                if (!ptrs.TryGetValue(r.id, out p))
                {
                    p = new Ptr { start = r.pos, last = r.pos, t0 = now };
                    if (!active || !area.Contains(r.pos) || isOverUI(r.pos)) p.ignore = true;
                    else if (!joyActive && canStartJoy(r.pos))
                    {
                        p.joy = true; joyActive = true; joyId = r.id;
                        joyBase = joyKnob = r.pos; joyVec = Vector2.zero;
                    }
                    ptrs[r.id] = p;
                }
                else
                {
                    p.len += Vector2.Distance(p.last, r.pos);
                    p.last = r.pos;
                    if (p.joy && joyActive && joyId == r.id)
                    {
                        Vector2 d = (r.pos - joyBase) / uiScale;
                        if (d.magnitude > GD.JR) d = d.normalized * GD.JR;
                        joyKnob = joyBase + d * uiScale;
                        joyVec = d.magnitude / GD.JR < .12f ? Vector2.zero : d / GD.JR;
                    }
                }
            }

            ended.Clear();
            foreach (var kv in ptrs) if (!seen.Contains(kv.Key)) ended.Add(kv.Key);
            foreach (var id in ended)
            {
                var p = ptrs[id];
                ptrs.Remove(id);
                if (p.joy) { if (joyActive && joyId == id) { joyActive = false; joyVec = Vector2.zero; } continue; }
                if (!p.ignore && active && p.len / uiScale < 18f && now - p.t0 < .45f) taps.Add(p.start);
            }
        }
    }
}
