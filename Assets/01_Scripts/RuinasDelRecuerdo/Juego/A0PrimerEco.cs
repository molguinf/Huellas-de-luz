using System.Collections;
using UnityEngine;
using C = HuellasDeLuz.Ruinas.ContenidoRuinas;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>
    /// A0 · El primer eco (Atrio del Silencio, Iriel). Documento maestro §06:
    /// hablar con Iriel → tocar A0_ANCLA (símbolo del círculo) → la arcada recordada (A0_ARCADA_Eco) cubre la grieta →
    /// cruzar su umbral de 6 m hasta A0_PlataformaFinal → se registra A0, la arcada queda restaurada (paso permanente)
    /// y la ruta al Puente queda abierta. No hay caída obligatoria; si se cae a la grieta, la escalera sur devuelve al patio.
    /// Estados guardados: ruinas.a0.iriel, ruinas.a0.pista, ruinas.a0.eco_visto, ruinas.a0.completado.
    /// </summary>
    public class A0PrimerEco : AcertijoRuinas
    {
        public const string Pista = "La piedra recuerda lo que alguna vez sostuvo.";

        public EcoDelPasado Arcada { get; private set; }
        public AnclaEco Ancla { get; private set; }
        Transform iriel, final, camObservacion;

        public override string Id => "A0";
        public override string Bandera => C.A0;
        public Vector3 PuntoFinal => final.position;

        public override void Preparar()
        {
            Transform z = Sesion.Zona("Z01_Atrio");
            Arcada = EcoDelPasado.Crear(transform, "A0_ARCADA", "La arcada", z, Sesion.Protagonista);
            Ancla = AnclaEco.Instalar(Buscar(z, "Anclas/A0_ANCLA"), Arcada, "Tocar la estela del círculo");
            Ancla.Bloqueo = () => Estado.Tiene(C.A0Iriel) ? null :
                "La estela late bajo tu mano, pero no sabes escucharla todavía. Quizá el guardián del patio pueda explicártelo.";
            Ancla.Activada += AlActivar;
            iriel = Buscar(z, "Personajes/Iriel");
            Personaje(iriel, "Iriel", Lineas, () =>
            {
                Estado.Activar(C.A0Iriel, C.PuntoSeguro("CP_Z01_Patio"));
                Estado.Activar(C.A0Pista);
            });
            final = Buscar(z, "Puntos/A0_PlataformaFinal");
            camObservacion = Buscar(z, "Camaras/A0_CAM_Observacion");
        }

        public override void AplicarEstadoGuardado()
        {
            if (Completado) Arcada.Restaurar(true);
        }

        LineaRuinas[] Lineas()
        {
            const string I = "Iriel", T = HudRuinas.Protagonista;
            if (Completado) return new[]
            {
                new LineaRuinas(I, "Ya sabes escuchar a las piedras. Sube la escalinata: el puente de Elian te espera, y Elian también."),
            };
            if (Estado.Tiene(C.A0Iriel)) return new[]
            {
                new LineaRuinas(I, Pista + " Toca la estela del círculo y cruza la arcada mientras el recuerdo dure."),
                new LineaRuinas(I, "Si se apaga antes de que llegues, vuelve a tocarla. La piedra no se cansa de recordar."),
            };
            return new[]
            {
                new LineaRuinas(I, "Llegas desde el fuego, todavía con ceniza en los pies. Aquí ya no arde nada: aquí todo se detuvo."),
                new LineaRuinas(I, "Soy Iriel. Guardo lo que esta ciudad recuerda. Sus habitantes siguen aquí, repitiendo decisiones que ya no pueden cambiar."),
                new LineaRuinas(T, "¿Y yo puedo cambiarlas?"),
                new LineaRuinas(I, "No. Recordar no es regresar. Pero las ruinas conservan la forma de lo que fueron, y un recuerdo bien mirado todavía sostiene."),
                new LineaRuinas(I, "Mira esa arcada caída sobre la grieta. " + Pista),
                new LineaRuinas(I, "Toca la estela del círculo y cruza mientras el recuerdo dure."),
            };
        }

        void AlActivar(AnclaEco a)
        {
            if (!Estado.Tiene(C.A0EcoVisto))
            {
                // La primera vez se muestra la reconstrucción entera, desde el punto de observación de la escena.
                Estado.Activar(C.A0EcoVisto);
                StartCoroutine(PrimerEco());
            }
            else Sesion.Hud.Avisar("La arcada vuelve a recordar su forma.");
        }

        IEnumerator PrimerEco()
        {
            yield return Sesion.Encuadrar(camObservacion.position, camObservacion.rotation, 2.8f);
            Sesion.Hud.Avisar("La arcada recuerda su forma. Crúzala antes de que el recuerdo se apague.");
        }

        void Update()
        {
            if (Sesion == null || !Sesion.Lista || Completado || !Estado.Tiene(C.A0Iriel)) return;
            if (Arcada.Recordado || Arcada.Estado == EcoDelPasado.Fase.Desvaneciendo)
                Sesion.Hud.MostrarEco(Arcada.Fraccion, Arcada.EnAviso || Arcada.Estado == EcoDelPasado.Fase.Sosteniendo, "La arcada");
            // A0 se registra al llegar a suelo firme al otro lado del umbral.
            if (Sesion.Protagonista.IsGrounded && DistanciaPlana(Pos, final.position) < 2.6f && Mathf.Abs(Pos.y - final.position.y) < 1f && SueloFirme())
                Completar();
        }

        bool SueloFirme()
        {
            foreach (RaycastHit hit in Physics.RaycastAll(Pos + Vector3.up * 0.4f, Vector3.down, 1.2f, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(Sesion.Protagonista.transform) && !EcoDelPasado.EsTemporal(hit.collider)) return true;
            return false;
        }

        void Completar()
        {
            Arcada.Restaurar(false);
            SonidosRuinas.Tocar("sello", 0.6f);
            Estado.Activar(C.A0, C.PuntoSeguro("CP_Z01_Salida"));
            Sesion.Hud.Avisar("Iriel, desde la otra orilla: «Eso era un eco. Ahora la arcada sigue en pie.» La ruta al Puente está abierta.");
        }

        public override string Objetivo()
        {
            if (Completado) return "Sube la gran escalinata hacia el Puente Quebrado.";
            if (!Estado.Tiene(C.A0Iriel)) return "Acércate al guardián.";
            if (Arcada.Solido) return "Cruza la arcada recordada hasta el anillo de luz del otro lado.";
            return "Toca la estela del círculo, junto a la arcada derrumbada.";
        }

        public override Vector3? Destino()
        {
            if (Completado) return new Vector3(0f, 12f, 57f);
            if (!Estado.Tiene(C.A0Iriel)) return iriel.Find("PuntoDialogo").position;
            if (Arcada.Solido) return final.position;
            return Ancla.Punto;
        }

        public override string[] Pistas()
        {
            if (!Estado.Tiene(C.A0Iriel)) return new[]
            {
                "Alguien espera junto a la arcada derrumbada, al fondo del patio.",
                "El guardián está a la izquierda de la arcada, entre los faroles cian.",
                "[Q] deja una estela hasta el guardián. [E] para hablar con él.",
            };
            return new[]
            {
                Pista,
                "Junto a la arcada derrumbada hay una estela con un círculo encendido: tócala con [E].",
                "Cuando aparezca la arcada recordada, crúzala hasta el anillo de luz. Si se apaga, vuelve a tocar la estela: no pierdes nada.",
            };
        }
    }
}
