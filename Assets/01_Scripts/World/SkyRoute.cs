using System;
using System.Collections;
using System.Text;
using HuellasDeLuz.Player;
using HuellasDeLuz.Procedural;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Ruta de las Islas del Viento: plataformas entre islas ancla fijas, colocadas con semilla + estado y validadas
    /// contra el alcance real del salto. Cambia cuando Noa parte. Si una semilla no da solución se prueba la
    /// siguiente, de modo que cualquier partida tiene ruta. Las reglas son simétricas: se puede ir y volver.
    /// Evolución de ShiftingRoute (decisión D-24).
    /// </summary>
    public class SkyRoute : MonoBehaviour
    {
        [Serializable]
        public class Segment
        {
            public string name = "Tramo";
            public Transform from;
            public float fromRadius = 6f;
            public Transform to;
            public float toRadius = 6f;
            public SkyPlatform[] platforms;
        }

        [SerializeField] Segment[] segments = null;
        [SerializeField] string hardFlag = "";
        [SerializeField] PlayerController metricsSource = null;
        [SerializeField] LayoutRules easyRules = new LayoutRules
        {
            RadiusMin = 1.9f, RadiusMax = 2.6f, MinGap = 1.0f, ReachSafety = 0.8f, MaxRise = 1.05f, MaxDrop = 1.05f,
            LateralSpread = 2.6f, HeightJitter = 0.25f, MaxTurnDegrees = 35f,
        };
        [SerializeField] LayoutRules hardRules = new LayoutRules
        {
            RadiusMin = 1.4f, RadiusMax = 2.1f, MinGap = 1.5f, ReachSafety = 0.74f, MinRunningJumps = 2, MaxRise = 1.1f, MaxDrop = 1.1f,
            LateralSpread = 4.5f, HeightJitter = 0.4f, MaxTurnDegrees = 42f,
        };
        [SerializeField] float travelTime = 2f;
        [SerializeField] float stagger = 0.18f;
        [SerializeField] Material particleMaterial = null;

        int appliedStage = -1;

        public bool IsShifting { get; private set; }
        public string LastReport { get; private set; }

        public static int SeedFor(int worldSeed, int stage, int segment, int attempt) =>
            worldSeed * 7919 + stage * 2377 + segment * 104729 + attempt * 31;

        JumpMetrics Metrics => metricsSource != null
            ? new JumpMetrics
            {
                WalkSpeed = metricsSource.WalkSpeed, RunSpeed = metricsSource.RunSpeed, JumpHeight = metricsSource.JumpHeight,
                Gravity = metricsSource.Gravity, FallGravityMultiplier = metricsSource.FallGravityMultiplier,
            }
            : JumpMetrics.Default;

        void Start()
        {
            ApplyStage(GameState.Has(hardFlag) ? 1 : 0, false);
            GameState.FlagSet += OnFlag;
        }

        void OnDestroy() => GameState.FlagSet -= OnFlag;

        void OnFlag(string flag)
        {
            if (flag == hardFlag)
                ApplyStage(1, true);
        }

        /// <summary>Calcula la disposición sin moverla. Devuelve falso si algún tramo no tiene solución.</summary>
        public bool TryLayout(int worldSeed, int stage, out PlatformSlot[][] layouts, StringBuilder report)
        {
            layouts = new PlatformSlot[segments.Length][];
            LayoutRules rules = stage == 0 ? easyRules : hardRules;
            bool ok = true;
            for (int k = 0; k < segments.Length; k++)
            {
                Segment s = segments[k];
                var from = new PlatformSlot(s.from.position, s.fromRadius);
                var to = new PlatformSlot(s.to.position, s.toRadius);
                bool found = false;
                for (int attempt = 0; attempt < 24 && !found; attempt++)
                {
                    found = RouteLayoutGenerator.TryGenerate(from, to, s.platforms.Length, rules, Metrics,
                        SeedFor(worldSeed, stage, k, attempt), null, out layouts[k], out int tries, 1500);
                    if (found)
                    {
                        report?.AppendLine($"  {s.name}, estado {stage}: válido (variante {attempt}, intento {tries}).");
                        RouteLayoutGenerator.Validate(from, layouts[k], to, rules, Metrics, report);
                    }
                }
                if (!found)
                    report?.AppendLine($"  {s.name}, estado {stage}: SIN SOLUCIÓN.");
                ok &= found;
            }
            return ok;
        }

        void ApplyStage(int stage, bool animate)
        {
            if (stage == appliedStage)
                return;
            var report = new StringBuilder();
            if (!TryLayout(GameState.WorldSeed, stage, out PlatformSlot[][] layouts, report))
            {
                Debug.LogError($"SkyRoute: no hay disposición válida.\n{report}", this);
                return;
            }
            LastReport = report.ToString();
            appliedStage = stage;

            if (animate)
            {
                StartCoroutine(Shift(layouts));
                return;
            }
            for (int k = 0; k < segments.Length; k++)
                for (int i = 0; i < segments[k].platforms.Length; i++)
                    segments[k].platforms[i].Place(layouts[k][i].Top, layouts[k][i].Radius);
        }

        IEnumerator Shift(PlatformSlot[][] layouts)
        {
            IsShifting = true;
            Audio.AudioDirector.Sfx("muros");
            float wait = 0f;
            for (int k = 0; k < segments.Length; k++)
            {
                for (int i = 0; i < segments[k].platforms.Length; i++)
                {
                    StartCoroutine(Move(segments[k].platforms[i], layouts[k][i], wait));
                    wait += stagger;
                }
            }
            yield return new WaitForSeconds(wait + travelTime + 0.1f);
            IsShifting = false;
        }

        IEnumerator Move(SkyPlatform platform, PlatformSlot target, float delay)
        {
            yield return new WaitForSeconds(delay);
            Vector3 from = platform.transform.position;
            float fromRadius = platform.Radius;
            platform.SetColliders(false);
            for (float t = 0f; t < travelTime; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / travelTime);
                platform.Place(Vector3.Lerp(from, target.Top, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 1.8f), Mathf.Lerp(fromRadius, target.Radius, k));
                yield return null;
            }
            platform.Place(target.Top, target.Radius);
            platform.SetColliders(true);
            LightBurst.Spawn(target.Top + Vector3.up * 0.2f, new Color(0.55f, 0.85f, 1f), particleMaterial, burstCount: 24, speed: 2f, size: 0.2f, lifetime: 1f, radius: target.Radius * 0.7f);
        }
    }
}
