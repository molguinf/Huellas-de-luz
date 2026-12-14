using UnityEngine;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>
    /// Base de los acertijos de Las Ruinas (A0–A5). Cada uno:
    ///  · Preparar(): localiza sus objetos en la escena por su ruta del inventario y les añade su comportamiento;
    ///  · AplicarEstadoGuardado(): deja la escena como estaba al guardar (restaurados, puertas, relojes) sin cinemáticas;
    ///  · Objetivo(), Destino() y Pistas(): lo que muestran el panel de objetivo, la estela de Q y la ayuda progresiva.
    /// La sesión pregunta siempre al primer acertijo no resuelto (AcertijoActual).
    /// </summary>
    public abstract class AcertijoRuinas : MonoBehaviour
    {
        public SesionRuinas Sesion { get; private set; }
        protected ProgresoRuinas Estado => Sesion.Progreso;

        public abstract string Id { get; }
        public abstract string Bandera { get; }
        public bool Completado => Estado.Tiene(Bandera);
        /// <summary>Cambia cuando cambia la etapa del acertijo: reinicia el nivel de la ayuda de Q.</summary>
        public virtual string ClaveAyuda => Id + ":" + Objetivo();

        public void Conectar(SesionRuinas s) => Sesion = s;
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
            if (t == null) Debug.LogError($"Ruinas {Id}: no se encuentra «{ruta}» en {raiz.name}.");
            return t;
        }

        /// <summary>Hace hablable a un personaje de la escena (usa su PuntoDialogo y su CamaraDialogo).</summary>
        protected AccionRuinas Personaje(Transform personaje, string nombre, System.Func<LineaRuinas[]> lineas, System.Action alTerminar)
        {
            var a = personaje.gameObject.AddComponent<AccionRuinas>();
            a.PuntoInteraccion = personaje.Find("PuntoDialogo");
            a.Objeto = personaje;
            a.Radio = 2.6f;
            a.Texto = () => "Hablar con " + nombre;
            Transform camara = personaje.Find("CamaraDialogo");
            a.Accion = s => s.Conversar(camara, lineas(), alTerminar);
            return a;
        }
    }
}
