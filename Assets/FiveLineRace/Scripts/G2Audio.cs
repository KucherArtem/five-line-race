using System.Collections.Generic;
using UnityEngine;

namespace FiveLineRace
{
    public enum Sfx
    {
        Click,
        Coin,
        Hit,
        Crash,
        Boost,
        Slow,
        Life,
        Start,
        Siren,
        Nitro,
        Jump,
        Split,
        TimeWarp,
        Shield,
        Ram
    }

    /// <summary>
    /// Все звуки и музыка синтезируются кодом при запуске: внешних
    /// аудиофайлов нет, поэтому проект остаётся полностью процедурным.
    /// Громкости музыки и эффектов хранятся отдельно в PlayerPrefs.
    /// </summary>
    public static class G2Audio
    {
        const string SoundKey = "FiveLineRace.Sound";
        const string MusicKey = "FiveLineRace.Music";

        // Частота берётся у аудиовыхода: на Android это обычно 48 кГц.
        // Совпадение частот убирает пересэмплирование и его призвуки.
        static int sampleRate = 44100;

        static AudioSource sfx;
        static AudioSource engine;
        static AudioSource musicA;
        static AudioSource musicB;
        static bool ready;

        // Учёт одновременных эффектов: сумма их пиков не должна выходить
        // за бюджет, иначе микшер клиппирует и звук начинает хрипеть.
        struct Voice
        {
            public float until;
            public float peak;
        }

        static readonly List<Voice> voices = new List<Voice>();
        static readonly Dictionary<AudioClip, float> clipPeaks =
            new Dictionary<AudioClip, float>();

        static AudioClip click;
        static AudioClip coin;
        static AudioClip hit;
        static AudioClip crash;
        static AudioClip boost;
        static AudioClip slow;
        static AudioClip life;
        static AudioClip start;
        static AudioClip siren;
        static AudioClip nitro;
        static AudioClip jump;
        static AudioClip split;
        static AudioClip timeWarp;
        static AudioClip shield;
        static AudioClip ram;

        // Плейлист из трёх треков; звучат по кругу с плавным кроссфейдом.
        static AudioClip[] tracks;
        static float[] trackLength;
        static AudioSource musicActive;
        static AudioSource musicIdle;
        static int trackIndex;
        static int nextTrackIndex;
        static float crossfade = -1f;
        static float trackTimer;
        static float musicGain;
        static bool musicWanted;
        static float musicLevel = 0.38f;

        const float CrossfadeTime = 3.0f;

        public static bool Enabled
        {
            get { return PlayerPrefs.GetInt(SoundKey, 1) != 0; }
        }

        public static bool MusicEnabled
        {
            get { return PlayerPrefs.GetInt(MusicKey, 1) != 0; }
        }

        static bool Ready
        {
            get { return ready && sfx != null && engine != null && musicA != null && musicB != null; }
        }

        /// <summary>Создаёт источники и клипы. Вызывается один раз при старте игры.</summary>
        public static void Init(GameObject host)
        {
            if (Ready) return;

            ready = false;

            // На Android выход обычно 48 кГц; генерируем сразу под него.
            sampleRate = AudioSettings.outputSampleRate;
            if (sampleRate < 22050 || sampleRate > 96000) sampleRate = 44100;
            voices.Clear();
            clipPeaks.Clear();

            sfx = host.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            sfx.spatialBlend = 0f;
            sfx.volume = 0.8f;

            engine = host.AddComponent<AudioSource>();
            engine.playOnAwake = false;
            engine.loop = true;
            engine.spatialBlend = 0f;
            engine.volume = 0f;

            musicA = host.AddComponent<AudioSource>();
            musicA.playOnAwake = false;
            musicA.loop = true;
            musicA.spatialBlend = 0f;
            musicA.volume = 0f;

            musicB = host.AddComponent<AudioSource>();
            musicB.playOnAwake = false;
            musicB.loop = true;
            musicB.spatialBlend = 0f;
            musicB.volume = 0f;

            musicActive = musicA;
            musicIdle = musicB;

            click = BuildClick();
            coin = BuildCoin();
            hit = BuildHit();
            crash = BuildCrash();
            boost = BuildBoost();
            slow = BuildSlow();
            life = BuildLife();
            start = BuildStart();
            siren = BuildSiren();
            nitro = BuildNitro();
            jump = BuildJump();
            split = BuildSplit();
            timeWarp = BuildTimeWarp();
            shield = BuildShield();
            ram = BuildRam();

            engine.clip = BuildEngine();

            tracks = new AudioClip[3];
            trackLength = new float[tracks.Length];
            for (int i = 0; i < tracks.Length; i++)
            {
                tracks[i] = BuildTrack(i);
                trackLength[i] = tracks[i].length;
            }

            musicActive.clip = tracks[0];
            musicIdle.clip = tracks[1];
            trackIndex = 0;
            nextTrackIndex = 1;
            crossfade = -1f;
            trackTimer = TrackTime(0);
            musicGain = 0f;
            musicWanted = false;

            if (Object.FindAnyObjectByType<AudioListener>() == null)
            {
                var cam = Object.FindAnyObjectByType<Camera>();
                if (cam != null) cam.gameObject.AddComponent<AudioListener>();
            }

            ready = true;
        }

