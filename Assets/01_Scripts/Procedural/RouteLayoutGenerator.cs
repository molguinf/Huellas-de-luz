using System;
using System.Text;
using UnityEngine;

namespace HuellasDeLuz.Procedural
{
    /// <summary>Plataforma circular de la ruta: centro de la superficie transitable y radio.</summary>
    [Serializable]
    public struct PlatformSlot
    {
        public Vector3 Top;
        public float Radius;
        public PlatformSlot(Vector3 top, float radius) { Top = top; Radius = radius; }
    }

    /// <summary>
    /// Métricas del salto del protagonista. Permiten calcular el alcance horizontal real
    /// para un desnivel dado (fórmula balística con la misma gravedad que PlayerController).
    /// </summary>
    [Serializable]
    public struct JumpMetrics
    {
        public float WalkSpeed;
        public float RunSpeed;
        public float JumpHeight;
        public float Gravity;
        public float FallGravityMultiplier;

        public static JumpMetrics Default => new JumpMetrics
        {
            WalkSpeed = 4f, RunSpeed = 7f, JumpHeight = 1.4f, Gravity = 20f, FallGravityMultiplier = 1.6f,
        };

        /// <summary>Tiempo en el aire hasta caer a <paramref name="rise"/> metros sobre el despegue; negativo si no se alcanza.</summary>
        public float AirTime(float rise)
        {
            if (rise >= JumpHeight)
                return -1f;
            float up = Mathf.Sqrt(2f * JumpHeight * Gravity) / Gravity;
            float down = Mathf.Sqrt(2f * (JumpHeight - rise) / (Gravity * FallGravityMultiplier));
            return up + down;
        }

        /// <summary>Altura de los pies respecto al despegue <paramref name="time"/> segundos después de saltar.</summary>
        public float HeightAt(float time)
        {
            float v0 = Mathf.Sqrt(2f * JumpHeight * Gravity);
            float up = v0 / Gravity;
            if (time <= up)
                return v0 * time - 0.5f * Gravity * time * time;
            float fall = time - up;
            return JumpHeight - 0.5f * Gravity * FallGravityMultiplier * fall * fall;
        }

        /// <summary>Alcance horizontal teórico (sin margen) para un desnivel.</summary>
        public float Reach(float rise, bool running)
        {
            float time = AirTime(rise);
            return time < 0f ? 0f : time * (running ? RunSpeed : WalkSpeed);
        }
    }

    /// <summary>Límites de una disposición. Cada salto se comprueba contra el alcance real con un margen de seguridad.</summary>
    [Serializable]
    public class LayoutRules
    {
        [Tooltip("Radio mínimo y máximo de las plataformas generadas.")]
        public float RadiusMin = 1.2f;
        public float RadiusMax = 1.7f;
        [Tooltip("Hueco mínimo entre bordes (evita plataformas solapadas o pegadas).")]
        public float MinGap = 1.5f;
        [Tooltip("Fracción del alcance teórico que se permite usar (0.8 = 20 % de margen).")]
        [Range(0.5f, 1f)] public float ReachSafety = 0.8f;
        [Tooltip("Si es verdadero, todos los saltos deben poder hacerse andando.")]
        public bool WalkingOnly = false;
        [Tooltip("Saltos mínimos por tramo que exigen correr (dificultad).")]
        public int MinRunningJumps = 0;
        [Tooltip("Subida máxima por salto, por debajo de la altura del salto.")]
        public float MaxRise = 1.0f;
        public float MaxDrop = 2.0f;
        [Tooltip("Desplazamiento lateral máximo respecto al eje del tramo.")]
        public float LateralSpread = 2.2f;
        [Tooltip("Variación de altura respecto a la pendiente del tramo.")]
        public float HeightJitter = 0.6f;
        [Tooltip("Ángulo máximo entre cada salto y la dirección del tramo, para que el camino siga siendo legible.")]
        public float MaxTurnDegrees = 40f;
        [Tooltip("Separación mínima entre plataformas no consecutivas.")]
        public float MinSeparation = 1.2f;
    }

