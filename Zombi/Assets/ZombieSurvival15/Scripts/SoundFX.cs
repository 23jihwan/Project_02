using System.Collections.Generic;
using UnityEngine;

namespace ZS15
{
    /// <summary>효과음을 코드로 합성합니다. 오디오 파일이 필요 없습니다.</summary>
    public class SoundFX : MonoBehaviour
    {
        const int SR = 44100;
        AudioSource src;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        public bool muted;

        void Awake()
        {
            src = GetComponent<AudioSource>();
            if (src == null) src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            BuildAll();
        }

        public void Play(string name, float vol = 1f)
        {
            if (muted) return;
            AudioClip c;
            if (clips.TryGetValue(name, out c)) src.PlayOneShot(c, Mathf.Clamp01(vol));
        }

        static float[] Buf(float dur) { return new float[(int)(dur * SR)]; }

        // wave: 0 sine, 1 square, 2 saw, 3 triangle
        static void Tone(float[] b, float start, float f0, float dur, int wave, float vol, float f1 = 0f)
        {
            int s0 = (int)(start * SR), n = (int)(dur * SR);
            double ph = 0;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float k = i / (float)n;
                float f = f1 > 0 ? f0 * Mathf.Pow(f1 / f0, k) : f0;
                ph += f / (double)SR;
                float p = (float)(ph - System.Math.Floor(ph));
                float x;
                switch (wave)
                {
                    case 1: x = p < .5f ? 1f : -1f; break;
                    case 2: x = 2f * p - 1f; break;
                    case 3: x = 1f - 4f * Mathf.Abs(p - .5f); break;
                    default: x = Mathf.Sin(2f * Mathf.PI * p); break;
                }
                float env = vol * Mathf.Pow(0.0001f / vol, k) * Mathf.Clamp01(i / (SR * .004f));
                b[s0 + i] += x * env;
            }
        }

        static void Noise(float[] b, float start, float dur, float vol, float cutoff)
        {
            int s0 = (int)(start * SR), n = (int)(dur * SR);
            float a = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / SR), y = 0f;
            var rng = new System.Random(n);
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float x = (float)(rng.NextDouble() * 2.0 - 1.0);
                y += a * (x - y);
                b[s0 + i] += y * vol * 2.2f * (1f - i / (float)n);
            }
        }

        void Add(string name, float[] b)
        {
            for (int i = 0; i < b.Length; i++) b[i] = Mathf.Clamp(b[i], -1f, 1f);
            var c = AudioClip.Create(name, b.Length, 1, SR, false);
            c.SetData(b, 0);
            clips[name] = c;
        }

        void BuildAll()
        {
            float[] b;
            b = Buf(.4f); Tone(b, 0, 58, .14f, 0, .6f, 40); Tone(b, .16f, 52, .12f, 0, .45f, 36); Add("beat", b);
            b = Buf(.4f); Noise(b, 0, .35f, .5f, 700); Tone(b, 0, 120, .3f, 2, .15f, 50); Add("hurt", b);
            b = Buf(.15f); Noise(b, 0, .12f, .4f, 2200); Add("shot", b);
            b = Buf(.1f); Noise(b, 0, .08f, .2f, 1400); Add("swing", b);
            b = Buf(.16f); Tone(b, 0, 150, .14f, 1, .07f, 55); Add("kill", b);
            b = Buf(.06f); Tone(b, 0, 520, .04f, 1, .03f); Add("tick", b);
            b = Buf(.25f); Tone(b, 0, 660, .08f, 3, .15f); Tone(b, .08f, 990, .12f, 3, .15f); Add("got", b);
            b = Buf(.15f); Tone(b, 0, 300, .12f, 3, .1f, 180); Add("cancel", b);
            b = Buf(.32f); Tone(b, 0, 170, .3f, 2, .05f, 95); Add("windup", b);
            b = Buf(1.4f); Tone(b, 0, 90, 1.2f, 2, .1f, 70); Tone(b, .1f, 95, 1.2f, 2, .08f, 72); Add("horde", b);
            b = Buf(.15f); Tone(b, 0, 900, .07f, 1, .06f, 450); Noise(b, 0, .1f, .25f, 3000); Add("block", b);
            b = Buf(.3f); Tone(b, 0, 520, .07f, 3, .12f); Tone(b, .07f, 780, .07f, 3, .12f); Tone(b, .14f, 1040, .12f, 3, .12f); Add("buy", b);
            b = Buf(.12f); Tone(b, 0, 440, .08f, 3, .08f); Add("click", b);
        }
    }
}
