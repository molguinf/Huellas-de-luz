using System;

namespace HuellasDeLuz.Jardines
{
    /// <summary>Interactuable que delega en funciones: para objetos simples (sello, reloj central) sin clase propia.</summary>
    public class AccionJardines : InteractuableJardines
    {
        public Func<string> Texto;
        public Func<SesionJardines, bool> Condicion;
        public Action<SesionJardines> Accion;
        public override string Indicacion => Texto != null ? Texto() : "";
        public override bool Disponible(SesionJardines sesion) => isActiveAndEnabled && (Condicion == null || Condicion(sesion));
        public override void Interactuar(SesionJardines sesion) => Accion?.Invoke(sesion);
    }
}
