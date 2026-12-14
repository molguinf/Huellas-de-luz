using System.Collections.Generic;
using HuellasDeLuz.Bahia;
using Unity.Cinemachine;
using UnityEngine;

namespace HuellasDeLuz.CameraSystem
{
    /// <summary>
    /// Encuadres breves de los mundos que siguen a la Bahía (recuerdos, conversaciones, acontecimientos de los acertijos).
    /// Es una cámara de Cinemachine más con prioridad alta mientras dura: la cámara de juego no se toca y el cerebro de la
    /// escena hace la mezcla suave de ida y de vuelta.
    ///
    /// Lo que añade a un punto de cámara fijo:
    ///  · comprueba con <see cref="EncuadreSeguro"/> (el mismo criterio de la Bahía, sin modificarlo) que la cámara no
    ///    está dentro de una pared y que desde ahí se ve lo que hay que ver; si no, busca alrededor del sujeto empezando
    ///    por la dirección pedida;
    ///  · <see cref="Enfocar(Bounds, Vector3, float)"/> calcula la distancia a partir del tamaño del sujeto y del campo de
    ///    visión: ni lo corta por acercarse demasiado ni lo pierde en el paisaje;
    ///  · mientras dura, la cámara se acerca muy despacio (un leve travelling) para que el plano respire;
    ///  · <see cref="Seguir"/> recorre una serie de puntos (el agua que avanza por un canal, por ejemplo) con la misma
    ///    comprobación en cada tramo.
    /// </summary>
    public class EncuadreCinematico : MonoBehaviour
    {
        const float DistanciaMinima = 2.2f, DistanciaMaxima = 60f;

        CinemachineCamera cam;
        Vector3 desde, hacia, mira, miraHacia;
        float inicio, duracionDeriva;
        bool siguiendo;
        readonly List<Vector3> ruta = new List<Vector3>(), rutaMira = new List<Vector3>();
        float rutaSegundos;

        public bool Activo { get; private set; }
        /// <summary>Dónde quedó la cámara en el último encuadre (para pruebas e informes).</summary>
        public Vector3 UltimaPosicion { get; private set; }
        public Vector3 UltimaMira { get; private set; }
        /// <summary>Verdadero si el punto pedido no servía y hubo que buscar otro.</summary>
        public bool UltimoCorregido { get; private set; }

        protected virtual void Awake()
        {
            var go = new GameObject("CM Encuadre " + GetType().Name.Replace("Encuadre", ""));
            go.transform.SetParent(transform, false);
            cam = go.AddComponent<CinemachineCamera>();
            LensSettings lens = cam.Lens;
            lens.FieldOfView = 50f;
            lens.NearClipPlane = 0.15f;
            lens.FarClipPlane = 6000f;
            cam.Lens = lens;
            cam.Priority = -100;
        }

        float Fov => cam != null ? cam.Lens.FieldOfView : 50f;

        /// <summary>Campo de visión del encuadre (teleobjetivo para lo lejano, abierto para el paisaje).</summary>
        public void Campo(float fov)
        {
            LensSettings lens = cam.Lens;
            lens.FieldOfView = fov;
            cam.Lens = lens;
        }

        // ---------------------------------------------------------------- API de siempre (puntos de cámara de la escena)

        /// <summary>Un punto de cámara de la escena: se respeta si sirve; si no, se busca otro mirando a lo mismo.</summary>
        public void Mostrar(Transform punto)
        {
            if (punto == null) return;
            Mostrar(punto.position, punto.rotation);
        }

        public void Mostrar(Vector3 posicion, Quaternion rotacion)
        {
            // Lo que mira el punto: lo primero que encuentra delante (como mucho a 14 m).
            Vector3 dir = rotacion * Vector3.forward;
            float d = 14f;
            if (Physics.SphereCast(posicion, 0.2f, dir, out RaycastHit h, 40f, ~((1 << 2) | (1 << 31)), QueryTriggerInteraction.Ignore))
                d = Mathf.Clamp(h.distance + 0.3f, 1.5f, 40f);
            Mostrar(posicion, posicion + dir * d);
        }

        public void Mostrar(Vector3 posicion, Vector3 objetivo)
        {
            float d = Vector3.Distance(posicion, objetivo);
            Vector3 p = posicion;
            UltimoCorregido = false;
            if (d < DistanciaMinima || d > DistanciaMaxima || !EncuadreSeguro.Libre(posicion, new[] { objetivo }))
            {
                Vector3 v = posicion - objetivo;
                float alto = Mathf.Clamp(v.y, 0.4f, 12f);
                v.y = 0f;
                p = BuscarHueco(objetivo, v, Mathf.Clamp(v.magnitude, DistanciaMinima + 0.6f, DistanciaMaxima), alto, new[] { objetivo });
                UltimoCorregido = true;
            }
            Colocar(p, objetivo, 0.05f);
        }