    /// <summary>
    /// Generación reproducible de tramos de ruta entre dos plataformas fijas (anclas).
    /// No usa UnityEngine.Random: la misma semilla y las mismas reglas producen siempre el mismo resultado.
    /// Toda disposición se valida antes de aceptarse; si ninguna pasa, no se devuelve nada.
    /// </summary>
    public static class RouteLayoutGenerator
    {
        /// <summary>Margen vertical mínimo sobre el borde de destino al saltar hacia arriba.</summary>
        const float EdgeClearance = 0.1f;

        /// <summary>Disposición sencilla y ordenada: plataformas iguales en una curva suave, con huecos cortos.</summary>
        public static PlatformSlot[] Gentle(PlatformSlot from, PlatformSlot to, int count, float gap,
            float radiusMin, float radiusMax, float curve)
        {
            Vector3 axis = Flat(to.Top - from.Top);
            float length = axis.magnitude;
            Vector3 dir = axis / length;
            Vector3 side = Vector3.Cross(Vector3.up, dir);

            float space = length - from.Radius - to.Radius;
            float radius = Mathf.Clamp((space - (count + 1) * gap) / (2f * count), radiusMin, radiusMax);
            gap = (space - 2f * radius * count) / (count + 1);

            var slots = new PlatformSlot[count];
            float cursor = from.Radius;
            for (int i = 0; i < count; i++)
            {
                cursor += gap + radius;
                float t = cursor / length;
                Vector3 top = from.Top + dir * cursor + side * (Mathf.Sin(t * Mathf.PI) * curve);
                top.y = StepHeight(from, to, i, count);
                slots[i] = new PlatformSlot(top, radius);
                cursor += radius;
            }
            return slots;
        }

        /// <summary>
        /// Busca con muestreo por rechazo una disposición que cumpla las reglas.
        /// <paramref name="isClear"/> permite rechazar posiciones ocupadas (puede ser null).
        /// </summary>
        public static bool TryGenerate(PlatformSlot from, PlatformSlot to, int count, LayoutRules rules, JumpMetrics metrics,
            int seed, Func<PlatformSlot, bool> isClear, out PlatformSlot[] result, out int attemptsUsed, int maxAttempts = 3000)
        {
            var random = new System.Random(seed);
            Vector3 axis = Flat(to.Top - from.Top);
            float length = axis.magnitude;
            Vector3 dir = axis / length;
            Vector3 side = Vector3.Cross(Vector3.up, dir);
            var candidate = new PlatformSlot[count];

            for (int attempt = 1; attempt <= maxAttempts; attempt++)
            {
                float diameters = 0f;
                for (int i = 0; i < count; i++)
                {
                    candidate[i].Radius = Range(random, rules.RadiusMin, rules.RadiusMax);
                    diameters += candidate[i].Radius * 2f;
                }

                float available = length - from.Radius - to.Radius - diameters;
                if (available < (count + 1) * rules.MinGap)
                    continue;

                // Reparto irregular del espacio libre entre los huecos.
                var weights = new float[count + 1];
                float weightSum = 0f;
                for (int i = 0; i <= count; i++)
                    weightSum += weights[i] = Range(random, 0.6f, 1.4f);

                float cursor = from.Radius;
                for (int i = 0; i < count; i++)
                {
                    cursor += available * weights[i] / weightSum + candidate[i].Radius;
                    Vector3 top = from.Top + dir * cursor + side * Range(random, -rules.LateralSpread, rules.LateralSpread);
                    top.y = StepHeight(from, to, i, count) + Range(random, -rules.HeightJitter, rules.HeightJitter);
                    candidate[i].Top = top;
                    cursor += candidate[i].Radius;
                }

                if (!Validate(from, candidate, to, rules, metrics, null))
                    continue;

                bool clear = true;
                for (int i = 0; i < count && clear; i++)
                    clear = isClear == null || isClear(candidate[i]);
                if (!clear)
                    continue;

                result = (PlatformSlot[])candidate.Clone();
                attemptsUsed = attempt;
                return true;
            }

            result = null;
            attemptsUsed = maxAttempts;
            return false;
        }

