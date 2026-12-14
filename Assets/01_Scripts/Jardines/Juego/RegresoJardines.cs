using System.Collections;
using HuellasDeLuz.Player;
using UnityEngine;

namespace HuellasDeLuz.Jardines
{
    /// <summary>
    /// Recuperación segura (mismo criterio que RegresoDeCeniza, en su propia clase): guarda las últimas huellas sobre suelo
    /// firme y, si la protagonista cae (cañón, cascadas, cornisas), la devuelve a la última con un fundido corto.
    /// Sin muerte ni penalización. El agua de la poza tampoco castiga: si se hunde bajo la superficie, vuelve a la orilla.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public class RegresoJardines : MonoBehaviour
    {
        struct Huella { public Collider suelo; public Vector3 local; public Quaternion giro; }
        public const float CaidaMaxima = 5f;
        public const float Limite = -20f;

        readonly Huella[] huellas = new Huella[8];
        int siguiente, cantidad;
        float siguienteRegistro, cima, resbalando;
        SesionJardines sesion;
        PlayerController player;
        CharacterController capsula;

        public bool Recuperando { get; private set; }
        public int Devoluciones { get; private set; }
        public Vector3 UltimoDestino { get; private set; }
        /// <summary>Por qué y dónde fue la última devolución (diagnóstico y pruebas).</summary>
        public string UltimaCausa { get; private set; }

        public void Conectar(SesionJardines s)
        {
            sesion = s;
            player = GetComponent<PlayerController>();
            capsula = GetComponent<CharacterController>();
            cima = transform.position.y;
        }

        public void Olvidar() { cantidad = 0; siguiente = 0; cima = transform.position.y; }

        bool SueloEn(Vector3 posicion, out RaycastHit encontrado)
        {
            encontrado = default;
            float distancia = float.MaxValue;
            foreach (RaycastHit hit in Physics.RaycastAll(posicion + Vector3.up * 0.6f, Vector3.down, 1.2f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(transform) || hit.normal.y <= 0.8f || hit.distance >= distancia) continue;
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
            if (player.Guiada) { cima = transform.position.y; resbalando = 0; return; }
            if (player.IsGrounded && !player.Resbalando)
            {
                cima = transform.position.y;
                if (Time.time >= siguienteRegistro && SueloEn(transform.position, out RaycastHit hit))
                {
                    huellas[siguiente] = new Huella { suelo = hit.collider, local = hit.transform.InverseTransformPoint(transform.position + Vector3.up * 0.06f), giro = transform.rotation };
                    siguiente = (siguiente + 1) % huellas.Length;
                    cantidad = Mathf.Min(cantidad + 1, huellas.Length);
                    siguienteRegistro = Time.time + 1.0f;
                }
            }
            else cima = Mathf.Max(cima, transform.position.y);
            resbalando = player.Resbalando ? resbalando + Time.deltaTime : 0;
            string causa = transform.position.y < Limite ? "límite" : cima - transform.position.y > CaidaMaxima ? $"caída de {cima - transform.position.y:F1} m"
                : resbalando > 1.8f ? "resbala por una pendiente" : sesion.Sumergida(transform.position) ? "bajo el agua" : null;
            if (causa != null)
            {
                UltimaCausa = $"{causa} en {transform.position}";
                StartCoroutine(Recuperar());
            }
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
            Transform punto = sesion.PuntoSeguroActual();
            giro = punto != null ? punto.rotation : transform.rotation;
            return punto != null ? punto.position + Vector3.up * 0.05f : sesion.Llegada;
        }

        IEnumerator Recuperar()
        {
            Recuperando = true; Devoluciones++;
            sesion.Hud.CerrarPaneles(); sesion.Hud.SetIndicacion(null);
            for (float t = 0; t < 0.25f; t += Time.unscaledDeltaTime) { sesion.Hud.OpacidadFundido(t / 0.25f); yield return null; }
            sesion.Hud.OpacidadFundido(1f);
            Vector3 destino = Destino(out Quaternion giro);
            UltimoDestino = destino;
            player.Teleport(destino, giro);
            cima = destino.y; resbalando = 0;
            yield return null;
            yield return null;
            for (float t = 0; t < 0.35f; t += Time.unscaledDeltaTime) { sesion.Hud.OpacidadFundido(1 - t / 0.35f); yield return null; }
            sesion.Hud.OpacidadFundido(0);
            Recuperando = false;
            sesion.AlRecuperar();
        }
    }
}
