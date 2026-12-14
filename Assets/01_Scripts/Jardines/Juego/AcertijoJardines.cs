using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.Jardines
{
    /// <summary>
    /// Base de los acertijos de Los Jardines (A0–A2). Cada uno:
    ///  · Preparar(): localiza sus objetos en la escena por su ruta del inventario y les añade su comportamiento;
    ///  · AplicarEstadoGuardado(): deja la escena como estaba al guardar (brotes, agua, árbol) sin cinemáticas;
    ///  · Objetivo(), Destino() y Pistas(): lo que muestran el panel de objetivo, la estela de Q y la ayuda progresiva.
    /// La sesión pregunta siempre al primer acertijo no resuelto (AcertijoActual).
    /// </summary>
    public abstract class AcertijoJardines : MonoBehaviour
    {
        public SesionJardines Sesion { get; private set; }
        protected ProgresoJardines Estado => Sesion.Progreso;

        public abstract string Id { get; }
        public abstract string Bandera { get; }
        public bool Completado => Estado.Tiene(Bandera);
        /// <summary>Cambia cuando cambia la etapa del acertijo: reinicia el nivel de la ayuda de Q.</summary>
        public virtual string ClaveAyuda => Id + ":" + Objetivo();

        public void Conectar(SesionJardines s) => Sesion = s;
        public abstract void Preparar();
        public abstract void AplicarEstadoGuardado();
        public abstract string Objetivo();
        public abstract Vector3? Destino();
        public abstract string[] Pistas();

        protected Vector3 Pos => Sesion.Protagonista.transform.position;

        protected static float DistanciaPlana(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        protected Transform Buscar(Transform raiz, string ruta)
        {
            Transform t = raiz.Find(ruta);
            if (t == null) Debug.LogError($"Jardines {Id}: no se encuentra «{ruta}» en {raiz.name}.");
            return t;
        }

        /// <summary>Hace hablable a un personaje de la escena (usa su PuntoDialogo y su CamaraDialogo).</summary>
        protected AccionJardines Personaje(Transform personaje, string nombre, Func<LineaJardines[]> lineas, Action alTerminar)
        {
            var a = personaje.gameObject.AddComponent<AccionJardines>();
            a.PuntoInteraccion = personaje.Find("PuntoDialogo");
            a.Objeto = personaje;
            a.Radio = 2.6f;
            a.Texto = () => "Hablar con " + nombre;
            Transform camara = personaje.Find("CamaraDialogo");
            a.Accion = s => s.Conversar(camara, lineas(), alTerminar);
            return a;
        }

        // ---------------------------------------------------------------- utilidades de escena y animación

        /// <summary>Busca un descendiente por nombre a cualquier profundidad.</summary>
        protected Transform Hondo(Transform raiz, string nombre, bool obligatorio = true)
        {
            Transform t = BuscarHondo(raiz, nombre);
            if (t == null && obligatorio) Debug.LogError($"Jardines {Id}: no se encuentra «{nombre}» bajo {raiz.name}.");
            return t;
        }

        static Transform BuscarHondo(Transform t, string nombre)
        {
            if (t.name == nombre) return t;
            foreach (Transform h in t)
            {
                Transform r = BuscarHondo(h, nombre);
                if (r != null) return r;
            }
            return null;
        }

        /// <summary>
        /// Copias propias de los materiales de un objeto (y sus hijos) que tienen la propiedad indicada: cada acertijo anima
        /// las suyas sin tocar las plantillas compartidas del proyecto.
        /// </summary>
        protected static List<Material> Propios(Transform t, string propiedad)
        {
            var lista = new List<Material>();
            if (t == null) return lista;
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                Material[] ms = r.materials;
                foreach (Material m in ms) if (m != null && m.HasProperty(propiedad)) lista.Add(m);
            }
            return lista;
        }

        protected static void Fijar(List<Material> ms, string propiedad, float valor)
        {
            if (ms == null) return;
            foreach (Material m in ms) if (m != null) m.SetFloat(propiedad, valor);
        }

        /// <summary>Animación suave de 0 a 1 durante «segundos» (con salida y entrada lentas).</summary>
        protected static IEnumerator Animar(float segundos, Action<float> paso)
        {
            for (float t = 0f; t < segundos; t += Time.deltaTime)
            {
                paso(Mathf.SmoothStep(0f, 1f, t / segundos));
                yield return null;
            }
            paso(1f);
        }

        protected static IEnumerator Esperar(float segundos)
        {
            for (float t = 0f; t < segundos; t += Time.deltaTime) yield return null;
        }

        /// <summary>Encuadre con un punto de cámara de la escena (si existe) durante una corrutina.</summary>
        protected void Encuadrar(Transform camara)
        {
            if (camara != null) Sesion.Encuadre.Mostrar(camara);
        }

        protected static void Encender(Light l, float intensidad) { if (l != null) { l.enabled = intensidad > 0.001f; l.intensity = intensidad; } }

        protected static void FijarEscala(Transform t, float k) { if (t != null) t.localScale = Vector3.one * Mathf.Max(0.0001f, k); }
    }
}