using HuellasDeLuz.UI;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>La bandera guarda la solución de la barca. La marea decide cuándo se puede cruzar.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class AccesoGalerias : MonoBehaviour
    {
        const float NivelDePaso = -16.5f;
        const float RecorridoReja = 3.65f;
        static readonly int BocaSeca = Shader.PropertyToID("_BahiaBocaSeca");

        public static readonly Vector3 FrenteMural = new Vector3(384f, 4.2f, 196f);
        public static readonly Vector3 Eco = new Vector3(408f, 4f, 201f);
        public static readonly Vector3 Embarque = new Vector3(414f, 4f, 200f);
        public static readonly Vector3 PieDeReja = new Vector3(630f, -13.85f, 255f);
        public static readonly Vector3[] VueltaDarsena =
        {
            BahiaMapa.Piedra_Puerto, new Vector3(396f, 4f, 204f),
            new Vector3(406f, 4f, 205f), new Vector3(408f, 4f, 213f), BahiaMapa.Bajamar[0]
        };

        public static AccesoGalerias Instancia { get; private set; }
        static bool Resuelta => GameState.Has(BahiaIds.RejaAbierta);
        static bool PasoDescubierto => MareaDeNubes.Instancia is MareaDeNubes marea && marea.Nivel <= NivelDePaso;
        public static bool EnCurso => GameState.Has(BahiaIds.BarcaAmarrada) && !GameState.Has(BahiaIds.AscuaTomada);
        public static bool RegresoAlPuerto => EnCurso && !PasoDescubierto;

        [SerializeField] AudioClip hierro = null;

        AudioSource sonido;
        MareaDeNubes mareaPuerto;
        Vector3 cerrada;
        Transform jugadora;
        float altura;
        bool izando;

        void OnEnable()
        {
            Instancia = this;
            cerrada = transform.position;
            Shader.SetGlobalFloat(BocaSeca, 1f);
        }

        void OnDisable()
        {
            if (Instancia != this)
                return;
            Instancia = null;
            Shader.SetGlobalFloat(BocaSeca, 0f);
            if (mareaPuerto != null) mareaPuerto.ConservarBajamar = null;
        }

        void Start()
        {
            jugadora = GameObject.FindWithTag("Player")?.transform;
            mareaPuerto = MareaDeNubes.Instancia;
            if (mareaPuerto != null) mareaPuerto.ConservarBajamar = EnLaCalzada;
            sonido = gameObject.AddComponent<AudioSource>();
            sonido.clip = hierro;
            sonido.playOnAwake = false;
            sonido.spatialBlend = 1f;
            sonido.minDistance = 5f;
            sonido.maxDistance = 55f;
            sonido.rolloffMode = AudioRolloffMode.Linear;
            sonido.dopplerLevel = 0f;
            izando = Resuelta && PasoDescubierto;
            altura = izando ? RecorridoReja : 0f;
            transform.position = cerrada + Vector3.up * altura;
        }

        void Update()
        {
            bool izar = Resuelta && PasoDescubierto;
            // Si alguien está bajo el hierro al volver desde dentro, deja que termine de cruzar.
            if (!izar && jugadora != null && Mathf.Abs(jugadora.position.z - cerrada.z) < 1.3f
                && Mathf.Abs(jugadora.position.x - cerrada.x) < 4f && jugadora.position.y < cerrada.y + 3f)
                izar = izando;

            if (izar != izando && hierro != null)
            {
                sonido.volume = 0.65f * GameSettings.EffectsVolume;
                sonido.Play();
            }
            izando = izar;
            altura = Mathf.MoveTowards(altura, izando ? RecorridoReja : 0f, 1.6f * Time.deltaTime);
            transform.position = cerrada + Vector3.up * altura;
        }

        bool EnLaCalzada()
        {
            if (!GameState.Has(BahiaIds.BarcaAmarrada) || jugadora == null)
                return false;
            Vector3 p = jugadora.position;
            Vector3[] ruta = BahiaMapa.Bajamar;
            for (int i = 1; i <= ruta.Length; i++)
            {
                Vector3 a = ruta[i - 1], b = i < ruta.Length ? ruta[i] : PieDeReja;
                Vector3 tramo = b - a;
                float t = Vector3.Dot(p - a, tramo) / tramo.sqrMagnitude;
                if (t >= 0f && t <= 1f && (p - a - tramo * t).sqrMagnitude < 6f * 6f)
                    return true;
            }
            return false;
        }

        internal static bool BajoLaBoveda(Vector3 p)
        {
            if (p.z < 258f || p.z > 282f)
                return false;
            float x = p.z <= 268f ? Mathf.Lerp(630f, 632f, (p.z - 258f) / 10f) : 632f + (p.z - 268f);
            float techo = p.z <= 268f ? Mathf.Lerp(-11f, -14f, (p.z - 258f) / 10f) : -14f - (p.z - 268f) * 0.5f;
            return Mathf.Abs(p.x - x) < 3.35f && p.y < techo && p.y > techo - 7f;
        }

        static bool Dentro
        {
            get
            {
                if (Instancia == null || Instancia.jugadora == null)
                    return false;
                Vector3 p = Instancia.jugadora.position;
                return BajoLaBoveda(p) || (p.x >= 644f && p.x <= 730f && p.z >= 235f && p.z <= 290f && p.y <= -25f);
            }
        }

        static bool AnteLaReja => Instancia != null && Instancia.jugadora != null
            && (Instancia.jugadora.position - PieDeReja).sqrMagnitude < 18f * 18f;

        public static string Objetivo
        {
            get
            {
                if (Dentro) return "Galerías del Eco. Busca el ascua de Ilen";
                if (!PasoDescubierto) return "Puerto. Espera la bajamar junto al inicio de las losas";
                if (AnteLaReja && Instancia.altura >= 3f) return "Cruza la reja y entra en las Galerías del Eco";
                return "Sigue las losas que la bajamar ha descubierto";
            }
        }

        public static string Pista
        {
            get
            {
                if (Dentro) return "Sigue las luces bajas de la galería hasta el ascua. [Q] para orientarte.";
                if (!PasoDescubierto) return "El paso empieza tras la dársena. La campana anuncia el cambio de marea. [Q] para orientarte.";
                return "Las piedras claras bordean la bajamar hasta el arco de la reja. [Q] para orientarte.";
            }
        }

        public static Vector3 Destino => Resuelta && Dentro ? BahiaMapa.Nicho_Ascua
            : Resuelta && PasoDescubierto ? PieDeReja
            : BahiaMapa.Bajamar[0];
    }
}
