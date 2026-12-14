using System;
using UnityEngine;

namespace HuellasDeLuz.Reino
{
    /// <summary>
    /// Atmósfera de El Reino de los Perritos (Mundo 6): un amanecer dorado al norte, detrás del santuario. Publica los
    /// valores globales de los sombreadores Huellas/Reino/* (ReinoComun.hlsl) y mezcla el aire de las cinco áreas según
    /// dónde esté la cámara: el puente sobre las nubes, las praderas, el valle, el jardín (apagado o vivo) y el prado.
    /// La niebla es poca a propósito: el puente y las islas lejanas tienen que verse. También publica la posición de la
    /// protagonista (plantas que se apartan, flores que se encienden) y el frente de color del jardín, que anima A2.
    /// Funciona en el editor para que la vista de escena y las capturas coincidan con el juego. No guarda estado.
    /// </summary>
    [ExecuteAlways]
    public class AtmosferaReino : MonoBehaviour
    {
        [Serializable]
        public class Aire
        {
            public Color cerca = new Color(0.36f, 0.48f, 0.40f);
            public Color lejos = new Color(0.66f, 0.76f, 0.74f);
            public float densidad = 0.006f;
            [Range(0, 1)] public float opacidad = 0.85f;
            public float caidaAltura = 0.06f;
            public float cotaBaja = 6f;
            public Color dispersion = new Color(1f, 0.80f, 0.52f);
            public float fuerzaDispersion = 0.8f;
            public Color ambienteCielo = new Color(0.56f, 0.68f, 0.72f);
            public Color ambienteHorizonte = new Color(0.42f, 0.52f, 0.42f);
            public Color ambienteSuelo = new Color(0.22f, 0.27f, 0.18f);
            public float sol = 1.75f;

            public static Aire Mezclar(Aire a, Aire b, float k)
            {
                return new Aire
                {
                    cerca = Color.Lerp(a.cerca, b.cerca, k), lejos = Color.Lerp(a.lejos, b.lejos, k),
                    densidad = Mathf.Lerp(a.densidad, b.densidad, k), opacidad = Mathf.Lerp(a.opacidad, b.opacidad, k),
                    caidaAltura = Mathf.Lerp(a.caidaAltura, b.caidaAltura, k), cotaBaja = Mathf.Lerp(a.cotaBaja, b.cotaBaja, k),
                    dispersion = Color.Lerp(a.dispersion, b.dispersion, k), fuerzaDispersion = Mathf.Lerp(a.fuerzaDispersion, b.fuerzaDispersion, k),
                    ambienteCielo = Color.Lerp(a.ambienteCielo, b.ambienteCielo, k), ambienteHorizonte = Color.Lerp(a.ambienteHorizonte, b.ambienteHorizonte, k),
                    ambienteSuelo = Color.Lerp(a.ambienteSuelo, b.ambienteSuelo, k), sol = Mathf.Lerp(a.sol, b.sol, k),
                };
            }
        }

