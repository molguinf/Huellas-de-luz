using System;
using HuellasDeLuz.Audio;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using UnityEngine;
using UnityEngine.Rendering;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Ambiente por zonas: niebla, luz ambiental, cielo y música se funden según dónde está el protagonista
    /// y según si esa zona ya se restauró. El progreso global calienta la luna y el cielo.
    /// </summary>
    public class AtmosphereDirector : MonoBehaviour
    {
        [Serializable]
        public class Zone
        {
            public string name = "Zona";
            public Vector3 center;
            public float radius = 60f;
            public string restoreFlag = "";
            public Color fogDead = new Color(0.1f, 0.13f, 0.2f);
            public Color fogLive = new Color(0.45f, 0.42f, 0.5f);
            public float densityDead = 0.0075f;
            public float densityLive = 0.0034f;
            public Color ambientDead = new Color(0.2f, 0.24f, 0.33f);
            public Color ambientLive = new Color(0.5f, 0.46f, 0.46f);
            public string musicDead = "";
            public string musicLive = "";
        }

        [SerializeField] Zone[] zones = null;
        [SerializeField] Light moon = null;
        [SerializeField] Color moonDead = new Color(0.74f, 0.79f, 0.92f);
        [SerializeField] Color moonLive = new Color(1f, 0.85f, 0.66f);
        [SerializeField] float moonIntensityDead = 1.05f;
        [SerializeField] float moonIntensityLive = 1.7f;
        [SerializeField] Material skyMaterial = null;
        [SerializeField] Vector3 heightFog = new Vector3(-22f, -70f, 0.92f);
        [SerializeField] float blendSpeed = 0.6f;
        [SerializeField] Camera mainCamera = null;

        Transform player;
        Zone zone;
        Color fog, ambient;
        float density, warm, nextZoneCheck;

        static readonly int HeightFogId = Shader.PropertyToID("_HL_HeightFog");
        static readonly int WindId = Shader.PropertyToID("_HL_Wind");
        static readonly int WarmId = Shader.PropertyToID("_Warm");

        public Zone CurrentZone => zone;

        void Awake()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            Shader.SetGlobalVector(HeightFogId, new Vector4(heightFog.x, heightFog.y, heightFog.z, 0f));
            Shader.SetGlobalVector(WindId, new Vector4(1f, 0.3f, 0.7f, 0f));
        }

        void Start()
        {
            GameObject p = GameObject.FindWithTag("Player");
            if (p != null)
                player = p.transform;
            PickZone();
            if (zone == null)
                return;
            bool live = IsLive(zone);
            fog = live ? zone.fogLive : zone.fogDead;
            ambient = live ? zone.ambientLive : zone.ambientDead;
            density = live ? zone.densityLive : zone.densityDead;
            warm = TargetWarm();
            Apply();
        }

        static bool IsLive(Zone z) => string.IsNullOrEmpty(z.restoreFlag) ? GameState.Has(Ids.FaroEncendido) : GameState.Has(z.restoreFlag) || GameState.Has(Ids.FaroEncendido);

        static float TargetWarm()
        {
            if (GameState.Has(Ids.FaroEncendido))
                return 1f;
            return Mundo1Guion.SoulsHelped * 0.16f;
        }

        void PickZone()
        {
            if (player == null || zones == null)
                return;
            float best = float.MaxValue;
            foreach (Zone z in zones)
            {
                float d = Vector3.Distance(player.position, z.center) / z.radius;
                if (d < best)
                {
                    best = d;
                    zone = z;
                }
            }
        }

        void Update()
        {
            if (Time.time >= nextZoneCheck)
            {
                nextZoneCheck = Time.time + 0.5f;
                PickZone();
            }
            if (zone == null)
                return;

            bool live = IsLive(zone);
            float k = 1f - Mathf.Exp(-blendSpeed * Time.deltaTime);
            fog = Color.Lerp(fog, live ? zone.fogLive : zone.fogDead, k);
            ambient = Color.Lerp(ambient, live ? zone.ambientLive : zone.ambientDead, k);
            density = Mathf.Lerp(density, live ? zone.densityLive : zone.densityDead, k);
            warm = Mathf.Lerp(warm, TargetWarm(), k * 0.5f);
            Apply();
            AudioDirector.Music(live ? zone.musicLive : zone.musicDead);
        }

        void Apply()
        {
            RenderSettings.fogColor = fog;
            RenderSettings.fogDensity = density;
            RenderSettings.ambientSkyColor = ambient;
            RenderSettings.ambientEquatorColor = ambient * 0.72f;
            RenderSettings.ambientGroundColor = ambient * 0.34f;
            if (mainCamera != null)
                mainCamera.backgroundColor = fog;
            if (moon != null)
            {
                moon.color = Color.Lerp(moonDead, moonLive, warm);
                moon.intensity = Mathf.Lerp(moonIntensityDead, moonIntensityLive, warm);
            }
            if (skyMaterial != null)
                skyMaterial.SetFloat(WarmId, warm);
        }
    }
}