        public static bool Toggle()
        {
            bool value = !Enabled;
            PlayerPrefs.SetInt(SoundKey, value ? 1 : 0);
            PlayerPrefs.Save();

            if (!value && engine != null)
            {
                engine.volume = 0f;
                engine.Stop();
            }

            return value;
        }

        /// <summary>Включает и выключает фоновую музыку (не трогая эффекты).</summary>
        public static bool ToggleMusic()
        {
            bool value = !MusicEnabled;
            PlayerPrefs.SetInt(MusicKey, value ? 1 : 0);
            PlayerPrefs.Save();

            if (!value) StopMusic();
            return value;
        }

        public static void Play(Sfx sound)
        {
            if (!Ready || !Enabled) return;

            AudioClip clip = Get(sound);
            if (clip == null) return;

            // Держим общий пик эффектов в пределах бюджета: музыка и мотор
            // занимают остаток, поэтому микшер не уходит в клиппинг.
            float now = Time.unscaledTime;
            float active = ActivePeak(now);
            float peak = PeakOf(clip) * sfx.volume;
            const float budget = 0.62f;
            float scale = 1f;

            if (active + peak > budget)
            {
                if (peak <= 0.0001f) return;
                scale = (budget - active) / peak;
                if (scale < 0.12f) return;
            }

            sfx.PlayOneShot(clip, scale);
            voices.Add(new Voice { until = now + clip.length, peak = peak * scale });
        }

        /// <summary>Суммарный пик ещё звучащих эффектов; истёкшие убирает.</summary>
        static float ActivePeak(float now)
        {
            float sum = 0f;

            for (int i = voices.Count - 1; i >= 0; i--)
            {
                if (voices[i].until <= now) voices.RemoveAt(i);
                else sum += voices[i].peak;
            }

            return sum;
        }

        /// <summary>Пик клипа, посчитанный один раз при первом обращении.</summary>
        static float PeakOf(AudioClip clip)
        {
            float peak;

            if (clipPeaks.TryGetValue(clip, out peak)) return peak;

            int count = clip.samples * clip.channels;
            var data = new float[count];
            clip.GetData(data, 0);

            peak = 0f;
            for (int i = 0; i < count; i++)
            {
                float value = Mathf.Abs(data[i]);
                if (value > peak) peak = value;
            }

            clipPeaks[clip] = peak;
            return peak;
        }

        /// <summary>
        /// Гул мотора: включается в заезде, тон растёт со скоростью,
        /// при выключении звука или аварии плавно затихает.
        /// </summary>
        public static void SetEngine(float speed01, bool running)
        {
            if (!Ready) return;

            if (!Enabled || !running)
            {
                engine.volume = Mathf.MoveTowards(engine.volume, 0f, 0.6f * Time.unscaledDeltaTime);
                if (engine.volume <= 0.001f && engine.isPlaying) engine.Stop();
                return;
            }

            if (!engine.isPlaying) engine.Play();

            float k = Mathf.Clamp01(speed01);
            engine.pitch = 0.78f + 0.72f * k;
            engine.volume = Mathf.MoveTowards(engine.volume, 0.075f + 0.035f * k,
                0.4f * Time.unscaledDeltaTime);
        }

        /// <summary>
        /// Фоновая музыка: звучит в меню и в заезде, плавно затихает на паузе
        /// и на экране аварии. Треки сменяют друг друга кроссфейдом.
        /// </summary>
        public static void SetMusic(bool on)
        {
            musicWanted = on;
            if (!Ready) return;
            UpdateMusic();
        }

