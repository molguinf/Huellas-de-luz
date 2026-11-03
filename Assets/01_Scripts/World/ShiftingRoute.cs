using System;
using System.Collections;
using System.Text;
using HuellasDeLuz.Player;
using HuellasDeLuz.Procedural;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Ruta de islas que se reordena. Empieza con una disposición sencilla y ordenada; al llamar a Reshape()
    /// las islas de cada tramo se mueven a una disposición más difícil generada con una semilla fija
    /// y validada contra el alcance real del salto. Las islas ancla (inicio y fin de cada tramo) no se mueven.
    /// Excepción documentada al GDD §9.2 (ruta principal manual), aprobada por la usuaria.
    /// </summary>
    public class ShiftingRoute : MonoBehaviour
    {
        [Serializable]
        public class Segment
        {
            public string name = "Tramo";
            public FloatingPlatform from;
            public FloatingPlatform to;
            [Tooltip("Islas que cambian, en orden de recorrido.")]
            public FloatingPlatform[] platforms;
            [Tooltip("Orbes de «huellas de luz»: 3 por hueco, en orden (platforms.Length + 1 huecos).")]
            public Transform[] trailOrbs;
        }

        [SerializeField] Segment[] segments = null;

        [Header("Generación")]
        [Tooltip("Semilla de la disposición difícil. La misma semilla produce siempre la misma ruta.")]
        [SerializeField] int seed = 7;
        [Tooltip("Si hay protagonista, se leen sus métricas reales de salto.")]
        [SerializeField] PlayerController metricsSource = null;
        [SerializeField] JumpMetrics fallbackMetrics = JumpMetrics.Default;

        [Header("Disposición sencilla (inicial)")]
        [SerializeField] float gentleGap = 1.3f;
        [SerializeField] float gentleRadiusMin = 1.5f;
        [SerializeField] float gentleRadiusMax = 2.8f;
        [SerializeField] float gentleCurve = 1.2f;
        [SerializeField] LayoutRules gentleRules = new LayoutRules
        {
            RadiusMin = 1.5f, RadiusMax = 2.8f, MinGap = 0.8f, WalkingOnly = true, MaxRise = 1.05f,
            LateralSpread = 2f, MaxTurnDegrees = 25f,
        };

        [Header("Disposición difícil (tras restaurar la luz)")]
        [SerializeField] LayoutRules hardRules = new LayoutRules
        {
            RadiusMin = 1.05f, RadiusMax = 1.8f, MinGap = 1.4f, ReachSafety = 0.75f, MinRunningJumps = 2,
            MaxRise = 1.1f, MaxDrop = 2f, LateralSpread = 2.4f, HeightJitter = 0.6f, MaxTurnDegrees = 40f,
        };

        [Header("Animación del cambio")]
        [SerializeField] float shakeTime = 0.6f;
        [SerializeField] float travelTime = 1.8f;
        [SerializeField] float stagger = 0.3f;
        [SerializeField] float arcHeight = 1.4f;
        [SerializeField] Material particleMaterial = null;
        [SerializeField] AudioSource audioSource = null;

        public bool IsShifting { get; private set; }
        public bool IsShifted { get; private set; }
        public int Seed => seed;

        /// <summary>Centro de las islas que cambian (para encuadrar la cámara).</summary>
        public Vector3 Centroid
        {
            get
            {
                Vector3 sum = Vector3.zero;
                int n = 0;
                foreach (Segment s in Valid())
                    foreach (FloatingPlatform p in s.platforms)
                    {
                        sum += p.Top;
                        n++;
                    }
                return n > 0 ? sum / n : transform.position;
            }
        }

        public JumpMetrics Metrics => metricsSource != null
            ? new JumpMetrics
            {
                WalkSpeed = metricsSource.WalkSpeed, RunSpeed = metricsSource.RunSpeed, JumpHeight = metricsSource.JumpHeight,
                Gravity = metricsSource.Gravity, FallGravityMultiplier = metricsSource.FallGravityMultiplier,
            }
            : fallbackMetrics;

        // ------------------------------------------------------------------ Disposición sencilla

        /// <summary>Coloca la ruta en su disposición sencilla (se usa al construir la escena). Devuelve si es válida.</summary>
        public bool ApplyGentleLayout(StringBuilder report)
        {
            bool valid = true;
            foreach (Segment s in Valid())
            {
                PlatformSlot from = Slot(s.from), to = Slot(s.to);
                PlatformSlot[] slots = RouteLayoutGenerator.Gentle(from, to, s.platforms.Length, gentleGap,
                    gentleRadiusMin, gentleRadiusMax, gentleCurve);
                report?.AppendLine($"  {s.name} (sencillo):");
                valid &= RouteLayoutGenerator.Validate(from, slots, to, gentleRules, Metrics, report);
                for (int i = 0; i < slots.Length; i++)
                {
                    s.platforms[i].transform.position = slots[i].Top;
                    s.platforms[i].SetRadius(slots[i].Radius);
                }
                PlaceTrail(s);
                AimLanterns(s);
            }
            return valid;
        }

        // ------------------------------------------------------------------ Disposición difícil

        /// <summary>
        /// Calcula la disposición difícil para una semilla sin mover nada.
        /// Con <paramref name="usePhysics"/> también rechaza posiciones ocupadas por otros colisionadores.
        /// </summary>
        public bool TryBuildHardLayout(int layoutSeed, bool usePhysics, out PlatformSlot[][] layouts, StringBuilder report)
        {
            Segment[] valid = Valid();
            layouts = new PlatformSlot[valid.Length][];
            bool ok = true;
            for (int k = 0; k < valid.Length; k++)
            {
                Segment s = valid[k];
                PlatformSlot from = Slot(s.from), to = Slot(s.to);
                Func<PlatformSlot, bool> clear = usePhysics ? slot => IsClear(slot) : null;
                // Cada tramo deriva su propia semilla de la principal, para que no se repita el mismo patrón.
                bool found = RouteLayoutGenerator.TryGenerate(from, to, s.platforms.Length, hardRules, Metrics,
                    layoutSeed * 7919 + k * 104729, clear, out layouts[k], out int attempts);
                report?.AppendLine($"  {s.name} (difícil, semilla {layoutSeed}): " +
                                   (found ? $"válido en el intento {attempts}" : $"sin disposición válida tras {attempts} intentos"));
                if (found)
                    RouteLayoutGenerator.Validate(from, layouts[k], to, hardRules, Metrics, report);
                ok &= found;
            }
            return ok;
        }

        bool IsClear(PlatformSlot slot)
        {
            // Espacio libre sobre la superficie para el protagonista (ignora las propias islas de la ruta).
            Vector3 center = slot.Top + Vector3.up * 1.4f;
            foreach (Collider c in Physics.OverlapSphere(center, slot.Radius + 0.3f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (c.CompareTag("Player"))
                    continue;
                bool own = false;
                foreach (Segment s in Valid())
                    foreach (FloatingPlatform p in s.platforms)
                        own |= p.Owns(c);
                if (!own)
                    return false;
            }
            return true;
        }

        /// <summary>Inicia el cambio a la disposición difícil. Devuelve falso si no hay disposición válida (la ruta no cambia).</summary>
        public bool Reshape()
        {
            if (IsShifting || IsShifted)
                return false;

            Physics.SyncTransforms();
            var report = new StringBuilder();
            if (!TryBuildHardLayout(seed, true, out PlatformSlot[][] layouts, report))
            {
                Debug.LogWarning($"ShiftingRoute: no se encontró una disposición válida con la semilla {seed}; la ruta no cambia.\n{report}", this);
                return false;
            }
            Debug.Log($"ShiftingRoute: ruta reordenada con la semilla {seed}.\n{report}", this);

            IsShifting = true;
            StartCoroutine(Run(layouts));
            return true;
        }

        IEnumerator Run(PlatformSlot[][] layouts)
        {
            Segment[] valid = Valid();
            int total = 0;
            foreach (Segment s in valid)
                total += s.platforms.Length;

            var moving = new FloatingPlatform[total];
            var fromTop = new Vector3[total];
            var toTop = new Vector3[total];
            var fromRadius = new float[total];
            var toRadius = new float[total];
            int n = 0;
            for (int k = 0; k < valid.Length; k++)
            {
                for (int i = 0; i < valid[k].platforms.Length; i++, n++)
                {
                    moving[n] = valid[k].platforms[i];
                    fromTop[n] = moving[n].Top;
                    fromRadius[n] = moving[n].Radius;
                    toTop[n] = layouts[k][i].Top;
                    toRadius[n] = layouts[k][i].Radius;
                    moving[n].SetCollidersEnabled(false);
                }
                SetTrailVisible(valid[k], false);
            }

            if (audioSource != null)
                audioSource.PlayOneShot(ProceduralSfx.Shift());

            var landed = new bool[total];
            float duration = (total - 1) * stagger + shakeTime + travelTime;
            for (float t = 0f; t < duration; t += Time.deltaTime)
            {
                for (int i = 0; i < total; i++)
                {
                    float local = t - i * stagger;
                    if (local < 0f)
                        continue;

                    if (local < shakeTime)
                    {
                        // Tiembla antes de soltarse.
                        float strength = 0.12f * (local / shakeTime);
                        moving[i].transform.position = fromTop[i] + new Vector3(
                            (Mathf.PerlinNoise(t * 18f, i) - 0.5f) * strength,
                            (Mathf.PerlinNoise(i, t * 18f) - 0.5f) * strength,
                            (Mathf.PerlinNoise(t * 18f + 5f, i) - 0.5f) * strength);
                        continue;
                    }

                    float k = Mathf.Clamp01((local - shakeTime) / travelTime);
                    float eased = Mathf.SmoothStep(0f, 1f, k);
                    moving[i].transform.position = Vector3.Lerp(fromTop[i], toTop[i], eased) + Vector3.up * (Mathf.Sin(eased * Mathf.PI) * arcHeight);
                    moving[i].SetRadius(Mathf.Lerp(fromRadius[i], toRadius[i], eased));

                    if (k >= 1f && !landed[i])
                    {
                        landed[i] = true;
                        Land(moving[i], toTop[i], toRadius[i]);
                    }
                }
                foreach (Segment s in valid)
                    AimLanterns(s);
                yield return null;
            }

            for (int i = 0; i < total; i++)
                if (!landed[i])
                    Land(moving[i], toTop[i], toRadius[i]);

            foreach (Segment s in valid)
            {
                AimLanterns(s);
                PlaceTrail(s);
                SetTrailVisible(s, true);
                foreach (Transform orb in s.trailOrbs)
                    if (orb != null)
                        LightBurst.Spawn(orb.position, new Color(1f, 0.85f, 0.55f), particleMaterial,
                            burstCount: 10, speed: 1f, size: 0.15f, lifetime: 0.8f);
            }

            IsShifting = false;
            IsShifted = true;
        }

        void Land(FloatingPlatform platform, Vector3 top, float radius)
        {
            platform.transform.position = top;
            platform.SetRadius(radius);
            platform.SetCollidersEnabled(true);
            LightBurst.Spawn(top + Vector3.up * 0.2f, new Color(0.55f, 0.85f, 1f), particleMaterial,
                burstCount: 30, speed: 2.2f, size: 0.2f, lifetime: 1.1f, radius: radius * 0.8f);
        }

        // ------------------------------------------------------------------ Utilidades

        void PlaceTrail(Segment s)
        {
            if (s.trailOrbs == null)
                return;
            for (int gap = 0; gap <= s.platforms.Length; gap++)
            {
                FloatingPlatform a = gap == 0 ? s.from : s.platforms[gap - 1];
                FloatingPlatform b = gap == s.platforms.Length ? s.to : s.platforms[gap];
                Vector3 dir = RouteLayoutGenerator.Flat(b.Top - a.Top).normalized;
                Vector3 start = a.Top + dir * a.Radius;
                Vector3 end = b.Top - dir * b.Radius;
                for (int j = 0; j < 3; j++)
                {
                    int index = gap * 3 + j;
                    if (index >= s.trailOrbs.Length || s.trailOrbs[index] == null)
                        continue;
                    float t = (j + 1) / 4f;
                    Vector3 position = Vector3.Lerp(start, end, t);
                    position.y = Mathf.Lerp(a.Top.y, b.Top.y, t) + 1.0f + Mathf.Sin(t * Mathf.PI) * 0.6f;
                    s.trailOrbs[index].position = position;
                }
            }
        }

        static void SetTrailVisible(Segment s, bool visible)
        {
            if (s.trailOrbs == null)
                return;
            foreach (Transform orb in s.trailOrbs)
                if (orb != null)
                    orb.gameObject.SetActive(visible);
        }

        static void AimLanterns(Segment s)
        {
            s.from.AimLanterns(s.platforms[0].Top);
            for (int i = 0; i < s.platforms.Length; i++)
                s.platforms[i].AimLanterns(i + 1 < s.platforms.Length ? s.platforms[i + 1].Top : s.to.Top);
        }

        static PlatformSlot Slot(FloatingPlatform p) => new PlatformSlot(p.Top, p.Radius);

        Segment[] Valid()
        {
            if (segments == null)
                return Array.Empty<Segment>();
            return Array.FindAll(segments, s => s != null && s.from != null && s.to != null
                                                && s.platforms != null && s.platforms.Length > 0
                                                && Array.TrueForAll(s.platforms, p => p != null));
        }

        // ------------------------------------------------------------------ Vista previa en el Editor

        void OnDrawGizmosSelected()
        {
            // Al seleccionar el objeto se dibuja en cian la disposición difícil que generará la semilla actual.
            if (IsShifted || !TryBuildHardLayout(seed, false, out PlatformSlot[][] layouts, null))
                return;
            Gizmos.color = new Color(0.4f, 0.9f, 1f);
            foreach (PlatformSlot[] layout in layouts)
            {
                for (int i = 0; i < layout.Length; i++)
                {
                    DrawCircle(layout[i].Top, layout[i].Radius);
                    if (i > 0)
                        Gizmos.DrawLine(layout[i - 1].Top, layout[i].Top);
                }
            }
        }

        static void DrawCircle(Vector3 center, float radius)
        {
            const int steps = 32;
            Vector3 previous = center + Vector3.forward * radius;
            for (int i = 1; i <= steps; i++)
            {
                float a = i / (float)steps * Mathf.PI * 2f;
                Vector3 next = center + new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * radius;
                Gizmos.DrawLine(previous, next);
                previous = next;
            }
        }
    }
}
