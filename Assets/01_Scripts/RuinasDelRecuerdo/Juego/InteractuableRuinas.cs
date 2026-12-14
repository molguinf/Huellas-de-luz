using System;
using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>
    /// Base de todo lo que se activa con E en Las Ruinas. Se mide desde el «PuntoInteraccion» o «PuntoDialogo» que la
    /// escena ya trae (suelo firme frente al objeto), así la indicación aparece donde el diseño colocó a la protagonista.
    /// </summary>
    public abstract class InteractuableRuinas : MonoBehaviour
    {
        static readonly List<InteractuableRuinas> activos = new List<InteractuableRuinas>();
        public static IReadOnlyList<InteractuableRuinas> Activos => activos;

        [SerializeField] float radio = 2.4f;
        public float Radio { get => radio; set => radio = value; }
        /// <summary>Suelo frente al objeto (de la escena). Si falta, la posición del propio objeto.</summary>
        public Transform PuntoInteraccion { get; set; }
        /// <summary>Lo que se mira para comprobar que nada se interpone.</summary>
        public Transform Objeto { get; set; }

        public virtual Vector3 Punto => PuntoInteraccion != null ? PuntoInteraccion.position : transform.position;
        public virtual Vector3 Centro => (Objeto != null ? Objeto.position : transform.position) + Vector3.up;
        public abstract string Indicacion { get; }
        public virtual bool Disponible(SesionRuinas sesion) => isActiveAndEnabled;
        public abstract void Interactuar(SesionRuinas sesion);

        protected virtual void OnEnable() { if (!activos.Contains(this)) activos.Add(this); }
        protected virtual void OnDisable() => activos.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar() => activos.Clear();
    }
}
