using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Publica la luz pequeña que acompaña a la protagonista. La bahía no usa luces de Unity: este foco cuesta
    /// unas pocas operaciones por píxel en lugar de una luz en tiempo real, importante en gráficos integrados.
    /// </summary>
    public class FocoProtagonista : MonoBehaviour
    {
        static readonly int Foco = Shader.PropertyToID("_OR_Foco"), FocoColor = Shader.PropertyToID("_OR_FocoColor");

        [SerializeField] Vector3 desplazamiento = new Vector3(0f, 1.4f, 0f);
        [SerializeField] float radioNormal = 7f;
        [SerializeField] Color colorNormal = new Color(0.32f, 0.3f, 0.34f);

        /// <summary>El ascua sustituye al foco normal mientras se lleva.</summary>
        public static float RadioExtra;
        public static Color ColorExtra;

        void LateUpdate()
        {
            bool ascua = RadioExtra > 0.01f;
            float parpadeo = ascua ? 1f + 0.06f * Mathf.Sin(Time.time * 9f) + 0.05f * Mathf.Sin(Time.time * 23f) : 1f;
            Vector3 p = transform.position + desplazamiento;
            Shader.SetGlobalVector(Foco, new Vector4(p.x, p.y, p.z, (ascua ? RadioExtra : radioNormal) * parpadeo));
            Shader.SetGlobalColor(FocoColor, ascua ? ColorExtra * parpadeo : colorNormal);
        }

        void OnDisable() => RadioExtra = 0f;
    }
}