        // ---------------------------------------------------------------- encuadre por sujeto

        /// <summary>
        /// Encuadra un sujeto entero (sus límites) desde la dirección sugerida (de dónde viene la cámara hacia el sujeto,
        /// por ejemplo un punto de cámara de la escena). <paramref name="aire"/> &gt; 1 deja espacio alrededor para el contexto.
        /// </summary>
        public void Enfocar(Bounds sujeto, Vector3 desdeSugerido, float aire = 1.6f, float alturaSobreCentro = -1f, bool conTexto = false, Vector3[] verTambien = null)
        {
            Vector3 c = sujeto.center;
            float radio = Mathf.Max(0.35f, sujeto.extents.magnitude);
            float semi = Mathf.Deg2Rad * Fov * 0.5f;
            float d = Mathf.Clamp(radio * aire / Mathf.Sin(semi), DistanciaMinima + 0.4f, DistanciaMaxima);
            Vector3 dir = desdeSugerido - c;
            if (alturaSobreCentro < 0f) alturaSobreCentro = Mathf.Clamp(dir.y, d * 0.12f, d * 0.45f);
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.back;
            dir.Normalize();
            Vector3 p = c + dir * Mathf.Sqrt(Mathf.Max(0.1f, d * d - alturaSobreCentro * alturaSobreCentro)) + Vector3.up * alturaSobreCentro;
            var lista = new List<Vector3> { c, c + Vector3.up * sujeto.extents.y * 0.8f };
            if (verTambien != null) lista.AddRange(verTambien);
            Vector3[] ver = lista.ToArray();
            UltimoCorregido = false;
            if (!EncuadreSeguro.Libre(p, ver))
            {
                p = BuscarHueco(c, dir, Mathf.Sqrt(Mathf.Max(0.1f, d * d - alturaSobreCentro * alturaSobreCentro)), alturaSobreCentro, ver);
                UltimoCorregido = true;
            }
            // Con un cuadro de texto abajo, el sujeto sube al tercio superior: se mira un poco por debajo de él.
            Vector3 mirar = c;
            if (conTexto)
                mirar -= Vector3.up * Vector3.Distance(p, c) * Mathf.Tan(Mathf.Deg2Rad * Fov * 0.5f) * 0.26f;
            Colocar(p, mirar, 0.07f);
        }

        /// <summary>
        /// Dónde poner la cámara cuando el sitio ideal está ocupado. A diferencia de la búsqueda de la Bahía (que acaba
        /// subiendo la cámara por encima de todo), sirve también dentro de una casa: desde el sujeto se lanza un rayo
        /// grueso en cada dirección y la cámara se queda en el hueco libre más largo, prefiriendo la dirección pedida.
        /// </summary>
        public static Vector3 BuscarHueco(Vector3 c, Vector3 preferida, float horizontal, float altura, Vector3[] ver)
        {
            const int mascara = ~((1 << 2) | (1 << 31));
            preferida.y = 0f;
            if (preferida.sqrMagnitude < 0.01f) preferida = Vector3.back;
            preferida.Normalize();
            float ideal = Mathf.Sqrt(horizontal * horizontal + altura * altura);
            Vector3 mejor = Vector3.zero;
            float puntos = float.MinValue;
            foreach (float alto in new[] { altura, altura * 0.5f, altura + 1.5f, Mathf.Max(0.3f, altura - 1f) })
                for (int k = 0; k < 36; k++)
                {
                    float giro = (k % 2 == 0 ? 1f : -1f) * ((k + 1) / 2) * 10f;
                    Vector3 v = Quaternion.Euler(0f, giro, 0f) * preferida * horizontal + Vector3.up * alto;
                    float largo = v.magnitude;
                    Vector3 dir = v / largo;
                    float libre = Physics.SphereCast(c, 0.4f, dir, out RaycastHit h, largo, mascara, QueryTriggerInteraction.Ignore)
                        ? h.distance - 0.15f : largo;
                    if (libre < 1.3f) continue;
                    Vector3 p = c + dir * libre;
                    if (!EncuadreSeguro.Libre(p, ver)) continue;
                    // Cerca del ideal, de frente a lo pedido y sin cambiar mucho la altura.
                    float s = Mathf.Min(libre, ideal) / ideal * 1.6f + Mathf.Cos(giro * Mathf.Deg2Rad) * 0.5f - Mathf.Abs(alto - altura) * 0.05f;
                    if (s > puntos) { puntos = s; mejor = p; }
                }
            return puntos > float.MinValue ? mejor : EncuadreSeguro.Buscar(c, preferida, horizontal, altura, ver);
        }

