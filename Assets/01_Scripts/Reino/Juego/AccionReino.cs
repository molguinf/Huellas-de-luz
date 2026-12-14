using System;

namespace HuellasDeLuz.Reino
{
    /// <summary>Interactuable que delega en funciones: para objetos simples (sello, reloj central) sin clase propia.</summary>
    public class AccionReino : InteractuableReino
    {
        public Func<string> Texto;
        public Func<SesionReino, bool> Condicion;
        public Action<SesionReino> Accion;
        public override string Indicacion => Texto != null ? Texto() : "";
        public override bool Disponible(SesionReino sesion) => isActiveAndEnabled && (Condicion == null || Condicion(sesion));
        public override void Interactuar(SesionReino sesion) => Accion?.Invoke(sesion);
    }
}