        [Header("Aire de cada área (amanecer)")]
        public Aire puente = new Aire
        {
            cerca = new Color(0.82f, 0.74f, 0.70f), lejos = new Color(0.84f, 0.77f, 0.80f), densidad = 0.0010f, opacidad = 0.52f,
            caidaAltura = 0.03f, cotaBaja = 10f, dispersion = new Color(1f, 0.78f, 0.52f), fuerzaDispersion = 1.15f,
            ambienteCielo = new Color(0.66f, 0.70f, 0.84f), ambienteHorizonte = new Color(0.80f, 0.70f, 0.62f), ambienteSuelo = new Color(0.46f, 0.40f, 0.38f), sol = 1.7f,
        };
        public Aire praderas = new Aire
        {
            cerca = new Color(0.78f, 0.78f, 0.68f), lejos = new Color(0.82f, 0.80f, 0.82f), densidad = 0.0012f, opacidad = 0.54f,
            caidaAltura = 0.035f, cotaBaja = 14f, dispersion = new Color(1f, 0.80f, 0.54f), fuerzaDispersion = 1.05f,
            ambienteCielo = new Color(0.62f, 0.70f, 0.82f), ambienteHorizonte = new Color(0.72f, 0.68f, 0.56f), ambienteSuelo = new Color(0.38f, 0.38f, 0.28f), sol = 1.85f,
        };
        public Aire valle = new Aire
        {
            cerca = new Color(0.72f, 0.80f, 0.80f), lejos = new Color(0.84f, 0.86f, 0.90f), densidad = 0.0016f, opacidad = 0.62f,
            caidaAltura = 0.04f, cotaBaja = 20f, dispersion = new Color(1f, 0.82f, 0.60f), fuerzaDispersion = 0.95f,
            ambienteCielo = new Color(0.60f, 0.70f, 0.82f), ambienteHorizonte = new Color(0.64f, 0.66f, 0.60f), ambienteSuelo = new Color(0.34f, 0.37f, 0.32f), sol = 1.75f,
        };
        public Aire jardinDormido = new Aire
        {
            cerca = new Color(0.74f, 0.74f, 0.76f), lejos = new Color(0.82f, 0.82f, 0.86f), densidad = 0.0018f, opacidad = 0.6f,
            caidaAltura = 0.04f, cotaBaja = 12f, dispersion = new Color(0.92f, 0.86f, 0.78f), fuerzaDispersion = 0.6f,
            ambienteCielo = new Color(0.62f, 0.66f, 0.74f), ambienteHorizonte = new Color(0.60f, 0.60f, 0.60f), ambienteSuelo = new Color(0.34f, 0.34f, 0.34f), sol = 1.45f,
        };
        public Aire jardinVivo = new Aire
        {
            cerca = new Color(0.90f, 0.80f, 0.66f), lejos = new Color(0.92f, 0.86f, 0.80f), densidad = 0.0013f, opacidad = 0.6f,
            caidaAltura = 0.035f, cotaBaja = 12f, dispersion = new Color(1f, 0.76f, 0.46f), fuerzaDispersion = 1.35f,
            ambienteCielo = new Color(0.68f, 0.70f, 0.82f), ambienteHorizonte = new Color(0.82f, 0.70f, 0.56f), ambienteSuelo = new Color(0.42f, 0.38f, 0.28f), sol = 2.0f,
        };
        public Aire prado = new Aire
        {
            cerca = new Color(0.92f, 0.84f, 0.72f), lejos = new Color(0.94f, 0.88f, 0.84f), densidad = 0.0009f, opacidad = 0.58f,
            caidaAltura = 0.03f, cotaBaja = 12f, dispersion = new Color(1f, 0.76f, 0.48f), fuerzaDispersion = 1.3f,
            ambienteCielo = new Color(0.70f, 0.72f, 0.84f), ambienteHorizonte = new Color(0.86f, 0.74f, 0.60f), ambienteSuelo = new Color(0.44f, 0.40f, 0.30f), sol = 2.0f,
        };

        [Header("Transformaciones")]
        [Tooltip("0 = el puente con sus farolas dormidas; 1 = las tres luces encendidas (A0): luz más cálida.")]
        [Range(0, 1)] public float calidezPuente = 0f;
        [Tooltip("Radio (m) del frente de color que sale del árbol del Jardín del Recuerdo. Negativo: todo apagado.")]
        public float radioVida = -20f;
        public float anchoVida = 18f;
        [Tooltip("0 = el jardín apagado; 1 = vivo (aire y luz dorada). Lo anima A2.")]
        [Range(0, 1)] public float jardinDespierto = 0f;
        public Color tinteDormido = new Color(0.62f, 0.62f, 0.66f);
        [Range(0, 1)] public float saturacionDormido = 0.18f;

        [Header("Viento, luz y flores")]
        public Vector3 direccionViento = new Vector3(0.6f, 0f, -0.3f);
        public float fuerzaViento = 0.8f;
        [Range(0, 1)] public float moteado = 0.35f;
        [Range(0, 2)] public float brilloFlores = 0f;
        public float radioReaccion = 2.6f;
        public Color cenit = new Color(0.42f, 0.56f, 0.82f);
        public Color horizonte = new Color(0.98f, 0.84f, 0.70f);

        [Header("Escena")]
        public Light sol;
        public Transform protagonista;
        [Tooltip("Para capturas y herramientas: fija el área en lugar de seguir a la cámara.")]
        public Transform puntoDeVista;

