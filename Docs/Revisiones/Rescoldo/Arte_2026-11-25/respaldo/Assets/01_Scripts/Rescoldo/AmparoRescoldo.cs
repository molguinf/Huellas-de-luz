using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    /// <summary>
    /// A0 — Amparo, la anciana que barre la senda (diseño §6 y §7 A0). Enseña a leer el suelo: lo barrido es firme y
    /// la ceniza que sube en remolinos con grietas rojas esconde costra. Responde si la protagonista ya se hundió en una.
    /// De pasada deja la pista obligatoria del Guardián (§2, D-27). Hablar con ella completa A0.
    /// La crea CostrasRescoldo en su sitio del mapa; su figura es la del modelo de almas.
    /// </summary>
    public class AmparoRescoldo : InteractuableRescoldo
    {
        static readonly string[] Ensenanza =
        {
            "La ceniza parece suelo, pero no lo es en todas partes. Debajo duerme la brasa, y la costra que la tapa es fina.",
            "Donde la ceniza se levanta sola en remolinos y asoma una grieta roja, no pongas el pie.",
            "Hubo uno que llegó antes que todos. No subió. Dijo que alguien tenía que alumbrar.",
            "Yo barro para el que llega. La senda sigue hasta las Celdas. Ve por lo barrido, despacio."
        };

        public override Vector3 Punto => transform.position + Vector3.up * 1.1f;
        public override string Indicacion => "Hablar con Amparo";
        public override bool Disponible(ProgresoRescoldo progreso) => isActiveAndEnabled && progreso.Tiene(ContenidoRescoldo.Guardian);

        public override void Interactuar(RescoldoSesion sesion)
        {
            ProgresoRescoldo progreso = sesion.Progreso;
            string[] lineas;
            if (progreso.Tiene(ContenidoRescoldo.A0))
                lineas = progreso.Tiene(ContenidoRescoldo.CostraRota)
                    ? new[] { "Lo barrido no se hunde. Lo demás, ya lo sabes." }
                    : new[] { "Por lo barrido, hija. Siempre por lo barrido." };
            else
            {
                string primera = progreso.Tiene(ContenidoRescoldo.CostraRota)
                    ? "Ya te mordió la ceniza, ¿eh? Aquí nadie cae lejos. Se cae, y se vuelve a lo barrido."
                    : "Por lo barrido, hija. Siempre por lo barrido.";
                lineas = new string[Ensenanza.Length + 1];
                lineas[0] = primera;
                Ensenanza.CopyTo(lineas, 1);
            }
            sesion.Hud.AbrirDialogo("Amparo", lineas, () =>
            {
                if (!progreso.Tiene(ContenidoRescoldo.A0))
                {
                    progreso.Activar(ContenidoRescoldo.A0);
                    progreso.Guardar();
                }
            });
        }
    }
}
