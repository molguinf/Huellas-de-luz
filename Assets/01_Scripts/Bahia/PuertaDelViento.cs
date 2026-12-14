using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// La entrada de la bajada al puerto, al sur de la plaza: postes con farolillos y cordeles de banderines que
    /// bajan por la ladera marcando el camino. Mientras el reloj está parado, los banderines cuelgan quietos y los
    /// farolillos son azules. Cuando vuelve a andar, el viento sopla ladera abajo: los banderines ondean, los
    /// farolillos se vuelven dorados (el color de la ruta) y un río de motas de luz baja por la cuesta.
    /// </summary>
    public class PuertaDelViento : MonoBehaviour
    {
        [SerializeField] string requiere = "";
        [SerializeField] Transform[] banderines = null;
        [SerializeField] GameObject farolesQuietos = null;
        [SerializeField] GameObject farolesVivos = null;
        [SerializeField] ParticleSystem corriente = null;
        [SerializeField] AudioSource silbido = null;

        static readonly int VeloPuerto = Shader.PropertyToID("_BahiaVeloPuerto");
        readonly Transform[] hojas = new Transform[2];
        readonly Collider[] cierres = new Collider[2];
        Material madera, bronce;
        float despliegue;
        Quaternion[] reposo;
        float fuerza;

        public bool Viva { get; private set; }

        void Start()
        {
            ConstruirCierre();
            despliegue = Abierta ? 1f : 0f;
            MoverCierre();
            if (banderines == null)
                return;
            reposo = new Quaternion[banderines.Length];
            for (int i = 0; i < banderines.Length; i++)
                reposo[i] = banderines[i].localRotation;
        }

        bool Abierta => string.IsNullOrEmpty(requiere) || GameState.Has(requiere);

        void ConstruirCierre()
        {
            Vector3 rumbo = BahiaMapa.Bajada_Puerto[1] - BahiaMapa.Bajada_Puerto[0];
            rumbo.y = 0f;
            rumbo.Normalize();
            Vector3 lateral = Vector3.Cross(Vector3.up, rumbo);
            madera = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(0.25f, 0.29f, 0.38f) };
            bronce = new Material(madera) { color = new Color(0.59f, 0.46f, 0.27f) };
            for (int i = 0; i < hojas.Length; i++)
            {
                int lado = 1 - 2 * i;
                Transform marco = new GameObject("Hoja de la Puerta del Viento").transform;
                marco.SetParent(transform, false);
                marco.SetPositionAndRotation(transform.position + rumbo * 0.7f + lateral * (lado * 3.86f), Quaternion.LookRotation(rumbo));
                hojas[i] = marco;
                cierres[i] = Pieza(marco, "Hoja", new Vector3(-lado * 1.92f, 2.12f, 0f), new Vector3(3.83f, 5.16f, 0.24f), madera);
                for (int tabla = 1; tabla <= 5; tabla++)
                    foreach (float cara in new[] { -0.13f, 0.13f })
                        Pieza(marco, "Listón", new Vector3(-lado * tabla * 0.63f, 2.28f, cara), new Vector3(0.046f, 4.62f, 0.027f), bronce).enabled = false;
                foreach (float elevacion in new[] { 0.30f, 2.42f, 4.52f })
                    Pieza(marco, "Travesaño", new Vector3(-lado * 1.92f, elevacion, 0f), new Vector3(3.81f, 0.16f, 0.34f), bronce).enabled = false;
            }
        }

        static Collider Pieza(Transform marco, string nombre, Vector3 centro, Vector3 tamano, Material acabado)
        {
            GameObject pieza = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pieza.name = nombre;
            pieza.transform.SetParent(marco, false);
            pieza.transform.localPosition = centro;
            pieza.transform.localScale = tamano;
            pieza.GetComponent<Renderer>().sharedMaterial = acabado;
            return pieza.GetComponent<Collider>();
        }

        void MoverCierre()
        {
            Vector3 rumbo = BahiaMapa.Bajada_Puerto[1] - BahiaMapa.Bajada_Puerto[0];
            float azimut = Mathf.Atan2(rumbo.x, rumbo.z) * Mathf.Rad2Deg;
            for (int i = 0; i < hojas.Length; i++)
            {
                hojas[i].rotation = Quaternion.Euler(0f, azimut + (1 - 2 * i) * Mathf.SmoothStep(0f, 103f, despliegue), 0f);
                cierres[i].enabled = !Abierta;
            }
            Shader.SetGlobalFloat(VeloPuerto, 1f - despliegue);
        }

        void OnDestroy()
        {
            Shader.SetGlobalFloat(VeloPuerto, 0f);
            Destroy(madera);
            Destroy(bronce);
        }

        void Update()
        {
            Viva = Abierta;
            float siguiente = Mathf.MoveTowards(despliegue, Viva ? 1f : 0f, Time.deltaTime * 0.38f);
            if (siguiente != despliegue)
            {
                despliegue = siguiente;
                MoverCierre();
            }
            fuerza = Mathf.MoveTowards(fuerza, Viva ? 1f : 0.08f, Time.deltaTime * 0.4f);
            if (farolesVivos != null && farolesVivos.activeSelf != Viva) farolesVivos.SetActive(Viva);
            if (farolesQuietos != null && farolesQuietos.activeSelf == Viva) farolesQuietos.SetActive(!Viva);
            if (corriente != null)
            {
                var em = corriente.emission;
                em.rateOverTime = 28f * fuerza;
                if (Viva && !corriente.isPlaying) corriente.Play();
            }
            if (silbido != null)
            {
                if (Viva && !silbido.isPlaying) silbido.Play();
                silbido.volume = 0.35f * fuerza * UI.GameSettings.EffectsVolume;
            }
            if (banderines == null || reposo == null)
                return;
            float t = Time.time;
            for (int i = 0; i < banderines.Length; i++)
            {
                // Cada banderín ondea a su ritmo, levantado por el viento que baja.
                float fase = i * 0.73f;
                float alza = (24f + 8f * Mathf.Sin(t * 1.3f + fase)) * fuerza;
                float flameo = Mathf.Sin(t * (5.5f + (i % 3)) + fase) * 14f * fuerza + Mathf.Sin(t * 0.9f + fase) * 3f;
                banderines[i].localRotation = reposo[i] * Quaternion.Euler(alza, flameo, 0f);
            }
        }
    }
}
