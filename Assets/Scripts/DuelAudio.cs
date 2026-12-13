using UnityEngine;

namespace ParryHero
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class DuelAudio : MonoBehaviour
    {
        AudioSource source;
        AudioClip heavy, flurry, strike, precise, miss;
        long soundedCue = -1;

        void Awake()
        {
            source = GetComponent<AudioSource>();
            heavy = Tone("강타 예고", 150, 76, .31f, .08f);
            flurry = Tone("연타 예고", 1020, 800, .067f, .32f, pulses: 3);
            strike = Tone("패링", 540, 310, .17f, .38f);
            precise = Tone("완벽 패링", 760, 1060, .24f, .45f);
            miss = Tone("피격", 113, 48, .23f, .18f);
        }

        public void BeginRound()
        {
            source.Stop();
            soundedCue = -1;
        }
        public void PresentCue(Duel d)
        {
            if (!d.IsFlashing || d.CueUs == soundedCue) return;
            soundedCue = d.CueUs;
            source.clip = d.Pattern == Attack.Heavy ? heavy : flurry;
            source.Play();
        }
        public void PlayResult(ParryResult hit)
        {
            var clip = hit.Grade == Grade.Miss ? miss : hit.Grade == Grade.Perfect ? precise : strike;
            source.PlayOneShot(clip, hit.Attack == Attack.Heavy ? .8f : .6f);
        }

        static AudioClip Tone(string label, float start, float end, float seconds, float overtone, int pulses = 1)
        {
            const int rate = 24000;
            int length = Mathf.RoundToInt(rate * seconds);
            int spacing = length + Mathf.RoundToInt(rate * .045f);
            var data = new float[length + (pulses - 1) * spacing];
            float phase = 0;
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / length;
                phase += 2 * Mathf.PI * Mathf.Lerp(start, end, t) / rate;
                float envelope = Mathf.Min(1, i / 100f) * Mathf.Exp(-5 * t) * Mathf.Min(1, (length - i) / 90f);
                data[i] = (Mathf.Sin(phase) + overtone * Mathf.Sin(phase * 2.63f)) * envelope * .42f;
            }
            for (int pulse = 1; pulse < pulses; pulse++)
                System.Array.Copy(data, 0, data, pulse * spacing, length);
            var clip = AudioClip.Create(label, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void OnDestroy()
        {
            foreach (var clip in new[] { heavy, flurry, strike, precise, miss })
                if (clip) Destroy(clip);
        }
    }
}
