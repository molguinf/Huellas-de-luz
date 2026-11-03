using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Transformación visible de la zona inicial al resolver el acertijo: disminuye la niebla, la luz
    /// se vuelve más cálida, se encienden los faroles, despiertan los cristales, crecen flores de luz,
    /// la superficie recupera color y se reconstruye el puente. Se ejecuta una sola vez.
    /// Todos los cambios ocurren en tiempo de ejecución; la escena guardada no se modifica.
    /// La persistencia de este estado llegará con el sistema de guardado (T-7.3).
    /// </summary>
    public class WorldRestoration : MonoBehaviour
    {
        [SerializeField] float duration = 4.5f;

        [Header("Atmósfera restaurada")]
        [SerializeField] float restoredFogDensity = 0.0085f;
        [SerializeField] Color restoredFogColor = new Color(0.17f, 0.21f, 0.30f);
        [SerializeField] Color restoredAmbientSky = new Color(0.42f, 0.46f, 0.58f);
        [SerializeField] Color restoredAmbientEquator = new Color(0.26f, 0.27f, 0.32f);
        [SerializeField] Color restoredAmbientGround = new Color(0.10f, 0.11f, 0.12f);
        [SerializeField] Light moon = null;
        [SerializeField] float restoredMoonIntensity = 1.3f;
        [SerializeField] Color restoredMoonColor = new Color(0.86f, 0.84f, 0.95f);
        [SerializeField] Camera targetCamera = null;
        [SerializeField] Volume restoredVolume = null;

        [Header("Elementos que despiertan")]
        [SerializeField] Light[] lightsToIgnite = null;
        [SerializeField] Renderer[] glowsToIgnite = null;
        [SerializeField] Renderer[] crystalsToAwaken = null;
        [SerializeField] Material awakenedCrystalMaterial = null;
        [SerializeField] Renderer[] surfacesToTint = null;
        [SerializeField] Color restoredSurfaceColor = new Color(0.36f, 0.52f, 0.42f);
        [SerializeField] Transform[] growables = null;
        [SerializeField] BridgeReconstruction bridge = null;

        [Header("Efectos")]
        [SerializeField] Transform effectCenter = null;
        [SerializeField] Material particleMaterial = null;
        [SerializeField] AudioSource audioSource = null;

        float fogDensity0, moonIntensity0;
        Color fogColor0, sky0, equator0, ground0, moonColor0;
        float[] lightTargets;
        Material[] glowMaterials, surfaceMaterials;
        Color[] glowTargets, surfaceColors0;
        Vector3[] growScales;

        public bool Played { get; private set; }

        void Awake()
        {
            fogDensity0 = RenderSettings.fogDensity;
            fogColor0 = RenderSettings.fogColor;
            sky0 = RenderSettings.ambientSkyColor;
            equator0 = RenderSettings.ambientEquatorColor;
            ground0 = RenderSettings.ambientGroundColor;
            if (moon != null)
            {
                moonIntensity0 = moon.intensity;
                moonColor0 = moon.color;
            }
            if (restoredVolume != null)
                restoredVolume.weight = 0f;

            // Estado «apagado» inicial de los elementos que se restaurarán.
            lightTargets = new float[Length(lightsToIgnite)];
            for (int i = 0; i < lightTargets.Length; i++)
            {
                lightTargets[i] = lightsToIgnite[i].intensity;
                lightsToIgnite[i].intensity = 0f;
            }

            glowMaterials = new Material[Length(glowsToIgnite)];
            glowTargets = new Color[glowMaterials.Length];
            for (int i = 0; i < glowMaterials.Length; i++)
            {
                glowMaterials[i] = glowsToIgnite[i].material;
                glowTargets[i] = glowMaterials[i].GetColor("_EmissionColor");
                glowMaterials[i].SetColor("_EmissionColor", Color.black);
            }

            surfaceMaterials = new Material[Length(surfacesToTint)];
            surfaceColors0 = new Color[surfaceMaterials.Length];
            for (int i = 0; i < surfaceMaterials.Length; i++)
            {
                surfaceMaterials[i] = surfacesToTint[i].material;
                surfaceColors0[i] = surfaceMaterials[i].GetColor("_BaseColor");
            }

            growScales = new Vector3[Length(growables)];
            for (int i = 0; i < growScales.Length; i++)
            {
                growScales[i] = growables[i].localScale;
                growables[i].localScale = Vector3.zero;
                growables[i].gameObject.SetActive(false);
            }
        }

        public void Play()
        {
            if (Played)
                return;
            Played = true;
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            Vector3 center = effectCenter != null ? effectCenter.position : transform.position;

            if (audioSource != null)
                audioSource.PlayOneShot(ProceduralSfx.Restoration());
            LightBurst.Spawn(center + Vector3.up, new Color(1f, 0.85f, 0.55f), particleMaterial,
                burstCount: 160, speed: 7f, size: 0.45f, lifetime: 2.5f, radius: 1f);
            Light flare = CreateFlare(center + Vector3.up * 2f);

            if (bridge != null)
                bridge.Reconstruct();
            for (int i = 0; i < growScales.Length; i++)
                StartCoroutine(Grow(growables[i], growScales[i], 0.6f + 2.4f * i / Mathf.Max(1, growScales.Length)));

            bool crystalsAwake = false;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / duration);
                ApplyAtmosphere(k);
                ApplyElements(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration * 1.5f)), k);

                if (flare != null)
                    flare.intensity = 12f * Mathf.Sin(Mathf.Clamp01(t / 2f) * Mathf.PI);

                if (!crystalsAwake && t > duration * 0.35f)
                {
                    crystalsAwake = true;
                    AwakenCrystals();
                }
                yield return null;
            }

            ApplyAtmosphere(1f);
            ApplyElements(1f, 1f);
            if (!crystalsAwake)
                AwakenCrystals();
            if (flare != null)
                Destroy(flare.gameObject);

            // Motas de luz que quedan flotando sobre la zona restaurada.
            LightBurst.Spawn(center + Vector3.up * 0.5f, new Color(1f, 0.9f, 0.7f), particleMaterial,
                burstCount: 0, speed: 0.35f, size: 0.16f, lifetime: 6f, loop: true, rate: 14f, boxSize: new Vector3(14f, 0.5f, 14f));
        }

        void ApplyAtmosphere(float k)
        {
            RenderSettings.fogDensity = Mathf.Lerp(fogDensity0, restoredFogDensity, k);
            RenderSettings.fogColor = Color.Lerp(fogColor0, restoredFogColor, k);
            RenderSettings.ambientSkyColor = Color.Lerp(sky0, restoredAmbientSky, k);
            RenderSettings.ambientEquatorColor = Color.Lerp(equator0, restoredAmbientEquator, k);
            RenderSettings.ambientGroundColor = Color.Lerp(ground0, restoredAmbientGround, k);
            if (targetCamera != null)
                targetCamera.backgroundColor = RenderSettings.fogColor;
            if (moon != null)
            {
                moon.intensity = Mathf.Lerp(moonIntensity0, restoredMoonIntensity, k);
                moon.color = Color.Lerp(moonColor0, restoredMoonColor, k);
            }
            if (restoredVolume != null)
                restoredVolume.weight = k;
        }

        void ApplyElements(float lightK, float colorK)
        {
            for (int i = 0; i < lightTargets.Length; i++)
                lightsToIgnite[i].intensity = lightTargets[i] * lightK;
            for (int i = 0; i < glowMaterials.Length; i++)
                glowMaterials[i].SetColor("_EmissionColor", glowTargets[i] * lightK);
            for (int i = 0; i < surfaceMaterials.Length; i++)
                surfaceMaterials[i].SetColor("_BaseColor", Color.Lerp(surfaceColors0[i], restoredSurfaceColor, colorK));
        }

        void AwakenCrystals()
        {
            if (crystalsToAwaken == null || awakenedCrystalMaterial == null)
                return;
            foreach (Renderer crystal in crystalsToAwaken)
            {
                if (crystal == null)
                    continue;
                crystal.sharedMaterial = awakenedCrystalMaterial;
                LightBurst.Spawn(crystal.bounds.center, new Color(0.5f, 0.85f, 1f), particleMaterial,
                    burstCount: 18, speed: 1.6f, size: 0.18f, lifetime: 1.2f);
            }
        }

        static IEnumerator Grow(Transform target, Vector3 finalScale, float delay)
        {
            yield return new WaitForSeconds(delay);
            target.gameObject.SetActive(true);
            const float time = 0.7f;
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                float k = t / time;
                float overshoot = 1f + 2.2f * Mathf.Pow(k - 1f, 3f) + 1.2f * Mathf.Pow(k - 1f, 2f); // ease-out con leve rebote
                target.localScale = finalScale * overshoot;
                yield return null;
            }
            target.localScale = finalScale;
        }

        static Light CreateFlare(Vector3 position)
        {
            var flare = new GameObject("Destello_Restauracion").AddComponent<Light>();
            flare.transform.position = position;
            flare.type = LightType.Point;
            flare.color = new Color(1f, 0.82f, 0.55f);
            flare.range = 28f;
            flare.intensity = 0f;
            flare.shadows = LightShadows.None;
            return flare;
        }

        static int Length<T>(T[] array) => array != null ? array.Length : 0;
    }
}
