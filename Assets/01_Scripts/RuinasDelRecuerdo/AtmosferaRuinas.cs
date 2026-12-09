using UnityEngine;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>
    /// Atmósfera de Las Ruinas del Recuerdo (Mundo 3). Solo publica valores visuales para los sombreadores
    /// Huellas/Ruinas/* (RuinasComun.hlsl): niebla por distancia, capas de niebla del abismo, dispersión hacia la luz
    /// y el color de los ecos. No contiene lógica de juego, ni estados, ni acertijos.
    /// Funciona también en el editor para que la vista de escena y las capturas coincidan con el juego.
    /// Codex puede animar sus campos (por ejemplo, más luz al completar el Palacio) sin tocar los materiales.
    /// </summary>
    [ExecuteAlways]
    public class AtmosferaRuinas : MonoBehaviour
    {
        [Header("Niebla por distancia")]
        [SerializeField] Color nieblaCerca = new Color(0.20f, 0.29f, 0.42f);
        [SerializeField] Color nieblaLejos = new Color(0.44f, 0.55f, 0.70f);
        [Tooltip("Densidad exponencial (1/m).")]
        [SerializeField] float densidad = 0.0032f;
        [Tooltip("Distancia (m) a la que el aire ya es del todo lejano (más pálido).")]
        [SerializeField] float distanciaLejos = 650f;
        [Tooltip("Opacidad máxima de la niebla: nunca tapa del todo las siluetas lejanas.")]
        [Range(0, 1)] [SerializeField] float opacidadMaxima = 0.9f;

        [Header("Dispersión hacia la luz blanca")]
        [SerializeField] Color colorDispersion = new Color(0.90f, 0.90f, 0.85f);
        [Range(0, 2)] [SerializeField] float fuerzaDispersion = 0.55f;

        [Header("Mar de niebla del abismo")]
        [Tooltip("Altura (m) por debajo de la cual empieza el mar de niebla.")]
        [SerializeField] float techoAbismo = -6f;
        [Tooltip("Espesor (m) hasta que la niebla es total.")]
        [SerializeField] float espesorAbismo = 70f;
        [SerializeField] Color colorAbismo = new Color(0.27f, 0.38f, 0.53f);

        [Header("Ecos del pasado")]
        [SerializeField] Color colorEco = new Color(0.643f, 0.878f, 0.929f);   // #A4E0ED
        [SerializeField] Color colorLuzBlanca = new Color(0.902f, 0.898f, 0.855f); // #E6E5DA

        [Header("Viento (vegetación y enredaderas)")]
        [SerializeField] Vector3 direccionViento = new Vector3(0.7f, 0f, 0.4f);
        [SerializeField] float fuerzaViento = 1f;

        static readonly int NieblaCerca = Shader.PropertyToID("_RR_NieblaCerca");
        static readonly int NieblaLejos = Shader.PropertyToID("_RR_NieblaLejos");
        static readonly int Niebla = Shader.PropertyToID("_RR_Niebla");
        static readonly int Dispersion = Shader.PropertyToID("_RR_Dispersion");
        static readonly int Abismo = Shader.PropertyToID("_RR_Abismo");
        static readonly int AbismoColor = Shader.PropertyToID("_RR_AbismoColor");
        static readonly int Eco = Shader.PropertyToID("_RR_Eco");
        static readonly int LuzBlanca = Shader.PropertyToID("_RR_LuzBlanca");
        static readonly int Viento = Shader.PropertyToID("_RR_Viento");

        void OnEnable() => Publicar();
        void OnValidate() => Publicar();
        void Update() => Publicar();

        public void Publicar()
        {
            Shader.SetGlobalColor(NieblaCerca, nieblaCerca);
            Shader.SetGlobalVector(NieblaLejos, new Vector4(nieblaLejos.r, nieblaLejos.g, nieblaLejos.b, Mathf.Max(1f, distanciaLejos)));
            Shader.SetGlobalVector(Niebla, new Vector4(densidad, opacidadMaxima, 0f, 0f));
            Shader.SetGlobalVector(Dispersion, new Vector4(colorDispersion.r, colorDispersion.g, colorDispersion.b, fuerzaDispersion));
            Shader.SetGlobalVector(Abismo, new Vector4(techoAbismo, Mathf.Max(1f, espesorAbismo), 0f, 0f));
            Shader.SetGlobalColor(AbismoColor, colorAbismo);
            Shader.SetGlobalColor(Eco, colorEco);
            Shader.SetGlobalColor(LuzBlanca, colorLuzBlanca);
            Vector3 v = direccionViento.sqrMagnitude > 0.0001f ? direccionViento.normalized : Vector3.right;
            Shader.SetGlobalVector(Viento, new Vector4(v.x, v.y, v.z, fuerzaViento));
        }
    }
}
