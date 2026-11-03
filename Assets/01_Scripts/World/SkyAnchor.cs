using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>Mantiene un objeto del cielo a distancia infinita: sigue la posición de la cámara sin girar con ella.</summary>
    public class SkyAnchor : MonoBehaviour
    {
        Camera cachedCamera;

        void LateUpdate()
        {
            if (cachedCamera == null)
                cachedCamera = Camera.main;
            if (cachedCamera != null)
                transform.position = cachedCamera.transform.position;
        }
    }
}
