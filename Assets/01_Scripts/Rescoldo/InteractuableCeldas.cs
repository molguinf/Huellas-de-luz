using System;
using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    public sealed class InteractuableCeldas : InteractuableRescoldo
    {
        Func<string> indicacion;
        Action accion;
        Func<bool> disponible;
        public void Conectar(Func<string> texto, Action activar, Func<bool> visible)
        {
            indicacion = texto;
            accion = activar;
            disponible = visible;
        }
        public override Vector3 Punto => transform.position;
        public override string Indicacion => indicacion();
        public override bool Disponible(ProgresoRescoldo progreso) =>
            base.Disponible(progreso) && disponible != null && disponible() && progreso.Tiene(ContenidoRescoldo.PieCeldas);
        public override void Interactuar(RescoldoSesion sesion) => accion();
    }
}