        /// <summary>Encuadra un objeto de la escena con todo lo que tiene dentro (y lo que se pase en <paramref name="extra"/>).</summary>
        public void Enfocar(Transform sujeto, Vector3 desdeSugerido, float aire = 1.6f, params Renderer[] extra)
        {
            Bounds b = Limites(sujeto, extra);
            Enfocar(b, desdeSugerido, aire);
        }

        /// <summary>
        /// Conversación: el personaje (y quien le habla, si cabe) en el tercio superior, desde el lado del punto de cámara
        /// de la escena, a una distancia de plano medio.
        /// </summary>
        public void Conversacion(Transform personaje, Vector3 protagonista, Vector3 desdeSugerido)
        {
            Bounds b = Limites(personaje);
            // Solo el cuerpo: sin halos ni partículas lejanas que inflen los límites.
            if (b.extents.magnitude > 3f) b = new Bounds(personaje.position + Vector3.up * 1.1f, new Vector3(1f, 2.2f, 1f));
            if (Vector3.Distance(personaje.position, protagonista) < 4f)
                DosPersonajes(b, protagonista, desdeSugerido);
            else
                Enfocar(b, desdeSugerido, 1.15f, -1f, true, new[] { b.center + Vector3.up * b.extents.y * 0.6f });
        }

        /// <summary>
        /// Plano de dos: por encima del hombro de la protagonista, de tres cuartos hacia quien le habla, para que se le
        /// vea la cara. Se comprueba que se vean los dos (pecho y cabeza de cada uno), no solo el punto medio.
        /// </summary>
        public void DosPersonajes(Bounds otro, Vector3 protagonista, Vector3 desdeSugerido)
        {
            Vector3 ella = protagonista + Vector3.up * 1.2f;
            Bounds ambos = otro;
            ambos.Encapsulate(protagonista);
            ambos.Encapsulate(protagonista + Vector3.up * 1.6f);
            Vector3 eje = otro.center - ella; eje.y = 0f;
            if (eje.sqrMagnitude < 0.01f) eje = Vector3.forward;
            eje.Normalize();
            Vector3 lado = Vector3.Cross(Vector3.up, eje);
            Vector3 hacia = desdeSugerido - ambos.center; hacia.y = 0f;
            if (Vector3.Dot(lado, hacia) < 0f) lado = -lado;   // del lado de la escena que ya pedía el punto de cámara
            Vector3 desde = ambos.center + (lado * 0.8f - eje * 0.6f) * 6f + Vector3.up * 1.2f;
            var ver = new[] { ella, protagonista + Vector3.up * 1.5f, otro.center, otro.center + Vector3.up * otro.extents.y * 0.6f };
            Enfocar(ambos, desde, 1.12f, -1f, true, ver);
        }

        public static Bounds Limites(Transform sujeto, params Renderer[] extra)
        {
            var b = new Bounds(sujeto != null ? sujeto.position : Vector3.zero, Vector3.one * 0.6f);
            bool primero = true;
            if (sujeto != null)
                foreach (Renderer r in sujeto.GetComponentsInChildren<Renderer>())
                {
                    if (r is ParticleSystemRenderer || !r.enabled) continue;
                    // Piezas que se van lejos del sujeto (velos de luz, suelos, halos enormes) no cuentan como parte de él.
                    if (Vector3.Distance(r.bounds.center, sujeto.position) > 12f) continue;
                    if (primero) { b = r.bounds; primero = false; }
                    else b.Encapsulate(r.bounds);
                }
            if (extra != null)
                foreach (Renderer r in extra)
                    if (r != null) { if (primero) { b = r.bounds; primero = false; } else b.Encapsulate(r.bounds); }
            return b;
        }

        // ---------------------------------------------------------------- recorrido

