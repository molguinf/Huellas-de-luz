using UnityEngine;
using UnityEngine.Rendering;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// La bahía no usa luces de Unity: sus sombreadores leen la luz del cielo de variables globales (_OR_*), que
    /// cambian con la hora de la marea. La protagonista usa el material URP Lit estándar, así que aquí se le da
    /// esa misma luz: una luz direccional sin sombras orientada como la luna, y el ambiente del cenit y del suelo.
    /// Los sombreadores de la bahía ignoran las luces de Unity, de modo que solo afecta al personaje.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class LuzDePersonaje : MonoBehaviour
    {
        static readonly int Sol = Shader.PropertyToID("_OR_Sol"), Luz = Shader.PropertyToID("_OR_Luz"),
            Cenit = Shader.PropertyToID("_OR_Cenit"), Suelo = Shader.PropertyToID("_OR_Suelo");

        [SerializeField] float intensidad = 1f;
        [SerializeField] float ambiente = 1f;

        Light luz;

        void Awake()
        {
            luz = GetComponent<Light>();
            luz.type = LightType.Directional;
            luz.shadows = LightShadows.None;
            RenderSettings.ambientMode = AmbientMode.Trilight;
        }

        void LateUpdate()
        {
            Vector3 haciaSol = Shader.GetGlobalVector(Sol);
            if (haciaSol.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(-haciaSol.normalized);
            Color c = Shader.GetGlobalColor(Luz);
            luz.color = c;
            luz.intensity = intensidad;
            Color arriba = Shader.GetGlobalColor(Cenit) * ambiente, abajo = Shader.GetGlobalColor(Suelo) * ambiente;
            RenderSettings.ambientSkyColor = arriba;
            RenderSettings.ambientEquatorColor = Color.Lerp(arriba, abajo, 0.5f);
            RenderSettings.ambientGroundColor = abajo;
        }
    }
}