        static void UpdateMusic()
        {
            bool want = musicWanted && MusicEnabled;
            float dt = Time.unscaledDeltaTime;

            musicGain = Mathf.MoveTowards(musicGain, want ? 1f : 0f,
                (want ? 0.45f : 0.9f) * dt);

            if (musicGain <= 0.001f)
            {
                if (!want) StopMusic();
                return;
            }

            if (want && !musicActive.isPlaying)
            {
                musicActive.clip = tracks[trackIndex];
                musicActive.volume = 0f;
                musicActive.Play();
            }

            if (want)
            {
                trackTimer -= dt;
                if (crossfade < 0f && trackTimer <= 0f) BeginCrossfade();
            }

            float activeWeight = 1f;
            float idleWeight = 0f;

            if (crossfade >= 0f)
            {
                crossfade += dt / CrossfadeTime;
                float k = Mathf.Clamp01(crossfade);
                activeWeight = 1f - k;
                idleWeight = k;

                if (k >= 1f)
                {
                    FinishCrossfade();
                    activeWeight = 1f;
                    idleWeight = 0f;
                }
            }

            if (musicActive != null && musicActive.isPlaying)
                musicActive.volume = musicGain * activeWeight * musicLevel;
            if (musicIdle != null && musicIdle.isPlaying)
                musicIdle.volume = musicGain * idleWeight * musicLevel;
        }

        static void BeginCrossfade()
        {
            nextTrackIndex = (trackIndex + 1) % tracks.Length;
            musicIdle.clip = tracks[nextTrackIndex];
            musicIdle.volume = 0f;
            musicIdle.Play();
            crossfade = 0f;
        }

        static void FinishCrossfade()
        {
            musicActive.volume = 0f;
            musicActive.Stop();

            AudioSource finished = musicActive;
            musicActive = musicIdle;
            musicIdle = finished;

            trackIndex = nextTrackIndex;
            nextTrackIndex = (trackIndex + 1) % tracks.Length;
            trackTimer = TrackTime(trackIndex);
            crossfade = -1f;
        }

        static void StopMusic()
        {
            if (musicActive != null)
            {
                musicActive.volume = 0f;
                musicActive.Stop();
            }

            if (musicIdle != null)
            {
                musicIdle.volume = 0f;
                musicIdle.Stop();
            }

            crossfade = -1f;
            musicGain = 0f;
            trackTimer = TrackTime(trackIndex);
        }

        static float TrackTime(int index)
        {
            if (trackLength == null || index < 0 || index >= trackLength.Length) return 12f;
            return Mathf.Max(6f, trackLength[index] - CrossfadeTime);
        }

        static AudioClip Get(Sfx sound)
        {
            switch (sound)
            {
                case Sfx.Click: return click;
                case Sfx.Coin: return coin;
                case Sfx.Hit: return hit;
                case Sfx.Crash: return crash;
                case Sfx.Boost: return boost;
                case Sfx.Slow: return slow;
                case Sfx.Life: return life;
                case Sfx.Start: return start;
                case Sfx.Siren: return siren;
                case Sfx.Nitro: return nitro;
                case Sfx.Jump: return jump;
                case Sfx.Split: return split;
                case Sfx.TimeWarp: return timeWarp;
                case Sfx.Shield: return shield;
                case Sfx.Ram: return ram;
            }
            return null;
        }

        // ---------- Синтез ----------

        delegate float Wave(float t);

        static AudioClip MakeClip(string name, float duration, Wave wave, bool fade = true)
        {
            int count = Mathf.CeilToInt(duration * sampleRate);
            var data = new float[count];

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)sampleRate;
                float value = wave(t);

                // Короткие вход/выход убирают щелчки на старте и в конце.
                if (fade)
                {
                    const float fadeTime = 0.0015f;
                    value *= Mathf.Min(Mathf.Clamp01(t / fadeTime),
                        Mathf.Clamp01((duration - t) / fadeTime));
                }

                data[i] = Mathf.Clamp(value, -1f, 1f);
            }

