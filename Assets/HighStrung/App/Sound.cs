using System.Collections.Generic;
using HighStrung.Core;
using UnityEngine;

namespace HighStrung.App
{
    /// <summary>
    /// Every sound of the game, computed when it starts. A cord is a simulated string, so a tight one rings high and long, and a
    /// loose one knocks. Each sound comes from the place it is made.
    /// </summary>
    public sealed class Sound : MonoBehaviour
    {
        const float Lowest = 73.42f; // D2, the note of a cord that barely carries anything
        const int Voices = 14;

        readonly List<AudioSource> voices = new List<AudioSource>();
        readonly AudioClip[] plucks = new AudioClip[5], twangs = new AudioClip[5];
        AudioClip knock, snip, thud, glass, swell, tick;
        AudioSource air;
        int next, rate;

        public static Sound Instance { get; private set; }

        public AudioClip Hum { get; private set; }

        void Awake()
        {
            Instance = this;
            rate = AudioSettings.outputSampleRate;
            for (int i = 0; i < plucks.Length; i++)
            {
                float f = Lowest * Mathf.Pow(2, i);
                plucks[i] = Clip($"Pluck {i}", Pluck(f, 2.4f));
                twangs[i] = Clip($"Twang {i}", Twang(f, 1.8f));
            }
            knock = Clip("Knock", Knock());
            snip = Clip("Snip", Snip());
            thud = Clip("Thud", Thud());
            glass = Clip("Glass", Glass());
            swell = Clip("Swell", Swell());
            tick = Clip("Tick", Tick());
            Hum = Clip("Hum", HumLoop());
            for (int i = 0; i < Voices; i++) voices.Add(Voice($"Voice {i}"));
            air = Voice("Air");
            air.clip = Clip("Air", AirLoop());
            air.loop = true;
            air.spatialBlend = 0;
            air.volume = 0;
            air.Play();
        }

        void Update() => air.volume = Mathf.MoveTowards(air.volume, 0.055f + 0.06f * Look.Awake, Time.deltaTime * 0.05f);

        AudioSource Voice(string label)
        {
            var s = new GameObject(label).AddComponent<AudioSource>();
            s.transform.SetParent(transform, false);
            s.playOnAwake = false;
            s.spatialBlend = 1;
            s.dopplerLevel = 0;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.minDistance = 1.9f;
            s.maxDistance = 12;
            return s;
        }

        void Play(AudioClip clip, Vector3 at, float volume, float pitch = 1, float delay = 0)
        {
            var s = voices[next];
            next = (next + 1) % voices.Count;
            s.Stop();
            s.transform.position = at;
            s.clip = clip;
            s.volume = volume;
            s.pitch = pitch;
            if (delay > 0) s.PlayDelayed(delay);
            else s.Play();
        }

        /// <summary>What a link sounds like when it is plucked with this much pull on it, in newtons.</summary>
        public void Link(LinkKind kind, double pull, Vector3 at, float volume = 0.8f, float delay = 0)
        {
            if (!Tuning.Rings(pull))
            {
                Play(knock, at, Mathf.Min(1, volume * 1.25f), kind == LinkKind.Spring ? 1.5f : 1, delay);
                return;
            }
            int note = Tuning.Note(pull), octave = Mathf.Clamp(note / 12, 0, plucks.Length - 1);
            Play((kind == LinkKind.Spring ? twangs : plucks)[octave], at, volume * (kind == LinkKind.Spring ? 0.75f : 1), Mathf.Pow(2, (note - 12 * octave) / 12f), delay);
        }

        public void Snip(Vector3 at) => Play(snip, at, 0.9f, Random.Range(0.96f, 1.05f));
        public void Thud(Vector3 at, float strength) => Play(thud, at, Mathf.Clamp01(strength), Random.Range(0.92f, 1.08f));
        public void Glass(Vector3 at) => Play(glass, at, 0.8f);
        public void Swell(Vector3 at) => Play(swell, at, 0.55f);
        public void Tick(Vector3 at) => Play(tick, at, 0.25f);

        AudioClip Clip(string label, float[] data)
        {
            var c = AudioClip.Create(label, data.Length, 1, rate, false);
            c.SetData(data, 0);
            return c;
        }

