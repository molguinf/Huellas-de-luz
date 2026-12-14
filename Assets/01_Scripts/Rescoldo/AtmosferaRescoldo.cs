using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    /// <summary>
    /// Publica la atmósfera de El Rescoldo para sus sombreadores (RescoldoAtmosfera.hlsl) y orienta las dos luces que
    /// iluminan a la protagonista (su material es URP Lit): la franja pálida del norte, desde arriba, y la Herida, desde abajo.
    /// Funciona también en el editor, para que las capturas y la vista de escena se vean igual que en el juego.
    /// No depende de ningún sistema de la Bahía.
    /// </summary>
    [ExecuteAlways]
    public class AtmosferaRescoldo : MonoBehaviour
    {
        [Header("Luz alta: la franja pálida del borde norte")]
        [SerializeField] Vector3 haciaLaFranja = new Vector3(0f, 0.62f, 0.78f);
        [SerializeField] Color colorAlto = new Color(0.50f, 0.50f, 0.62f);
        [SerializeField] float fuerzaAlta = 0.55f;
        [SerializeField] Color cenit = new Color(0.075f, 0.065f, 0.10f);
        [SerializeField] Color suelo = new Color(0.07f, 0.045f, 0.045f);

        [Header("La Herida: resplandor desde abajo")]
        [SerializeField] Color brasa = new Color(1.0f, 0.36f, 0.12f);
        [SerializeField] float fuerzaBrasa = 1.5f;
        [SerializeField] float radioHerida = 95f;
        [SerializeField] float bocaHerida = -6f;
        [SerializeField] float alcanceBrasa = 75f;

        [Header("Aire de ceniza")]
        [SerializeField] Color colorAire = new Color(0.16f, 0.13f, 0.16f);
        [SerializeField] Color colorAireAlto = new Color(0.30f, 0.28f, 0.36f);
        [SerializeField] float densidad = 0.0032f;
        [SerializeField] float caidaConAltura = 0.010f;
        [SerializeField] float alturaReferencia = 0f;
        [SerializeField] float calidezBaja = 0.9f;

        [Header("Capas de la distancia (E1)")]
        [Tooltip("Color del aire lejano: cada plano de distancia es más pálido que el anterior.")]
        [SerializeField] Color colorAireLejos = new Color(0.16f, 0.145f, 0.235f);
        [Tooltip("Distancia (m) a la que el aire ya es del todo lejano.")]
        [SerializeField] float distanciaLejos = 480f;
        [Tooltip("Mar bajo de ceniza: densidad. No se ve cerca; llena la distancia a ras de suelo.")]
        [SerializeField] float brumaDensidad = 0.0028f;
        [Tooltip("Altura característica del mar bajo de ceniza (m).")]
        [SerializeField] float brumaAltura = 11f;
        [SerializeField] Color brumaColor = new Color(0.2f, 0.185f, 0.245f);
        [Tooltip("Cuánto brilla el aire al mirar hacia la franja (la salida).")]
        [SerializeField] float dispersionFranja = 0.75f;

        [Header("Luces de la protagonista")]
        [SerializeField] Light luzAlta = null;
        [SerializeField] Light luzBrasa = null;
        [SerializeField] Transform protagonista = null;
        [Tooltip("Luz de relleno suave desde la cámara. Solo la reciben la protagonista y lo que usa URP Lit: los " +
                 "sombreadores de El Rescoldo no leen luces de Unity. Sin ella, la protagonista se ve de espaldas a las " +
                 "dos luces (ambas vienen del norte) y queda negra contra la ceniza.")]
        [SerializeField] Color colorRelleno = new Color(0.62f, 0.6f, 0.78f);
        [SerializeField] float fuerzaRelleno = 0.55f;

        Light luzRelleno;
        bool validando;
        float fuego;

        public void Fragua(float intensidad) => fuego = Mathf.Clamp01(intensidad);

        static readonly int Alto = Shader.PropertyToID("_RC_Alto"), AltoColor = Shader.PropertyToID("_RC_AltoColor"),
            Cenit = Shader.PropertyToID("_RC_Cenit"), Suelo = Shader.PropertyToID("_RC_Suelo"), Brasa = Shader.PropertyToID("_RC_Brasa"),
            Herida = Shader.PropertyToID("_RC_Herida"), Aire = Shader.PropertyToID("_RC_Aire"), AireColor = Shader.PropertyToID("_RC_AireColor"),
            AireAlto = Shader.PropertyToID("_RC_AireAlto"), AireLejos = Shader.PropertyToID("_RC_AireLejos"),
            Bruma = Shader.PropertyToID("_RC_Bruma"), BrumaColor = Shader.PropertyToID("_RC_BrumaColor");

        void OnEnable() => Publicar();
        void Update() => Publicar();
        void OnDisable()
        {
            if (luzRelleno != null)
            {
                if (Application.isPlaying) Destroy(luzRelleno.gameObject); else DestroyImmediate(luzRelleno.gameObject);
                luzRelleno = null;
            }
        }

        /// <summary>Relleno que acompaña a la cámara: ilumina el lado de la protagonista que se ve. No se guarda en la escena.</summary>
        void Relleno()
        {
            if (fuerzaRelleno <= 0f || (luzRelleno == null && validando)) return;
            if (luzRelleno == null)
            {
                var go = new GameObject("Luz_Relleno_Rescoldo") { hideFlags = HideFlags.DontSave | HideFlags.NotEditable };
                go.transform.SetParent(transform, false);
                luzRelleno = go.AddComponent<Light>();
                luzRelleno.type = LightType.Directional;
                luzRelleno.shadows = LightShadows.None;
            }
            Camera cam = Camera.main;
            Vector3 mira = cam != null ? cam.transform.forward : Vector3.forward;
            // Desde detrás y un poco por encima de la cámara, nunca rasante: modela sin aplanar.
            mira = (mira + Vector3.down * 0.35f).normalized;
            luzRelleno.transform.rotation = Quaternion.LookRotation(mira, Vector3.up);
            luzRelleno.color = colorRelleno;
            luzRelleno.intensity = fuerzaRelleno;
        }
        void OnValidate() { validando = true; Publicar(); validando = false; }

        public void Publicar()
        {
            Vector3 alto = haciaLaFranja.normalized;
            Relleno();
            float t = Application.isPlaying ? Time.time : (float)(System.DateTime.Now.TimeOfDay.TotalSeconds % 1000.0);
            Shader.SetGlobalVector(Alto, new Vector4(alto.x, alto.y, alto.z, fuerzaAlta));
            Shader.SetGlobalColor(AltoColor, colorAlto);
            Shader.SetGlobalColor(Cenit, Color.Lerp(cenit, new Color(.22f,.105f,.143f), fuego));
            Shader.SetGlobalColor(Suelo, suelo);
            Shader.SetGlobalVector(Brasa, new Vector4(brasa.r, brasa.g, brasa.b, fuerzaBrasa * (1f + fuego * .55f)));
            Shader.SetGlobalVector(Herida, new Vector4(radioHerida, bocaHerida, alcanceBrasa, t));
            Shader.SetGlobalVector(Aire, new Vector4(densidad, caidaConAltura, alturaReferencia, calidezBaja));
            Shader.SetGlobalColor(AireColor, colorAire);
            Shader.SetGlobalColor(AireAlto, Color.Lerp(colorAireAlto, new Color(.49f,.27f,.25f), fuego));
            Shader.SetGlobalVector(AireLejos, new Vector4(colorAireLejos.r, colorAireLejos.g, colorAireLejos.b, distanciaLejos));
            Shader.SetGlobalVector(Bruma, new Vector4(brumaDensidad, brumaAltura, dispersionFranja, 0f));
            Shader.SetGlobalColor(BrumaColor, brumaColor);

            if (luzAlta != null)
            {
                luzAlta.transform.rotation = Quaternion.LookRotation(-alto, Vector3.up);
                luzAlta.color = colorAlto;
                luzAlta.intensity = fuerzaAlta * 1.6f;
            }
            if (luzBrasa != null && protagonista != null)
            {
                // Misma cuenta que RC_LuzHerida: desde el punto más cercano de la grieta hacia la protagonista.
                Vector3 p = protagonista.position;
                Vector2 h = new Vector2(p.x, p.z);
                float r = h.magnitude;
                Vector2 dir = r > 0.001f ? h / r : Vector2.up;
                Vector3 fuente = r > radioHerida ? new Vector3(dir.x * radioHerida, bocaHerida, dir.y * radioHerida) : new Vector3(p.x, bocaHerida - 12f, p.z);
                Vector3 v = p - fuente;
                float d = v.magnitude;
                float caida = 1f / (1f + (d / alcanceBrasa) * (d / alcanceBrasa));
                luzBrasa.transform.rotation = Quaternion.LookRotation(v / Mathf.Max(d, 0.001f), Vector3.up);
                luzBrasa.color = brasa;
                luzBrasa.intensity = fuerzaBrasa * caida * 2.2f + 0.06f;
            }
        }
    }
}
