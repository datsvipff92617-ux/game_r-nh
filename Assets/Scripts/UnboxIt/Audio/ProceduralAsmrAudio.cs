using System.Collections.Generic;
using UnityEngine;

namespace UnboxIt
{
    /// <summary>
    /// Tổng hợp âm thanh ASMR thủ tục bằng PCM một lần lúc khởi động (không cần asset .wav ngoài, Zero-GC khi chơi).
    /// </summary>
    public class ProceduralAsmrAudio : MonoBehaviour
    {
        public static ProceduralAsmrAudio Instance { get; private set; }

        private const int SampleRate = 22050;
        private readonly Dictionary<AsmrSoundId, AudioClip> _clips = new Dictionary<AsmrSoundId, AudioClip>();
        private AudioSource _sfxSource2D;
        private AudioSource _sfxSource3D;
        private AudioSource _ambientSource;

        private void Awake()
        {
            Instance = this;
            _sfxSource2D = gameObject.AddComponent<AudioSource>();
            _sfxSource2D.spatialBlend = 0f;
            _sfxSource2D.playOnAwake = false;

            _sfxSource3D = gameObject.AddComponent<AudioSource>();
            _sfxSource3D.spatialBlend = 0.85f;
            _sfxSource3D.minDistance = 2.5f;
            _sfxSource3D.maxDistance = 24f;
            _sfxSource3D.playOnAwake = false;

            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.loop = true;
            _ambientSource.volume = 0f; // Tắt tiếng ù nền khó chịu
            _ambientSource.spatialBlend = 0f;

            BuildAllClips();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Play2D(AsmrSoundId id, float volume = 0.7f, float pitchMin = 0.94f, float pitchMax = 1.06f)
        {
            if (!_clips.TryGetValue(id, out AudioClip clip) || clip == null) return;
            _sfxSource2D.pitch = Random.Range(pitchMin, pitchMax);
            _sfxSource2D.PlayOneShot(clip, volume);
        }

        public void PlayAtPoint(AsmrSoundId id, Vector3 worldPos, float volume = 0.85f, float pitchMin = 0.92f, float pitchMax = 1.08f)
        {
            if (!_clips.TryGetValue(id, out AudioClip clip) || clip == null) return;
            _sfxSource3D.transform.position = worldPos;
            _sfxSource3D.pitch = Random.Range(pitchMin, pitchMax);
            _sfxSource3D.PlayOneShot(clip, volume);
        }

        private void BuildAllClips()
        {
            _clips[AsmrSoundId.TapeRip] = CreateSoftTapePeel("TapeRip");
            _clips[AsmrSoundId.CardboardTear] = CreateNoiseSweep("CardboardTear", 0.22f, 0.8f, 450f, 950f, 0.55f);
            _clips[AsmrSoundId.BubblePop] = CreateBubblePop("BubblePop");
            _clips[AsmrSoundId.NailPry] = CreateMetallicSqueakAndSnap("NailPry");
            _clips[AsmrSoundId.WoodSnap] = CreateWoodCrack("WoodSnap");
            _clips[AsmrSoundId.SteelCut] = CreateHighSnap("SteelCut", 2600f, 0.11f);
            _clips[AsmrSoundId.MetalGrindSpark] = CreateGrinderBuzz("MetalGrindSpark");
            _clips[AsmrSoundId.HeatTorchHiss] = CreateNoiseSweep("HeatTorchHiss", 0.26f, 0.55f, 900f, 1500f, 0.2f);
            _clips[AsmrSoundId.ConcreteChip] = CreateWoodCrack("ConcreteChip");
            _clips[AsmrSoundId.PaperRustle] = CreateNoiseSweep("PaperRustle", 0.18f, 0.55f, 2200f, 4200f, 0.45f);
            _clips[AsmrSoundId.SafeDialClick] = CreateHighSnap("SafeDialClick", 1850f, 0.065f);
            _clips[AsmrSoundId.VaultDoorOpen] = CreateVaultGroan("VaultDoorOpen");
            _clips[AsmrSoundId.CoreKnock] = CreateDoubleKnock("CoreKnock");
            _clips[AsmrSoundId.WindUpToyChime] = CreateWindUpToyChime("WindUpToyChime");
            _clips[AsmrSoundId.ScrapPickup] = CreateToneBlip("ScrapPickup", 480f, 740f, 0.09f);
            _clips[AsmrSoundId.ScrapDrop] = CreateToneBlip("ScrapDrop", 240f, 130f, 0.10f);
            _clips[AsmrSoundId.CompactorCrush] = CreateCompactorCrush("CompactorCrush");
            _clips[AsmrSoundId.CashRegister] = CreateCashRegister("CashRegister");
            _clips[AsmrSoundId.BladeSnap] = CreateHighSnap("BladeSnap", 3600f, 0.12f);
            _clips[AsmrSoundId.UpgradeBuy] = CreateCashRegister("UpgradeBuy");
            _clips[AsmrSoundId.ReceiptPrint] = CreateThermalPrinter("ReceiptPrint");
            _clips[AsmrSoundId.VacuumHumPulse] = CreateToneBlip("VacuumHumPulse", 140f, 175f, 0.12f);
            _clips[AsmrSoundId.XRayScanPulse] = CreateToneBlip("XRayScanPulse", 680f, 1280f, 0.18f);
            _clips[AsmrSoundId.BombTick] = CreateHighSnap("BombTick", 2400f, 0.055f);
            _clips[AsmrSoundId.ExplosionBoom] = CreateNoiseSweep("ExplosionBoom", 0.58f, 1.0f, 420f, 55f, 0.85f);
            _clips[AsmrSoundId.ElectricZap] = CreateNoiseSweep("ElectricZap", 0.24f, 0.9f, 2600f, 900f, 0.9f);
            _clips[AsmrSoundId.MimicScreech] = CreateToneBlip("MimicScreech", 920f, 310f, 0.32f);
            _clips[AsmrSoundId.EmpBlast] = CreateToneBlip("EmpBlast", 1600f, 85f, 0.42f);
            _clips[AsmrSoundId.DefuseSuccess] = CreateToneBlip("DefuseSuccess", 520f, 1040f, 0.22f);
            _clips[AsmrSoundId.KeyFoundChime] = CreateWindUpToyChime("KeyFoundChime");
            _clips[AsmrSoundId.ConveyorDeliveryChime] = CreateCashRegister("ConveyorDeliveryChime");
            _clips[AsmrSoundId.RobotDamageHit] = CreateNoiseSweep("RobotDamageHit", 0.20f, 0.95f, 380f, 110f, 0.7f);
        }

        private static AudioClip MakeClip(string name, float[] samples)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateNoiseSweep(string name, float duration, float gain, float freqStart, float freqEnd, float roughness)
        {
            int len = Mathf.FloorToInt(SampleRate * duration);
            float[] data = new float[len];
            System.Random rng = new System.Random(name.GetHashCode());
            float lp = 0f;

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float env = Mathf.Sin(t * Mathf.PI) * Mathf.Pow(1f - t * 0.35f, 0.6f);
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                float freq = Mathf.Lerp(freqStart, freqEnd, t);
                float alpha = Mathf.Clamp01(freq / (SampleRate * 0.5f));
                lp = Mathf.Lerp(lp, white, alpha);
                float hp = white - lp;
                float crackle = Mathf.Sin(t * 95f) * roughness + (1f - roughness);
                data[i] = Mathf.Clamp((hp * 0.7f + lp * 0.3f) * env * crackle * gain, -1f, 1f);
            }
            return MakeClip(name, data);
        }

