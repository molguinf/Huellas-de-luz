using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    public class DialogoRescoldo : InteractuableRescoldo
    {
        [SerializeField] string hablante = "El Guardián";
        [SerializeField, TextArea(2, 5)] string[] lineas =
        { "Te dije que te esperaría arriba. Esto es arriba, aunque no lo parezca." };
        [SerializeField] string descubrimiento = ContenidoRescoldo.Guardian;
        public override string Indicacion => "Hablar con el Guardián";
        public override void Interactuar(RescoldoSesion sesion)
        {
            sesion.Hud.AbrirDialogo(hablante, lineas, () =>
            {
                sesion.Progreso.Activar(descubrimiento);
                sesion.Progreso.Guardar();
            });
        }
    }
}
