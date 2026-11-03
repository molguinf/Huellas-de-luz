using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Isla pequeña que puede cambiar de sitio y tamaño. La raíz no tiene escala: los objetos hijos (campanas, luces)
    /// mantienen su forma; solo el hijo «visual» se escala con el radio.
    /// </summary>
    public class SkyPlatform : MonoBehaviour
    {
        [SerializeField] Transform visual = null;
        [Tooltip("Radio de la malla sin escalar.")]
        [SerializeField] float baseRadius = 2f;

        float radius;
        Collider[] colliders;

        public float Radius => radius > 0f ? radius : baseRadius;

        public void Place(Vector3 top, float newRadius)
        {
            transform.position = top;
            radius = newRadius;
            if (visual != null)
            {
                float s = newRadius / baseRadius;
                visual.localScale = new Vector3(s, Mathf.Lerp(1f, s, 0.5f), s);
            }
        }

        public void SetColliders(bool enabled)
        {
            colliders ??= GetComponentsInChildren<Collider>(true);
            foreach (Collider c in colliders)
                c.enabled = enabled;
        }
    }
}
