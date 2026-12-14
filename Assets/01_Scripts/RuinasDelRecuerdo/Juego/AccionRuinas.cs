using System;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>Interactuable que delega en funciones: para objetos simples (sello, reloj central) sin clase propia.</summary>
    public class AccionRuinas : InteractuableRuinas
    {
        public Func<string> Texto;
        public Func<SesionRuinas, bool> Condicion;
        public Action<SesionRuinas> Accion;
        public override string Indicacion => Texto != null ? Texto() : "";
        public override bool Disponible(SesionRuinas sesion) => isActiveAndEnabled && (Condicion == null || Condicion(sesion));
        public override void Interactuar(SesionRuinas sesion) => Accion?.Invoke(sesion);
    }
}
