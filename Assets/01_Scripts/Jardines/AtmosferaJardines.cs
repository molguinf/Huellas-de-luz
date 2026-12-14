using System;
using UnityEngine;

namespace HuellasDeLuz.Jardines
{
    /// <summary>
    /// Atmósfera de Los Jardines de las Almas (Mundo 4). Publica los valores globales de los sombreadores
    /// Huellas/Jardines/* (JardinesComun.hlsl) y hace la transición de aire y luz entre las cuatro áreas según dónde
    /// esté la cámara: el bosque hondo y verde, el sendero dorado, el cañón húmedo y turquesa, y el Corazón (apagado o vivo).
    /// También publica la posición de la protagonista (plantas que se apartan, flores que se encienden) y el frente de vida
    /// del Corazón, que anima A2. Funciona en el editor para que la vista de escena y las capturas coincidan con el juego.
    /// No guarda estado: el progreso lo decide ProgresoJardines.
    /// </summary>
    [ExecuteAlways]
    public class AtmosferaJardines : MonoBehaviour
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

        [Header("Aire de cada área")]
        public Aire bosque = new Aire
        {
            cerca = new Color(0.30f, 0.44f, 0.34f), lejos = new Color(0.60f, 0.72f, 0.66f), densidad = 0.0042f, opacidad = 0.86f,
            caidaAltura = 0.07f, cotaBaja = 4f, dispersion = new Color(1f, 0.82f, 0.52f), fuerzaDispersion = 0.95f,
            ambienteCielo = new Color(0.50f, 0.64f, 0.66f), ambienteHorizonte = new Color(0.42f, 0.54f, 0.40f), ambienteSuelo = new Color(0.24f, 0.30f, 0.19f), sol = 1.85f,
        };
        public Aire sendero = new Aire
        {
            cerca = new Color(0.42f, 0.52f, 0.40f), lejos = new Color(0.72f, 0.80f, 0.74f), densidad = 0.0026f, opacidad = 0.72f,
            caidaAltura = 0.06f, cotaBaja = -40f, dispersion = new Color(1f, 0.84f, 0.56f), fuerzaDispersion = 1.0f,
            ambienteCielo = new Color(0.58f, 0.70f, 0.72f), ambienteHorizonte = new Color(0.46f, 0.55f, 0.42f), ambienteSuelo = new Color(0.24f, 0.28f, 0.18f), sol = 1.9f,
        };
        public Aire canon = new Aire
        {
            cerca = new Color(0.36f, 0.52f, 0.52f), lejos = new Color(0.66f, 0.78f, 0.80f), densidad = 0.0034f, opacidad = 0.84f,
            caidaAltura = 0.045f, cotaBaja = 12f, dispersion = new Color(0.98f, 0.86f, 0.64f), fuerzaDispersion = 0.8f,
            ambienteCielo = new Color(0.52f, 0.68f, 0.76f), ambienteHorizonte = new Color(0.46f, 0.58f, 0.52f), ambienteSuelo = new Color(0.24f, 0.31f, 0.25f), sol = 1.7f,
        };
        public Aire corazonDormido = new Aire
        {
            cerca = new Color(0.46f, 0.50f, 0.46f), lejos = new Color(0.70f, 0.74f, 0.72f), densidad = 0.0026f, opacidad = 0.6f,
            caidaAltura = 0.05f, cotaBaja = -90f, dispersion = new Color(0.92f, 0.84f, 0.68f), fuerzaDispersion = 0.55f,
            ambienteCielo = new Color(0.56f, 0.62f, 0.64f), ambienteHorizonte = new Color(0.44f, 0.48f, 0.42f), ambienteSuelo = new Color(0.24f, 0.25f, 0.20f), sol = 1.55f,
        };
        public Aire corazonVivo = new Aire
        {
            cerca = new Color(0.48f, 0.56f, 0.42f), lejos = new Color(0.80f, 0.84f, 0.76f), densidad = 0.0015f, opacidad = 0.55f,
            caidaAltura = 0.05f, cotaBaja = -90f, dispersion = new Color(1f, 0.82f, 0.50f), fuerzaDispersion = 1.25f,
            ambienteCielo = new Color(0.62f, 0.72f, 0.72f), ambienteHorizonte = new Color(0.52f, 0.58f, 0.44f), ambienteSuelo = new Color(0.27f, 0.30f, 0.19f), sol = 2.05f,
        };

