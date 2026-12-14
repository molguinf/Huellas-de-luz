using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using C = HuellasDeLuz.Ruinas.ContenidoRuinas;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>
    /// A5 · El Palacio de los Ecos (Palacio y Puerta del Perdón). Documento maestro §09, culminación del mundo:
    ///  · Solo se llega con A3 y A4 resueltos (las dos puertas del palacio los exigen).
    ///  · Tres relieves en el muro sur (1 puente, 2 hoja, 3 página) fijan el orden: pérdida, cuidado, comprensión.
    ///  · Tres estelas en los arcos de memoria (A5_ANCLA_PUENTE/HOJA/PAGINA). Cada una, en su orden, muestra el recuerdo de su
    ///    arco (Elian, Nerea, Silas) y despierta un tramo de la escalinata (A5_TRAMO_1..3). Los tres se mantienen mientras
    ///    dura el acertijo (sin temporizador: nunca dejan a nadie a medio subir). Fuera de orden, el arco se ilumina un
    ///    instante, se apaga y una línea recuerda los relieves; lo ya despertado no se pierde.
    ///  · Con los tres tramos despiertos se enciende el anillo de contemplación (A5_Contemplacion): la protagonista recuerda
    ///    a su perrita viva (A5_RECUERDO_PERRITA: correa, manta, huellas; nunca su alma ni un reencuentro) y conserva el
    ///    recuerdo. No es una elección moral: la única acción es «Conservar el recuerdo».
    ///  · Entonces la escalinata queda en piedra, el palacio se transforma (Z08_RayosFinal, Z08_VegetacionFinal), las almas
    ///    reaccionan y se abre la Puerta del Perdón (hojas, velo y luz). Cruzar el velo (A5_SalidaMundo4) cierra el mundo.
    /// Guardado: ruinas.a5.palacio, .relieves, .recuerdo_perrita, .completado y ruinas.salida. Los ecos no se guardan.
    /// </summary>
    public class A5PalacioDeLosEcos : AcertijoRuinas
    {
        static readonly int Aparicion = Shader.PropertyToID("_Aparicion");
        public static readonly string[] Claves = { "PUENTE", "HOJA", "PAGINA" };
        static readonly string[] Ideas = { "la pérdida", "el cuidado", "la comprensión" };
        static readonly string[] Simbolos = { "el puente", "la hoja", "la página" };

        public readonly EcoDelPasado[] Tramos = new EcoDelPasado[3];
        public readonly AnclaEco[] Anclas = new AnclaEco[3];
        public readonly Transform[] Arcos = new Transform[3];
        public AccionRuinas Relieves { get; private set; }
        public AccionRuinas Conservar { get; private set; }
        public PuertaRuinas PuertaPerdon { get; private set; }
        public int ErroresOrden { get; private set; }
        public bool RecuerdoVisible { get; private set; }
        public bool Saliendo { get; private set; }

        Transform contemplacion, recuerdoPerrita, camRelieves, camContemplacion, camEscalinata, camCiudad, camPortal;
        Transform rayos, vegetacion, velo, luzPortal, salida;
        readonly Transform[] camArcos = new Transform[3];
        MaterialPropertyBlock bloque;
        bool ocupado;

        public override string Id => "A5";
        public override string Bandera => C.A5;

        /// <summary>Cuántos tramos están despiertos en orden (0–3).</summary>
        public int Despertados { get { int n = 0; while (n < 3 && Tramos[n].Recordado) n++; return n; } }
        public Vector3 PuntoContemplacion => contemplacion.position;

        public override void Preparar()
        {
            bloque = new MaterialPropertyBlock();
            Transform z = Sesion.Zona("Z08_Palacio"), p9 = Sesion.Zona("Z09_Puerta");
            for (int k = 0; k < 3; k++)
            {
                Tramos[k] = EcoDelPasado.Crear(transform, $"A5_TRAMO_{k + 1}", $"El tramo de {Ideas[k]}", z, Sesion.Protagonista);
                Arcos[k] = Buscar(z, $"Recuerdos/A5_ARCO_{Claves[k]}_Recuerdo");
                if (Arcos[k] != null) Arcos[k].gameObject.SetActive(false);
                camArcos[k] = Buscar(z, $"Camaras/A5_ARCO_{Claves[k]}_CAM");
                Anclas[k] = AnclaEco.Instalar(Buscar(z, $"Anclas/A5_ANCLA_{Claves[k]}"), Tramos[k], $"Recordar {Ideas[k]} ({Simbolos[k]})");
                Anclas[k].SinLimite = true;
                int kk = k;
                // El orden lo marcan los relieves: fuera de orden, la estela no despierta su tramo.
                Anclas[k].Bloqueo = () => FueraDeOrden(kk);
                Anclas[k].Activada += a => StartCoroutine(Despertar(kk));
            }

            camRelieves = Buscar(z, "Camaras/A5_CAM_Relieves");
            camContemplacion = Buscar(z, "Camaras/A5_CAM_Contemplacion");
            camEscalinata = Buscar(z, "Camaras/A5_CAM_Escalinata");
            contemplacion = Buscar(z, "Puntos/A5_Contemplacion");
            recuerdoPerrita = Buscar(z, "Recuerdos/A5_RECUERDO_PERRITA");
            if (recuerdoPerrita != null) recuerdoPerrita.gameObject.SetActive(false);
            rayos = Buscar(z, "Restaurado/LuzFinal/Z08_RayosFinal");
            vegetacion = Buscar(z, "Restaurado/LuzFinal/Z08_VegetacionFinal");

            // Los relieves del muro sur (no traen punto de interacción): se miran desde el suelo del salón, frente a ellos.
            var r = new GameObject("A5_Relieves_Mirar").transform;
            r.SetParent(transform, false);
            r.position = new Vector3(0f, 100f, 566f);
            Relieves = r.gameObject.AddComponent<AccionRuinas>();
            Relieves.Radio = 3.2f;
            Relieves.Objeto = r;
            Relieves.Texto = () => "Contemplar los relieves del muro";
            Relieves.Condicion = s => !ocupado;
            Relieves.Accion = s => StartCoroutine(MirarRelieves());

            var c = new GameObject("A5_Conservar").transform;
            c.SetParent(transform, false);
            c.position = contemplacion.position;
            Conservar = c.gameObject.AddComponent<AccionRuinas>();
            Conservar.Radio = 2.2f;
            Conservar.Objeto = c;
            Conservar.Texto = () => "Conservar el recuerdo";
            Conservar.Condicion = s => RecuerdoVisible && !ocupado && !Completado;
            Conservar.Accion = s => StartCoroutine(ConservarRecuerdo());

            Transform interactivos = Buscar(p9, "Interactivos");
            PuertaPerdon = PuertaRuinas.Crear(transform, interactivos, "A5_PUERTA_PERDON");
            velo = interactivos.Find("A5_PUERTA_PERDON_Velo");
            luzPortal = interactivos.Find("A5_PUERTA_PERDON_Luz");
            salida = Buscar(p9, "Puntos/A5_SalidaMundo4");
            camCiudad = Buscar(p9, "Camaras/Z09_CAM_Ciudad");
            camPortal = Buscar(p9, "Camaras/Z09_CAM_Portal");
        }

        public override void AplicarEstadoGuardado()
        {
            if (!Completado)
            {
                // Los descansos y la cima solo se alcanzan por los tramos recordados, que no se guardan: si la partida se
                // guardó allí, se vuelve al pie de la escalinata (la sesión coloca a la protagonista después de esto).
                string ps = Estado.Estado.puntoSeguro;
                if (ps == C.PuntoSeguro("CP_Z08_Descanso1") || ps == C.PuntoSeguro("CP_Z08_Descanso2") ||
                    ps == C.PuntoSeguro("CP_Z09_Llegada") || ps == C.PuntoSeguro("CP_Z09_Portal"))
                    Estado.FijarPuntoSeguro(C.PuntoSeguro("CP_Z08_Escalinata"));
                // Recargada tras contemplar y antes de conservar: el recuerdo sigue en el suelo, sin repetir la escena ni
                // obligar a despertar otra vez los tres tramos (conservar ya los deja en piedra).
                if (Estado.Tiene(C.A5Recuerdo) && recuerdoPerrita != null)
                {
                    recuerdoPerrita.gameObject.SetActive(true);
                    Fundir(recuerdoPerrita.GetComponentsInChildren<Renderer>(true), 1f);
                    RecuerdoVisible = true;
                }
                return;
            }
            foreach (EcoDelPasado t in Tramos) t.Restaurar(true);
            Transformar();
            PuertaPerdon?.Abrir(true);
            AbrirVelo();
        }

        string FueraDeOrden(int k)
        {
            if (Completado || ocupado) return ocupado ? "Espera a que el recuerdo termine." : null;
            if (!Estado.Tiene(C.A3) || !Estado.Tiene(C.A4)) return "La estela no responde. Este recuerdo necesita lo que aprendiste en el acueducto y en el archivo.";
            if (Tramos[k].Recordado) return null;            // renovar uno despierto nunca falla
            if (k == Despertados) return null;
            ErroresOrden++;
            SonidosRuinas.Tocar("revision", 0.8f);
            StartCoroutine(Destello(k));
            return k > Despertados
                ? $"El arco de {Simbolos[k]} se ilumina un instante y se apaga. Los relieves del muro sur cuentan otro orden: {Ideas[Despertados]} va antes."
                : null;
        }

        IEnumerator Destello(int k)
        {
            Transform arco = Arcos[k];
            if (arco == null) yield break;
            Renderer[] rs = arco.GetComponentsInChildren<Renderer>(true);
            arco.gameObject.SetActive(true);
            for (float t = 0f; t < 1.4f; t += Time.deltaTime) { Fundir(rs, 0.45f * Mathf.Sin(t / 1.4f * Mathf.PI)); yield return null; }
            Fundir(rs, 0f);
            if (!Tramos[k].Recordado) arco.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- relieves

        IEnumerator MirarRelieves()
        {
            ocupado = true;
            Sesion.EmpezarCinematica();
            if (camRelieves != null) Sesion.Encuadre.Mostrar(camRelieves);
            bool terminado = false;
            var lineas = new List<LineaRuinas>
            {
                new LineaRuinas("", "Tres relieves numerados en el muro sur. En el primero, un puente partido. En el segundo, una hoja. En el tercero, una página abierta."),
                new LineaRuinas(HudRuinas.Protagonista, "El puente de Elian. El jardín de Nerea. El relato de Silas."),
                new LineaRuinas(HudRuinas.Protagonista, "Primero perdieron. Después cuidaron lo que quedaba. Y al final entendieron. En ese orden."),
            };
            if (!Sesion.Hud.AbrirConversacion(lineas, () => terminado = true)) terminado = true;
            while (!terminado) yield return null;
            Sesion.Encuadre.Soltar();
            Sesion.TerminarCinematica();
            ocupado = false;
            Estado.Activar(C.A5Relieves);
        }

        // ---------------------------------------------------------------- estelas y escalinata

        IEnumerator Despertar(int k)
        {
            Estado.Activar(C.A5Relieves);   // despertar en orden también enseña el orden
            if (Tramos[k].VecesRecordado > 1) { Sesion.Hud.Avisar($"El tramo de {Ideas[k]} sigue en pie."); yield break; }
            ocupado = true;
            Sesion.EmpezarCinematica();
            Transform arco = Arcos[k];
            Renderer[] rs = arco != null ? arco.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            if (arco != null) arco.gameObject.SetActive(true);
            if (camArcos[k] != null) Sesion.Encuadre.Mostrar(camArcos[k]);
            for (float t = 0f; t < 1.3f; t += Time.deltaTime) { Fundir(rs, t / 1.3f); yield return null; }
            Fundir(rs, 1f);
            bool terminado = false;
            if (!Sesion.Hud.AbrirConversacion(new List<LineaRuinas> { new LineaRuinas("", LineaArco(k)) }, () => terminado = true)) terminado = true;
            while (!terminado) yield return null;
            if (camEscalinata != null) Sesion.Encuadre.Mostrar(camEscalinata);
            yield return new WaitForSeconds(2.2f);
            Sesion.Encuadre.Soltar();
            Sesion.TerminarCinematica();
            ocupado = false;
            // El recuerdo del arco se queda, tenue, mientras su tramo esté despierto.
            Fundir(rs, 0.55f);
            Sesion.Hud.Avisar(k < 2 ? $"Un tramo de la escalinata recuerda su forma: {Ideas[k]}." :
                "Los tres tramos de la escalinata están en pie. Al pie de ella, un anillo de luz se enciende en el suelo.");
        }

        static string LineaArco(int k) => k == 0
            ? "Pérdida. Un constructor, de pie ante su puente roto, con las manos todavía manchadas de cal. No pudo sostenerlo todo a la vez."
            : k == 1
            ? "Cuidado. Una mujer riega un jardín que ya no florece. Lo riega igual, cada mañana."
            : "Comprensión. Un archivero escribe la última página del relato. Cuando termina, deja la pluma y apaga la lámpara.";

        void Fundir(Renderer[] rs, float k)
        {
            foreach (Renderer f in rs)
            {
                if (f == null || f is ParticleSystemRenderer) continue;
                f.GetPropertyBlock(bloque);
                bloque.SetFloat(Aparicion, Mathf.SmoothStep(0f, 1f, k));
                f.SetPropertyBlock(bloque);
            }
        }

        // ---------------------------------------------------------------- el recuerdo de la perrita

        IEnumerator Contemplar()
        {
            ocupado = true;
            Sesion.EmpezarCinematica();
            Sesion.Hud.SetIndicacion(null);
            Renderer[] rs = recuerdoPerrita != null ? recuerdoPerrita.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            if (recuerdoPerrita != null) recuerdoPerrita.gameObject.SetActive(true);
            Fundir(rs, 0f);
            if (camContemplacion != null) Sesion.Encuadre.Mostrar(camContemplacion);
            SonidosRuinas.Tocar("eco", 0.6f);
            for (float t = 0f; t < 2.2f; t += Time.deltaTime) { Fundir(rs, t / 2.2f); yield return null; }
            Fundir(rs, 1f);
            const string T = HudRuinas.Protagonista;
            var lineas = new List<LineaRuinas>
            {
                new LineaRuinas("", "En el suelo del palacio aparecen una correa gastada, una manta doblada y unas huellas pequeñas que brillan."),
                new LineaRuinas(T, "Su correa. Tiraba de ella cada mañana, como si el mundo fuera a acabarse si no salíamos ya."),
                new LineaRuinas(T, "Y la manta… siempre la arrastraba hasta el sol de la ventana. Se dormía con el hocico encima de mis zapatos."),
                new LineaRuinas(T, "Toda esta ciudad repite lo que perdió. Yo también. Pensaba que para seguir tenía que dejar de recordarla."),
                new LineaRuinas("", "Las huellas no se apagan. Siguen ahí, quietas, esperando."),
            };
            bool terminado = false;
            if (!Sesion.Hud.AbrirConversacion(lineas, () => terminado = true)) terminado = true;
            while (!terminado) yield return null;
            Sesion.Encuadre.Soltar();
            Sesion.TerminarCinematica();
            ocupado = false;
            RecuerdoVisible = true;
            Estado.Activar(C.A5Recuerdo, C.PuntoSeguro("CP_Z08_Escalinata"));
        }

        IEnumerator ConservarRecuerdo()
        {
            if (Completado) yield break;
            ocupado = true;
            Sesion.EmpezarCinematica();
            Sesion.Hud.SetIndicacion(null);
            if (camContemplacion != null) Sesion.Encuadre.Mostrar(camContemplacion);
            bool terminado = false;
            if (!Sesion.Hud.AbrirConversacion(new List<LineaRuinas>
            {
                new LineaRuinas(HudRuinas.Protagonista, "No voy a olvidarte. No hace falta. Te llevo conmigo, y sigo subiendo."),
            }, () => terminado = true)) terminado = true;
            while (!terminado) yield return null;

            // El recuerdo no desaparece: se recoge en luz.
            Renderer[] rs = recuerdoPerrita != null ? recuerdoPerrita.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            SonidosRuinas.Tocar("sello", 1f);
            for (float t = 0f; t < 1.8f; t += Time.deltaTime) { Fundir(rs, 1f - t / 1.8f); yield return null; }
            if (recuerdoPerrita != null) recuerdoPerrita.gameObject.SetActive(false);
            RecuerdoVisible = false;

            Estado.Activar(C.A5, C.PuntoSeguro("CP_Z08_Escalinata"));
            if (camEscalinata != null) Sesion.Encuadre.Mostrar(camEscalinata);
            for (int k = 0; k < 3; k++) { Tramos[k].Restaurar(false); yield return new WaitForSeconds(0.7f); }
            SonidosRuinas.Tocar("campana", 0.8f);
            Transformar();
            yield return new WaitForSeconds(1.6f);
            if (camPortal != null) Sesion.Encuadre.Mostrar(camPortal);
            PuertaPerdon?.Abrir(false);
            yield return new WaitForSeconds(1.2f);
            AbrirVelo();
            yield return new WaitForSeconds(2f);
            Sesion.Encuadre.Soltar();
            Sesion.TerminarCinematica();
            ocupado = false;
            Sesion.Hud.Avisar("La escalinata queda en piedra y la luz entra en el palacio. Por toda la ciudad, las almas levantan la vista. La Puerta del Perdón está abierta.");
        }

        /// <summary>Luz y vegetación finales del palacio; los recuerdos de los arcos se elevan y se van (las almas, libres).</summary>
        void Transformar()
        {
            Mostrar(rayos);
            Mostrar(vegetacion);
            foreach (Transform a in Arcos) if (a != null) a.gameObject.SetActive(false);
        }

        void AbrirVelo()
        {
            if (velo != null) velo.gameObject.SetActive(true);
            if (luzPortal != null) luzPortal.gameObject.SetActive(true);
        }

        static void Mostrar(Transform t)
        {
            for (Transform p = t; p != null && p.name != "Ruinas_del_Recuerdo"; p = p.parent) p.gameObject.SetActive(true);
        }

        // ---------------------------------------------------------------- bucle

        void Update()
        {
            if (Sesion == null || !Sesion.Lista) return;
            if (!Estado.Tiene(C.A5Palacio) && Sesion.Protagonista.IsGrounded && ContenidoRuinas.Zona(Pos).Id == "Z08" && Pos.y > 98f)
                Estado.Activar(C.A5Palacio);
            if (Completado)
            {
                if (!Saliendo && salida != null && DistanciaPlana(Pos, salida.position) < 2.2f && Mathf.Abs(Pos.y - salida.position.y) < 2f)
                    StartCoroutine(Salir());
                return;
            }
            // Con los tres tramos despiertos, el anillo de contemplación espera a la protagonista.
            if (!ocupado && !RecuerdoVisible && Despertados == 3 && !Sesion.EnCinematica && Sesion.Protagonista.IsGrounded &&
                DistanciaPlana(Pos, contemplacion.position) < 1.8f && Mathf.Abs(Pos.y - contemplacion.position.y) < 1f)
                StartCoroutine(Contemplar());
        }

        /// <summary>
        /// Cruzar el velo: una última mirada a la ciudad y el paso común a todos los mundos (Viaje.ViajeEntreMundos):
        /// «Fin del mundo: Las Ruinas del Recuerdo», la luz sube y empieza el mundo siguiente.
        /// </summary>
        IEnumerator Salir()
        {
            Saliendo = true;
            Estado.Activar(C.Salida);
            Sesion.Progreso.Guardar();
            Sesion.EmpezarCinematica();
            if (camCiudad != null) Sesion.Encuadre.Mostrar(camCiudad);
            yield return new WaitForSeconds(2.5f);
            Viaje.ViajeEntreMundos.Terminar(Viaje.Mundos.Ruinas);
            // Mientras dura el paso, la protagonista no se mueve (fuera de las pruebas, la escena cambia antes de terminar).
            while (Viaje.ViajeEntreMundos.EnCurso) yield return null;
            Sesion.Encuadre.Soltar();
            Sesion.TerminarCinematica();
        }

        // ---------------------------------------------------------------- objetivo, destino, pistas

        public override string ClaveAyuda => Id + ":" + Despertados + ":" + (RecuerdoVisible ? 1 : 0) + ":" + (Estado.Tiene(C.A5Relieves) ? 1 : 0);

        public override string Objetivo()
        {
            if (Completado) return "Sube la escalinata y cruza la Puerta del Perdón.";
            if (!Estado.Tiene(C.A5Palacio)) return "Entra en el Palacio de los Ecos.";
            if (RecuerdoVisible) return "Conserva el recuerdo.";
            if (Despertados == 3) return "Detente en el anillo de luz, al pie de la escalinata.";
            if (!Estado.Tiene(C.A5Relieves)) return "Contempla los relieves del muro sur del salón.";
            return $"Despierta las estelas de los arcos en el orden de los relieves ({Despertados} de 3).";
        }

        public override Vector3? Destino()
        {
            if (Completado) return new Vector3(0f, 130.57f, 733.5f);
            if (!Estado.Tiene(C.A5Palacio)) return new Vector3(-24f, 100f, 579f);
            if (RecuerdoVisible || Despertados == 3) return contemplacion.position;
            if (!Estado.Tiene(C.A5Relieves)) return Relieves.Punto;
            return Anclas[Despertados].Punto;
        }

        public override string[] Pistas()
        {
            if (Completado) return new[] { "La escalinata ya es de piedra. La Puerta del Perdón está arriba, al final." };
            if (RecuerdoVisible) return new[] { "Quédate en el anillo de luz y pulsa [E]: conservar el recuerdo es la única forma de seguir." };
            if (Despertados == 3) return new[] { "El anillo de luz está en el suelo del salón, justo antes del primer tramo de la escalinata." };
            if (!Estado.Tiene(C.A5Relieves)) return new[]
            {
                "En el muro sur del salón, el que da a la entrada, hay tres relieves numerados.",
                "Acércate al centro del muro sur y pulsa [E] para contemplarlos.",
            };
            return new[]
            {
                "Los relieves dicen el orden: 1 el puente, 2 la hoja, 3 la página.",
                "El puente fue la pérdida de Elian; la hoja, el cuidado de Nerea; la página, la comprensión de Silas.",
                $"Ahora toca la estela de {Simbolos[Despertados]}. [Q] te lleva hasta ella.",
            };
        }
    }
}