        /// <summary>A plucked string: a burst of noise going round a loop one period long, a little duller each time.</summary>
        float[] Pluck(float f, float seconds)
        {
            var random = new System.Random(3);
            var data = new float[(int)(seconds * rate)];
            float period = rate / f;
            int n = (int)period;
            float part = period - n;
            var loop = new float[n + 2];
            float soft = 0;
            for (int i = 0; i < loop.Length; i++)
            {
                // Plucked a fifth of the way along, which takes out every fifth overtone.
                soft = Mathf.Lerp((float)random.NextDouble() * 2 - 1, soft, 0.45f);
                loop[i] = soft;
            }
            int fifth = Mathf.Max(1, n / 5);
            var shaped = new float[loop.Length];
            for (int i = 0; i < loop.Length; i++) shaped[i] = loop[i] - loop[(i + loop.Length - fifth) % loop.Length] * 0.8f;
            loop = shaped;
            float keep = Mathf.Pow(0.001f, 1 / (f * Mathf.Lerp(2.6f, 1.3f, Mathf.InverseLerp(70, 1200, f)))), last = 0;
            int at = 0;
            float body = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float a = loop[at], b = loop[(at + 1) % loop.Length];
                float v = Mathf.Lerp(b, a, part);
                float filtered = keep * (0.62f * v + 0.38f * last);
                last = v;
                loop[at] = filtered;
                at = (at + 1) % loop.Length;
                body += (v - body) * 0.12f;
                data[i] = v * 0.55f + body * 0.9f;
            }
            return Shape(data, 0.002f, 0.25f, 0.85f);
        }