        /// <summary>
        /// Âm thanh lột băng dính thật êm tai (lọc dải giấy dính mềm, bỏ hoàn toàn tiếng rè/ù tần số lạ).
        /// </summary>
        private static AudioClip CreateSoftTapePeel(string name)
        {
            float duration = 0.16f;
            int len = Mathf.FloorToInt(SampleRate * duration);
            float[] data = new float[len];
            System.Random rng = new System.Random(2026);
            float lp1 = 0f;
            float lp2 = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float env = Mathf.Sin(t * Mathf.PI) * 0.42f;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp1 = Mathf.Lerp(lp1, white, 0.32f);
                lp2 = Mathf.Lerp(lp2, lp1, 0.12f);
                float band = lp1 - lp2;
                data[i] = Mathf.Clamp(band * env, -0.45f, 0.45f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateBubblePop(string name)
        {
            float duration = 0.075f;
            int len = Mathf.FloorToInt(SampleRate * duration);
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float freq = Mathf.Lerp(950f, 260f, Mathf.Pow(t, 0.45f));
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float env = Mathf.Exp(-t * 18f) * Mathf.Clamp01(t * 40f);
                data[i] = Mathf.Sin(phase) * env * 0.9f;
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateMetallicSqueakAndSnap(string name)
        {
            float duration = 0.32f;
            int len = Mathf.FloorToInt(SampleRate * duration);
            float[] data = new float[len];
            System.Random rng = new System.Random(42);
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                if (t < 0.72f)
                {
                    float st = t / 0.72f;
                    float freq = Mathf.Lerp(1400f, 2350f, st) + Mathf.Sin(st * 40f) * 140f;
                    phase += (2f * Mathf.PI * freq) / SampleRate;
                    float env = Mathf.Sin(st * Mathf.PI) * 0.45f;
                    data[i] = (Mathf.Sin(phase) * 0.7f + Mathf.Sin(phase * 2.13f) * 0.3f) * env;
                }
                else
                {
                    float nt = (t - 0.72f) / 0.28f;
                    float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                    float env = Mathf.Exp(-nt * 22f);
                    data[i] = (noise * 0.6f + Mathf.Sin(nt * 120f) * 0.4f) * env * 0.9f;
                }
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateWoodCrack(string name)
        {
            float duration = 0.16f;
            int len = Mathf.FloorToInt(SampleRate * duration);
            float[] data = new float[len];
            System.Random rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float env = Mathf.Exp(-t * 24f);
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                float thud = Mathf.Sin(2f * Mathf.PI * 165f * t * duration);
                data[i] = Mathf.Clamp((noise * 0.65f + thud * 0.55f) * env * 0.85f, -1f, 1f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateHighSnap(string name, float freq, float duration)
        {
            int len = Mathf.FloorToInt(SampleRate * duration);
            float[] data = new float[len];
            System.Random rng = new System.Random(name.GetHashCode());
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float env = Mathf.Exp(-t * 32f);
                float ring = Mathf.Sin(2f * Mathf.PI * freq * t * duration) + 0.5f * Mathf.Sin(2f * Mathf.PI * freq * 1.47f * t * duration);
                float click = (float)(rng.NextDouble() * 2.0 - 1.0) * Mathf.Exp(-t * 60f);
                data[i] = Mathf.Clamp((ring * 0.5f + click * 0.7f) * env * 0.8f, -1f, 1f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateGrinderBuzz(string name)
        {
            float duration = 0.22f;
            int len = Mathf.FloorToInt(SampleRate * duration);
            float[] data = new float[len];
            System.Random rng = new System.Random(77);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float sec = t * duration;
                float env = Mathf.Sin(t * Mathf.PI);
                float saw = Mathf.Repeat(sec * 310f, 1f) * 2f - 1f;
                float sparks = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.45f;
                data[i] = (saw * 0.35f + sparks) * env * 0.65f;
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateVaultGroan(string name)
        {
            float duration = 1.25f;
            int len = Mathf.FloorToInt(SampleRate * duration);
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float freq = Mathf.Lerp(95f, 145f, t) + Mathf.Sin(t * 24f) * 18f;
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float env = Mathf.Sin(t * Mathf.PI);
                data[i] = (Mathf.Sin(phase) * 0.6f + Mathf.Sin(phase * 3.01f) * 0.25f) * env * 0.75f;
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateDoubleKnock(string name)
        {
            float duration = 0.55f;
            int len = Mathf.FloorToInt(SampleRate * duration);
            float[] data = new float[len];
            float[] offsets = { 0.02f, 0.24f };
            for (int k = 0; k < offsets.Length; k++)
            {
                int start = Mathf.FloorToInt(offsets[k] * SampleRate);
                int knockLen = Mathf.FloorToInt(0.14f * SampleRate);
                for (int i = 0; i < knockLen && start + i < len; i++)
                {
                    float t = i / (float)knockLen;
                    float env = Mathf.Exp(-t * 16f);
                    float sec = i / (float)SampleRate;
                    float body = Mathf.Sin(2f * Mathf.PI * 135f * sec) + 0.45f * Mathf.Sin(2f * Mathf.PI * 290f * sec);
                    data[start + i] += body * env * 0.75f;
                }
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateWindUpToyChime(string name)
        {
            float duration = 0.95f;
            int len = Mathf.FloorToInt(SampleRate * duration);
            float[] data = new float[len];
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f }; // C5 E5 G5 C6
            for (int n = 0; n < notes.Length; n++)
            {
                int start = Mathf.FloorToInt(n * 0.20f * SampleRate);
                int noteLen = Mathf.FloorToInt(0.28f * SampleRate);
                for (int i = 0; i < noteLen && start + i < len; i++)
                {
                    float t = i / (float)noteLen;
                    float sec = i / (float)SampleRate;
                    float env = Mathf.Exp(-t * 7f);
                    float bell = Mathf.Sin(2f * Mathf.PI * notes[n] * sec) + 0.35f * Mathf.Sin(2f * Mathf.PI * notes[n] * 2f * sec);
                    data[start + i] += bell * env * 0.42f;
                }
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateToneBlip(string name, float f0, float f1, float duration)
        {
            int len = Mathf.FloorToInt(SampleRate * duration);
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float freq = Mathf.Lerp(f0, f1, t);
                phase += (2f * Mathf.PI * freq) / SampleRate;
                float env = Mathf.Sin(t * Mathf.PI);
                data[i] = Mathf.Sin(phase) * env * 0.55f;
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateCompactorCrush(string name)
        {
            float duration = 0.55f;
            int len = Mathf.FloorToInt(SampleRate * duration);
            float[] data = new float[len];
            System.Random rng = new System.Random(1987);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float sec = i / (float)SampleRate;
                float env = Mathf.Sin(t * Mathf.PI);
                float rumble = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(110f, 52f, t) * sec);
                float crunch = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.4f;
                data[i] = Mathf.Clamp((rumble * 0.65f + crunch) * env * 0.8f, -1f, 1f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateCashRegister(string name)
        {
            float duration = 0.42f;
            int len = Mathf.FloorToInt(SampleRate * duration);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float sec = i / (float)SampleRate;
                float env1 = Mathf.Exp(-t * 10f);
                float env2 = t > 0.18f ? Mathf.Exp(-(t - 0.18f) * 9f) : 0f;
                float s1 = Mathf.Sin(2f * Mathf.PI * 1318.5f * sec) * env1;
                float s2 = Mathf.Sin(2f * Mathf.PI * 1760f * sec) * env2;
                data[i] = (s1 + s2) * 0.45f;
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateThermalPrinter(string name)
        {
            float duration = 0.9f;
            int len = Mathf.FloorToInt(SampleRate * duration);
            float[] data = new float[len];
            System.Random rng = new System.Random(87);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)len;
                float sec = i / (float)SampleRate;
                float stepper = Mathf.Sin(2f * Mathf.PI * 420f * sec) * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 26f * sec));
                float paper = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.2f;
                float tear = t > 0.86f ? (float)(rng.NextDouble() * 2.0 - 1.0) * 0.7f : 0f;
                data[i] = Mathf.Clamp((stepper * 0.28f + paper + tear) * 0.7f, -1f, 1f);
            }
            return MakeClip(name, data);
        }

        private static AudioClip CreateWarehouseNightHum()
        {
            float duration = 2.0f;
            int len = Mathf.FloorToInt(SampleRate * duration);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float sec = i / (float)SampleRate;
                float hum = Mathf.Sin(2f * Mathf.PI * 60f * sec) * 0.45f
                          + Mathf.Sin(2f * Mathf.PI * 120f * sec) * 0.22f
                          + Mathf.Sin(2f * Mathf.PI * 180f * sec) * 0.08f;
                data[i] = hum * 0.25f;
            }
            return MakeClip("WarehouseNightHum", data);
        }
    }
}