        /// <summary>
        /// Comprueba que cada salto del tramo sea posible y legible. Si <paramref name="report"/> no es null,
        /// escribe el detalle de cada salto.
        /// </summary>
        public static bool Validate(PlatformSlot from, PlatformSlot[] slots, PlatformSlot to, LayoutRules rules,
            JumpMetrics metrics, StringBuilder report)
        {
            int count = slots.Length;
            Vector3 axisDir = Flat(to.Top - from.Top).normalized;
            bool valid = true;
            int runningJumps = 0;

            for (int i = 0; i <= count; i++)
            {
                PlatformSlot a = i == 0 ? from : slots[i - 1];
                PlatformSlot b = i == count ? to : slots[i];
                Vector3 offset = Flat(b.Top - a.Top);
                float gap = offset.magnitude - a.Radius - b.Radius;
                float rise = b.Top.y - a.Top.y;
                float walkReach = metrics.Reach(rise, false) * rules.ReachSafety;
                float runReach = metrics.Reach(rise, true) * rules.ReachSafety;
                float maxGap = rules.WalkingOnly ? walkReach : runReach;
                float turn = Vector3.Angle(offset, axisDir);
                bool needsRun = gap > walkReach;
                if (needsRun)
                    runningJumps++;

                // Al subir, los pies deben superar el borde de destino cuando el protagonista llega a él.
                float speed = needsRun ? metrics.RunSpeed : metrics.WalkSpeed;
                float clearance = metrics.HeightAt(gap / speed) - rise;

                string problem = null;
                if (rise > 0f && clearance < EdgeClearance)
                    problem = $"no supera el borde al subir (margen {clearance:0.00} m)";
                else if (gap < rules.MinGap)
                    problem = $"hueco demasiado corto (< {rules.MinGap:0.0} m)";
                else if (gap > maxGap)
                    problem = $"hueco mayor que el alcance seguro ({maxGap:0.00} m)";
                else if (rise > rules.MaxRise)
                    problem = $"subida mayor que {rules.MaxRise:0.0} m";
                else if (-rise > rules.MaxDrop)
                    problem = $"bajada mayor que {rules.MaxDrop:0.0} m";
                else if (turn > rules.MaxTurnDegrees)
                    problem = $"giro de {turn:0}° (máx. {rules.MaxTurnDegrees:0}°)";

                valid &= problem == null;
                report?.AppendLine($"    salto {i + 1}: hueco {gap:0.00} m, desnivel {rise:+0.00;-0.00} m, " +
                                   $"{(needsRun ? "corriendo" : "andando")} (seguro: {walkReach:0.00} / {runReach:0.00} m)" +
                                   (problem != null ? $"  ✗ {problem}" : ""));
            }

            if (runningJumps < rules.MinRunningJumps)
            {
                valid = false;
                report?.AppendLine($"    ✗ solo {runningJumps} saltos exigen correr (mínimo {rules.MinRunningJumps})");
            }

            // Plataformas no consecutivas: sin solapes ni contactos (incluye las anclas).
            for (int i = -1; i <= count; i++)
            {
                for (int j = i + 2; j <= count; j++)
                {
                    PlatformSlot a = i < 0 ? from : slots[i];
                    PlatformSlot b = j == count ? to : slots[j];
                    float separation = Flat(b.Top - a.Top).magnitude - a.Radius - b.Radius;
                    if (separation < rules.MinSeparation)
                    {
                        valid = false;
                        report?.AppendLine($"    ✗ plataformas {i + 1} y {j + 1} demasiado juntas ({separation:0.00} m)");
                    }
                }
            }
            return valid;
        }

        /// <summary>Reparte el desnivel del tramo a partes iguales entre los saltos (no según la distancia).</summary>
        static float StepHeight(PlatformSlot from, PlatformSlot to, int index, int count)
            => from.Top.y + (to.Top.y - from.Top.y) * (index + 1) / (count + 1);

        public static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        static float Range(System.Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);
    }
}
