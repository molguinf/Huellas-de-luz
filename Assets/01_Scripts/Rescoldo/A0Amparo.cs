using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    public class A0Amparo : MonoBehaviour
    {
        [SerializeField] RescoldoSesion sesion;
        [SerializeField] AmparoRescoldo amparo;
        [SerializeField] PuntoSeguroCeniza umbral, pieCeldas;
        [SerializeField] GameObject nucleo;
        [SerializeField] Light farol;
        [SerializeField] AudioClip motivoDeRescoldo;
        CinemachineCamera vista;
        AudioSource sonido;
        AudioClip confirmacion;
        RegresoDeCeniza regreso;
        string ultimoObjetivo;
        int etapaAyuda = -1, pista;
        float tiempoAyuda;

        public Vector3 Umbral => umbral.Posicion;
        public AmparoRescoldo Amparo => amparo;
        public Vector3 Destino => sesion.Progreso.Tiene(ContenidoRescoldo.A0) ? pieCeldas.Posicion :
            sesion.Progreso.Tiene(ContenidoRescoldo.Conversacion) ? Umbral :
            SendaRescoldo.Punto(SendaRescoldo.Proyectar(amparo.transform.position, out _));

        void Start()
        {
            regreso = sesion.Protagonista.GetComponent<RegresoDeCeniza>();
            var objeto = new GameObject("CM A0");
            objeto.transform.SetParent(transform);
            vista = objeto.AddComponent<CinemachineCamera>();
            vista.Priority = -20;
            sonido = gameObject.AddComponent<AudioSource>();
            sonido.playOnAwake = false;
            Luz(sesion.Progreso.Tiene(ContenidoRescoldo.A0));
        }

        void Update()
        {
            if (!sesion.Lista || sesion.Hud.Modal || sesion.EnCinematica || regreso.Recuperando) return;
            var progreso = sesion.Progreso;
            var persona = sesion.Protagonista;
            Vector3 p = persona.transform.position;
            if (!progreso.Tiene(ContenidoRescoldo.AmparoDescubierta) && Vector3.Distance(p, amparo.Punto) < 12f)
                progreso.Activar(ContenidoRescoldo.AmparoDescubierta);

            if (persona.IsGrounded && progreso.Tiene(ContenidoRescoldo.Conversacion))
            {
                float d = SendaRescoldo.Proyectar(p, out float lateral);
                if (!progreso.Tiene(ContenidoRescoldo.A0) && lateral < SendaRescoldo.Ancho * 0.5f &&
                    Mathf.Abs(d - SendaRescoldo.DistanciaUmbral) < 2.3f)
                    StartCoroutine(MostrarCamino());
                else if (progreso.Tiene(ContenidoRescoldo.A0) && !progreso.Tiene(ContenidoRescoldo.PieCeldas) &&
                         Vector3.Distance(p, pieCeldas.Posicion) < 4f)
                {
                    progreso.FijarPuntoSeguro(pieCeldas.Id);
                    progreso.Activar(ContenidoRescoldo.PieCeldas);
                    sesion.Hud.Avisar("Al pie de las Celdas");
                }
            }
            string objetivo = Objetivo();
            if (ultimoObjetivo != objetivo) { ultimoObjetivo = objetivo; sesion.RecordarObjetivo(); }
            int etapa = progreso.Tiene(ContenidoRescoldo.PieCeldas) ? 3 : progreso.Tiene(ContenidoRescoldo.A0) ? 2 :
                progreso.Tiene(ContenidoRescoldo.Conversacion) ? 1 : 0;
            if (etapa != etapaAyuda) { etapaAyuda = etapa; pista = 0; tiempoAyuda = 0f; }
            string[] pistas = ContenidoRescoldo.Pistas(progreso);
            if (pistas == null || pista >= pistas.Length) return;
            tiempoAyuda += Time.deltaTime;
            if (tiempoAyuda < 25f + pista * 15f) return;
            sesion.Hud.Avisar(pistas[pista++]);
            tiempoAyuda = 0f;
        }

        public string Objetivo()
        {
            var progreso = sesion.Progreso;
            if (progreso.Tiene(ContenidoRescoldo.Conversacion) && !progreso.Tiene(ContenidoRescoldo.A0))
            {
                float d = SendaRescoldo.Proyectar(sesion.Protagonista.transform.position, out _);
                return d > SendaRescoldo.DistanciaUmbral + 3f ? "Vuelve al farol del Umbral por la senda barrida." :
                    "Sigue las losas barridas hasta el farol del Umbral.";
            }
            if (!progreso.Tiene(ContenidoRescoldo.Guardian) && !progreso.Tiene(ContenidoRescoldo.AmparoDescubierta))
                return "Acércate al Guardián junto a la salida del Ojo.";
            if (!progreso.Tiene(ContenidoRescoldo.Conversacion) &&
                Vector3.Distance(amparo.Punto, sesion.Protagonista.transform.position) < amparo.Radio)
                return "Habla con Amparo [E].";
            return ContenidoRescoldo.Objetivo(progreso);
        }

        public void EncuadrarConversacion()
        {
            Vector3 p = sesion.Protagonista.transform.position;
            Vector3 eje = amparo.transform.position - p;
            eje.y = 0f;
            Vector3 lado = Vector3.Cross(Vector3.up, eje.normalized);
            Vector3 centro = (p + amparo.transform.position) * 0.5f + Vector3.up * 1.14f;
            Vector3 a = PosicionSegura(centro, centro + lado * 3f + Vector3.up * 0.55f);
            Vector3 b = PosicionSegura(centro, centro - lado * 3f + Vector3.up * 0.55f);
            Vector3 posicion = (a - centro).sqrMagnitude > (b - centro).sqrMagnitude ? a : b;
            if (Vector3.Distance(posicion, centro) > 1.8f) PonerVista(posicion, centro);
        }

        public void TerminarConversacion()
        {
            vista.Priority = -20;
            sesion.Progreso.Activar(ContenidoRescoldo.AmparoDescubierta);
            sesion.Progreso.Activar(ContenidoRescoldo.Conversacion);
        }

        IEnumerator MostrarCamino()
        {
            sesion.EnCinematica = true;
            sesion.AplicarBloqueos();
            var progreso = sesion.Progreso;
            progreso.Activar(ContenidoRescoldo.SendaRecorrida);
            Vector3 eje = SendaRescoldo.Direccion(SendaRescoldo.DistanciaUmbral);
            Vector3 baseVista = Umbral + Vector3.up * 1.5f;
            Vector3 camara = PosicionSegura(baseVista, baseVista - eje * 7f + Vector3.up * 4.5f);
            Vector3 camino = SendaRescoldo.PuntoApoyado(135f, sesion.Protagonista.transform) + Vector3.up * 2.5f;
            Vector3 celdas = pieCeldas.Posicion + Vector3.up * 12f;
            PonerVista(camara, camino);
            StartCoroutine(sesion.Hud.MostrarTitulo("Umbral del Llano", "El camino a las Celdas"));
            Luz(true);
            if (motivoDeRescoldo != null) sonido.PlayOneShot(motivoDeRescoldo);
            yield return new WaitForSeconds(1f);
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                vista.transform.LookAt(Vector3.Lerp(camino, celdas, Mathf.SmoothStep(0f, 1f, t / 3f)));
                yield return null;
            }
            progreso.FijarPuntoSeguro(umbral.Id);
            progreso.Activar(ContenidoRescoldo.A0);
            sesion.Hud.Avisar("Sigue las losas hacia las Celdas.");
            Confirmar();
            vista.Priority = -20;
            sesion.EnCinematica = false;
        }

        Vector3 PosicionSegura(Vector3 centro, Vector3 deseada)
        {
            Vector3 delta = deseada - centro;
            float distancia = delta.magnitude;
            foreach (RaycastHit hit in Physics.SphereCastAll(centro, 0.25f, delta.normalized, distancia, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(amparo.transform) || hit.transform.IsChildOf(sesion.Protagonista.transform)) continue;
                distancia = Mathf.Min(distancia, Mathf.Max(0.1f, hit.distance - 0.2f));
            }
            return centro + delta.normalized * distancia;
        }

        void PonerVista(Vector3 posicion, Vector3 foco)
        {
            vista.transform.SetPositionAndRotation(posicion, Quaternion.LookRotation(foco - posicion));
            vista.Priority = 40;
        }

        void Luz(bool encendida)
        {
            nucleo.SetActive(encendida);
            farol.intensity = encendida ? 2f : 0.35f;
        }

        void Confirmar()
        {
            const int frecuencia = 44100;
            var datos = new float[frecuencia * 2];
            for (int i = 0; i < datos.Length; i++)
            {
                float t = i / (float)frecuencia;
                datos[i] = (Mathf.Sin(t * 2f * Mathf.PI * 392f) + 0.35f * Mathf.Sin(t * 2f * Mathf.PI * 784f)) *
                    Mathf.Min(t * 22f, 1f) * Mathf.Exp(-3.5f * t) * 0.14f;
            }
            confirmacion = AudioClip.Create("Campanilla del Umbral", datos.Length, 1, frecuencia, false);
            confirmacion.SetData(datos, 0);
            sonido.PlayOneShot(confirmacion);
        }

        void OnDestroy()
        {
            if (confirmacion != null) Destroy(confirmacion);
        }
    }
}