        /// <summary>A coil: the same note with a slow wobble and overtones that don't line up, as in a real spring.</summary>
        float[] Twang(float f, float seconds)
        {
            var data = new float[(int)(seconds * rate)];
            var ratio = new[] { 1f, 2.01f, 2.76f, 4.07f, 5.40f, 7.1f };
            var level = new[] { 0.55f, 0.26f, 0.22f, 0.12f, 0.09f, 0.05f };
            var phase = new float[ratio.Length];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate, wobble = 1 + 0.018f * Mathf.Sin(t * 2 * Mathf.PI * 7.5f) * Mathf.Exp(-t * 1.6f), sum = 0;
                for (int k = 0; k < ratio.Length; k++)
                {
                    phase[k] += f * ratio[k] * wobble / rate;
                    phase[k] -= Mathf.Floor(phase[k]);
                    sum += Mathf.Sin(phase[k] * 2 * Mathf.PI) * level[k] * Mathf.Exp(-t * (1.7f + k * 1.5f));
                }
                data[i] = sum;
            }
            return Shape(data, 0.003f, 0.3f, 0.8f);
        }

        float[] Knock()
        {
            var random = new System.Random(5);
            var data = new float[(int)(0.22f * rate)];
            float low = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                low += ((float)random.NextDouble() * 2 - 1 - low) * 0.07f;
                data[i] = low * 2.2f * Mathf.Exp(-t * 55) + 0.5f * Mathf.Sin(2 * Mathf.PI * (118 - 90 * t) * t) * Mathf.Exp(-t * 34);
            }
            return Shape(data, 0.001f, 0.05f, 0.95f);
        }

        float[] Snip()
        {
            var random = new System.Random(9);
            var data = new float[(int)(0.26f * rate)];
            void Click(float when, float bright, float level)
            {
                float high = 0;
                for (int i = (int)(when * rate); i < data.Length; i++)
                {
                    float t = i / (float)rate - when, noise = (float)random.NextDouble() * 2 - 1;
                    high += (noise - high) * 0.35f;
                    data[i] += level * ((noise - high) * Mathf.Exp(-t * 210) + 0.3f * Mathf.Sin(2 * Mathf.PI * bright * t) * Mathf.Exp(-t * 60) + 0.18f * Mathf.Sin(2 * Mathf.PI * bright * 1.63f * t) * Mathf.Exp(-t * 85));
                }
            }
            // The blades slide, then meet.
            for (int i = 0; i < (int)(0.055f * rate); i++)
            {
                float t = i / (float)rate;
                data[i] += 0.10f * ((float)random.NextDouble() * 2 - 1) * Mathf.Sin(Mathf.PI * t / 0.055f);
            }
            Click(0.052f, 3900, 0.9f);
            Click(0.079f, 2850, 0.45f);
            return Shape(data, 0.001f, 0.04f, 0.8f);
        }

        float[] Thud()
        {
            var random = new System.Random(11);
            var data = new float[(int)(0.5f * rate)];
            float low = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                low += ((float)random.NextDouble() * 2 - 1 - low) * 0.03f;
                data[i] = Mathf.Sin(2 * Mathf.PI * (62 + 38 * Mathf.Exp(-t * 22)) * t) * Mathf.Exp(-t * 11) + low * 1.5f * Mathf.Exp(-t * 30);
            }
            return Shape(data, 0.002f, 0.1f, 0.85f);
        }

        float[] Glass()
        {
            var random = new System.Random(13);
            var data = new float[(int)(1.1f * rate)];
            for (int k = 0; k < 26; k++)
            {
                float when = (float)(random.NextDouble() * random.NextDouble()) * 0.35f, f = 1800 + (float)random.NextDouble() * 5200, level = 0.05f + 0.13f * (float)random.NextDouble(), fall = 14 + 30 * (float)random.NextDouble();
                for (int i = (int)(when * rate); i < data.Length; i++)
                {
                    float t = i / (float)rate - when;
                    data[i] += level * Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * fall);
                }
            }
            return Shape(data, 0.001f, 0.2f, 0.6f);
        }

        float[] Swell()
        {
            var data = new float[(int)(4.5f * rate)];
            var notes = new[] { 146.83f, 220f, 293.66f, 369.99f, 440f, 587.33f };
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate, sum = 0;
                for (int k = 0; k < notes.Length; k++)
                {
                    float rise = Mathf.SmoothStep(0, 1, (t - 0.10f * k) / 0.9f);
                    sum += rise * Mathf.Sin(2 * Mathf.PI * notes[k] * t + 0.35f * Mathf.Sin(2 * Mathf.PI * (4.1f + 0.3f * k) * t)) / (1.6f + 0.6f * k);
                }
                data[i] = sum * Mathf.Exp(-Mathf.Max(0, t - 0.8f) * 0.95f);
            }
            return Shape(data, 0.05f, 0.8f, 0.7f);
        }

        float[] Tick()
        {
            var data = new float[(int)(0.05f * rate)];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                data[i] = Mathf.Sin(2 * Mathf.PI * 1250 * t) * Mathf.Exp(-t * 130);
            }
            return Shape(data, 0.001f, 0.01f, 0.5f);
        }

        /// <summary>The hum of a filament, one second long so that it loops without a seam, and tuned to the scale of the cords.</summary>
        float[] HumLoop()
        {
            var data = new float[rate];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate * 2 * Mathf.PI;
                data[i] = 0.5f * Mathf.Sin(110 * t) + 0.22f * Mathf.Sin(220 * t) + 0.08f * Mathf.Sin(330 * t);
            }
            return data;
        }

        /// <summary>The quiet under everything: a few slow, soft tones that come and go. Every tone fits the loop exactly.</summary>
        float[] AirLoop()
        {
            const int seconds = 24;
            var data = new float[seconds * rate];
            var tones = new[] { 73f, 110f, 146.75f, 220f, 293.5f };
            for (int k = 0; k < tones.Length; k++)
            {
                float f = Mathf.Round(tones[k] * seconds) / seconds;
                int slow = k + 1;
                for (int i = 0; i < data.Length; i++)
                {
                    float t = i / (float)rate, breath = 0.5f - 0.5f * Mathf.Cos(2 * Mathf.PI * slow * t / seconds + k * 1.9f);
                    data[i] += Mathf.Sin(2 * Mathf.PI * f * t) * breath * breath / (1.5f + k);
                }
            }
            float most = 0;
            foreach (float v in data) most = Mathf.Max(most, Mathf.Abs(v));
            for (int i = 0; i < data.Length; i++) data[i] *= 0.6f / most;
            return data;
        }

        /// <summary>Soft start, soft end, and a set loudness.</summary>
        float[] Shape(float[] data, float attack, float release, float peak)
        {
            float most = 1e-6f;
            foreach (float v in data) most = Mathf.Max(most, Mathf.Abs(v));
            int a = Mathf.Max(1, (int)(attack * rate)), r = Mathf.Max(1, (int)(release * rate));
            for (int i = 0; i < data.Length; i++)
                data[i] *= peak / most * Mathf.Min(1, i / (float)a) * Mathf.Min(1, (data.Length - 1 - i) / (float)r);
            return data;
        }
    }
}
