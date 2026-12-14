using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using C = HuellasDeLuz.Ruinas.ContenidoRuinas;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>
    /// A4 · Las páginas perdidas (Archivo de los Recuerdos, Silas). Documento maestro §09:
    /// tres nichos con un eco de observación cada uno (A4_NICHO_AVISO/EVACUACION/ABANDONO_ANCLA: nube, puerta, casa vacía).
    /// Despertarlo reproduce su escena (A4_NICHO_*_Recuerdo), la anota en el Cuaderno (Páginas) y hace aparecer su página
    /// (A4_PAGINA_*) sobre el atril del nicho, donde se recoge. En el atril central (A4_ATRIL, ranuras 1–3) se colocan,
    /// se retiran y se intercambian sin perderlas; «Comprobar el orden» acepta aviso → evacuación → abandono.
    /// Un orden equivocado no castiga: Silas recuerda que el aviso precedió a la partida y las páginas se quedan donde estaban.
    /// Al acertar se abren A4_PUERTA_PALACIO (galería norte) y Puerta_JardinPalacio (requieren A3 + A4).
    /// Guardado: ruinas.a4.silas, .pista, .eco_*, .pagina_* (recogida), valores ruinas.a4.ranura_1..3 y .completado.
    /// </summary>
    public class A4PaginasPerdidas : AcertijoRuinas
    {
        static readonly int Aparicion = Shader.PropertyToID("_Aparicion");
        public static readonly string[] Simbolos = { "la nube", "la puerta", "la casa vacía" };
        public static readonly string[] Titulos = { "El aviso de la crecida", "La evacuación", "La ciudad abandonada" };

        public sealed class Pagina
        {
            public int Numero;          // 1 aviso, 2 evacuación, 3 abandono (orden de la historia)
            public string Clave;        // aviso, evacuacion, abandono
            public Transform Ancla, Escena, Objeto, PuntoPagina;
            public Vector3 PosNicho;
            public Quaternion GiroNicho;
            public AccionRuinas Eco, Recoger;
            public string[] Lineas;
        }

        public readonly List<Pagina> Paginas = new List<Pagina>();
        public readonly Transform[] Ranuras = new Transform[3];
        public AccionRuinas Atril { get; private set; }
        public AtrilRuinasUI Panel { get; private set; }
        public PuertaRuinas PuertaPalacio { get; private set; }
        public PuertaRuinas PuertaJardin { get; private set; }
        public int Intentos { get; private set; }
        Transform silas, camAtril, camNave;
        MaterialPropertyBlock bloque;
        bool mirando;

        public override string Id => "A4";
        public override string Bandera => C.A4;

        public int Recogidas
        {
            get { int n = 0; foreach (Pagina p in Paginas) if (Estado.Tiene(C.A4Pagina(p.Clave))) n++; return n; }
        }

        /// <summary>Página en la ranura (1–3): 0 vacía, 1 aviso, 2 evacuación, 3 abandono.</summary>
        public int EnRanura(int ranura) => Estado.Valor(C.A4Ranura(ranura), 0);
        public bool Recogida(int pagina) => pagina >= 1 && pagina <= 3 && Estado.Tiene(C.A4Pagina(Paginas[pagina - 1].Clave));
        /// <summary>Ranura (1–3) en la que está una página, o 0 si no está en el atril.</summary>
        public int RanuraDe(int pagina) { for (int r = 1; r <= 3; r++) if (EnRanura(r) == pagina) return r; return 0; }
        public int Colocadas { get { int n = 0; for (int r = 1; r <= 3; r++) if (EnRanura(r) != 0) n++; return n; } }

        public override void Preparar()
        {
            bloque = new MaterialPropertyBlock();
            Transform z = Sesion.Zona("Z06_Archivo");
            silas = Buscar(z, "Personajes/Silas");
            Personaje(silas, "Silas", Lineas, () =>
            {
                Estado.Activar(C.A4Silas, C.PuntoSeguro("CP_Z06_Atril"));
                Estado.Activar(C.A4Pista);
            });

            NuevaPagina(z, 1, "aviso", "AVISO", new[]
            {
                "Nubes negras se amontonan sobre las montañas. El aire huele a lluvia y a piedra mojada.",
                "Un mensajero sube corriendo la escalinata del Archivo y clava un papel empapado en la puerta: «El agua viene. Subid antes de que anochezca».",
                "Alguien lo lee en voz alta. Nadie se mueve todavía.",
            });
            NuevaPagina(z, 2, "evacuacion", "EVACUACION", new[]
            {
                "Las puertas de las casas se abren una tras otra. Las familias salen con faroles y con lo poco que pueden cargar.",
                "Suben en silencio hacia el palacio, por la gran escalinata.",
                "Un niño se vuelve a mirar su casa. Su madre le coge de la mano y sigue subiendo.",
            });
            NuevaPagina(z, 3, "abandono", "ABANDONO", new[]
            {
                "A la mañana siguiente, la niebla cubre la ciudad. El agua ya se ha retirado.",
                "Las mesas siguen puestas y las puertas abiertas, por si acaso. En las calles no queda nadie.",
                "Nadie volvió a encender un farol.",
            });

            Transform atril = Buscar(z, "Interactivos/A4_ATRIL");
            for (int r = 0; r < 3; r++) Ranuras[r] = atril.Find("Ranura_" + (r + 1));
            camAtril = atril.Find("Camara");
            camNave = Buscar(z, "Camaras/A4_CAM_Nave");
            Atril = atril.gameObject.AddComponent<AccionRuinas>();
            Atril.PuntoInteraccion = atril.Find("PuntoInteraccion");
            Atril.Objeto = atril;
            Atril.Radio = 2.4f;
            Atril.Texto = () => Colocadas > 0 || Recogidas > 0 ? "Ordenar las páginas en el atril" : "Mirar el atril de Silas";
            Atril.Condicion = s => !Completado && !Panel.Abierto;
            Atril.Accion = s => AbrirAtril();

            Panel = AtrilRuinasUI.Crear(Sesion.Hud, this);
            Transform interactivos = Buscar(z, "Interactivos");
            PuertaPalacio = PuertaRuinas.Crear(transform, interactivos, "A4_PUERTA_PALACIO");
            PuertaJardin = PuertaRuinas.Crear(transform, Buscar(Sesion.Zona("Z07_Jardines"), "Interactivos"), "Puerta_JardinPalacio");
        }

        void NuevaPagina(Transform z, int numero, string clave, string id, string[] lineas)
        {
            var p = new Pagina
            {
                Numero = numero, Clave = clave, Lineas = lineas,
                Ancla = Buscar(z, $"Anclas/A4_NICHO_{id}_ANCLA"),
                Escena = Buscar(z, $"Recuerdos/A4_NICHO_{id}_Recuerdo"),
                Objeto = Buscar(z, $"Interactivos/A4_PAGINA_{id}"),
                PuntoPagina = Buscar(z, $"Puntos/A4_NICHO_{id}_PuntoPagina"),
            };
            p.PosNicho = p.Objeto.position;
            p.GiroNicho = p.Objeto.rotation;
            if (p.Escena != null) p.Escena.gameObject.SetActive(false);

            p.Eco = p.Ancla.gameObject.AddComponent<AccionRuinas>();
            p.Eco.PuntoInteraccion = p.Ancla.Find("PuntoInteraccion");
            p.Eco.Objeto = p.Ancla;
            p.Eco.Radio = 2.3f;
            p.Eco.Texto = () => Estado.Tiene(C.A4Eco(clave)) ? $"Volver a mirar el eco de {Simbolos[numero - 1]}" : $"Despertar el eco de {Simbolos[numero - 1]}";
            p.Eco.Condicion = s => !mirando;
            p.Eco.Accion = s => StartCoroutine(Mirar(p));

            var punto = new GameObject("Recoger_" + id).transform;
            punto.SetParent(transform, false);
            punto.position = p.PosNicho;
            p.Recoger = punto.gameObject.AddComponent<AccionRuinas>();
            p.Recoger.PuntoInteraccion = p.PuntoPagina;
            p.Recoger.Objeto = p.Objeto;
            p.Recoger.Radio = 2f;
            p.Recoger.Texto = () => $"Recoger la página de {Simbolos[numero - 1]}";
            p.Recoger.Condicion = s => !mirando && Estado.Tiene(C.A4Eco(clave)) && !Estado.Tiene(C.A4Pagina(clave));
            p.Recoger.Accion = s => Recoger(p);
            Paginas.Add(p);
        }

        public override void AplicarEstadoGuardado()
        {
            ColocarPaginas();
            if (!Completado) return;
            PuertaPalacio?.Abrir(true);
            PuertaJardin?.Abrir(true);
        }

        /// <summary>Cada página donde le toca: en su ranura, en su nicho (eco visto, sin recoger) u oculta (la lleva ella).</summary>
        public void ColocarPaginas()
        {
            foreach (Pagina p in Paginas)
            {
                int ranura = 0;
                for (int r = 1; r <= 3; r++) if (EnRanura(r) == p.Numero) ranura = r;
                if (ranura > 0 && Ranuras[ranura - 1] != null)
                {
                    p.Objeto.gameObject.SetActive(true);
                    p.Objeto.SetPositionAndRotation(Ranuras[ranura - 1].position, Ranuras[ranura - 1].rotation);
                }
                else if (Estado.Tiene(C.A4Eco(p.Clave)) && !Estado.Tiene(C.A4Pagina(p.Clave)))
                {
                    p.Objeto.gameObject.SetActive(true);
                    p.Objeto.SetPositionAndRotation(p.PosNicho, p.GiroNicho);
                }
                else p.Objeto.gameObject.SetActive(false);
            }
        }

        // ---------------------------------------------------------------- ecos de los nichos

        IEnumerator Mirar(Pagina p)
        {
            mirando = true;
            Sesion.EmpezarCinematica();
            Renderer[] figuras = p.Escena != null ? p.Escena.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            if (p.Escena != null) p.Escena.gameObject.SetActive(true);
            Fundir(figuras, 0f);
            Bounds b = new Bounds(p.Ancla.position + Vector3.up, Vector3.one);
            foreach (Renderer f in figuras) b.Encapsulate(f.bounds);
            // Encuadre desde detrás de la protagonista, algo elevado, hacia la escena del recuerdo.
            Vector3 punto = p.Eco.Punto;
            Vector3 atras = punto - b.center; atras.y = 0f;
            Vector3 desde = punto + atras.normalized * 2.2f + Vector3.up * 2.1f;
            Sesion.Encuadre.Mostrar(desde, b.center);
            SonidosRuinas.Tocar("eco", 0.8f);
            for (float t = 0f; t < 1.3f; t += Time.deltaTime) { Fundir(figuras, t / 1.3f); yield return null; }
            Fundir(figuras, 1f);
            bool terminado = false;
            var lineas = new List<LineaRuinas>();
            foreach (string l in p.Lineas) lineas.Add(new LineaRuinas("", l));
            if (!Sesion.Hud.AbrirConversacion(lineas, () => terminado = true)) terminado = true;
            while (!terminado) yield return null;
            for (float t = 0f; t < 0.9f; t += Time.deltaTime) { Fundir(figuras, 1f - t / 0.9f); yield return null; }
            if (p.Escena != null) p.Escena.gameObject.SetActive(false);
            Sesion.Encuadre.Soltar();
            Sesion.TerminarCinematica();
            mirando = false;
            bool primera = Estado.Activar(C.A4Eco(p.Clave), C.PuntoSeguro(p.Numero == 2 ? "CP_Z06_Galeria" : "CP_Z06_Atril"));
            ColocarPaginas();
            if (primera && !Estado.Tiene(C.A4Pagina(p.Clave)))
            {
                SonidosRuinas.Tocar("tic", 0.6f);
                Sesion.Hud.Avisar($"Sobre el atril del nicho ha aparecido una página con el símbolo de {Simbolos[p.Numero - 1]}.");
            }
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

        void Recoger(Pagina p)
        {
            if (!Estado.Activar(C.A4Pagina(p.Clave))) return;
            SonidosRuinas.Tocar("tic", 0.8f);
            Audio.AudioDirector.Sfx("hojas", 0.5f);
            ColocarPaginas();
            int n = Recogidas;
            Sesion.Hud.Avisar(n < 3 ? $"Llevas la página de {Simbolos[p.Numero - 1]} ({n} de 3)."
                : "Ya llevas las tres páginas. El atril central espera en la nave.");
        }

        // ---------------------------------------------------------------- atril

        void AbrirAtril()
        {
            if (Completado) return;
            Sesion.Hud.CerrarPaneles();
            if (camAtril != null) Sesion.Encuadre.Mostrar(camAtril);
            Panel.Abrir();
        }

        /// <summary>Lo llama el panel al cerrarse.</summary>
        public void AlCerrarAtril()
        {
            if (!completando) Sesion.Encuadre.Soltar();
        }

        /// <summary>Cambia la página de una ranura por la siguiente que se lleva en la mano (o la deja vacía; la que había
        /// vuelve a la mano). Nunca toca las demás ranuras: lo ya colocado no se mueve y ninguna página se pierde.</summary>
        public void Cambiar(int ranura)
        {
            if (Completado || ranura < 1 || ranura > 3) return;
            int actual = EnRanura(ranura);
            int siguiente = actual;
            for (int i = 0; i < 4; i++)
            {
                siguiente = (siguiente + 1) % 4;
                if (siguiente == 0 || (Recogida(siguiente) && RanuraDe(siguiente) == 0)) break;
            }
            if (siguiente == actual) return;
            Estado.PonerValor(C.A4Ranura(ranura), siguiente);
            SonidosRuinas.Tocar("tic", 0.7f);
            ColocarPaginas();
        }

        /// <summary>Pone una página concreta en una ranura (intercambiando si hace falta). Lo usan el panel y las pruebas.</summary>
        public void Poner(int ranura, int pagina)
        {
            if (Completado || ranura < 1 || ranura > 3 || (pagina != 0 && !Recogida(pagina))) return;
            int actual = EnRanura(ranura);
            for (int r = 1; r <= 3; r++)
                if (r != ranura && pagina != 0 && EnRanura(r) == pagina) Estado.PonerValor(C.A4Ranura(r), actual);
            Estado.PonerValor(C.A4Ranura(ranura), pagina);
            SonidosRuinas.Tocar("tic", 0.7f);
            ColocarPaginas();
        }

        public void RetirarTodas()
        {
            if (Completado) return;
            for (int r = 1; r <= 3; r++) Estado.PonerValor(C.A4Ranura(r), 0);
            ColocarPaginas();
        }

        /// <summary>Comprueba el orden. Devuelve el texto de respuesta para el panel.</summary>
        public string Comprobar()
        {
            if (Completado) return "";
            if (Colocadas < 3)
            {
                SonidosRuinas.Tocar("revision", 0.7f);
                return Recogidas < 3
                    ? $"Faltan páginas. Llevas {Recogidas} de 3: las demás siguen en los nichos del Archivo."
                    : "Coloca las tres páginas antes de comprobar el orden.";
            }
            Intentos++;
            if (EnRanura(1) == 1 && EnRanura(2) == 2 && EnRanura(3) == 3)
            {
                StartCoroutine(Completar());
                return "";
            }
            SonidosRuinas.Tocar("revision", 0.9f);
            return EnRanura(1) != 1
                ? "Silas niega despacio: «El aviso precedió a la partida. Todo empezó con aquella nube.»"
                : "Silas niega despacio: «Nadie abandona una ciudad antes de dejarla. Lee otra vez lo que pasó después del aviso.»";
        }

        bool completando;

        IEnumerator Completar()
        {
            completando = true;
            Panel.Cerrar();
            Sesion.EmpezarCinematica();
            Sesion.Hud.SetIndicacion(null);
            Estado.Activar(C.A4, C.PuntoSeguro("CP_Z06_Atril"));
            SonidosRuinas.Tocar("sello", 1f);
            if (camAtril != null) Sesion.Encuadre.Mostrar(camAtril);
            yield return new WaitForSeconds(2f);
            if (camNave != null) Sesion.Encuadre.Mostrar(camNave);
            PuertaPalacio?.Abrir(false);
            PuertaJardin?.Abrir(true);
            yield return new WaitForSeconds(2.4f);
            Sesion.Encuadre.Soltar();
            Sesion.TerminarCinematica();
            completando = false;
            Sesion.Hud.Avisar("Silas lee el relato entero, en voz baja. «Ahora sí.» La puerta de la galería norte se abre hacia el Palacio de los Ecos.");
        }

        // ---------------------------------------------------------------- Silas

        LineaRuinas[] Lineas()
        {
            const string S = "Silas", T = HudRuinas.Protagonista;
            if (Completado) return new[]
            {
                new LineaRuinas(S, "Aviso, evacuación, abandono. Ahora lo leo entero, y por primera vez no busco otro final."),
                new LineaRuinas(S, "Comprender no cambia lo que pasó. Pero ya no me retiene aquí. La puerta del palacio está abierta: ve tú primero."),
            };
            if (Estado.Tiene(C.A4Silas))
            {
                if (Recogidas == 3) return new[]
                {
                    new LineaRuinas(S, "Ya las tienes todas. Ponlas en el atril como ocurrieron: primero lo que se avisó, después lo que se hizo, al final lo que quedó."),
                };
                return new[]
                {
                    new LineaRuinas(S, "La nube, la puerta, la casa vacía. Cada nicho guarda una."),
                    new LineaRuinas(S, "Si las pones mal, no pasa nada: se pueden retirar. Las páginas tienen paciencia; yo también."),
                };
            }
            return new[]
            {
                new LineaRuinas(S, "Pasa, pasa. Aquí dentro el agua no llegó nunca… solo el silencio."),
                new LineaRuinas(S, "Soy Silas. Escribí el relato de cómo cayó la ciudad, para que nadie lo olvidara. Tres páginas: lo que se avisó, lo que se hizo, lo que quedó."),
                new LineaRuinas(S, "Y las he perdido. Se me fueron a los nichos del Archivo, y ahora cada una repite su recuerdo sola, sin las otras."),
                new LineaRuinas(T, "¿Importa el orden, si todo terminó igual?"),
                new LineaRuinas(S, "Sin orden, un relato es solo ruido. Y el ruido no deja descansar a nadie."),
                new LineaRuinas(S, "Busca la nube, la puerta y la casa vacía, y trae sus páginas a este atril. El aviso precedió a la partida: eso lo recuerdo bien."),
            };
        }

        // ---------------------------------------------------------------- objetivo, destino, pistas

        Pagina Pendiente()
        {
            Pagina mejor = null;
            float d = float.MaxValue;
            foreach (Pagina p in Paginas)
            {
                if (Estado.Tiene(C.A4Pagina(p.Clave))) continue;
                Vector3 meta = Estado.Tiene(C.A4Eco(p.Clave)) ? p.Recoger.Punto : p.Eco.Punto;
                float dd = DistanciaPlana(Pos, meta) + Mathf.Abs(Pos.y - meta.y) * 3f;
                if (dd < d) { d = dd; mejor = p; }
            }
            return mejor;
        }

        public override string ClaveAyuda => Id + ":" + (Estado.Tiene(C.A4Silas) ? 1 : 0) + ":" + Recogidas;

        public override string Objetivo()
        {
            if (Completado) return "Sube a la galería norte y cruza la puerta del Palacio de los Ecos.";
            if (!Estado.Tiene(C.A4Silas) && Recogidas == 0) return "Habla con Silas, junto al atril central del Archivo.";
            if (Recogidas < 3) return $"Encuentra las páginas perdidas en los nichos del Archivo ({Recogidas} de 3).";
            return "Coloca las tres páginas en el atril en el orden en que ocurrieron.";
        }

        public override Vector3? Destino()
        {
            if (Completado) return new Vector3(-110f, 73f, 504f);
            if (!Estado.Tiene(C.A4Silas) && Recogidas == 0) return silas.Find("PuntoDialogo").position;
            Pagina p = Pendiente();
            if (p != null) return Estado.Tiene(C.A4Eco(p.Clave)) ? p.Recoger.Punto : p.Eco.Punto;
            return Atril.Punto;
        }

        public override string[] Pistas()
        {
            if (Completado) return new[] { "La puerta del Palacio está en la galería norte del Archivo, arriba. Las escaleras están en las naves laterales." };
            if (!Estado.Tiene(C.A4Silas) && Recogidas == 0) return new[]
            {
                "Silas está en la nave central, junto al atril.",
                "[Q] deja una estela hasta Silas.",
            };
            if (Recogidas < 3) return new[]
            {
                "Tres nichos con su símbolo: la nube y la casa vacía en la planta baja; la puerta, arriba, en la galería este.",
                "Despierta el eco del nicho y recoge la página que aparece sobre su atril.",
                "[Q] te lleva al nicho más cercano que te falta.",
            };
            return new[]
            {
                "Lee las páginas en el Cuaderno [Tab], categoría Páginas. Cuentan un solo día, de principio a fin.",
                "«El aviso precedió a la partida.» Después de partir, la ciudad quedó vacía.",
                "En el atril: la nube en la primera ranura, la puerta en la segunda, la casa vacía en la tercera.",
            };
        }
    }
}
