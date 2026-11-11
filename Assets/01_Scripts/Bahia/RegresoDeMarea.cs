using System.Collections;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Player;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Caer al mar de nubes no castiga: la marea devuelve a la protagonista al último suelo seguro.
    /// Por eso la marea puede cerrar un camino con alguien encima sin atraparlo ni hacerle perder nada.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class RegresoDeMarea : MonoBehaviour
    {
        [SerializeField] GameHUD hud = null;
        [Tooltip("Metros que se puede hundir en las nubes antes de volver.")]
        [SerializeField] float margen = 0.9f;
        [Tooltip("Altura sobre las nubes que debe tener un suelo para considerarse seguro.")]
        [SerializeField] float alturaSegura = 2.2f;
        [Tooltip("Zonas donde no llegan las nubes (el interior de las Galerías).")]
        [SerializeField] Bounds[] zonasSecas = null;
        [Tooltip("Hondonadas de niebla: quien entra vuelve, como en el mar de nubes.")]
        [SerializeField] Bounds[] zonasHondas = null;
        [Tooltip("Dentro de estas zonas solo cuenta como seguro el suelo firme.")]
        [SerializeField] Bounds[] zonasDudosas = null;
        [Tooltip("Segundos resbalando por una ladera antes de que la marea la recoja.")]
        [SerializeField] float tiempoResbalando = 1.8f;
        [Tooltip("Metros de caída libre a partir de los cuales la marea la recoge en el aire.")]
        [SerializeField] float caidaMaxima = 16f;
        [Tooltip("Segundos sin salir de una hondonada, muy por debajo del último suelo seguro, antes de volver.")]
        [SerializeField] float tiempoEnFoso = 8f;

        PlayerController player;
        readonly Vector3[] huellas = new Vector3[6];
        int ultima = -1;
        float siguiente;
        bool volviendo;
        float resbalando;
        float cima;
        float yAnterior;
        Vector3 anclaFoso;
        float desdeFoso;

        public int Regresos { get; private set; }
        public Vector3 UltimoSeguro => ultima >= 0 ? huellas[ultima] : transform.position;

        void Awake() => player = GetComponent<PlayerController>();

        bool EnZonaSeca(Vector3 p)
        {
            if (zonasSecas != null)
                foreach (Bounds b in zonasSecas)
                    if (b.Contains(p))
                        return true;
            return false;
        }

        static bool Dentro(Bounds[] lista, Vector3 p)
        {
            if (lista != null)
                foreach (Bounds b in lista)
                    if (b.Contains(p))
                        return true;
            return false;
        }

        bool SobreFirme(Vector3 p) => !Dentro(zonasDudosas, p) || (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out RaycastHit hit, 1.6f) && hit.collider.GetComponentInParent<SueloFirme>() != null);

        /// <summary>Solo se recuerda el suelo donde se puede estar de pie: volver a una ladera sería volver a caer.</summary>
        bool SueloLlano() => player.SueloNormalY > 0.8f;

        /// <summary>Ladera sin salida o caída larga: fuera del camino la marea también la recoge.</summary>
        bool Perdida(Vector3 p)
        {
            // Hondonada sin salida: muy por debajo del último suelo seguro y sin avanzar.
            if ((p - anclaFoso).sqrMagnitude > 9f || UltimoSeguro.y - p.y < 6f)
            {
                anclaFoso = p;
                desdeFoso = Time.time;
            }
            if (Time.time - desdeFoso > tiempoEnFoso)
            {
                desdeFoso = Time.time;
                return true;
            }
            if (!player.InputEnabled || Mathf.Abs(p.y - yAnterior) > 4f || player.IsGrounded && !player.Resbalando)
            {
                cima = p.y;
                resbalando = 0f;
                yAnterior = p.y;
                return false;
            }
            yAnterior = p.y;
            cima = Mathf.Max(cima, p.y);
            resbalando = player.Resbalando ? resbalando + Time.deltaTime : Mathf.Max(0f, resbalando - Time.deltaTime);
            return resbalando > tiempoResbalando || cima - p.y > caidaMaxima;
        }

        void Update()
        {
            MareaDeNubes marea = MareaDeNubes.Instancia;
            if (marea == null || volviendo)
                return;
            Vector3 p = transform.position;
            bool seco = EnZonaSeca(p);

            if (player.IsGrounded && !player.Resbalando && Time.time >= siguiente && (seco || p.y > marea.Nivel + alturaSegura) && SobreFirme(p) && SueloLlano())
            {
                siguiente = Time.time + 1.2f;
                ultima = (ultima + 1) % huellas.Length;
                huellas[ultima] = p;
            }
            bool hundida = !seco && p.y < marea.Nivel - margen, honda = Dentro(zonasHondas, p), perdida = Perdida(p);
            if (hundida || honda || perdida)
            {
                Debug.Log($"BAHIA [regreso] {(hundida ? "marea" : honda ? "honda" : "perdida")} en {p}, resbala {resbalando:0.0}, cima {cima:0.0}, foso {Time.time - desdeFoso:0.0}, seguro {UltimoSeguro}");
                StartCoroutine(Volver(marea));
            }
        }

        /// <summary>El suelo más reciente que siga por encima de la marea actual.</summary>
        Vector3 Destino(MareaDeNubes marea)
        {
            for (int i = 0; i < huellas.Length; i++)
            {
                int k = (ultima - i + huellas.Length) % huellas.Length;
                if (huellas[k] != Vector3.zero && (EnZonaSeca(huellas[k]) || huellas[k].y > marea.Nivel + alturaSegura))
                    return huellas[k];
            }
            Checkpoints.Checkpoint c = Checkpoints.Checkpoint.Find(Save.GameState.Data.checkpointId);
            return c != null && (EnZonaSeca(c.SpawnPosition) || c.SpawnPosition.y > marea.Nivel + alturaSegura) ? c.SpawnPosition : BahiaMapa.Piedra_Orilla + Vector3.up * 0.5f + Vector3.forward * 2.4f;
        }

        IEnumerator Volver(MareaDeNubes marea)
        {
            volviendo = true;
            Regresos++;
            if (hud != null)
                yield return hud.FadeTo(1f, 0.45f, new Color(0.42f, 0.47f, 0.66f));
            player.Teleport(Destino(marea) + Vector3.up * 0.2f, transform.rotation);
            resbalando = 0f;
            cima = yAnterior = transform.position.y;
            yield return new WaitForSeconds(0.2f);
            if (hud != null)
                yield return hud.FadeTo(0f, 0.7f);
            volviendo = false;
        }
    }
}