            var clip = AudioClip.Create(name, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Пила с PolyBLEP-сглаживанием скачка. Обычная пила на 48 кГц даёт
        /// наложение высоких гармоник — на динамике телефона это слышно
        /// как песок и треск. Здесь скачок сглажен на длине одного шага.
        /// cycles — фаза в оборотах (0..1), dt — приращение фазы за сэмпл.
        /// </summary>
        static float SawBlep(float cycles, float dt)
        {
            cycles -= Mathf.Floor(cycles);
            float y = 2f * cycles - 1f;

            if (cycles < dt)
            {
                float t = cycles / dt;
                y -= t + t - t * t - 1f;
            }
            else if (cycles > 1f - dt)
            {
                float t = (cycles - 1f) / dt;
                y -= t * t + t + t + 1f;
            }

            return y;
        }

        /// <summary>Треугольник: гармоники спадают как 1/n², звучит мягче пилы.</summary>
        static float Triangle(float cycles)
        {
            cycles -= Mathf.Floor(cycles);
            return 4f * Mathf.Abs(cycles - 0.5f) - 1f;
        }

        static float Tone(float frequency, float t)
        {
            return Mathf.Sin(2f * Mathf.PI * frequency * t);
        }

        static AudioClip BuildClick()
        {
            return MakeClip("flr_click", 0.06f, t =>
            {
                float env = Mathf.Exp(-70f * t);
                return (Tone(880f, t) * 0.6f + Tone(1760f, t) * 0.25f) * env * 0.45f;
            });
        }

        static AudioClip BuildCoin()
        {
            return MakeClip("flr_coin", 0.22f, t =>
            {
                float frequency = t < 0.055f ? 1318.5f : 1760f;
                float env = Mathf.Exp(-15f * t);
                return (Tone(frequency, t) + Tone(frequency * 2f, t) * 0.3f) * env * 0.3f;
            });
        }

        static AudioClip BuildHit()
        {
            var rng = new System.Random(7);
            return MakeClip("flr_hit", 0.3f, t =>
            {
                float thud = Tone(95f, t) * Mathf.Exp(-9f * t);
                float crack = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-28f * t);
                return (thud * 0.7f + crack * 0.35f) * Mathf.Exp(-7f * t) * 0.8f;
            });
        }

        static AudioClip BuildCrash()
        {
            var rng = new System.Random(21);
            return MakeClip("flr_crash", 0.8f, t =>
            {
                float boom = Tone(150f - 90f * t, t) * 0.5f;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                return (noise * 0.55f + boom) * Mathf.Exp(-3.5f * t) * 0.8f;
            });
        }

        static AudioClip BuildBoost()
        {
            return MakeClip("flr_boost", 0.4f, t =>
            {
                float frequency = Mathf.Lerp(280f, 950f, t / 0.4f);
                float env = Mathf.Min(1f, t * 40f) * Mathf.Exp(-3f * t);
                return (Tone(frequency, t) * 0.45f + Tone(frequency * 0.5f, t) * 0.2f) * env;
            });
        }

        static AudioClip BuildSlow()
        {
            return MakeClip("flr_slow", 0.4f, t =>
            {
                float frequency = Mathf.Lerp(900f, 260f, t / 0.4f);
                float env = Mathf.Min(1f, t * 40f) * Mathf.Exp(-3f * t);
                return (Tone(frequency, t) * 0.45f + Tone(frequency * 0.5f, t) * 0.2f) * env;
            });
        }

        static AudioClip BuildLife()
        {
            return MakeClip("flr_life", 0.45f, t =>
            {
                float frequency = t < 0.11f ? 880f : 1318.5f;
                float local = t < 0.11f ? t : t - 0.11f;
                float env = Mathf.Exp(-9f * local);
                return (Tone(frequency, t) + Tone(frequency * 2f, t) * 0.25f) * env * 0.28f;
            });
        }

        static AudioClip BuildStart()
        {
            return MakeClip("flr_start", 0.55f, t =>
            {
                float frequency = Mathf.Lerp(90f, 320f, Mathf.Clamp01(t / 0.4f));
                float env = Mathf.Min(1f, t * 30f) * Mathf.Exp(-2.2f * t);
                return SawBlep(frequency * t, frequency / sampleRate) * env * 0.22f;
            });
        }

