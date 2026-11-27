using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    /// <summary>
    /// La ceniza que cae como nieve alrededor de la cámara. Las partículas viven en el mundo (no se arrastran con la
    /// cámara); solo la caja donde nacen la sigue. Cuando se encienda la Fragua, la gravedad se invertirá y subirá.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(ParticleSystem))]
    public class CenizaQueCae : MonoBehaviour
    {
        [SerializeField] Transform seguir = null;

        void LateUpdate()
        {
            Transform t = seguir;
            if (t == null && Camera.main != null)
                t = Camera.main.transform;
            if (t != null)
                transform.position = t.position + Vector3.up * 8f;
        }
    }
}
