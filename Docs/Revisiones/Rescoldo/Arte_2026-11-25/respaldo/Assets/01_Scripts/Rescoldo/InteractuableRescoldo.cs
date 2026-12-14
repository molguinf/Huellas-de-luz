using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    public abstract class InteractuableRescoldo : MonoBehaviour
    {
        static readonly List<InteractuableRescoldo> activos = new List<InteractuableRescoldo>();
        public static IReadOnlyList<InteractuableRescoldo> Activos => activos;
        [SerializeField] float radio = 2.8f;
        public float Radio => radio;
        public virtual Vector3 Punto => transform.position + Vector3.up;
        public abstract string Indicacion { get; }
        public virtual bool Disponible(ProgresoRescoldo progreso) => isActiveAndEnabled;
        public abstract void Interactuar(RescoldoSesion sesion);
        protected virtual void OnEnable() { if (!activos.Contains(this)) activos.Add(this); }
        protected virtual void OnDisable() => activos.Remove(this);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reiniciar() => activos.Clear();
    }
}
