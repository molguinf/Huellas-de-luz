using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Isla de la ruta que puede cambiar de tamaño y de sitio: ajusta la superficie transitable,
    /// el contorno y la base rocosa al radio indicado y orienta sus faroles hacia la siguiente isla.
    /// La raíz de la isla no tiene rotación ni escala; su posición es el centro de la superficie.
    /// </summary>
    public class FloatingPlatform : MonoBehaviour
    {
        [SerializeField] float radius = 2f;
        [SerializeField] Transform surface = null;
        [SerializeField] Transform rim = null;
        [SerializeField] Transform rockBase = null;
        [Tooltip("Profundidad de la base rocosa en proporción al radio.")]
        [SerializeField] float depthFactor = 1.8f;
        [SerializeField] Transform[] lanterns = null;

        Collider[] colliders;

        public float Radius => radius;
        public Vector3 Top => transform.position;

        public void SetRadius(float value)
        {
            radius = Mathf.Max(0.5f, value);
            if (surface != null)
                surface.localScale = new Vector3(radius * 2f, surface.localScale.y, radius * 2f);
            if (rim != null)
                rim.localScale = new Vector3(radius * 2f + 0.1f, rim.localScale.y, radius * 2f + 0.1f);
            if (rockBase != null)
                rockBase.localScale = new Vector3(radius * 1.02f, radius * depthFactor, radius * 1.02f);
        }

        /// <summary>Coloca los faroles en el borde de salida, a los lados, para que no estorben el salto.</summary>
        public void AimLanterns(Vector3 nextTop)
        {
            if (lanterns == null || lanterns.Length == 0)
                return;
            Vector3 dir = nextTop - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f)
                return;
            dir.Normalize();
            Vector3 side = Vector3.Cross(Vector3.up, dir);

            for (int i = 0; i < lanterns.Length; i++)
            {
                if (lanterns[i] == null)
                    continue;
                float sign = i % 2 == 0 ? 1f : -1f;
                // Islas grandes: a los lados de la salida. Islas pequeñas: sobre el borde, a 60° de la salida,
                // para que el poste no quede en la zona de aterrizaje.
                lanterns[i].position = radius > 4f
                    ? transform.position + dir * (radius - 0.5f) + side * (1.8f * sign)
                    : transform.position + Quaternion.Euler(0f, 60f * sign, 0f) * dir * (radius - 0.25f);
            }
        }

        public void SetCollidersEnabled(bool enabled)
        {
            colliders ??= GetComponentsInChildren<Collider>(true);
            foreach (Collider c in colliders)
                if (c != null)
                    c.enabled = enabled;
        }

        public bool Owns(Collider c) => c != null && c.transform.IsChildOf(transform);
    }
}