        static AudioClip BuildSiren()
        {
            // Классическая двухтональная сирена «нии-нау»: два ровных тона
            // чередуются с короткими плавными переходами. В отличие от
            // сплошного «воя» она звучит собраннее и не режет слух.
            const float duration = 2.4f;
            const float half = 0.33f;
            const float period = half * 2f;
            const float ramp = 0.14f;
            float phase = 0f;

            return MakeClip("flr_siren", duration, t =>
            {
                // 0 — низкий тон, 1 — высокий; переход занимает ~46 мс.
                float k = (t % period) / half;
                float blend;
                if (k < 1f - ramp) blend = 0f;
                else if (k < 1f) blend = Mathf.SmoothStep(0f, 1f, (k - (1f - ramp)) / ramp);
                else if (k < 2f - ramp) blend = 1f;
                else blend = 1f - Mathf.SmoothStep(0f, 1f, (k - (2f - ramp)) / ramp);

                float frequency = Mathf.Lerp(640f, 880f, blend);
                phase += 2f * Mathf.PI * frequency / sampleRate;

                float tone = Mathf.Sin(phase) * 0.5f
                    + Mathf.Sin(phase * 2f) * 0.2f
                    + Mathf.Sin(phase * 3f) * 0.08f;
                float env = Mathf.Min(1f, t * 26f) * Mathf.Clamp01((duration - t) / 0.2f);
                return tone * env * 0.55f;
            });
        }

        static AudioClip BuildNitro()
        {
            // Нитро: низкий рёв турбины с подъёмом и мягкий «воздух».
            var rng = new System.Random(31);
            float phase = 0f;
            float air = 0f;

            return MakeClip("flr_nitro", 0.6f, t =>
            {
                float k = Mathf.Clamp01(t / 0.6f);
                float frequency = Mathf.Lerp(130f, 700f, k * k);
                phase += 2f * Mathf.PI * frequency / sampleRate;
                air += ((float)(rng.NextDouble() * 2.0 - 1.0) - air) * 0.18f;

                float growl = Mathf.Sin(phase) * 0.5f + Mathf.Sin(phase * 2f) * 0.18f;
                float env = Mathf.Min(1f, t * 26f) * Mathf.Exp(-2.4f * t);
                return (growl + air * 0.7f * (0.3f + k)) * env * 0.55f;
            });
        }

        static AudioClip BuildJump()
        {
            // Прыжок: пружинистый подъём тона с лёгким дрожанием.
            float phase = 0f;

            return MakeClip("flr_jump", 0.42f, t =>
            {
                float frequency = 300f + 620f * (1f - Mathf.Exp(-16f * t))
                    + 26f * Mathf.Sin(2f * Mathf.PI * 18f * t);
                phase += 2f * Mathf.PI * frequency / sampleRate;

                float tone = Mathf.Sin(phase) * 0.55f + Mathf.Sin(phase * 2f) * 0.12f;
                float env = Mathf.Min(1f, t * 60f) * Mathf.Exp(-5.5f * t);
                return tone * env * 0.5f;
            });
        }

        static AudioClip BuildSplit()
        {
            // Междурядье: короткий шипящий «вжух» проезда между машинами.
            var rng = new System.Random(43);
            float low = 0f;

            return MakeClip("flr_split", 0.5f, t =>
            {
                float k = Mathf.Clamp01(t / 0.5f);
                low += ((float)(rng.NextDouble() * 2.0 - 1.0) - low) * 0.12f;

                float env = Mathf.Sin(Mathf.PI * k);
                float whistle = Tone(780f + 520f * k, t) * 0.10f;
                return (low * 0.9f + whistle) * env * 0.8f;
            });
        }

        static AudioClip BuildTimeWarp()
        {
            // Замедление формулы: глубокий нисходящий тон, будто мир
            // растягивается во времени.
            float phase = 0f;

            return MakeClip("flr_timewarp", 0.7f, t =>
            {
                float k = Mathf.Clamp01(t / 0.7f);
                float frequency = Mathf.Lerp(1100f, 150f, k * k);
                phase += 2f * Mathf.PI * frequency / sampleRate;

                float tone = Mathf.Sin(phase) * 0.5f + Mathf.Sin(phase * 0.5f) * 0.3f;
                float env = Mathf.Min(1f, t * 30f) * Mathf.Exp(-2.6f * t);
                return tone * env * 0.55f;
            });
        }

        static AudioClip BuildShield()
        {
            // Броня: мягкий «включающийся» аккорд с металлической дрожью.
            float phase1 = 0f;
            float phase2 = 0f;

            return MakeClip("flr_shield", 0.55f, t =>
            {
                float k = Mathf.Clamp01(t / 0.55f);
                phase1 += 2f * Mathf.PI * Mathf.Lerp(330f, 520f, k) / sampleRate;
                phase2 += 2f * Mathf.PI * Mathf.Lerp(495f, 780f, k) / sampleRate;

                float tone = Mathf.Sin(phase1) * 0.35f + Mathf.Sin(phase2) * 0.28f
                    + Mathf.Sin(phase1 * 2f) * 0.08f;
                float shimmer = 1f + 0.06f * Mathf.Sin(2f * Mathf.PI * 20f * t);
                float env = Mathf.Min(1f, t * 50f) * Mathf.Exp(-3.2f * t);
                return tone * shimmer * env * 0.6f;
            });
        }

