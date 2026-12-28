using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace RainPost
{
    /// <summary>
    /// Streamed scene music, synthesized rain and tactile cues with Kenney CC0 recordings.
    /// The worker only builds PCM.
    /// Unity objects are created on the main thread, a few clips per frame.
    /// </summary>
    public sealed class PostAudio : IDisposable, IAudioService
    {
        const int Rate = 24000;
        readonly AudioSource rain, delivery, effects;
        readonly Dictionary<string, MusicLayer> layers = new Dictionary<string, MusicLayer>();
        sealed class MusicLayer
        {
            public AudioSource Source;
            public float Fade;
            public int ResumeSample;
        }
        string current;
        bool drawing;
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        // Imported clips belong to Resources, unlike the PCM clips created by Upload.
        readonly Dictionary<string, Recording> recordings = new Dictionary<string, Recording>();
        struct Recording
        {
            public AudioClip Clip;
            public float Gain;
            public float Accent;
        }
        readonly Dictionary<string, float> previous = new Dictionary<string, float>();
        readonly Queue<Sound> ready = new Queue<Sound>();
        bool muted, loaded;
        volatile bool disposed;
        float clock, master = 1f, weather, music;

        public PostAudio(GameObject owner)
        {
            rain = Source(owner, true);
            delivery = Source(owner, false);
            delivery.clip = Resources.Load<AudioClip>("Music/Draw");
            effects = Source(owner, false);
            // Short physical attacks from recordings, with a smaller synthesized tail.
            Record("click",  "click_001",    .29f, .22f);
            Record("select", "select_002",   .18f, .38f);
            Record("tick",   "tick_001",     .23f, .45f);
            Record("card",   "card-slide-2", .40f, .24f);
            Record("stamp",  "card-place-4", .47f, .68f);
            Record("open",   "card-fan-1",   .26f, .58f);
            ThreadPool.QueueUserWorkItem(Build);
        }

        void Record(string id, string file, float gain, float accent)
        {
            var clip = Resources.Load<AudioClip>("Sounds/" + file);
            if (clip) recordings.Add(id, new Recording { Clip = clip, Gain = gain, Accent = accent });
        }

        static AudioSource Source(GameObject owner, bool loop)
        {
            var source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            source.volume = loop ? 0f : 1f;
            return source;
        }

        void Build(object unused)
        {
            try
            {
                foreach (Sound sound in Synthesize())
                {
                    if (disposed) break;
                    lock (ready) ready.Enqueue(sound);
                }
            }
            catch (Exception ex) { lock (ready) ready.Enqueue(new Sound { Error = ex }); }
            finally { lock (ready) ready.Enqueue(null); }
        }

        void Upload()
        {
            for (int i = 0; i < 6; i++)
            {
                Sound sound;
                lock (ready)
                {
                    if (ready.Count == 0) return;
                    sound = ready.Dequeue();
                }
                if (sound == null) { loaded = true; return; }
                if (sound.Error != null) { Debug.LogWarning(sound.Error); continue; }
                AudioClip clip = AudioClip.Create("RainPost/" + sound.Id, sound.Data.Length / sound.Channels,
                    sound.Channels, Rate, false);
                if (!clip || !clip.SetData(sound.Data, 0))
                {
                    if (clip) UnityEngine.Object.Destroy(clip);
                    continue;
                }
                clips.Add(sound.Id, clip);
                if (sound.Channels == 2)
                {
                    rain.clip = clip;
                    rain.Play();
                    return;
                }
            }
        }

        public void SetMuted(bool mute) { muted = mute; }

        void SwitchMusic(string scene)
        {
            current = scene;
            if (!layers.TryGetValue(scene, out var layer))
            {
                var clip = Resources.Load<AudioClip>("Music/" + scene);
                if (!clip) { Debug.LogError("Missing scene music: " + scene); return; }
                layer = new MusicLayer { Source = Source(rain.gameObject, true) };
                layer.Source.clip = clip;
                layers.Add(scene, layer);
            }
            // Reversing a fade should never restart a cue.
            if (layer.Fade > 0f) return;
            layer.Source.timeSamples = layer.ResumeSample;
            layer.Source.Play();
        }

        public void Tick(float unscaledDeltaTime, string scene, bool paused, bool deliveryMusic)
        {
            if (disposed || !rain) return;
            if (!loaded) Upload();
            float dt = Mathf.Clamp(unscaledDeltaTime, 0f, .1f);
            clock += dt;
            if (current != scene) SwitchMusic(scene);
            master = Mathf.MoveTowards(master, muted ? 0f : 1f, 15f * dt);
            bool ending = scene == "Ending";
            weather = Mathf.MoveTowards(weather, ending ? 0f : paused ? .45f : .85f, (ending ? .55f : 1.25f) * dt);
            rain.volume = master * weather;
            effects.volume = master;

            // One cue per envelope flight, independent of how many items follow.
            delivery.volume = master;
            if (drawing != deliveryMusic)
            {
                drawing = deliveryMusic;
                if (drawing) delivery.Play();
                else delivery.Stop();
            }
            float target = drawing ? .08f : paused ? .4f : 1f;
            music = Mathf.MoveTowards(music, target, (drawing ? 5f : 1.5f) * dt);
            foreach (var entry in layers)
            {
                var layer = entry.Value;
                bool active = entry.Key == current;
                if (!active && layer.Fade == 0f) continue;
                var source = layer.Source;
                layer.Fade = Mathf.MoveTowards(layer.Fade, active ? 1f : 0f, 1.8f * dt);
                source.volume = master * music * Mathf.Sqrt(layer.Fade);
                if (!active && layer.Fade == 0f)
                {
                    // Frequent short visits should eventually hear the entire piece.
                    if (entry.Key == "Map" || entry.Key == "Battle" || entry.Key == "Theme")
                        layer.ResumeSample = Mathf.Clamp(source.timeSamples, 0, source.clip.samples - 1);
                    source.Stop();
                }
            }
        }

#if RAINPOST_TESTS
        public Action<AudioClip> PreviewCue;
#endif
        public void Play(string id)
        {
#if RAINPOST_TESTS
            if (PreviewCue!=null && clips.TryGetValue(id,out var preview)) PreviewCue(preview);
#endif
            if (disposed || muted || !effects || string.IsNullOrEmpty(id)) return;
            recordings.TryGetValue(id, out var sample);
            clips.TryGetValue(id, out var clip);
            if (!sample.Clip && !clip) return;
            float last;
            float interval = id == "win" || id == "lose" ? 1.5f : .045f;
            if (previous.TryGetValue(id, out last) && clock - last < interval) return;
            previous[id] = clock;
            if (sample.Clip) effects.PlayOneShot(sample.Clip, sample.Gain);
            if (clip) effects.PlayOneShot(clip, sample.Clip ? sample.Accent : 1f);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (var layer in layers.Values)
            {
                if (!layer.Source) continue;
                layer.Source.Stop();
                UnityEngine.Object.Destroy(layer.Source);
            }
            layers.Clear();
            foreach (var source in new[] { rain, delivery, effects })
            {
                if (!source) continue;
                source.Stop();
                UnityEngine.Object.Destroy(source);
            }
            foreach (var clip in clips.Values) if (clip) UnityEngine.Object.Destroy(clip);
            clips.Clear();
            recordings.Clear();
        }

        sealed class Sound
        {
            public string Id;
            public float[] Data;
            public int Channels;
            public Exception Error;
        }

        static IEnumerable<Sound> Synthesize()
        {
            var random = new System.Random(17042);
            var cues = new Dictionary<string, float[]>();
            Func<string, double, float[]> cue = (id, duration) =>
                cues[id] = new float[(int)(Rate * duration)];

            float[] a = cue("click", .105);
            Rustle(a, random, 0, .045, .52, .26);
            Tone(a, 0, 620, .10, 51);
            a = cue("select", .15);
            Bell(a, 0, 78, .11, 32);
            Rustle(a, random, 0, .024, .43, .14);
            a = cue("card", .19);
            Rustle(a, random, 0, .141, .38, .34);
            Rustle(a, random, .047, .13, .81, .19);
            Tone(a, .088, 225, .072, 48);
            a = cue("open", .48);
            Rustle(a, random, 0, .15, .34, .24);
            Rustle(a, random, .056, .31, .68, .20);
            Rustle(a, random, .185, .19, .28, .18);
            Bell(a, .119, 69, .08, 11);
            a = cue("inspect", .53);
            Bell(a, 0, 81, .097, 12);
            Bell(a, .093, 88, .080, 10);
            Rustle(a, random, 0, .18, .52, .10);
            a = cue("stamp", .29);
            Tone(a, 0, 147, .34, 30);
            Tone(a, .006, 396, .16, 64);
            Rustle(a, random, 0, .072, .68, .53);
            Tone(a, .094, 193, .12, 42);
            Rustle(a, random, .094, .049, .50, .14);
            a = cue("charge0", .72);
            Rustle(a, random, 0, .35, .46, .21);
            Rustle(a, random, .4, .31, .73, .56);
            Bell(a, .28, 86, .052, 9);
            a = cue("charge1", .72);
            for (int i=0; i<3; i++) Tone(a, .14*i, 830+110*i, .092, 33);
            Tone(a, .49, 1390, .068, 11);
            Tone(a, .49, 174, .15, 10);
            a = cue("charge2", .72);
            Bell(a, 0, 51, .12, 4);
            Bell(a, .13, 58, .09, 5);
            Bell(a, .26, 63, .08, 7);
            Rustle(a, random, .45, .26, .35, .46);
            a = cue("block", .52);
            Bell(a, 0, 81, .19, 9);
            Tone(a, 0, 213, .14, 17);
            a = cue("shatter", .45);
            for (int i=0; i<6; i++) Bell(a, .029*i, 86+(i*7)%15, .047, 18);
            a = cue("hit", .34);
            Tone(a, 0, 91, .32, 18);
            Tone(a, .002, 167, .26, 32);
            Rustle(a, random, 0, .185, .18, .66);
            Rustle(a, random, .011, .068, .70, .31);
            a = cue("heal", .84);
            Bell(a, 0, 74, .11, 6);
            Bell(a, .135, 78, .096, 5);
            Bell(a, .27, 81, .08, 6);
            a = cue("turn", .44);
            Rustle(a, random, 0, .25, .38, .21);
            Bell(a, .035, 64, .09, 13);
            Bell(a, .155, 69, .085, 14);
            a = cue("miss", .23);
            Tone(a, 0, 196, .175, 24);
            Tone(a, .065, 146, .14, 25);
            Rustle(a, random, 0, .12, .24, .25);
            a = cue("tick", .089);
            Tone(a, 0, 984, .10, 62);
            Tone(a, .002, 413, .096, 80);
            a = cue("good", .25);
            Bell(a, 0, 81, .135, 19);
            Bell(a, .045, 86, .075, 23);
            a = cue("bonus", .56);
            Bell(a, 0, 78, .126, 8);
            Bell(a, .08, 81, .115, 9);
            Bell(a, .16, 86, .10, 8);
            a = cue("win", 3.1);
            int[] victory = { 50, 57, 62, 66, 69, 76, 74 };
            for (int i = 0; i < victory.Length; i++)
                Bell(a, i * .105 + (i == 6 ? .27 : 0), victory[i], .145 - .009 * i, 1.65);
            a = cue("lose", 2.47);
            Bell(a, 0, 71, .13, 2.7);
            Bell(a, .27, 66, .123, 2.4);
            Bell(a, .65, 62, .097, 2.3);
            Bell(a, .73, 47, .137, 2.0);

            foreach (var pair in cues)
            {
                Taper(pair.Value, 28, Math.Min(960, pair.Value.Length / 4));
                yield return new Sound { Id = pair.Key, Data = pair.Value, Channels = 1 };
            }
            yield return new Sound { Id = "rain", Data = Rain(random), Channels = 2 };
        }

        static double Hz(int key) { return 440 * Math.Pow(2, (key - 69) / 12.0); }

        static void Bell(float[] data, double at, int key, double gain, double decay)
        {
            double f = Hz(key);
            Tone(data, at, f, gain, decay);
            Tone(data, at, f * 2.003, gain * .25, decay * 1.65);
            Tone(data, at, f * 3.008, gain * .12, decay * 2.5);
        }

        // A damped resonator avoids a sine/exponential call for each output sample.
        static void Tone(float[] data, double at, double frequency, double gain, double decay)
        {
            double omega = 2 * Math.PI * frequency / Rate, r = Math.Exp(-decay / Rate);
            double b1 = 2 * r * Math.Cos(omega), b2 = -r * r;
            double now = 0, prev = -gain * Math.Sin(omega) / r;
            int start = (int)(Rate * at);
            for (int i = start; i < data.Length; i++)
            {
                data[i] += (float)(now * Math.Min(1.0, (i - start) / 40.0));
                double next = b1 * now + b2 * prev;
                prev = now;
                now = next;
            }
        }

        static void Rustle(float[] data, System.Random random, double at, double duration, double brightness, double gain)
        {
            int start = (int)(Rate * at), len = (int)(Rate * duration);
            double high = 0, low = 0;
            for (int k = 0; k < len && start + k < data.Length; k++)
            {
                high += brightness * (2 * random.NextDouble() - 1 - high);
                low += .115 * (high - low);
                double x = k / (double)len;
                data[start + k] += (float)((high - low) * gain * Math.Min(1, x * 16) * (1 - x) * (1 - x));
            }
        }

        static void Taper(float[] data, int attack, int release)
        {
            for (int i = 0; i < attack; i++) data[i] *= i / (float)attack;
            for (int i = 0; i < release; i++) data[data.Length - 1 - i] *= i / (float)release;
        }

        static float[] Rain(System.Random random)
        {
            const int frames = (int)(18.37 * Rate), blend = Rate;
            float[] stereo = new float[(frames + blend) * 2];
            double wind = 0, sub = 0;
            double[] roof = new double[2], veil = new double[2];
            for (int i = 0; i < frames + blend; i++)
            {
                wind += .047 * (random.NextDouble() * 2 - 1 - wind);
                sub += .009 * (wind - sub);
                double gust = .93 + .073 * Math.Sin(i * .000043) + .05 * Math.Sin(i * .000079);
                for (int ch = 0; ch < 2; ch++)
                {
                    double x = random.NextDouble() * 2 - 1;
                    roof[ch] += .091 * (x - roof[ch]);
                    veil[ch] += .48 * (x - veil[ch]);
                    stereo[i * 2 + ch] = (float)(gust *
                        (.88 * (wind - sub) + .80 * roof[ch] + .31 * veil[ch] + .084 * x));
                }
            }
            // Small, randomly placed impacts on glass and on the awning.
            for (int drop = 0; drop < 1200; drop++)
            {
                int start = random.Next(frames + blend - 2400);
                int len = random.Next(300, 2100);
                double v = .18 + .69 * random.NextDouble(), pan = random.NextDouble();
                double filter = .13 + .52 * random.NextDouble(), noise = 0;
                double resonance = .25 + .53 * random.NextDouble();
                double omega = 2 * Math.PI * random.Next(450, 2800) / Rate;
                for (int i = 0; i < len; i++)
                {
                    double x = (double)i / len;
                    noise += filter * (random.NextDouble() * 2 - 1 - noise);
                    double sound = (noise + .19 * resonance * Math.Sin(omega * i)) * v *
                        Math.Min(i / 17.0, 1) * (1 - x) * (1 - x) * (1 - x);
                    stereo[(start + i) * 2] += (float)(sound * (1 - pan));
                    stereo[(start + i) * 2 + 1] += (float)(sound * pan);
                }
            }
            // Equal-power crossfade between unrelated noise tails.
            for (int i = 0; i < blend; i++)
            {
                double t = i * Math.PI / (2 * blend);
                for (int c = 0; c < 2; c++)
                {
                    int pos = 2 * i + c;
                    stereo[pos] = (float)(stereo[pos] * Math.Sin(t) + stereo[pos + frames * 2] * Math.Cos(t));
                }
            }
            Array.Resize(ref stereo, frames * 2);
            Level(stereo, .017, .145);
            return stereo;
        }

        static void Level(float[] sound, double rms, double peakLimit)
        {
            double sum = 0, peak = 0;
            foreach (float v in sound) { sum += v * v; peak = Math.Max(peak, Math.Abs(v)); }
            float gain = (float)Math.Min(rms / Math.Sqrt(sum / sound.Length), peakLimit / peak);
            for (int i = 0; i < sound.Length; i++) sound[i] *= gain;
        }
    }
}
