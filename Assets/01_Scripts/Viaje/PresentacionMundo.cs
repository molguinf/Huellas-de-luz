using System;
using System.Collections;
using System.Collections.Generic;
using HuellasDeLuz.CameraSystem;
using UnityEngine;

namespace HuellasDeLuz.Viaje
{
    /// <summary>
    /// La presentación con la que empieza cada mundo después de la Bahía, la primera vez que se llega:
    ///  1. el nombre del mundo con la estética de textos de la Bahía (el título del propio HUD, vestido por InterfazMundo);
    ///  2. la cámara recorre despacio el paisaje (planos del propio mundo, comprobados contra paredes);
    ///  3. aparece el Guardián, el mismo de la Bahía y El Rescoldo (Alma_Guardian con el material de las almas de la
    ///     Bahía y su mismo movimiento), junto a la protagonista;
    ///  4. dice una sola frase, breve, sobre el mundo que empieza;
    ///  5. se aparta en un destello y el control vuelve.
    /// Cada mundo aporta su título, sus planos, su frase y cómo abrir un diálogo con su HUD; esto pone el orden y los tiempos.
    /// </summary>
    public class PresentacionMundo : MonoBehaviour
    {
        public const string RecursoGuardian = "Huellas/Guardian/Guardian";

        /// <summary>Hay una presentación en marcha (las pruebas automáticas la esperan).</summary>
        public static bool EnCurso { get; private set; }
        public static int Presentaciones { get; private set; }
        /// <summary>El Guardián de la última presentación (para las pruebas).</summary>
        public static GameObject UltimoGuardian { get; private set; }

        public sealed class Datos
        {
            public Mundo Mundo;
            public string Capitulo;
            public EncuadreCinematico Encuadre;
            public Transform Protagonista;
            /// <summary>Planos del paisaje: (desde, hacia) de la cámara y lo que mira. Se recorren en orden.</summary>
            public List<(Vector3 camara, Vector3 mira)> Paisaje = new List<(Vector3, Vector3)>();
            public float SegundosPaisaje = 8f;
            public string Frase;
            public Func<string, string, IEnumerator> Titulo;
            /// <summary>Abre el diálogo del Guardián con el HUD del mundo; llama a la acción al cerrarlo.</summary>
            public Func<string, Action, bool> Decir;
            public Action<bool> Bloquear;
        }

        /// <summary>
        /// Dos planos de paisaje a partir de donde aparece la protagonista: uno alto y abierto por detrás de ella mirando
        /// hacia donde va el camino, y otro de costado, más lejos, que gira despacio hacia el horizonte.
        /// </summary>
        public static List<(Vector3 camara, Vector3 mira)> PlanosDesde(Transform protagonista, float alto = 7f, float lejos = 60f)
        {
            Vector3 p = protagonista.position, f = protagonista.forward;
            f.y = 0f; f = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward;
            Vector3 r = Vector3.Cross(Vector3.up, f);
            return new List<(Vector3, Vector3)>
            {
                (p - f * 9f + r * 4f + Vector3.up * alto, p + f * lejos + Vector3.up * (alto * 0.5f)),
                (p + f * 3f - r * 9f + Vector3.up * (alto + 3f), p + f * (lejos * 1.4f) + r * 10f + Vector3.up * alto),
            };
        }

        public static void Empezar(MonoBehaviour anfitrion, Datos d)
        {
            if (anfitrion == null || d == null) return;
            anfitrion.StartCoroutine(Ejecutar(anfitrion, d));
        }