        static AudioClip BuildRam()
        {
            // Таран: низкий рёв и короткий удар в начале.
            var rng = new System.Random(53);
            float phase = 0f;

            return MakeClip("flr_ram", 0.65f, t =>
            {
                float k = Mathf.Clamp01(t / 0.65f);
                float frequency = Mathf.Lerp(75f, 45f, k);
                phase += 2f * Mathf.PI * frequency / sampleRate;

                float growl = Mathf.Sin(phase) * 0.5f
                    + SawBlep(frequency * 1.5f * t, frequency * 1.5f / sampleRate) * 0.18f;
                float hit = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-26f * t) * 0.5f;
                return (growl * Mathf.Exp(-3.4f * t) + hit) * 0.7f;
            });
        }

        /// <summary>
        /// Три синтвейв-трека для плейлиста. Каждый — луп на 8 тактов
        /// со своим темпом, аккордами и рисунком барабанов. Хвосты нот
        /// заворачиваются в начало клипа, поэтому петля стыкуется без щелчка.
        /// </summary>
        static AudioClip BuildTrack(int index)
        {
            float bpm;
            float[][] chords;
            float[] roots;
            int[] arp;
            float bassAmp, arpAmp, padAmp, drumAmp;
            int bassSteps, arpSteps, hatSteps;
            bool fourOnFloor, lead;

            if (index == 0)
            {
                // Спокойный синтвейв: Am–F–C–G, 96 BPM.
                bpm = 96f;
                chords = new[]
                {
                    new[] { 110.00f, 130.81f, 164.81f },
                    new[] {  87.31f, 110.00f, 130.81f },
                    new[] { 130.81f, 164.81f, 196.00f },
                    new[] {  98.00f, 123.47f, 146.83f }
                };
                roots = new[] { 55.00f, 43.65f, 65.41f, 49.00f };
                arp = new[] { 0, 1, 2, 1, 0, 2, 1, 2, 0, 1, 2, 1, 2, 1, 0, 1 };
                bassAmp = 0.17f; arpAmp = 0.055f; padAmp = 0.032f; drumAmp = 1.00f;
                bassSteps = 8; arpSteps = 16; hatSteps = 8;
                fourOnFloor = false; lead = false;
            }
            else if (index == 1)
            {
                // Быстрый гоночный: Dm–Bb–F–C, 118 BPM, бочка на каждой доле.
                bpm = 118f;
                chords = new[]
                {
                    new[] { 146.83f, 174.61f, 220.00f },
                    new[] { 116.54f, 146.83f, 174.61f },
                    new[] { 174.61f, 220.00f, 261.63f },
                    new[] { 130.81f, 164.81f, 196.00f }
                };
                roots = new[] { 73.42f, 58.27f, 87.31f, 65.41f };
                arp = new[] { 0, 2, 1, 2, 0, 1, 2, 1, 0, 2, 1, 2, 1, 2, 0, 2 };
                bassAmp = 0.18f; arpAmp = 0.050f; padAmp = 0.026f; drumAmp = 1.15f;
                bassSteps = 8; arpSteps = 16; hatSteps = 16;
                fourOnFloor = true; lead = false;
            }
            else
            {
                // Медленный ночной: Em–C–G–D, 84 BPM, с мелодией.
                bpm = 84f;
                chords = new[]
                {
                    new[] { 164.81f, 196.00f, 246.94f },
                    new[] { 130.81f, 164.81f, 196.00f },
                    new[] { 196.00f, 246.94f, 293.66f },
                    new[] { 146.83f, 185.00f, 220.00f }
                };
                roots = new[] { 82.41f, 65.41f, 98.00f, 73.42f };
                arp = new[] { 0, 1, 2, 1, 0, 2, 1, 2, 0, 1, 2, 1, 2, 1, 0, 1 };
                bassAmp = 0.16f; arpAmp = 0.045f; padAmp = 0.040f; drumAmp = 0.82f;
                bassSteps = 4; arpSteps = 8; hatSteps = 8;
                fourOnFloor = false; lead = true;
            }

            const int bars = 8;
            float beat = 60f / bpm;
            float bar = beat * 4f;
            float length = bar * bars;
            int count = Mathf.RoundToInt(length * sampleRate);
            var data = new float[count];

            var rng = new System.Random(19 + index * 41);
            float bassDecay = index == 2 ? 3.0f : 4.2f;
            float bassDur = bar / bassSteps * 0.82f;

            for (int b = 0; b < bars; b++)
            {
                float t0 = b * bar;
                int ci = b % 4;
                float[] chord = chords[ci];
                float root = roots[ci];

                // Бас: ровные шаги с акцентом на сильной доле.
                for (int k = 0; k < bassSteps; k++)
                {
                    float start = t0 + k * bar / bassSteps;
                    float amp = (k % 4 == 0) ? bassAmp : bassAmp * 0.68f;
                    float freq = root;
                    float dur = bassDur;
                    AddNote(data, start, dur, amp, t =>
                    {
                        float env = Mathf.Min(1f, t * 320f) * Mathf.Exp(-bassDecay * t);
                        float fade = Mathf.Clamp01((dur - 0.01f - t) / 0.02f);
                        return (SawBlep(freq * t, freq / sampleRate) * 0.62f + Tone(freq * 0.5f, t) * 0.34f) * env * fade;
                    });
                }

                // Арпеджио по тонам аккорда, октавой выше.
                for (int k = 0; k < arpSteps; k++)
                {
                    float start = t0 + k * bar / arpSteps;
                    float freq = chord[arp[k % arp.Length]] * 2f;
                    float amp = (k % 4 == 0) ? arpAmp * 1.3f : arpAmp;
                    float dur = bar / arpSteps * 0.9f;
                    AddNote(data, start, dur, amp, t =>
                    {
                        float env = Mathf.Min(1f, t * 700f) * Mathf.Exp(-12f * t);
                        float fade = Mathf.Clamp01((dur - 0.01f - t) / 0.02f);
                        return (SawBlep(freq * t, freq / sampleRate) * 0.5f + Tone(freq * 2f, t) * 0.22f) * env * fade;
                    });
                }

                // Тёплая подложка на весь такт.
                for (int n = 0; n < 3; n++)
                {
                    float freq = chord[n] * 2f;
                    AddNote(data, t0, bar, padAmp, t =>
                    {
                        float attack = Mathf.Clamp01(t / 0.22f);
                        float release = Mathf.Clamp01((bar - t) / 0.30f);
                        float drift = 1f + 0.0025f * Mathf.Sin(2f * Mathf.PI * 4.5f * t);
                        return (Tone(freq * drift, t) * 0.55f + Tone(freq * 2f, t) * 0.16f
                                + SawBlep(freq * drift * 1.004f * t, freq * 1.004f / sampleRate) * 0.10f) * attack * release;
                    });
                }

                // Мелодия для медленного трека: через такт, по тонам аккорда.
                if (lead && (b % 2 == 1))
                {
                    int[] melody = { 0, 2, 1, 2, 0, 1, 2, 1 };
                    for (int k = 0; k < 8; k++)
                    {
                        float start = t0 + k * beat * 0.5f;
                        float freq = chord[melody[k]] * 4f;
                        float dur = beat * 0.62f;
                        AddNote(data, start, dur, 0.030f, t =>
                        {
                            float env = Mathf.Min(1f, t * 260f) * Mathf.Exp(-3.4f * t);
                            float fade = Mathf.Clamp01((dur - 0.01f - t) / 0.03f);
                            float vibrato = 1f + 0.006f * Mathf.Sin(2f * Mathf.PI * 5.2f * t);
                            return (Tone(freq * vibrato, t) * 0.7f + Tone(freq * 2f, t) * 0.18f)
                                * env * fade;
                        });
                    }
                }

                // Бараны: бочка, снейр и хэты. В быстром треке бочка на каждой доле.
                if (fourOnFloor)
                {
                    for (int k = 0; k < 4; k++)
                    {
                        AddNote(data, t0 + beat * k, 0.26f, 0.38f * drumAmp, t =>
                        {
                            float env = Mathf.Exp(-15f * t);
                            float phase = 2f * Mathf.PI * (155f * t - 250f * t * t);
                            return Mathf.Sin(phase) * env;
                        });
                    }
                }
                else
                {
                    AddNote(data, t0, 0.26f, 0.42f * drumAmp, t =>
                    {
                        float env = Mathf.Exp(-15f * t);
                        float phase = 2f * Mathf.PI * (155f * t - 250f * t * t);
                        return Mathf.Sin(phase) * env;
                    });
                    AddNote(data, t0 + beat * 2f, 0.26f, 0.42f * drumAmp, t =>
                    {
                        float env = Mathf.Exp(-15f * t);
                        float phase = 2f * Mathf.PI * (155f * t - 250f * t * t);
                        return Mathf.Sin(phase) * env;
                    });
                }

                for (int s = 0; s < 2; s++)
                {
                    AddNote(data, t0 + beat * (1f + s * 2f), 0.20f, 0.13f * drumAmp, t =>
                    {
                        float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                        return (n * 0.7f + Tone(185f, t) * 0.3f) * Mathf.Exp(-19f * t);
                    });
                }

                for (int h = 0; h < hatSteps; h++)
                {
                    AddNote(data, t0 + h * bar / hatSteps, 0.06f,
                        (hatSteps == 16 ? 0.021f : 0.030f) * drumAmp, t =>
                    {
                        float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                        return n * Mathf.Exp(-70f * t);
                    });
                }
            }

            // Нормализация: поднимаем трек до ровного уровня без клиппинга.
            float peak = 0f;
            for (int i = 0; i < count; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            if (peak > 0.0001f)
            {
                float k = 0.85f / peak;
                for (int i = 0; i < count; i++) data[i] *= k;
            }

            // Два каскада высоких частот ниже 45 Гц: динамик телефона саб-бас
            // не тянет, а бочка с затуханием до 25 Гц только перегружает усилитель.
            HighPass(data, 45f);
            HighPass(data, 45f);
            peak = 0f;
            for (int i = 0; i < count; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            if (peak > 0.0001f)
            {
                float k = 0.85f / peak;
                for (int i = 0; i < count; i++) data[i] *= k;
            }

            var clip = AudioClip.Create("flr_track" + index, count, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>
        /// Мягкий однополюсной фильтр высоких частот. Прогоняем буфер дважды:
        /// первый проход прогревает состояние, поэтому петля стыкуется без щелчка.
        /// </summary>
        static void HighPass(float[] data, float cutoff)
        {
            float rc = 1f / (2f * Mathf.PI * cutoff);
            float dt = 1f / sampleRate;
            float alpha = rc / (rc + dt);
            float prevIn = 0f;
            float prevOut = 0f;

            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < data.Length; i++)
                {
                    float x = data[i];
                    float y = alpha * (prevOut + x - prevIn);
                    prevIn = x;
                    prevOut = y;
                    if (pass == 1) data[i] = y;
                }
            }
        }

        /// <summary>Добавляет ноту в буфер с заворотом хвоста в начало петли.</summary>
        static void AddNote(float[] data, float startSec, float durSec, float amp, Wave wave)
        {
            int start = Mathf.RoundToInt(startSec * sampleRate);
            int n = Mathf.RoundToInt(durSec * sampleRate);
            int len = data.Length;
            int fadeSamples = Mathf.Max(1, Mathf.RoundToInt(0.0015f * sampleRate));

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)sampleRate;
                int idx = (start + i) % len;

                // Мягкие вход и выход снимают щелчки на атаках барабанов
                // и на стыке нот, не меняя характер звука.
                float inK = Mathf.Clamp01(i / (float)fadeSamples);
                float outK = Mathf.Clamp01((n - 1 - i) / (float)fadeSamples);
                data[idx] += wave(t) * amp * Mathf.Min(inK, outK);
            }
        }

        static AudioClip BuildEngine()
        {
            // 55 Гц и 7 Гц укладываются в секунду целое число раз — петля без щелчка.
            // Саб-бас 27,5 Гц убран: динамик телефона его не воспроизводит,
            // а только перегружается. Остаются слышимые 55/110/220 Гц.
            return MakeClip("flr_engine", 1f, t =>
            {
                float body = Triangle(55f * t) * 0.30f + Tone(110f, t) * 0.34f + Tone(220f, t) * 0.10f;
                float wobble = 1f + 0.06f * Mathf.Sin(2f * Mathf.PI * 7f * t);
                return body * wobble * 0.5f;
            }, false);
        }
    }
}