        static readonly int NieblaCerca = Shader.PropertyToID("_RE_NieblaCerca");
        static readonly int NieblaLejos = Shader.PropertyToID("_RE_NieblaLejos");
        static readonly int Niebla = Shader.PropertyToID("_RE_Niebla");
        static readonly int Dispersion = Shader.PropertyToID("_RE_Dispersion");
        static readonly int Viento = Shader.PropertyToID("_RE_Viento");
        static readonly int Jugador = Shader.PropertyToID("_RE_Jugador");
        static readonly int Corazon = Shader.PropertyToID("_RE_Corazon");
        static readonly int Apagado = Shader.PropertyToID("_RE_Apagado");
        static readonly int Cielo = Shader.PropertyToID("_RE_Cielo");
        static readonly int Horizonte = Shader.PropertyToID("_RE_Horizonte");
        static readonly int Ambiente = Shader.PropertyToID("_RE_Ambiente");

        public Aire Actual { get; private set; }

        void OnEnable() => Publicar();
        void OnValidate() => Publicar();
        void Update() => Publicar();

        /// <summary>Peso de cada área en un punto (transiciones de unos 30 m entre áreas).</summary>
        public Aire AireEn(Vector3 p)
        {
            Aire puenteAhora = Aire.Mezclar(puente, Aire.Mezclar(puente, prado, 0.45f), calidezPuente);
            puenteAhora.sol = Mathf.Lerp(puente.sol, puente.sol + 0.25f, calidezPuente);
            Aire jardin = Aire.Mezclar(jardinDormido, jardinVivo, jardinDespierto);
            Aire a = puenteAhora;
            a = Aire.Mezclar(a, praderas, MundoReino.S(235f, 290f, p.z));
            a = Aire.Mezclar(a, valle, MundoReino.S(460f, 510f, p.z));
            a = Aire.Mezclar(a, jardin, MundoReino.S(640f, 690f, p.z));
            a = Aire.Mezclar(a, prado, MundoReino.S(790f, 840f, p.z));
            return a;
        }

        public void Publicar()
        {
            Vector3 p = puntoDeVista != null ? puntoDeVista.position
                : Camera.main != null ? Camera.main.transform.position
                : protagonista != null ? protagonista.position : Vector3.zero;
            Aire a = AireEn(p);
            Actual = a;
            Shader.SetGlobalColor(NieblaCerca, a.cerca);
            Shader.SetGlobalVector(NieblaLejos, new Vector4(a.lejos.r, a.lejos.g, a.lejos.b, 1600f));
            Shader.SetGlobalVector(Niebla, new Vector4(a.densidad, a.opacidad, a.caidaAltura, a.cotaBaja));
            Shader.SetGlobalVector(Dispersion, new Vector4(a.dispersion.r, a.dispersion.g, a.dispersion.b, a.fuerzaDispersion));
            Vector3 v = direccionViento.sqrMagnitude > 1e-4f ? direccionViento.normalized : Vector3.right;
            Shader.SetGlobalVector(Viento, new Vector4(v.x, v.y, v.z, fuerzaViento));
            Vector3 pie = protagonista != null ? protagonista.position : new Vector3(0f, -999f, 0f);
            Shader.SetGlobalVector(Jugador, new Vector4(pie.x, pie.y, pie.z, radioReaccion));
            Shader.SetGlobalVector(Corazon, new Vector4(MundoReino.Arbol.x, MundoReino.Arbol.z, radioVida, anchoVida));
            Shader.SetGlobalVector(Apagado, new Vector4(tinteDormido.r, tinteDormido.g, tinteDormido.b, saturacionDormido));
            Shader.SetGlobalColor(Cielo, cenit);
            Shader.SetGlobalColor(Horizonte, horizonte);
            Shader.SetGlobalVector(Ambiente, new Vector4(moteado, brilloFlores, 0f, 0f));
            RenderSettings.ambientSkyColor = a.ambienteCielo;
            RenderSettings.ambientEquatorColor = a.ambienteHorizonte;
            RenderSettings.ambientGroundColor = a.ambienteSuelo;
            // La sonda ambiental no siempre se recalcula al cambiar los colores en juego: se compone aquí (tres luces).
            var sh = new UnityEngine.Rendering.SphericalHarmonicsL2();
            sh.AddAmbientLight(a.ambienteHorizonte);
            sh.AddDirectionalLight(Vector3.up, (a.ambienteCielo - a.ambienteHorizonte) * 1.5f, 1f);
            sh.AddDirectionalLight(Vector3.down, (a.ambienteSuelo - a.ambienteHorizonte) * 1.5f, 1f);
            RenderSettings.ambientProbe = sh;
            if (sol != null) sol.intensity = a.sol;
        }
    }
}
