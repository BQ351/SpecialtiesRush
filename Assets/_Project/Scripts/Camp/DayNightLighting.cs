using UnityEngine;
using UnityEngine.Rendering;

namespace SpecialtiesRush.Camp
{
    /// <summary>
    /// Luz según la hora del CampClock: amanecer cálido, mediodía claro, atardecer naranja y noche azulada
    /// (oscura pero jugable). De noche se encienden las luces de la fogata y las linternas del campamento.
    /// Usa una copia del material del cielo para no modificar el asset.
    /// </summary>
    public class DayNightLighting : MonoBehaviour
    {
        [SerializeField] Light sun;
        [SerializeField] Light[] nightLights;

        [Header("Horas")]
        [SerializeField] float sunrise = 6f;
        [SerializeField] float sunset = 20f;

        [Header("Colores")]
        [SerializeField] Color dayLight = new(1f, 0.93f, 0.82f);
        [SerializeField] Color goldenLight = new(1f, 0.62f, 0.35f);
        [SerializeField] Color moonLight = new(0.55f, 0.65f, 0.95f);
        [SerializeField] Color daySky = new(0.62f, 0.72f, 0.85f), dayEquator = new(0.55f, 0.6f, 0.5f), dayGround = new(0.3f, 0.28f, 0.22f);
        [SerializeField] Color nightSky = new(0.16f, 0.2f, 0.34f), nightEquator = new(0.12f, 0.14f, 0.22f), nightGround = new(0.06f, 0.06f, 0.08f);
        [SerializeField] Color dayFog = new(0.7f, 0.79f, 0.84f), duskFog = new(0.85f, 0.6f, 0.45f), nightFog = new(0.06f, 0.08f, 0.15f);

        Material sky;
        float skyExposure = 1f;
        Color skyTint = Color.white;
        float[] nightIntensity;

        void Start()
        {
            if (sun == null) sun = RenderSettings.sun;
            if (RenderSettings.skybox != null)
            {
                sky = new Material(RenderSettings.skybox);
                RenderSettings.skybox = sky;
                if (sky.HasProperty("_Exposure")) skyExposure = sky.GetFloat("_Exposure");
                if (sky.HasProperty("_TintColor")) skyTint = sky.GetColor("_TintColor");
            }
            RenderSettings.ambientMode = AmbientMode.Trilight;
            nightIntensity = new float[nightLights?.Length ?? 0];
            for (int i = 0; i < nightIntensity.Length; i++) nightIntensity[i] = nightLights[i] != null ? nightLights[i].intensity : 0f;
        }

        void Update()
        {
            var clock = CampClock.Instance;
            float h = clock != null ? clock.Hour : 12f;

            // 0 de noche, 1 de día, con transiciones de ~1,5 h al amanecer y al atardecer.
            float day = Smooth(sunrise - 0.75f, sunrise + 0.75f, h) * (1f - Smooth(sunset - 0.75f, sunset + 0.75f, h));
            // Hora dorada: cerca del amanecer y del atardecer.
            float golden = Mathf.Max(1f - Mathf.Abs(h - (sunrise + 0.6f)) / 1.5f, 1f - Mathf.Abs(h - (sunset - 0.6f)) / 1.5f);
            golden = Mathf.Clamp01(golden) * day;

            if (sun != null)
            {
                float t = Mathf.InverseLerp(sunrise, sunset, h);
                bool isDay = day > 0.35f;
                float elevation = isDay ? Mathf.Lerp(8f, 65f, Mathf.Sin(t * Mathf.PI)) : 40f;
                float azimuth = isDay ? Mathf.Lerp(-110f, 110f, t) : 150f;
                sun.transform.rotation = Quaternion.Euler(elevation, azimuth, 0f);
                var dayColor = Color.Lerp(dayLight, goldenLight, golden);
                sun.color = isDay ? dayColor : moonLight;
                sun.intensity = isDay ? Mathf.Lerp(0.35f, 1.3f, day) : Mathf.Lerp(0.3f, 0.35f, day);
                sun.shadowStrength = isDay ? 1f : 0.5f;
            }

            RenderSettings.ambientSkyColor = Color.Lerp(nightSky, daySky, day);
            RenderSettings.ambientEquatorColor = Color.Lerp(nightEquator, dayEquator, day);
            RenderSettings.ambientGroundColor = Color.Lerp(nightGround, dayGround, day);
            RenderSettings.fogColor = Color.Lerp(nightFog, Color.Lerp(dayFog, duskFog, golden), day);

            if (sky != null)
            {
                if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", skyExposure * Mathf.Lerp(0.12f, 1f, day));
                if (sky.HasProperty("_TintColor")) sky.SetColor("_TintColor", Color.Lerp(new Color(0.35f, 0.4f, 0.65f), Color.Lerp(skyTint, new Color(1f, 0.75f, 0.6f), golden * 0.6f), day));
            }

            float night = 1f - day;
            for (int i = 0; i < nightIntensity.Length; i++)
            {
                if (nightLights[i] == null) continue;
                nightLights[i].enabled = night > 0.05f;
                nightLights[i].intensity = nightIntensity[i] * Mathf.Clamp01(night * 1.5f);
            }
        }

        void OnDestroy()
        {
            if (sky != null) Destroy(sky);
        }

        static float Smooth(float a, float b, float v)
        {
            float t = Mathf.Clamp01((v - a) / (b - a));
            return t * t * (3f - 2f * t);
        }
    }
}
