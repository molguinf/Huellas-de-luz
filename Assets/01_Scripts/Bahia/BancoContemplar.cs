using System.Collections;
using HuellasDeLuz.CameraSystem;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Player;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Banco del caminante: la protagonista se sienta y mira lo que el banco mira, y la cámara se queda a su espalda.
    /// Es un momento de contemplación: no pasa nada más, y se levanta en cuanto el jugador quiere seguir.
    /// Si el reloj anda, sentarse deja pasar el tiempo hasta la hora siguiente: nadie se queda esperando una marea.
    /// </summary>
    public class BancoContemplar : Interactable
    {
        [SerializeField] string bandera = "";
        [SerializeField] Vector3 miraHacia = Vector3.zero;
        [SerializeField] float altura = 4.5f;
        [SerializeField] float atras = 9f;

        bool sentada;

        public bool Sentada => sentada;
        public Vector3 MiraHacia => miraHacia;
        /// <summary>Grados entre lo que mira el banco y lo que debería mirar (para revisar bancos mal girados).</summary>
        public float Desvio { get; private set; }
        public override string Prompt => "Sentarte a mirar";
        public override bool CanInteract => base.CanInteract && !sentada;

        public override void Interact(PlayerInteractor interactor)
        {
            if (!sentada)
                StartCoroutine(Contemplar(interactor));
        }

        IEnumerator Contemplar(PlayerInteractor interactor)
        {
            sentada = true;
            if (!string.IsNullOrEmpty(bandera))
                Save.GameState.Set(bandera);
            var player = interactor.GetComponent<PlayerController>();
            var anim = player.GetComponent<AnimacionProtagonista>();
            interactor.Suspended = true;

            Vector3 vista = miraHacia - transform.position;
            vista.y = 0f;
            vista.Normalize();
            // Se sienta de frente, a lo ancho del banco, del lado que da al paisaje.
            Vector3 sitio = transform.position;
            sitio.y = SueloBajoElBanco(sitio);
            Vector3 eje = EjeDelBanco(sitio);
            Vector3 frente = Vector3.Cross(eje, Vector3.up).normalized;
            if (Vector3.Dot(frente, vista) < 0f)
                frente = -frente;
            // Si el banco está girado respecto a su vista, manda la vista: se sienta mirando lo que hay que mirar.
            Desvio = Vector3.Angle(frente, vista);
            if (Desvio > 30f)
                frente = vista;
            Quaternion mirada = Quaternion.LookRotation(frente, Vector3.up);

            player.Guiar(true);
            Vector3 p0 = player.transform.position;
            Quaternion r0 = player.transform.rotation;
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 0.7f);
                player.transform.SetPositionAndRotation(Vector3.Lerp(p0, sitio, k), Quaternion.Slerp(r0, mirada, k));
                yield return null;
            }
            player.transform.SetPositionAndRotation(sitio, mirada);
            if (anim != null)
                anim.Poner(AnimacionProtagonista.Postura.Banco);

            // La cámara se aparta un poco a su espalda y mira lo mismo que ella; el jugador puede mirar alrededor.
            float yaw = Mathf.Atan2(vista.x, vista.z) * Mathf.Rad2Deg;
            (float camYaw, float camPitch) = MejorVista(sitio + Vector3.up * 1.5f, yaw);
            OrbitCameraInput.Instancia?.Guiar(camYaw, camPitch, 6f, 1.8f, 1.1f);

            MareaDeNubes marea = MareaDeNubes.Instancia;
            if (marea != null && marea.EnMarcha)
                marea.AvanzarHora();
            yield return new WaitForSeconds(1.5f);
            interactor.Hud.ShowToast("Muévete cuando quieras levantarte", 3f);

            float tope = Time.time + (player.AutomationActive ? 3f : 3600f);
            while (player.Movimiento.sqrMagnitude < 0.09f && !player.SaltoPulsado && Time.time < tope)
                yield return null;

            // Se levanta y vuelve al sitio desde el que llegó: muchos bancos miran al vacío.
            if (anim != null)
                anim.Poner(AnimacionProtagonista.Postura.Normal);
            OrbitCameraInput.Instancia?.Soltar();
            Vector3 dePie = p0;
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                player.transform.position = Vector3.Lerp(sitio, dePie, Mathf.SmoothStep(0f, 1f, t / 0.6f));
                yield return null;
            }
            player.Guiar(false);
            interactor.Suspended = false;
            sentada = false;
        }

        /// <summary>
        /// Ángulo de cámara a su espalda con el aire libre: prueba primero lo más parecido a mirar lo que ella mira,
        /// luego girando a los lados y subiendo. Si delante de la cámara hay roca, se ve su nuca y nada más.
        /// </summary>
        static (float yaw, float pitch) MejorVista(Vector3 cabeza, float yaw)
        {
            const float distancia = 7.8f;
            float mejorLibre = -1f, mejorYaw = yaw + 14f, mejorPitch = 8f;
            // Antes subir por detrás que girar de lado: de lado se ve la roca, por detrás se ve lo que ella mira.
            foreach (float giro in new[] { 14f, -14f, 30f, -30f, 50f, -50f, 70f, -70f })
                foreach (float pitch in new[] { 8f, 18f, 30f, 42f })
                {
                    Vector3 dir = Quaternion.Euler(pitch, yaw + giro, 0f) * Vector3.back;
                    float libre = distancia;
                    foreach (RaycastHit h in Physics.SphereCastAll(cabeza, 0.3f, dir, distancia, ~0, QueryTriggerInteraction.Ignore))
                        if (h.collider.GetComponentInParent<PlayerController>() == null)
                            libre = Mathf.Min(libre, h.distance);
                    if (libre >= distancia - 0.01f)
                        return (yaw + giro, pitch);
                    if (libre > mejorLibre + 0.5f)
                    {
                        mejorLibre = libre;
                        mejorYaw = yaw + giro;
                        mejorPitch = pitch;
                    }
                }
            return (mejorYaw, mejorPitch);
        }

        /// <summary>El suelo donde apoya el banco (el empedrado puede estar más alto que el punto del mapa).</summary>
        float SueloBajoElBanco(Vector3 p)
        {
            float y = float.NegativeInfinity;
            foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * 2f, Vector3.down, 5f, ~0, QueryTriggerInteraction.Ignore))
                if (h.collider.GetComponentInParent<PlayerController>() == null && h.normal.y > 0.8f && h.point.y > p.y - 0.6f && h.point.y < p.y + 1.7f)
                {
                    // El asiento queda unos 0,44 m sobre el suelo: se busca la superficie más alta por debajo de él.
                    bool esAsiento = false;
                    foreach (RaycastHit g in Physics.RaycastAll(h.point + Vector3.down * 0.05f, Vector3.down, 0.7f, ~0, QueryTriggerInteraction.Ignore))
                        if (g.collider.GetComponentInParent<PlayerController>() == null && h.point.y - g.point.y > 0.3f && h.point.y - g.point.y < 0.6f)
                            esAsiento = true;
                    if (!esAsiento)
                        y = Mathf.Max(y, h.point.y);
                }
            return float.IsNegativeInfinity(y) ? p.y : y;
        }

        /// <summary>Dirección larga del asiento, medida con rayos desde fuera hacia el centro.</summary>
        Vector3 EjeDelBanco(Vector3 suelo)
        {
            Vector3 centro = suelo + Vector3.up * 0.38f;
            Vector3 mejor = Vector3.right;
            float largo = -1f;
            for (int a = 0; a < 180; a += 10)
            {
                Vector3 d = Quaternion.Euler(0f, a, 0f) * Vector3.forward;
                float e = 0f;
                foreach (float s in new[] { 1f, -1f })
                    if (Physics.Raycast(centro + d * s * 1.6f, -d * s, out RaycastHit h, 1.6f, ~0, QueryTriggerInteraction.Ignore) && h.collider.GetComponentInParent<PlayerController>() == null)
                        e += 1.6f - h.distance;
                if (e > largo)
                {
                    largo = e;
                    mejor = d;
                }
            }
            return mejor;
        }
    }
}
