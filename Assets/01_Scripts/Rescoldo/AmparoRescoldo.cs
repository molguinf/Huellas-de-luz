using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    [RequireComponent(typeof(AmparoAnimacion))]
    public class AmparoRescoldo : InteractuableRescoldo
    {
        AmparoAnimacion animacion;

        void Awake() => animacion = GetComponent<AmparoAnimacion>();
        protected override void OnEnable()
        {
            base.OnEnable();
            CostrasRescoldo.Cedio += OirCostra;
        }
        protected override void OnDisable()
        {
            CostrasRescoldo.Cedio -= OirCostra;
            base.OnDisable();
        }
        void OirCostra(Vector3 punto)
        {
            if (Vector3.Distance(transform.position, punto) < 35f) animacion.Mirar(punto, 2.5f);
        }

        public override Vector3 Punto => transform.position + Vector3.up * 1.22f;
        public override string Indicacion => "Hablar con Amparo";

        public override void Interactuar(RescoldoSesion sesion)
        {
            var a0 = sesion.A0;
            if (a0 == null) return;
            var progreso = sesion.Progreso;
            bool cayo = progreso.Tiene(ContenidoRescoldo.CostraRota);
            bool converso = progreso.Tiene(ContenidoRescoldo.Conversacion);
            var lineas = converso
                ? new[] { new LineaRescoldo("Amparo", "Sigue las losas hasta el farol del Umbral. Las Celdas quedan más allá.", animacion.Asentir) }
                : new[]
                {
                    new LineaRescoldo("Amparo", cayo ? "Ya te mordió la ceniza, ¿eh? Desde el fondo se puede salir de un salto." : "Por lo barrido, hija. Siempre por lo barrido.", animacion.Asentir),
                    new LineaRescoldo(RescoldoHUD.Protagonista, "¿Cómo sé dónde puedo pisar?"),
                    new LineaRescoldo("Amparo", "Si la ceniza se levanta sola y ves grietas rojas, vuelve a las losas. Si cruje bajo tus pies, todavía puedes apartarte."),
                    new LineaRescoldo(RescoldoHUD.Protagonista, "¿Tú limpias todo este camino?"),
                    new LineaRescoldo("Amparo", "Alguien tiene que hacerlo. Aunque mañana vuelva a estar cubierto.", () => animacion.BajarLaVista(2f)),
                    new LineaRescoldo("Amparo", "Hubo uno que llegó antes que todos. No subió. Dijo que alguien tenía que alumbrar."),
                    new LineaRescoldo("Amparo", "Sigue las losas hasta el farol del Umbral. Desde allí verás el camino a las Celdas.", () => animacion.Mirar(a0.Umbral, 3f))
                };
            if (!sesion.Hud.AbrirConversacion(lineas, () =>
            {
                a0.TerminarConversacion();
                animacion.Barrer();
            })) return;
            animacion.Atender(sesion.Protagonista.transform.position);
            a0.EncuadrarConversacion();
        }
    }
}
