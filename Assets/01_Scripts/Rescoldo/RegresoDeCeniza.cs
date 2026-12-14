using System.Collections;
using HuellasDeLuz.Player;
using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    /// <summary>Ocho huellas relativas al soporte. Independiente de RegresoDeMarea y de los checkpoints de Bahía.</summary>
    [DefaultExecutionOrder(50)]
    [RequireComponent(typeof(PlayerController))]
    public class RegresoDeCeniza : MonoBehaviour
    {
        struct Huella { public Collider suelo; public Vector3 local; public Quaternion giro; }
        [SerializeField] RescoldoSesion sesion;
        [SerializeField] Transform inicioSeguro;
        readonly Huella[] huellas = new Huella[8];
        int siguiente, cantidad;
        float siguienteRegistro, cima, resbalando;
        PlayerController player;
        CharacterController capsula;
        public bool Recuperando { get; private set; }
        public int Devoluciones { get; private set; }
        public int HuellasValidas => cantidad;
        public bool RegistroSuspendido { get; set; }
        void Awake() { player = GetComponent<PlayerController>(); capsula = GetComponent<CharacterController>(); cima = transform.position.y; }
        void Start()
        {
            PuntoSeguroCeniza punto = PuntoSeguroCeniza.Buscar(sesion.Progreso.Estado.puntoSeguro);
            if (punto != null && SueloEn(punto.Posicion, out _) && Libre(punto.Posicion, null))
                player.Teleport(punto.Posicion, punto.transform.rotation);
            cima = transform.position.y;
        }
        bool SueloEn(Vector3 posicion, out RaycastHit encontrado)
        {
            encontrado = default;
            float distancia = float.MaxValue;
            foreach (RaycastHit hit in Physics.RaycastAll(posicion + Vector3.up * 0.6f, Vector3.down, 1.2f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(transform) || hit.normal.y <= 0.8f || hit.distance >= distancia) continue;
                MarcaSueloRescoldo marca = hit.collider.GetComponentInParent<MarcaSueloRescoldo>();
                if (marca != null && !marca.PermiteHuella) continue;
                // A0: ni las costras ni sus huecos son posiciones seguras, aunque el fondo del hueco sea terreno firme.
                if (SendaRescoldo.EnZonaSinHuella(hit.point)) continue;
                encontrado = hit; distancia = hit.distance;
            }
            return encontrado.collider != null;
        }
        bool Libre(Vector3 posicion, Collider soporte)
        {
            Vector3 centro = posicion + transform.TransformVector(capsula.center);
            float radio = capsula.radius * 0.9f;
            float mitad = capsula.height * 0.5f - capsula.radius;
            foreach (Collider c in Physics.OverlapCapsule(centro + Vector3.up * mitad, centro - Vector3.up * mitad, radio, ~0, QueryTriggerInteraction.Ignore))
                if (!c.transform.IsChildOf(transform) && c != soporte) return false;
            return true;
        }
        void Update()
        {
            if (Recuperando || sesion == null || !sesion.Lista) return;
            if (player.Guiada || RegistroSuspendido) { cima = transform.position.y; resbalando = 0; return; }
            if (player.IsGrounded && !player.Resbalando)
            {
                cima = transform.position.y;
                if (Time.time >= siguienteRegistro && SueloEn(transform.position, out RaycastHit hit))
                {
                    huellas[siguiente] = new Huella { suelo = hit.collider, local = hit.transform.InverseTransformPoint(transform.position + Vector3.up * 0.06f), giro = transform.rotation };
                    siguiente = (siguiente + 1) % huellas.Length; cantidad = Mathf.Min(cantidad + 1, huellas.Length);
                    siguienteRegistro = Time.time + 1.2f;
                }
            }
            else cima = Mathf.Max(cima, transform.position.y);
            resbalando = player.Resbalando ? resbalando + Time.deltaTime : 0;
            float caida = sesion.A1 != null && sesion.A1.Activo && A1Celdas.Contiene(transform.position) &&
                cima > 10f ? 5f : 16f;
            if (transform.position.y < RescoldoMapa.LimiteCaida || cima - transform.position.y > caida || resbalando > 1.8f)
                StartCoroutine(Recuperar());
        }
        Vector3 Destino(out Quaternion giro)
        {
            Physics.SyncTransforms();
            for (int i = 0; i < cantidad; i++)
            {
                Huella h = huellas[(siguiente - 1 - i + huellas.Length) % huellas.Length];
                if (h.suelo == null || !h.suelo.enabled || !h.suelo.gameObject.activeInHierarchy) continue;
                Vector3 p = h.suelo.transform.TransformPoint(h.local);
                if (SueloEn(p, out RaycastHit hit) && hit.collider == h.suelo && Libre(p, h.suelo)) { giro = h.giro; return p; }
            }
            PuntoSeguroCeniza punto = PuntoSeguroCeniza.Buscar(sesion.Progreso.Estado.puntoSeguro);
            Transform fallback = punto != null ? punto.transform : inicioSeguro;
            giro = fallback != null ? fallback.rotation : transform.rotation;
            return fallback != null ? fallback.position : RescoldoMapa.Ojo + Vector3.up;
        }
        /// <summary>
        /// A0: regreso a un destino elegido por quien lo pide (la senda barrida tras romper una costra), con el mismo
        /// fundido y el mismo bloqueo de control. Si el destino no es firme o está ocupado, usa la última huella segura.
        /// </summary>
        public bool RecuperarHacia(Vector3 destino, Quaternion giro)
        {
            if (Recuperando || !isActiveAndEnabled) return false;
            StartCoroutine(Recuperar(destino, giro));
            return true;
        }
        IEnumerator Recuperar() => Recuperar(null, Quaternion.identity);
        IEnumerator Recuperar(Vector3? pedido, Quaternion giroPedido)
        {
            Recuperando = true; Devoluciones++;
            sesion.Hud.CerrarPaneles(); sesion.Hud.SetIndicacion(null);
            for (float t = 0; t < 0.22f; t += Time.unscaledDeltaTime) { sesion.Hud.OpacidadFundido(t / 0.22f); yield return null; }
            Vector3 destino; Quaternion giro;
            Physics.SyncTransforms();
            if (pedido.HasValue && SueloEn(pedido.Value, out _) && Libre(pedido.Value, null)) { destino = pedido.Value; giro = giroPedido; }
            else destino = Destino(out giro);
            player.Teleport(destino, giro); cima = destino.y; resbalando = 0;
            yield return null;
            for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime) { sesion.Hud.OpacidadFundido(1 - t / 0.3f); yield return null; }
            sesion.Hud.OpacidadFundido(0); Recuperando = false;
        }
    }
}