        static IEnumerator Ejecutar(MonoBehaviour anfitrion, Datos d)
        {
            EnCurso = true;
            Presentaciones++;
            d.Bloquear?.Invoke(true);
            // Si se llega desde el mundo anterior, la luz del paso se abre ahora sobre el paisaje.
            ViajeEntreMundos.ConsumirLlegada(d.Mundo.Escena);

            // 1 · Nombre del mundo y 2 · paisaje, a la vez: el título se lee mientras la cámara se mueve.
            if (d.Titulo != null) anfitrion.StartCoroutine(d.Titulo(d.Mundo.Nombre, d.Capitulo));
            if (d.Encuadre != null && d.Paisaje.Count > 0)
            {
                d.Encuadre.Campo(46f);
                float porPlano = d.SegundosPaisaje / d.Paisaje.Count;
                foreach (var plano in d.Paisaje)
                {
                    Vector3 lado = plano.camara - plano.mira;
                    var ruta = new List<Vector3> { plano.mira, plano.mira + Vector3.Cross(Vector3.up, lado.normalized) * Mathf.Min(6f, lado.magnitude * 0.08f) };
                    d.Encuadre.Seguir(ruta, porPlano, new Vector2(lado.x, lado.z).magnitude, lado, lado.y);
                    yield return new WaitForSeconds(porPlano);
                }
            }
            else yield return new WaitForSeconds(4f);

            // 3 · El Guardián aparece a un lado de la protagonista, mirándola.
            GameObject guardian = Aparecer(d.Protagonista);
            UltimoGuardian = guardian;
            // Se mide a su tamaño real antes de que empiece a crecer: el encuadre lo abarca entero.
            Bounds cuerpo = guardian != null ? CameraSystem.EncuadreCinematico.Limites(guardian.transform) : default;
            Audio.AudioDirector.Sfx("pista", 0.6f);
            if (guardian != null)
            {
                guardian.transform.localScale = Vector3.one * 0.2f;
                anfitrion.StartCoroutine(Escala(guardian.transform, 0.2f, 1f, 1.1f));
            }
            if (d.Encuadre != null)
            {
                d.Encuadre.Campo(50f);
                // Encuadre de conversación a su tamaño final: los dos, desde detrás de la protagonista.
                if (guardian != null)
                {
                    d.Encuadre.DosPersonajes(cuerpo, d.Protagonista.position, d.Protagonista.position - d.Protagonista.forward * 4f + Vector3.up * 1.6f);
                }
            }
            yield return new WaitForSeconds(1.7f);

            // 4 · Una frase breve.
            bool cerrado = false;
            if (d.Decir == null || string.IsNullOrEmpty(d.Frase) || !d.Decir(d.Frase, () => cerrado = true)) cerrado = true;
            float limite = Time.time + 60f;
            while (!cerrado && Time.time < limite) yield return null;

            // 5 · Se aparta en un destello y el control vuelve.
            if (guardian != null)
            {
                yield return Escala(guardian.transform, 1f, 0.05f, 0.9f, true);
                Destroy(guardian);
            }
            if (d.Encuadre != null) { d.Encuadre.Soltar(); d.Encuadre.Campo(50f); }
            d.Bloquear?.Invoke(false);
            EnCurso = false;
        }

        /// <summary>El Guardián de la Bahía, en el suelo a 2,8 m de la protagonista, un poco a su izquierda.</summary>
        public static GameObject Aparecer(Transform protagonista)
        {
            var prefab = Resources.Load<GameObject>(RecursoGuardian);
            if (prefab == null || protagonista == null)
            {
                Debug.LogWarning("Presentación: falta el Guardián en Resources/" + RecursoGuardian + " (Tools ▸ Huellas ▸ Preparar viaje entre mundos).");
                return null;
            }
            Vector3 frente = protagonista.forward; frente.y = 0f;
            if (frente.sqrMagnitude < 0.01f) frente = Vector3.forward;
            frente.Normalize();
            Vector3 izquierda = Vector3.Cross(frente, Vector3.up);
            Vector3 sitio = protagonista.position;
            // Prueba unos cuantos sitios cercanos hasta encontrar suelo libre.
            foreach (Vector3 v in new[] { frente * 2.6f + izquierda * 1.2f, frente * 2.6f - izquierda * 1.2f, frente * 3.2f, izquierda * 2.6f, -izquierda * 2.6f, -frente * 2.6f })
            {
                Vector3 p = protagonista.position + v + Vector3.up * 2f;
                if (Physics.Raycast(p, Vector3.down, out RaycastHit h, 5f, ~((1 << 2) | (1 << 31)), QueryTriggerInteraction.Ignore)
                    && Mathf.Abs(h.point.y - protagonista.position.y) < 1.2f
                    && !Physics.CheckCapsule(h.point + Vector3.up * 0.5f, h.point + Vector3.up * 1.6f, 0.4f, ~((1 << 2) | (1 << 31)), QueryTriggerInteraction.Ignore))
                {
                    sitio = h.point;
                    break;
                }
            }
            Vector3 mira = protagonista.position - sitio; mira.y = 0f;
            GameObject g = Instantiate(prefab, sitio, Quaternion.LookRotation(mira.sqrMagnitude > 0.01f ? mira : -frente));
            g.name = "Guardian_Presentacion";
            var luz = new GameObject("Luz").AddComponent<Light>();
            luz.transform.SetParent(g.transform, false);
            luz.transform.localPosition = new Vector3(0f, 1.6f, 0.4f);
            luz.type = LightType.Point;
            luz.color = new Color(1f, 0.86f, 0.62f);
            luz.range = 5f;
            luz.intensity = 1.4f;
            luz.shadows = LightShadows.None;
            return g;
        }

        static IEnumerator Escala(Transform t, float desde, float hasta, float segundos, bool subir = false)
        {
            Vector3 base0 = t.position;
            for (float k = 0f; k < 1f; k += Time.deltaTime / segundos)
            {
                if (t == null) yield break;
                float s = Mathf.SmoothStep(desde, hasta, k);
                t.localScale = Vector3.one * Mathf.Max(0.01f, s);
                if (subir) t.position = base0 + Vector3.up * k * k * 1.4f;
                yield return null;
            }
            if (t != null) t.localScale = Vector3.one * Mathf.Max(0.01f, hasta);
        }
    }
}
