using System;
using UnityEngine;

namespace Kingdoms
{
    sealed class KingdomAudio : MonoBehaviour
    {
        const int SampleRate = 22050;
        KingdomAudioSettings volumes;
        AudioSource effects, ambience;
        AudioClip click, placed, completed, unlock, wind;

        void Awake()
        {
            effects = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            click = MakeClip("Menu click", .055f, (t, noise) =>
                (.24f * noise + .76f * Wave(360, t)) * Math.Exp(-t * 48));
            placed = MakeClip("Placement", .23f, (t, noise) =>
                (.22f * noise + .60f * Wave(120, t) + .18f * Wave(242, t)) * Math.Exp(-t * 15));
            completed = MakeClip("Construction complete", .52f, (t, _) =>
                .54f * Bell(t, 0, 392) + .39f * Bell(t, .10, 587.33));
            unlock = MakeClip("Milestone", .85f, (t, _) =>
                .62f * Bell(t, 0, 392) + .47f * Bell(t, .12, 493.88) + .43f * Bell(t, .25, 587.33));
        }

        public void StartAmbience(KingdomAudioSettings settings)
        {
            volumes = settings;
            if (ambience || !Application.isPlaying) return;
            ambience = gameObject.AddComponent<AudioSource>();
            ambience.playOnAwake = false;
            ambience.loop = true;
            ambience.volume = volumes ? volumes.ValleyWind : KingdomAudioSettings.DefaultValleyWind;
            ambience.clip = wind = MakeWind();
            ambience.Play();
        }

        public void Click() => Play(click, volumes ? volumes.MenuClick : KingdomAudioSettings.DefaultMenuClick);
        public void Place() => Play(placed, volumes ? volumes.BuildingPlacement : KingdomAudioSettings.DefaultPlacement);
        public void CompleteWork() => Play(completed, volumes ? volumes.ConstructionComplete : KingdomAudioSettings.DefaultConstructionComplete);
        public void Unlock() => Play(unlock, volumes ? volumes.LevelUpAndUnlock : KingdomAudioSettings.DefaultMilestone);

        void Play(AudioClip clip, float volume)
        {
            if (effects && clip && volume > 0f) effects.PlayOneShot(clip, volume);
        }

        static AudioClip MakeClip(string name, float seconds, Func<double, double, double> sample)
        {
            var random = new System.Random(6193);
            var samples = new float[Mathf.CeilToInt(seconds * SampleRate)];
            for (int frame = 0; frame < samples.Length; frame++)
            {
                double t = (double)frame / SampleRate;
                double edge = Math.Min(t, seconds - t);
                double fade = Math.Clamp(edge / .005, 0, 1);
                samples[frame] = (float)(sample(t, random.NextDouble() * 2 - 1) * fade);
            }
            return CreateClip(name, samples);
        }

        static AudioClip MakeWind()
        {
            const int length = 8 * SampleRate, overlap = SampleRate;
            var random = new System.Random(4729);
            var tail = new float[length + overlap];
            double low = 0, gust = 0;
            for (int i = 0; i < tail.Length; i++)
            {
                double t = (double)i / SampleRate;
                double noise = random.NextDouble() * 2 - 1;
                low = low * .96 + noise * .04;
                gust = gust * .996 + noise * .004;
                double swell = .64 + .24 * Wave(.24, t) + .11 * Wave(.43, t);
                tail[i] = (float)((low * .48 + gust * .38) * swell);
            }
            var samples = new float[length];
            Array.Copy(tail, samples, length);
            for (int i = 0; i < overlap; i++)
                samples[i] = Mathf.Lerp(tail[length + i], tail[i], (float)i / overlap);
            return CreateClip("Valley wind", samples);
        }

        static AudioClip CreateClip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static double Wave(double hz, double time) => Math.Sin(2 * Math.PI * hz * time);

        static double Bell(double t, double start, double hz)
        {
            t -= start;
            return t <= 0 ? 0 : Math.Min(1, t / .012) * Math.Exp(-t * 8) *
                (.81 * Wave(hz, t) + .15 * Wave(hz * 2, t) + .04 * Wave(hz * 3, t));
        }

        void OnDestroy()
        {
            if (effects) effects.Stop();
            if (ambience) ambience.Stop();
            Destroy(click);
            Destroy(placed);
            Destroy(completed);
            Destroy(unlock);
            Destroy(wind);
        }
    }
}
