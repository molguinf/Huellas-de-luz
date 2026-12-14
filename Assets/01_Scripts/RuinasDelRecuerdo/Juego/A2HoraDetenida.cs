using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using C = HuellasDeLuz.Ruinas.ContenidoRuinas;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>
    /// A2 · La hora detenida (Barrio Perdido y Plaza de los Relojes, Mara). Documento maestro §07:
    /// tres objetos en tres casas (A2_TAZA, A2_CARTA, A2_FAROL), en cualquier orden; cada uno reproduce su eco narrativo
    /// (A2_*_Recuerdo) y lo anota en el Cuaderno. En la Plaza, tres relojes con el mismo símbolo (A2_RELOJ_*) y seis marcas
    /// discretas (00, 04, 08, 12, 16, 18); E mueve la aguja a la marca siguiente. A2_CONFIRMAR comprueba los tres:
    /// si alguno no es correcto, solo se ilumina su pedestal (LuzRevision) y los correctos no se tocan; si todos lo son,
    /// suena la campana y se abren A2_PUERTA_ACUEDUCTO y A2_PUERTA_ARCHIVO (exterior; el interior exige A3).
    /// La campana no responde hasta reunir los tres recuerdos: el acertijo premia mirarlos, no probar combinaciones.
    /// Estados guardados: ruinas.a2.mara, .pista, .recuerdo_taza/carta/farol, .plaza, .completado y los valores
    /// ruinas.a2.reloj_taza/carta/farol (hora de cada aguja).
    /// </summary>
    public class A2HoraDetenida : AcertijoRuinas
    {
        public static readonly int[] Marcas = { 0, 4, 8, 12, 16, 18 };
        static readonly int Aparicion = Shader.PropertyToID("_Aparicion");

        public sealed class Recuerdo
        {
            public string Simbolo, Bandera, Nombre;
            public int Hora;
            public Transform Objeto, Escena, Camara;
            public AccionRuinas Accion;
            public string[] Lineas;
        }

        public sealed class Reloj
        {
            public string Simbolo;
            public int Solucion;
            public Transform Pedestal, Aguja;
            public GameObject Revision;
            public Quaternion Base;
            public AccionRuinas Accion;
            public float Mostrada;
        }

        public readonly List<Recuerdo> Recuerdos = new List<Recuerdo>();
        public readonly List<Reloj> Relojes = new List<Reloj>();
        public PuertaRuinas PuertaAcueducto { get; private set; }
        public PuertaRuinas PuertaArchivo { get; private set; }
        public AccionRuinas Confirmar { get; private set; }
        public int Intentos { get; private set; }
        Transform mara, campana, camConfirmar;
        Quaternion campanaBase;
        float campanaTiempo = -1f;
        MaterialPropertyBlock bloque;
        bool mirando;

        public override string Id => "A2";
        public override string Bandera => C.A2;
        public int RecuerdosVistos => (Estado.Tiene(C.A2Taza) ? 1 : 0) + (Estado.Tiene(C.A2Carta) ? 1 : 0) + (Estado.Tiene(C.A2Farol) ? 1 : 0);

        public override void Preparar()
        {
            bloque = new MaterialPropertyBlock();
            Transform barrio = Sesion.Zona("Z03_Barrio"), plaza = Sesion.Zona("Z05_Plaza");
            mara = Buscar(barrio, "Personajes/Mara");
            Personaje(mara, "Mara", Lineas, () => { Estado.Activar(C.A2Mara); Estado.Activar(C.A2Pista); });

            NuevoRecuerdo(barrio, "taza", C.A2Taza, 8, "el desayuno", new[]
            {
                "Una mesa puesta junto a la ventana: pan, una jarra y tres tazas humeantes.",
                "Una niña sopla su taza; su madre se ríe y le aparta el pelo de la cara.",
                "Afuera, la luz de la mañana apenas toca los tejados. En la torre suenan las ocho.",
            });
            NuevoRecuerdo(barrio, "carta", C.A2Carta, 12, "la despedida", new[]
            {
                "Ante la puerta, dos personas se abrazan. Una aprieta contra el pecho una carta sellada.",
                "«Volveré antes de que anochezca. Guárdamela hasta entonces.»",
                "El sol está en lo más alto y las sombras casi no existen. Es mediodía: las doce.",
            });
            NuevoRecuerdo(barrio, "farol", C.A2Farol, 18, "la evacuación", new[]
            {
                "La calle se llena de faroles encendidos. Los vecinos salen con lo que pueden cargar, hacia la escalinata.",
                "Alguien deja la puerta abierta, por si acaso. Nadie mira atrás.",
                "Cae la tarde. La torre marca las dieciocho, y ya no volverá a marcar otra hora.",
            });

            foreach (var (simbolo, solucion) in new[] { ("taza", 8), ("carta", 12), ("farol", 18) })
            {
                Transform p = Buscar(plaza, "Interactivos/A2_RELOJ_" + simbolo.ToUpperInvariant());
                var r = new Reloj
                {
                    Simbolo = simbolo, Solucion = solucion, Pedestal = p, Aguja = p.Find("Aguja"),
                    Revision = p.Find("LuzRevision")?.gameObject,
                };
                r.Base = r.Aguja.localRotation;
                r.Mostrada = Hora(r);
                r.Accion = p.gameObject.AddComponent<AccionRuinas>();
                r.Accion.PuntoInteraccion = p.Find("PuntoInteraccion");
                r.Accion.Objeto = p;
                r.Accion.Radio = 2.2f;
                r.Accion.Texto = () => $"Mover la aguja del reloj {De(r.Simbolo)}  ·  marca {Hora(r):00}";
                r.Accion.Condicion = s => !Completado;
                r.Accion.Accion = s => Avanzar(r);
                Relojes.Add(r);
            }

            Transform central = Buscar(plaza, "Interactivos/A2_CONFIRMAR");
            campana = central.Find("Campana");
            campanaBase = campana.localRotation;
            camConfirmar = central.Find("Camara");
            Confirmar = central.gameObject.AddComponent<AccionRuinas>();
            Confirmar.PuntoInteraccion = central.Find("PuntoInteraccion");
            Confirmar.Objeto = central;
            Confirmar.Radio = 2.4f;
            Confirmar.Texto = () => "Hacer sonar el reloj central";
            Confirmar.Condicion = s => !Completado;
            Confirmar.Accion = s => Comprobar();

            Transform interactivos = Buscar(plaza, "Interactivos");
            PuertaAcueducto = PuertaRuinas.Crear(transform, interactivos, "A2_PUERTA_ACUEDUCTO");
            PuertaArchivo = PuertaRuinas.Crear(transform, interactivos, "A2_PUERTA_ARCHIVO");
        }

        /// <summary>«de la taza», «de la carta», «del farol».</summary>
        public static string De(string s) => s == "farol" ? "del farol" : "de la " + s;
        static string ElLa(string s) => s == "farol" ? "el farol" : "la " + s;

        void NuevoRecuerdo(Transform barrio, string simbolo, string bandera, int hora, string nombre, string[] lineas)
        {
            string id = "A2_" + simbolo.ToUpperInvariant();
            Transform objeto = Buscar(barrio, "Interactivos/" + id);
            var r = new Recuerdo
            {
                Simbolo = simbolo, Bandera = bandera, Hora = hora, Nombre = nombre, Objeto = objeto, Lineas = lineas,
                Escena = Buscar(barrio, "Recuerdos/" + id + "_Recuerdo"), Camara = objeto.Find("Camara"),
            };
            r.Accion = objeto.gameObject.AddComponent<AccionRuinas>();
            r.Accion.PuntoInteraccion = objeto.Find("PuntoInteraccion");
            r.Accion.Objeto = objeto;
            r.Accion.Radio = 2.2f;
            r.Accion.Texto = () => Estado.Tiene(r.Bandera) ? $"Volver a mirar el recuerdo {De(simbolo)}" : $"Tocar {ElLa(simbolo)}";
            r.Accion.Condicion = s => !mirando;
            r.Accion.Accion = s => StartCoroutine(Mirar(r));
            if (r.Escena != null) r.Escena.gameObject.SetActive(false);
            Recuerdos.Add(r);
        }

        public override void AplicarEstadoGuardado()
        {
            foreach (Reloj r in Relojes) { r.Mostrada = Hora(r); PonerAguja(r, r.Mostrada); }
            if (!Completado) return;
            PuertaAcueducto?.Abrir(true);
            PuertaArchivo?.Abrir(true);
        }

        // ---------------------------------------------------------------- recuerdos (ecos narrativos)

        IEnumerator Mirar(Recuerdo r)
        {
            mirando = true;
            Sesion.EmpezarCinematica();
            Renderer[] figuras = r.Escena != null ? r.Escena.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            if (r.Escena != null) r.Escena.gameObject.SetActive(true);
            Fundir(figuras, 0f);
            Bounds b = new Bounds(r.Objeto.position + Vector3.up, Vector3.one);
            // Solo las figuras y el objeto: sin partículas ni halos que se extienden lejos y alejarían la cámara.
            foreach (Renderer f in figuras)
                if (!(f is ParticleSystemRenderer) && f.bounds.extents.magnitude < 4f && Vector3.Distance(f.bounds.center, r.Objeto.position) < 6f)
                    b.Encapsulate(f.bounds);
            Vector3 desde = r.Camara != null ? r.Camara.position : r.Objeto.position + Vector3.up * 2f - r.Objeto.forward * 3f;
            // La escena del recuerdo entera (figuras y objeto) por encima del cuadro de texto, sin paredes delante.
            Sesion.Encuadre.Enfocar(b, desde, 1.2f, -1f, true);
            SonidosRuinas.Tocar("eco", 0.8f);
            for (float t = 0f; t < 1.3f; t += Time.deltaTime) { Fundir(figuras, t / 1.3f); yield return null; }
            Fundir(figuras, 1f);
            bool terminado = false;
            var lineas = new List<LineaRuinas>();
            foreach (string l in r.Lineas) lineas.Add(new LineaRuinas("", l));
            if (!Sesion.Hud.AbrirConversacion(lineas, () => terminado = true)) terminado = true;
            while (!terminado) yield return null;
            for (float t = 0f; t < 0.9f; t += Time.deltaTime) { Fundir(figuras, 1f - t / 0.9f); yield return null; }
            if (r.Escena != null) r.Escena.gameObject.SetActive(false);
            Sesion.Encuadre.Soltar();
            Sesion.TerminarCinematica();
            mirando = false;
            Estado.Activar(r.Bandera, C.PuntoSeguro("CP_Z03_Placita"));
            if (RecuerdosVistos == 3 && !Completado)
                Sesion.Hud.Avisar("Ya tienes los tres recuerdos de Mara. Los relojes de la plaza llevan sus mismos símbolos.");
        }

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

        // ---------------------------------------------------------------- relojes

        public int Hora(Reloj r) => Estado.Valor(C.HoraReloj(r.Simbolo), 0);

        public static int Siguiente(int hora)
        {
            int i = System.Array.IndexOf(Marcas, hora);
            return Marcas[(i + 1) % Marcas.Length];
        }

        public void Avanzar(Reloj r)
        {
            if (Completado) return;
            int nueva = Siguiente(Hora(r));
            Estado.PonerValor(C.HoraReloj(r.Simbolo), nueva);
            // Un pedestal señalado se apaga en cuanto se corrige su aguja: la revisión es suya, no de todos.
            if (r.Revision != null) r.Revision.SetActive(false);
            SonidosRuinas.Tocar("tic", 0.9f);
        }

        void PonerAguja(Reloj r, float hora) => r.Aguja.localRotation = r.Base * Quaternion.Euler(0f, 0f, -15f * hora);

        void Comprobar()
        {
            if (Completado) return;
            int vistos = RecuerdosVistos;
            if (vistos < 3)
            {
                SonidosRuinas.Tocar("revision", 0.8f);
                Sesion.Hud.Avisar($"La campana no responde. Aún faltan recuerdos del barrio por reunir ({vistos} de 3).");
                return;
            }
            Intentos++;
            bool todos = true;
            foreach (Reloj r in Relojes)
            {
                bool bien = Hora(r) == r.Solucion;
                todos &= bien;
                if (r.Revision != null) r.Revision.SetActive(!bien);
            }
            if (todos) { StartCoroutine(Completar()); return; }
            campanaTiempo = 0f;
            SonidosRuinas.Tocar("revision", 0.9f);
            Sesion.Hud.Avisar("La campana suena apagada. Los pedestales que se iluminan no marcan la hora de su recuerdo.");
        }

        IEnumerator Completar()
        {
            Sesion.EmpezarCinematica();
            Sesion.Hud.SetIndicacion(null);
            Estado.Activar(C.A2, C.PuntoSeguro("CP_Z05_Centro"));
            campanaTiempo = 0f;
            SonidosRuinas.Tocar("campana", 1f);
            if (camConfirmar != null) Sesion.Encuadre.Mostrar(camConfirmar);
            yield return new WaitForSeconds(2.2f);
            PuertaAcueducto?.Abrir(false);
            PuertaArchivo?.Abrir(false);
            yield return new WaitForSeconds(1.6f);
            Sesion.Encuadre.Soltar();
            Sesion.TerminarCinematica();
            Sesion.Hud.Avisar("La campana vuelve a sonar. Mara: «Primero el desayuno, luego la carta, al final los faroles… Ya me acuerdo.» Se abren las puertas del Acueducto y del Archivo.");
        }

        void Update()
        {
            if (Sesion == null || !Sesion.Lista) return;
            // Agujas: giro corto hasta la marca guardada.
            foreach (Reloj r in Relojes)
            {
                float meta = Hora(r);
                if (meta < r.Mostrada - 0.01f) meta += 24f;
                if (Mathf.Abs(meta - r.Mostrada) > 0.01f)
                {
                    r.Mostrada = Mathf.MoveTowards(r.Mostrada, meta, Time.deltaTime * 14f);
                    if (r.Mostrada >= 24f) r.Mostrada -= 24f;
                    PonerAguja(r, r.Mostrada);
                }
            }
            // Campana: balanceo en X local que se apaga (corto si es un error, largo si es la solución).
            if (campanaTiempo >= 0f)
            {
                campanaTiempo += Time.deltaTime;
                float largo = Completado ? 5f : 1.4f, amplitud = Completado ? 18f : 6f;
                float a = amplitud * Mathf.Sin(campanaTiempo * 5f) * Mathf.Clamp01(1f - campanaTiempo / largo);
                campana.localRotation = campanaBase * Quaternion.Euler(a, 0f, 0f);
                if (campanaTiempo > largo) { campanaTiempo = -1f; campana.localRotation = campanaBase; }
            }
            if (!Estado.Tiene(C.A2Plaza) && DistanciaPlana(Pos, new Vector3(0f, 48f, 330f)) < 24f && Mathf.Abs(Pos.y - 48f) < 3f)
                Estado.Activar(C.A2Plaza);
        }

        // ---------------------------------------------------------------- Mara

        LineaRuinas[] Lineas()
        {
            const string M = "Mara", T = HudRuinas.Protagonista;
            if (Completado) return new[]
            {
                new LineaRuinas(M, "El desayuno, la despedida, la evacuación. Así fue. Gracias por devolverme el orden."),
                new LineaRuinas(M, "Al este de la plaza está el acueducto. Nerea cuidaba el agua; quizá ella también te espere."),
            };
            if (Estado.Tiene(C.A2Mara))
            {
                if (RecuerdosVistos == 3) return new[]
                {
                    new LineaRuinas(M, "Los relojes de la plaza llevan los mismos símbolos que mis cosas. Si cada uno marca su hora, la campana volverá a sonar."),
                };
                return new[]
                {
                    new LineaRuinas(M, "La taza, la carta, el farol. Cada casa guarda uno, bajo su símbolo. Yo ya no sé el orden; las cosas sí."),
                };
            }
            return new[]
            {
                new LineaRuinas(M, "¿Has visto a mi familia? No… no puede ser. Se fueron hace tanto."),
                new LineaRuinas(M, "Aquel día pasaron tres cosas. Lo sé porque las guardé: una taza, una carta y un farol. Pero ya no sé en qué orden."),
                new LineaRuinas(M, "A veces creo que la carta fue lo último. Otras, que fue lo primero. Y el farol… el farol pudo ser por la mañana."),
                new LineaRuinas(T, "¿Dónde están esas cosas?"),
                new LineaRuinas(M, "En las casas, cada una bajo su símbolo. Si las miras, quizá te enseñen la hora. Y en la plaza, los relojes… los relojes nunca se equivocaban."),
            };
        }

        // ---------------------------------------------------------------- objetivo, destino, pistas

        Recuerdo FaltaMasCercano()
        {
            Recuerdo mejor = null;
            float d = float.MaxValue;
            foreach (Recuerdo r in Recuerdos)
            {
                if (Estado.Tiene(r.Bandera)) continue;
                float dd = DistanciaPlana(Pos, r.Accion.Punto);
                if (dd < d) { d = dd; mejor = r; }
            }
            return mejor;
        }

        public override string Objetivo()
        {
            if (Completado) return "Sigue hacia el Acueducto de los Ecos, por la puerta este de la plaza.";
            int vistos = RecuerdosVistos;
            if (!Estado.Tiene(C.A2Mara) && vistos == 0) return "Busca a Mara en la placita del Barrio Perdido.";
            if (vistos < 3) return $"Encuentra los recuerdos del barrio: la taza, la carta y el farol ({vistos} de 3).";
            return "Ajusta los tres relojes de la plaza y confírmalos en el reloj central.";
        }

        public override Vector3? Destino()
        {
            if (Completado) return new Vector3(54f, 48f, 325f);
            if (!Estado.Tiene(C.A2Mara) && RecuerdosVistos == 0) return mara.Find("PuntoDialogo").position;
            Recuerdo falta = FaltaMasCercano();
            if (falta != null) return falta.Accion.Punto;
            return Confirmar.Punto;
        }

        public override string[] Pistas()
        {
            if (Completado) return new[] { "El Acueducto de los Ecos está al este de la plaza, tras la puerta que acaba de abrirse." };
            if (!Estado.Tiene(C.A2Mara) && RecuerdosVistos == 0) return new[]
            {
                "Mara espera en la placita del pozo, en el centro del barrio.",
                "Sigue la calle de losas claras desde la entrada del barrio.",
                "[Q] deja una estela hasta Mara.",
            };
            if (RecuerdosVistos < 3) return new[]
            {
                "Cada casa del barrio lleva su símbolo encendido sobre la puerta.",
                "Los objetos están dentro de las casas de la taza, la carta y el farol, sobre un pedestal.",
                "[Q] te lleva hasta el recuerdo más cercano que te falta.",
            };
            return new[]
            {
                "Cada reloj lleva en la corona el símbolo de uno de los recuerdos.",
                "Los recuerdos del Cuaderno [Tab] dicen a qué hora ocurrió cada momento.",
                "Mueve cada aguja hasta la marca de su recuerdo y haz sonar el reloj central. Un pedestal iluminado necesita otra hora; los demás ya están bien.",
            };
        }
    }
}
