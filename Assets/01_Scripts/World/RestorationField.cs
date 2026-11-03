using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Publica en el shader del mundo las esferas de restauración: dentro de ellas el color y las plantas
    /// vuelven a la vida. No crea objetos, por lo que el coste no depende de cuántas plantas haya.
    /// </summary>
    public static class RestorationField
    {
        const int Max = 12; // igual que HL_MAX_SPHERES en HuellasCommon.hlsl

        static readonly Vector4[] spheres = new Vector4[Max];
        static int count;

        static readonly int SpheresId = Shader.PropertyToID("_HL_Spheres");
        static readonly int CountId = Shader.PropertyToID("_HL_SphereCount");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void Clear()
        {
            count = 0;
            for (int i = 0; i < Max; i++)
                spheres[i] = Vector4.zero;
            Publish();
        }

        /// <summary>Crea o actualiza una esfera. <paramref name="slot"/> debe empezar en -1.</summary>
        public static void SetSphere(ref int slot, Vector3 center, float radius)
        {
            if (slot < 0)
            {
                if (count >= Max)
                {
                    Debug.LogWarning("RestorationField: se ha superado el máximo de esferas.");
                    return;
                }
                slot = count++;
            }
            spheres[slot] = new Vector4(center.x, center.y, center.z, radius);
            Publish();
        }

        /// <summary>Valor de restauración en un punto, igual que en el shader (para lógica y pruebas).</summary>
        public static float Sample(Vector3 p)
        {
            float r = 0f;
            for (int i = 0; i < count; i++)
            {
                Vector4 s = spheres[i];
                float soft = 3f + s.w * 0.1f;
                r = Mathf.Max(r, Mathf.Clamp01((s.w - Vector3.Distance(p, s)) / soft));
            }
            return r;
        }

        static void Publish()
        {
            Shader.SetGlobalVectorArray(SpheresId, spheres);
            Shader.SetGlobalFloat(CountId, count);
        }
    }
}