        [Header("Corazón del Jardín")]
        [Tooltip("Radio (m) del frente de vida que sale del Árbol Antiguo. Negativo: todo dormido.")]
        public float radioVida = -20f;
        public float anchoVida = 14f;
        [Tooltip("0 = el Corazón dormido; 1 = vivo (aire y luz). Lo anima A2.")]
        [Range(0, 1)] public float corazonDespierto = 0f;
        public Color tinteDormido = new Color(0.55f, 0.55f, 0.50f);
        [Range(0, 1)] public float saturacionDormido = 0.32f;

        [Header("Viento, luz y flores")]
        public Vector3 direccionViento = new Vector3(0.55f, 0f, 0.35f);
        public float fuerzaViento = 1f;
        [Range(0, 1)] public float moteado = 0.85f;
        [Range(0, 2)] public float brilloFlores = 0f;
        public float radioReaccion = 2.6f;
        public Color cenit = new Color(0.30f, 0.52f, 0.78f);
        public Color horizonte = new Color(0.82f, 0.88f, 0.84f);

        [Header("Escena")]
        public Light sol;
        public Transform protagonista;
        [Tooltip("Para capturas y herramientas: fija el área en lugar de seguir a la cámara.")]
        public Transform puntoDeVista;

        static readonly int NieblaCerca = Shader.PropertyToID("_JA_NieblaCerca");
        static readonly int NieblaLejos = Shader.PropertyToID("_JA_NieblaLejos");
        static readonly int Niebla = Shader.PropertyToID("_JA_Niebla");
        static readonly int Dispersion = Shader.PropertyToID("_JA_Dispersion");
        static readonly int Viento = Shader.PropertyToID("_JA_Viento");
        static readonly int Jugador = Shader.PropertyToID("_JA_Jugador");
        static readonly int Corazon = Shader.PropertyToID("_JA_Corazon");
        static readonly int Apagado = Shader.PropertyToID("_JA_Apagado");
        static readonly int Cielo = Shader.PropertyToID("_JA_Cielo");
        static readonly int Horizonte = Shader.PropertyToID("_JA_Horizonte");
        static readonly int Ambiente = Shader.PropertyToID("_JA_Ambiente");

        public Aire Actual { get; private set; }

        void OnEnable() => Publicar();
        void OnValidate() => Publicar();
        void Update() => Publicar();

        /// <summary>Peso de cada área en un punto (transiciones de unos 30 m entre áreas).</summary>
        public Aire AireEn(Vector3 p)
        {
            Aire corazon = Aire.Mezclar(corazonDormido, corazonVivo, corazonDespierto);
            Aire a = bosque;
            a = Aire.Mezclar(a, sendero, MundoJardines.S(100f, 140f, p.z));
            a = Aire.Mezclar(a, canon, MundoJardines.S(205f, 240f, p.z));
            a = Aire.Mezclar(a, corazon, MundoJardines.S(425f, 465f, p.z));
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
            Shader.SetGlobalVector(NieblaLejos, new Vector4(a.lejos.r, a.lejos.g, a.lejos.b, 520f));
            Shader.SetGlobalVector(Niebla, new Vector4(a.densidad, a.opacidad, a.caidaAltura, a.cotaBaja));
            Shader.SetGlobalVector(Dispersion, new Vector4(a.dispersion.r, a.dispersion.g, a.dispersion.b, a.fuerzaDispersion));
            Vector3 v = direccionViento.sqrMagnitude > 1e-4f ? direccionViento.normalized : Vector3.right;
            Shader.SetGlobalVector(Viento, new Vector4(v.x, v.y, v.z, fuerzaViento));
            Vector3 pie = protagonista != null ? protagonista.position : new Vector3(0f, -999f, 0f);
            Shader.SetGlobalVector(Jugador, new Vector4(pie.x, pie.y, pie.z, radioReaccion));
            Shader.SetGlobalVector(Corazon, new Vector4(MundoJardines.Arbol.x, MundoJardines.Arbol.z, radioVida, anchoVida));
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