        /// <summary>
        /// Plano que acompaña algo que avanza (el agua por un canal): la mira recorre <paramref name="puntos"/> en
        /// <paramref name="segundos"/>, la cámara va a un lado, a <paramref name="distancia"/>, comprobando cada tramo.
        /// </summary>
        public void Seguir(IList<Vector3> puntos, float segundos, float distancia, Vector3 lado, float altura)
        {
            if (puntos == null || puntos.Count == 0) return;
            ruta.Clear(); rutaMira.Clear();
            lado.y = 0f;
            if (lado.sqrMagnitude < 0.01f) lado = Vector3.right;
            lado.Normalize();
            Vector3 anterior = Vector3.zero;
            for (int i = 0; i < puntos.Count; i++)
            {
                Vector3 m = puntos[i];
                Vector3 p = m + lado * distancia + Vector3.up * altura;
                if (!EncuadreSeguro.Libre(p, new[] { m }))
                    p = EncuadreSeguro.Buscar(m, lado, distancia, altura, m);
                // Sin saltos bruscos entre tramos: como mucho, lo que avanza la mira.
                if (i > 0)
                {
                    float paso = Vector3.Distance(puntos[i], puntos[i - 1]) * 1.4f + 1f;
                    if (Vector3.Distance(p, anterior) > paso) p = anterior + (p - anterior).normalized * paso;
                }
                anterior = p;
                ruta.Add(p);
                rutaMira.Add(m);
            }
            rutaSegundos = Mathf.Max(0.5f, segundos);
            siguiendo = true;
            inicio = Time.time;
            cam.transform.SetPositionAndRotation(ruta[0], Quaternion.LookRotation(rutaMira[0] - ruta[0]));
            UltimaPosicion = ruta[0];
            UltimaMira = rutaMira[0];
            if (!Activo) Mezcla(EntradaSegundos);
            cam.Priority = 100;
            Activo = true;
        }

        // ---------------------------------------------------------------- cierre

        /// <summary>Segundos de la mezcla al entrar en un plano y al devolver la cámara al jugador (vuelve antes de lo que entra).</summary>
        public float EntradaSegundos = 1.6f, SalidaSegundos = 1.0f;

        /// <summary>Fija la mezcla por defecto del cerebro para el próximo cambio de cámara (suave al empezar y al acabar).</summary>
        static void Mezcla(float segundos)
        {
            CinemachineBrain brain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
            if (brain == null) return;
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, segundos);
        }

        public void Soltar()
        {
            if (Activo) Mezcla(SalidaSegundos);
            cam.Priority = -100;
            Activo = false;
            siguiendo = false;
        }

        void Colocar(Vector3 p, Vector3 objetivo, float acercamiento)
        {
            siguiendo = false;
            desde = p;
            mira = objetivo;
            // El travelling se acerca un poco al sujeto sin entrar nunca en la distancia mínima, y solo si el camino está libre.
            float d = Vector3.Distance(p, objetivo);
            hacia = Vector3.MoveTowards(p, objetivo, Mathf.Min(d * acercamiento, Mathf.Max(0f, d - DistanciaMinima)));
            if (!EncuadreSeguro.Libre(hacia, new[] { objetivo })) hacia = p;
            miraHacia = objetivo;
            inicio = Time.time;
            duracionDeriva = 7f;
            cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation((objetivo - p).sqrMagnitude > 0.001f ? objetivo - p : Vector3.forward));
            UltimaPosicion = p;
            UltimaMira = objetivo;
            if (!Activo) Mezcla(EntradaSegundos);
            cam.Priority = 100;
            Activo = true;
        }

        void LateUpdate()
        {
            if (!Activo) return;
            if (siguiendo)
            {
                float u = Mathf.Clamp01((Time.time - inicio) / rutaSegundos) * (ruta.Count - 1);
                int i = Mathf.Min(Mathf.FloorToInt(u), ruta.Count - 2);
                if (ruta.Count == 1) i = 0;
                float f = ruta.Count == 1 ? 0f : Mathf.SmoothStep(0f, 1f, u - i);
                Vector3 p = ruta.Count == 1 ? ruta[0] : Vector3.Lerp(ruta[i], ruta[i + 1], f);
                Vector3 m = ruta.Count == 1 ? rutaMira[0] : Vector3.Lerp(rutaMira[i], rutaMira[i + 1], f);
                // Suaviza un poco más que la interpolación por tramos.
                Vector3 actual = cam.transform.position;
                p = Vector3.Lerp(actual, p, 1f - Mathf.Exp(-Time.deltaTime * 3f));
                Quaternion q = Quaternion.LookRotation((m - p).sqrMagnitude > 0.001f ? m - p : cam.transform.forward);
                cam.transform.SetPositionAndRotation(p, Quaternion.Slerp(cam.transform.rotation, q, 1f - Mathf.Exp(-Time.deltaTime * 4f)));
                return;
            }
            float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.time - inicio) / duracionDeriva));
            Vector3 pos = Vector3.Lerp(desde, hacia, k);
            Vector3 obj = Vector3.Lerp(mira, miraHacia, k);
            cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation((obj - pos).sqrMagnitude > 0.001f ? obj - pos : Vector3.forward));
        }
    }
}
