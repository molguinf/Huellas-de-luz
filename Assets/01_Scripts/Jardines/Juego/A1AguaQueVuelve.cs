using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.Jardines
{
    /// <summary>
    /// A1 · El agua que vuelve a fluir. El cañón está seco: la gran cascada no cae y la Poza es un hueco de piedra.
    /// Dos mecanismos naturales, en orden:
    ///  1. El lirio de piedra del manantial (cornisa este, cota 50): al abrirlo, el agua llena la fuente, corre por la
    ///     acequia, cruza el arco de piedra, cae a la Balsa alta y asoma por la pared oeste (el Velo).
    ///  2. El lirio del labio de la Balsa (se llega cruzando el arco): al abrirlo, el agua cae por la cascada madre, la Poza
    ///     se llena, suben los nenúfares (el camino hacia la grieta del Corazón) y el cauce vuelve a correr hasta el Remanso.
    /// El agua sigue una ruta preparada: cada tramo es una lámina que se llena a lo largo de su recorrido (_Llenado) o una
    /// cascada que aparece (_Presencia). No hay simulación. Abril (junto a la Poza) cuenta de dónde venía el agua.
    /// </summary>
    public class A1AguaQueVuelve : AcertijoJardines
    {
        class Lirio
        {
            public Transform raiz, puntoInteraccion;
            public readonly List<Transform> petalos = new List<Transform>();
            public readonly List<Quaternion> cerrado = new List<Quaternion>();
            public List<Material> nucleo, halo;
            public Light luz;
        }

        class Tramo
        {
            public Transform t;
            public List<Material> llenado, presencia;
        }

        readonly Lirio[] lirios = new Lirio[2];
        readonly Dictionary<string, Tramo> tramos = new Dictionary<string, Tramo>();
        readonly List<Transform> nenufares = new List<Transform>();
        readonly List<Vector3> posNenufar = new List<Vector3>();
        readonly Dictionary<string, GameObject> brumas = new Dictionary<string, GameObject>();
        Transform poza, abril, camaras;
        Vector3 pozaLlena;
        bool enCurso;

        public override string Id => "A1";
        public override string Bandera => ContenidoJardines.A1;
        /// <summary>Altura actual de la superficie de la Poza (para el regreso si la protagonista se hunde).</summary>
        public float NivelPoza { get; private set; } = MundoJardines.FondoPoza;
        public bool EnCurso => enCurso;
        public IReadOnlyList<Transform> Nenufares => nenufares;

        static readonly string[] Etapa1 = { "A1_Fuente", "A1_Acequia1", "A1_AguaArco", "A1_CascadaPequena", "A1_Balsa", "A1_Velo" };
        static readonly string[] Etapa2 = { "A1_Acequia2", "A1_CascadaMadre", "A1_Poza", "A1_Cauce", "A1_Remanso" };

        public override void Preparar()
        {
            Transform z3 = Sesion.Zona("Z3_Canon");
            Transform acertijos = Buscar(z3, "Acertijos");
            camaras = Buscar(z3, "Camaras");
            Transform agua = Hondo(z3, "A1");
            foreach (string id in Etapa1) Registrar(agua, id);
            foreach (string id in Etapa2) Registrar(agua, id);
            foreach (string b in new[] { "A1_BrumaMadre", "A1_BrumaVelo", "A1_BrumaPequena" })
            {
                Transform t = Hondo(agua, b, false);
                if (t != null) { brumas[b] = t.gameObject; t.gameObject.SetActive(false); }
            }
            poza = tramos["A1_Poza"].t;
            pozaLlena = poza.position;
            Secar();

            for (int i = 0; i < 2; i++)
            {
                int n = i + 1;
                var l = new Lirio { raiz = Buscar(acertijos, "A1_Lirio" + n) };
                l.puntoInteraccion = l.raiz.Find("PuntoInteraccion");
                for (int k = 0; k < 6; k++)
                {
                    Transform p = l.raiz.Find("Petalo_" + k);
                    if (p == null) continue;
                    l.petalos.Add(p); l.cerrado.Add(p.localRotation);
                }
                l.nucleo = Propios(l.raiz.Find("Nucleo"), "_Encendido");
                l.halo = Propios(l.raiz.Find("Halo"), "_Encendido");
                Transform luz = l.raiz.Find("Luz");
                l.luz = luz != null ? luz.GetComponent<Light>() : null;
                Abrir(l, 0f);
                lirios[i] = l;

                var accion = l.raiz.gameObject.AddComponent<AccionJardines>();
                accion.PuntoInteraccion = l.puntoInteraccion;
                accion.Objeto = l.raiz.Find("Nucleo");
                accion.Radio = 2.4f;
                if (n == 1)
                {
                    accion.Texto = () => "Abrir el lirio de piedra";
                    accion.Condicion = s => !Estado.Tiene(ContenidoJardines.A1Lirio1) && !enCurso && !s.EnCinematica;
                    accion.Accion = s => StartCoroutine(PrimerLirio());
                }
                else
                {
                    accion.Texto = () => Estado.Tiene(ContenidoJardines.A1Lirio1) ? "Abrir el lirio del labio" : "Tocar el lirio de piedra";
                    accion.Condicion = s => !Completado && !enCurso && !s.EnCinematica;
                    accion.Accion = s =>
                    {
                        if (Estado.Tiene(ContenidoJardines.A1Lirio1)) StartCoroutine(SegundoLirio());
                        else s.Hud.Avisar("El lirio está cerrado y seco. Aquí todavía no llega agua: tiene que venir de más arriba.");
                    };
                }
            }

            Transform grupo = acertijos.Find("A1_Nenufares");
            if (grupo != null)
                foreach (Transform h in grupo) { nenufares.Add(h); posNenufar.Add(h.position); }
            ColocarNenufares(0f);

            abril = Buscar(Buscar(z3, "Personajes"), "Abril");
            Personaje(abril, "Abril", LineasAbril, () =>
            {
                Estado.Activar(ContenidoJardines.A1Abril);
                if (Completado) Estado.Activar(ContenidoJardines.A1Abrazo);
            });
        }

        void Registrar(Transform agua, string id)
        {
            Transform t = Hondo(agua, id);
            if (t == null) return;
            tramos[id] = new Tramo { t = t, llenado = Propios(t, "_Llenado"), presencia = Propios(t, "_Presencia") };
        }

        bool Cascada(string id) => id.Contains("Cascada") || id == "A1_Velo";

        void Fluir(string id, float k)
        {
            if (!tramos.TryGetValue(id, out Tramo tr)) return;
            if (Cascada(id)) { Fijar(tr.presencia, "_Presencia", k); Fijar(tr.llenado, "_Llenado", 1f); }
            else Fijar(tr.llenado, "_Llenado", k);
            tr.t.gameObject.SetActive(k > 0.001f);
        }

        void Secar()
        {
            foreach (string id in Etapa1) Fluir(id, 0f);
            foreach (string id in Etapa2) Fluir(id, 0f);
            Nivel(0f);
        }

        /// <summary>Nivel de la Poza: 0 = fondo seco, 1 = llena (cota 8,6).</summary>
        void Nivel(float k)
        {
            NivelPoza = Mathf.Lerp(MundoJardines.FondoPoza + 0.2f, MundoJardines.CotaPoza, k);
            poza.position = new Vector3(pozaLlena.x, NivelPoza, pozaLlena.z);
        }

        void ColocarNenufares(float k)
        {
            for (int i = 0; i < nenufares.Count; i++)
            {
                float ki = Mathf.Clamp01(k * 1.6f - i * 0.1f);
                nenufares[i].gameObject.SetActive(ki > 0.01f);
                Vector3 p = posNenufar[i];
                // Suben con el agua, un poco por debajo, y se abren al llegar a la superficie.
                float y = Mathf.Min(p.y, NivelPoza + 0.3f) - (1f - ki) * 0.6f;
                nenufares[i].position = new Vector3(p.x, y, p.z);
                nenufares[i].localScale = Vector3.one * Mathf.Lerp(0.25f, 1f, ki);
            }
        }

        void Abrir(Lirio l, float k)
        {
            for (int i = 0; i < l.petalos.Count; i++)
                l.petalos[i].localRotation = l.cerrado[i] * Quaternion.Euler(70f * k, 0f, 0f);
            Fijar(l.nucleo, "_Encendido", k);
            Fijar(l.halo, "_Encendido", Mathf.Lerp(0.35f, 1f, k));
            Encender(l.luz, Mathf.Lerp(0.25f, 1.8f, k));
        }

        void Brumas(string id, bool activa) { if (brumas.TryGetValue(id, out GameObject g)) g.SetActive(activa); }

        public override void AplicarEstadoGuardado()
        {
            if (Estado.Tiene(ContenidoJardines.A1Lirio1))
            {
                Abrir(lirios[0], 1f);
                foreach (string id in Etapa1) Fluir(id, 1f);
                Brumas("A1_BrumaVelo", true); Brumas("A1_BrumaPequena", true);
            }
            if (Completado)
            {
                Abrir(lirios[1], 1f);
                foreach (string id in Etapa2) Fluir(id, 1f);
                Nivel(1f);
                ColocarNenufares(1f);
                Brumas("A1_BrumaMadre", true);
            }
        }

        /// <summary>
        /// El lirio entero tal como quedará abierto (los pétalos se separan: se reserva su sitio), con algo de agua y piedra
        /// alrededor, desde el lado del punto de cámara de la escena y sin paredes delante.
        /// </summary>
        void EnfocarLirio(Lirio l, Transform cam)
        {
            var renderers = new List<Renderer>();
            foreach (Transform p in l.petalos) renderers.AddRange(p.GetComponentsInChildren<Renderer>());
            Transform nucleo = l.raiz.Find("Nucleo");
            if (nucleo != null) renderers.AddRange(nucleo.GetComponentsInChildren<Renderer>());
            Bounds b = CameraSystem.EncuadreCinematico.Limites(nucleo != null ? nucleo : l.raiz, renderers.ToArray());
            b.Expand(new Vector3(b.size.x, b.size.y * 0.5f, b.size.z) * 0.7f);
            Sesion.Encuadre.Enfocar(b, cam != null ? cam.position : Pos + Vector3.up * 2f, 1.45f);
        }

        // ---------------------------------------------------------------- las dos etapas

        IEnumerator PrimerLirio()
        {
            if (enCurso) yield break;
            enCurso = true;
            Estado.Activar(ContenidoJardines.A1Lirio1);
            Sesion.EmpezarCinematica();
            EnfocarLirio(lirios[0], camaras.Find("A1_CAM_Lirio1"));
            SonidosJardines.Tocar("lirio", 0.9f);
            yield return Animar(2.2f, k => Abrir(lirios[0], k));
            SonidosJardines.Tocar("agua", 0.7f);
            yield return Animar(1.6f, k => Fluir("A1_Fuente", k));
            yield return Animar(2.2f, k => Fluir("A1_Acequia1", k));
            Encuadrar(camaras.Find("A1_CAM_Arco"));
            yield return Animar(2.4f, k => Fluir("A1_AguaArco", k));
            SonidosJardines.Tocar("agua", 0.6f);
            yield return Animar(0.9f, k => Fluir("A1_CascadaPequena", k));
            Brumas("A1_BrumaPequena", true);
            yield return Animar(2.6f, k => Fluir("A1_Balsa", k));
            Sesion.Encuadre.Soltar();
            Sesion.TerminarCinematica();
            // El Velo asoma por la pared oeste mientras la protagonista ya puede moverse.
            yield return Animar(2f, k => Fluir("A1_Velo", k));
            Brumas("A1_BrumaVelo", true);
            Sesion.Hud.Avisar("El agua llena la balsa alta, pero no cae hacia la poza: en el labio hay otro lirio cerrado.");
            enCurso = false;
        }

        IEnumerator SegundoLirio()
        {
            if (enCurso || Completado) yield break;
            enCurso = true;
            Sesion.EmpezarCinematica();
            Sesion.Hud.SetIndicacion(null);
            EnfocarLirio(lirios[1], camaras.Find("A1_CAM_Lirio2"));
            SonidosJardines.Tocar("lirio", 0.9f);
            yield return Animar(2f, k => Abrir(lirios[1], k));
            yield return Animar(1.8f, k => Fluir("A1_Acequia2", k));
            Encuadrar(camaras.Find("A1_CAM_Cascada"));
            SonidosJardines.Tocar("agua", 1f);
            yield return Animar(1.6f, k => Fluir("A1_CascadaMadre", k));
            Brumas("A1_BrumaMadre", true);
            Fluir("A1_Poza", 1f);
            Encuadrar(camaras.Find("A1_CAM_Nenufares"));
            SonidosJardines.Tocar("agua", 0.8f);
            yield return Animar(6.5f, k => { Nivel(k); ColocarNenufares(Mathf.Clamp01((k - 0.55f) / 0.45f)); });
            Estado.Activar(ContenidoJardines.A1, "jardines.cp.poza");
            Encuadrar(camaras.Find("A1_CAM_Cauce"));
            yield return Animar(3.2f, k => { Fluir("A1_Cauce", k); Fluir("A1_Remanso", Mathf.Clamp01((k - 0.75f) * 4f)); });
            yield return Esperar(0.5f);
            Sesion.Encuadre.Soltar();
            Sesion.TerminarCinematica();
            enCurso = false;
        }

        // ---------------------------------------------------------------- objetivo y ayuda

        public override string Objetivo()
        {
            if (!Estado.Tiene(ContenidoJardines.A1Lirio1))
                return Estado.Tiene(ContenidoJardines.A1Abril)
                    ? "Sube por la cornisa este hasta el manantial y abre su lirio de piedra."
                    : "Sigue el cañón hasta la gran cascada seca.";
            if (!Completado) return "Cruza el arco de piedra y abre el lirio del labio de la balsa.";
            return "";
        }

        public override Vector3? Destino()
        {
            if (!Estado.Tiene(ContenidoJardines.A1Lirio1))
                return Estado.Tiene(ContenidoJardines.A1Abril) ? lirios[0].puntoInteraccion.position : abril.Find("PuntoDialogo").position;
            return lirios[1].puntoInteraccion.position;
        }

        public override string[] Pistas()
        {
            if (!Estado.Tiene(ContenidoJardines.A1Lirio1) && !Estado.Tiene(ContenidoJardines.A1Abril))
                return new[] { "El sendero baja por el fondo del cañón. Al final hay una poza seca y alguien sentado junto a ella.", "Abril espera a la izquierda de la poza seca, sobre una piedra." };
            if (!Estado.Tiene(ContenidoJardines.A1Lirio1))
                return new[]
                {
                    "El agua venía de arriba, del manantial de la cornisa este.",
                    "La cornisa sale del fondo del cañón por la pared derecha (este) y sube pegada a la roca hasta lo alto.",
                    "Arriba, junto a la fuente seca, hay un lirio de piedra con un núcleo turquesa apagado. Pulsa E a su lado.",
                };
            return new[]
            {
                "El agua cruza el arco de piedra. Cruza tú también por encima.",
                "Al otro lado del arco está la balsa alta. Rodéala hasta su labio, sobre la cascada seca.",
                "El segundo lirio está en el borde de la balsa, mirando al vacío de la cascada madre. Pulsa E a su lado.",
            };
        }

        // ---------------------------------------------------------------- Abril

        LineaJardines[] LineasAbril()
        {
            const string A = "Abril", T = HudJardines.Protagonista;
            if (Completado)
                return Estado.Tiene(ContenidoJardines.A1Abrazo)
                    ? new[] { new LineaJardines(A, "Me quedo un poco más. Los nenúfares te llevan hasta la grieta del norte; detrás está el Corazón del Jardín.") }
                    : new[]
                    {
                        new LineaJardines("", "Abril se ha quitado los zapatos. Tiene los pies en el agua y los ojos cerrados."),
                        new LineaJardines(A, "Está fría. Igual que entonces."),
                        new LineaJardines(A, "Ya sé que él no vuelve con el agua. Lo sabía antes de que cayera. Pero ahora puedo estar aquí sin que me duela solo el silencio."),
                        new LineaJardines(A, "Gracias. No por arreglarlo. Por dejarme oírlo otra vez."),
                        new LineaJardines(A, "Los nenúfares te llevan hasta la grieta del norte. Detrás está el Corazón del Jardín."),
                    };
            if (Estado.Tiene(ContenidoJardines.A1Lirio1))
                return new[]
                {
                    new LineaJardines(A, "¡La oigo! Arriba, en la balsa... pero no cae."),
                    new LineaJardines(A, "En el labio de la balsa había otro lirio. Mi hermano decía que era la puerta del agua. Se llega cruzando el arco de piedra."),
                };
            if (Estado.Tiene(ContenidoJardines.A1Abril))
                return new[]
                {
                    new LineaJardines(A, "El manantial está arriba, en la cornisa del este. La cornisa sale de aquí mismo, pegada a la pared."),
                    new LineaJardines(A, "Si el lirio de la fuente se abre, el agua sabrá el camino. Siempre lo supo."),
                };
            return new[]
            {
                new LineaJardines("", "Una muchacha está sentada junto a la poza seca. A su alrededor, las piedras todavía tienen las marcas oscuras del agua que hubo."),
                new LineaJardines(A, "Antes, desde aquí no se oía nada más que la cascada. Mi hermano y yo veníamos a gritar debajo, a ver quién aguantaba más."),
                new LineaJardines(A, "Ya no cae. Y él tampoco viene."),
                new LineaJardines(T, "¿De dónde venía el agua?"),
                new LineaJardines(A, "Del manantial de arriba, en la cornisa del este. Pasaba por el arco de piedra, llenaba la balsa alta y caía hasta aquí."),
                new LineaJardines(A, "Había lirios de piedra que la dejaban pasar. Se cerraron cuando todo se secó."),
                new LineaJardines(A, "Si el agua vuelve, ya sé que él no vuelve con ella. Pero me gustaría oírla otra vez."),
            };
        }
    }
}
