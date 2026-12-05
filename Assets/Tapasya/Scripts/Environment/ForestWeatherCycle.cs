using UnityEngine;
using UnityEngine.Rendering;
using Unity.Cinemachine;

namespace Tapasya.Environment
{
    public sealed class ForestWeatherCycle : MonoBehaviour
    {
        public enum Phase { Sunny, Rainy, Night }
        // The final Sunny is the next loop's first state, avoiding a double hold.
        public static readonly Phase[] Sequence = { Phase.Sunny, Phase.Rainy, Phase.Night, Phase.Rainy };
        [Min(1)] public float phaseDuration = 75;
        [Min(1)] public float transitionDuration = 18;
        public Light sun, combatFill;
        public ParticleSystem rain;
        public AudioSource rainAudio, nightAudio, forestAudio;
        [Min(1)] public float minimumThunderInterval = 10;
        [Min(1)] public float maximumThunderInterval = 24;
        public Material sky;
        [Min(0)] public float lightningIntensity = 5;
        [Min(.05f)] public float lightningDuration = .45f;
        [Min(0)] public float thunderShakeStrength = .22f;
        [Min(0)] public float heavyRainEmission = 6000;
        [Header("Atmospheric depth")]
        [Min(0)] public float sunnyFogDensity = .009f;
        [Min(0)] public float rainyFogDensity = .018f;
        [Min(0)] public float nightFogDensity = .013f;
        public int PhaseIndex { get; private set; }
        public float Elapsed { get; private set; }
        public float RainAmount { get; private set; }
        public float NightAmount { get; private set; }
        Material originalSky, liveSky;
        AudioClip rainClip, nightClip, thunderClip;
        AudioSource thunderAudio;
        float thunderCountdown;
        CinemachineImpulseSource thunderImpulse;
        float lightningRemaining;
        void Awake()
        {
            originalSky = RenderSettings.skybox;
            if (sky) { liveSky = new Material(sky); RenderSettings.skybox = liveSky; }
            rainClip = Sound(false); nightClip = Sound(true);
            thunderClip = ThunderSound();
            thunderAudio = gameObject.AddComponent<AudioSource>();
            thunderAudio.playOnAwake = false;
            thunderAudio.loop = false;
            thunderAudio.spatialBlend = 0;
            thunderAudio.clip = thunderClip;
            thunderImpulse = gameObject.AddComponent<CinemachineImpulseSource>();
            thunderImpulse.ImpulseDefinition.ImpulseChannel = 1;
            thunderImpulse.ImpulseDefinition.ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump;
            thunderImpulse.ImpulseDefinition.ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform;
            thunderImpulse.ImpulseDefinition.ImpulseDuration = .65f;
            if (rain)
            {
                var main = rain.main;
                // Leave room for a full lifetime of heavy rainfall without hitting the particle cap.
                main.maxParticles = Mathf.Max(main.maxParticles,
                    Mathf.CeilToInt(heavyRainEmission * main.startLifetime.constantMax * 1.2f));
            }
            ResetThunderCountdown();
            if (rainAudio) { rainAudio.clip = rainClip; rainAudio.Play(); }
            if (nightAudio) { nightAudio.clip = nightClip; nightAudio.Play(); }
            Apply(0, 0);
        }
        void Update()
        {
            Elapsed += Time.deltaTime;
            float length = Mathf.Max(1, phaseDuration) + Mathf.Max(1, transitionDuration);
            while (Elapsed >= length) { Elapsed -= length; PhaseIndex = (PhaseIndex + 1) % Sequence.Length; }
            float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01((Elapsed - phaseDuration) / Mathf.Max(1, transitionDuration)));
            Phase a = Sequence[PhaseIndex], b = Sequence[(PhaseIndex + 1) % Sequence.Length];
            Apply(Mathf.Lerp(a == Phase.Rainy ? 1 : 0, b == Phase.Rainy ? 1 : 0, t),
                Mathf.Lerp(a == Phase.Night ? 1 : 0, b == Phase.Night ? 1 : 0, t));
            UpdateThunder();
            UpdateLightning();
        }
        void UpdateLightning()
        {
            lightningRemaining = Mathf.Max(0, lightningRemaining - Time.deltaTime);
            float t = 1 - lightningRemaining / Mathf.Max(.05f, lightningDuration);
            // A strong initial crack followed by a shorter secondary flicker.
            float flash = lightningRemaining <= 0 ? 0 :
                Mathf.Exp(-t * 14) + .55f * Mathf.Exp(-Mathf.Pow((t - .38f) / .09f, 2));
            if (liveSky && flash > 0)
                liveSky.SetFloat("_Exposure", liveSky.GetFloat("_Exposure") + lightningIntensity * flash * .25f);
        }
        void ResetThunderCountdown()
        {
            float minimum = Mathf.Max(1, minimumThunderInterval);
            thunderCountdown = Random.Range(minimum, Mathf.Max(minimum, maximumThunderInterval));
        }
        void UpdateThunder()
        {
            if (RainAmount < .55f)
            {
                if (thunderAudio.isPlaying) thunderAudio.Stop();
                ResetThunderCountdown();
                return;
            }
            thunderAudio.volume = RainAmount * .55f * Tapasya.Audio.GameAudio.EffectsVolume;
            thunderCountdown -= Time.deltaTime;
            if (thunderCountdown > 0 || thunderAudio.isPlaying) return;
            thunderAudio.pitch = Random.Range(.88f, 1.08f);
            thunderAudio.Play();
            lightningRemaining = Mathf.Max(.05f, lightningDuration);
            thunderImpulse.GenerateImpulseWithForce(thunderShakeStrength * RainAmount);
            ResetThunderCountdown();
        }
        public void Preview(Phase phase) { Apply(phase == Phase.Rainy ? 1 : 0, phase == Phase.Night ? 1 : 0); }
        void Apply(float wet, float dark)
        {
            RainAmount = wet; NightAmount = dark;
            Color dayFog = new Color(.47f,.57f,.58f), rainFog = new Color(.26f,.34f,.39f), nightFog = new Color(.075f,.12f,.21f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(dayFog, rainFog, wet), nightFog, dark);
            RenderSettings.fogDensity = Mathf.Lerp(Mathf.Lerp(sunnyFogDensity,rainyFogDensity,wet),nightFogDensity,dark);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(Color.Lerp(new Color(.55f,.64f,.7f),new Color(.34f,.43f,.5f),wet), new Color(.22f,.3f,.46f),dark);
            RenderSettings.ambientEquatorColor = RenderSettings.ambientSkyColor * .7f;
            RenderSettings.ambientGroundColor = RenderSettings.ambientSkyColor * .45f;
            Material s = liveSky ? liveSky : sky;
            if (s)
            {
                s.SetColor("_SkyTint",Color.Lerp(Color.Lerp(new Color(.46f,.61f,.79f),new Color(.28f,.34f,.4f),wet),new Color(.025f,.045f,.1f),dark));
                s.SetFloat("_Exposure",Mathf.Lerp(Mathf.Lerp(1.15f,.65f,wet),.22f,dark));
                s.SetFloat("_AtmosphereThickness",Mathf.Lerp(1,2.1f,wet));
            }
            if (rain)
            {
                // Sound and visible density use the same weather envelope.
                var emission = rain.emission;
                emission.rateOverTime = heavyRainEmission * wet;
                if (Application.isPlaying && wet > 0 && !rain.isPlaying) rain.Play();
            }
            float volume = Tapasya.Audio.GameAudio.EffectsVolume;
            if (rainAudio) rainAudio.volume = wet * .16f * volume;
            if (nightAudio) nightAudio.volume = dark * .07f * volume;
            if (forestAudio) forestAudio.volume = (1-wet*.7f)*(1-dark*.65f)*.06f*volume;
        }
        static AudioClip Sound(bool insects)
        {
            const int rate = 22050, seconds = 8;
            float[] data = new float[rate * seconds]; var random = new System.Random(insects ? 73 : 108);
            float low = 0;
            for (int i=0;i<data.Length;i++)
            {
                float t = i/(float)rate, noise = (float)random.NextDouble()*2-1;
                low = low*.94f + noise*.06f;
                float envelope = Mathf.Min(1,Mathf.Min(t*8,(seconds-t)*8));
                data[i] = envelope * (insects ? Mathf.Sin(t*2*Mathf.PI*3800)*Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*2*Mathf.PI*3)),10)*.15f + low*.04f : noise*.23f+low*.7f);
            }
            var clip=AudioClip.Create(insects?"Forest night insects":"Forest rainfall",data.Length,1,rate,false);clip.SetData(data,0);return clip;
        }
        static AudioClip ThunderSound()
        {
            const int rate = 22050, seconds = 7;
            var data = new float[rate * seconds];
            var random = new System.Random(216);
            float rumble = 0, body = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)rate;
                float noise = (float)random.NextDouble() * 2 - 1;
                rumble = rumble * .985f + noise * .015f;
                body = body * .8f + noise * .2f;
                float attack = Mathf.Clamp01(t / .025f);
                float tail = Mathf.Clamp01((seconds - t) / 1.5f);
                float swell = .7f + .3f * Mathf.Sin(t * 9 + Mathf.Sin(t * 3));
                float crack = noise * Mathf.Exp(-t * 13) * .35f;
                data[i] = Mathf.Clamp(attack * tail * (crack +
                    (rumble * 4 * swell + body * .65f) * Mathf.Exp(-t * .48f)), -.95f, .95f);
            }
            var clip = AudioClip.Create("Forest thunder", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
        void OnDisable()
        {
            if (thunderAudio) thunderAudio.Stop();
            lightningRemaining = 0;
            ResetThunderCountdown();
        }
        void OnDestroy()
        {
            if (liveSky) { RenderSettings.skybox=originalSky; Destroy(liveSky); }
            if (rainClip) Destroy(rainClip); if (nightClip) Destroy(nightClip);
            if (thunderAudio) Destroy(thunderAudio);
            if (thunderImpulse) Destroy(thunderImpulse);
            if (thunderClip) Destroy(thunderClip);
        }
    }
}
