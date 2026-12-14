using System;
using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.Jardines
{
    /// <summary>
    /// Base de todo lo que se activa con E en Las Jardines. Se mide desde el «PuntoInteraccion» o «PuntoDialogo» que la
    /// escena ya trae (suelo firme frente al objeto), así la indicación aparece donde el diseño colocó a la protagonista.
    /// </summary>
    public abstract class InteractuableJardines : MonoBehaviour
    {
        static readonly List<InteractuableJardines> activos = new List<InteractuableJardines>();
        public static IReadOnlyList<InteractuableJardines> Activos => activos;

        [SerializeField] float radio = 2.4f;
        public float Radio { get => radio; set => radio = value; }
        /// <summary>Suelo frente al objeto (de la escena). Si falta, la posición del propio objeto.</summary>
        public Transform PuntoInteraccion { get; set; }
        /// <summary>Lo que se mira para comprobar que nada se interpone.</summary>
        public Transform Objeto { get; set; }

        public virtual Vector3 Punto => PuntoInteraccion != null ? PuntoInteraccion.position : transform.position;
        public virtual Vector3 Centro => (Objeto != null ? Objeto.position : transform.position) + Vector3.up;
        public abstract string Indicacion { get; }
        public virtual bool Disponible(SesionJardines sesion) => isActiveAndEnabled;
        public abstract void Interactuar(SesionJardines sesion);

        protected virtual void OnEnable() { if (!activos.Contains(this)) activos.Add(this); }
        protected virtual void OnDisable() => activos.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar() => activos.Clear();
    }
}
