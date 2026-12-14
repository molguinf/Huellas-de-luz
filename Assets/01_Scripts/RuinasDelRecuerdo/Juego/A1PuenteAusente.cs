using System.Collections;
using UnityEngine;
using C = HuellasDeLuz.Ruinas.ContenidoRuinas;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>
    /// A1 · El puente ausente (Puente Quebrado, Elian). Documento maestro §06:
    /// tres tramos rotos (A1_TRAMO_01..03), cada uno con su estela, activada desde suelo firme (estribo, descanso 1,
    /// descanso 2). Cada eco dura 25 s, avisa a los 8 s y sostiene a la protagonista hasta que pisa el siguiente descanso.
    /// Orden físico 1 → 2 → 3. En la orilla norte, A1_SELLO estabiliza los tres tramos (restaurados para siempre) y abre
    /// Puerta_Barrio. Una caída devuelve al último descanso firme (RegresoRuinas). Nunca es una sola interacción.
    /// Estados guardados: ruinas.a1.elian, .pista, .descanso1, .descanso2, .orilla, .completado.
    /// </summary>
    public class A1PuenteAusente : AcertijoRuinas
    {
        public const string Pista = "No intentes recordar todo de una vez; alcanza primero la siguiente piedra.";
        static readonly string[] Ordinal = { "primer", "segundo", "tercer" };
        // Cotas reales (RuinasMapa): tramos z 66–78, 84–96, 102–114; descansos 78–84 y 96–102; cabeza norte desde 114.
        static readonly float[] TramoZ0 = { 66f, 84f, 102f }, TramoZ1 = { 78f, 96f, 114f };
        const float Y = 12f;

        public readonly EcoDelPasado[] Tramos = new EcoDelPasado[3];
        public readonly AnclaEco[] Anclas = new AnclaEco[3];
        public PuertaRuinas PuertaBarrio { get; private set; }
        public AccionRuinas Sello { get; private set; }
        Transform elian, disco, camLateral;
        float giroDisco;

        public override string Id => "A1";
        public override string Bandera => C.A1;
        public Vector3 PuntoSello => Sello.Punto;
        public static Vector3 Descanso(int k) => new Vector3(-0.6f, Y, k == 0 ? 81f : 99f);
        public static Vector3 CabezaNorte => new Vector3(0f, Y, 118.5f);

        public override void Preparar()
        {
            Transform z = Sesion.Zona("Z02_Puente");
            for (int k = 0; k < 3; k++)
            {
                string id = $"A1_TRAMO_0{k + 1}";
                Tramos[k] = EcoDelPasado.Crear(transform, id, $"El {Ordinal[k]} tramo", z, Sesion.Protagonista);
                Anclas[k] = AnclaEco.Instalar(Buscar(z, $"Anclas/{id}_ANCLA"), Tramos[k], $"Recordar el {Ordinal[k]} tramo");
                int kk = k;
                Anclas[k].Activada += a => AlActivar(kk);
            }
            elian = Buscar(z, "Personajes/Elian");
            Personaje(elian, "Elian", Lineas, () => { Estado.Activar(C.A1Elian); Estado.Activar(C.A1Pista); });
            PuertaBarrio = PuertaRuinas.Crear(transform, Buscar(z, "Interactivos"), "Puerta_Barrio");
            Transform sello = Buscar(z, "Interactivos/A1_SELLO");
            disco = sello.Find("Disco");
            Sello = sello.gameObject.AddComponent<AccionRuinas>();
            Sello.PuntoInteraccion = sello.Find("PuntoInteraccion");
            Sello.Objeto = sello;
            Sello.Radio = 2.4f;
            Sello.Texto = () => "Poner la mano sobre el sello de Elian";
            Sello.Condicion = s => !Completado;
            Sello.Accion = s => StartCoroutine(Estabilizar());
            camLateral = Buscar(z, "Camaras/A1_CAM_LateralEste");
        }

        public override void AplicarEstadoGuardado()
        {
            if (!Completado) return;
            foreach (EcoDelPasado t in Tramos) t.Restaurar(true);
            PuertaBarrio?.Abrir(true);
        }

        LineaRuinas[] Lineas()
        {
            const string E = "Elian", T = HudRuinas.Protagonista;
            if (Completado) return new[]
            {
                new LineaRuinas(E, "Lo he visto entero otra vez. Aquella noche no pude salvarlo… pero hoy ha vuelto a unir las dos orillas."),
                new LineaRuinas(E, "Mara vive al otro lado, en el barrio. Ella también perdió el orden de las cosas. Ve con cuidado."),
            };
            if (Estado.Tiene(C.A1Elian)) return new[]
            {
                new LineaRuinas(E, Pista),
                new LineaRuinas(E, "Cada estela guarda un solo tramo. Cruza hasta el descanso y despierta allí la siguiente. Mi sello está en la otra orilla."),
            };
            return new[]
            {
                new LineaRuinas(E, "¿Vienes del Atrio? Entonces Iriel ya te enseñó a escuchar a las piedras."),
                new LineaRuinas(E, "Yo levanté este puente. Cuando la ciudad empezó a caer quise sostenerlo entero, todo a la vez… y se me fue de las manos, tramo a tramo."),
                new LineaRuinas(T, "¿Se puede cruzar?"),
                new LineaRuinas(E, "Se puede recordar. Pero " + char.ToLowerInvariant(Pista[0]) + Pista.Substring(1)),
                new LineaRuinas(E, "Cada estela guarda un solo tramo, y solo un rato. Los descansos son firmes: ahí puedes respirar."),
                new LineaRuinas(E, "En la otra orilla está mi sello. Si llegas, ponle la mano: lo que hayas recordado se quedará en pie."),
            };
        }

        void AlActivar(int k)
        {
            if (Tramos[k].VecesRecordado == 1)
                Sesion.Hud.Avisar(k == 0 ? "El primer tramo vuelve, solo él. Cruza hasta el descanso antes de que se apague."
                    : $"El {Ordinal[k]} tramo recuerda su forma. Alcanza la siguiente piedra.");
            else Sesion.Hud.Avisar($"El {Ordinal[k]} tramo vuelve a sostenerse.");
        }

        /// <summary>0 = estribo sur (o antes), 1 = descanso 1, 2 = descanso 2, 3 = orilla norte; −1 = sobre un tramo.</summary>
        public int Tramo(Vector3 p)
        {
            if (p.z < TramoZ0[0] || p.y < Y - 4f) return 0;
            if (p.z >= TramoZ1[2]) return 3;
            for (int k = 0; k < 3; k++) if (p.z >= TramoZ0[k] && p.z < TramoZ1[k]) return -1 - k;
            return p.z < TramoZ0[1] ? 1 : 2;
        }

        void Update()
        {
            if (Sesion == null || !Sesion.Lista) return;
            if (Completado)
            {
                // El disco del sello gira despacio: el puente está fijado.
                if (disco != null) { giroDisco += Time.deltaTime * 12f; disco.localRotation = Quaternion.Euler(0f, giroDisco, 0f); }
                return;
            }
            // La barra muestra el tramo despierto más cercano (el que se pisa o el siguiente), no el más antiguo.
            EcoDelPasado visible = null;
            float cerca = 22f;
            for (int k = 0; k < 3; k++)
            {
                if (!Tramos[k].Recordado) continue;
                float d = DistanciaPlana(Pos, new Vector3(0f, Y, (TramoZ0[k] + TramoZ1[k]) * 0.5f));
                if (d < cerca) { cerca = d; visible = Tramos[k]; }
            }
            if (visible != null)
                Sesion.Hud.MostrarEco(visible.Fraccion, visible.EnAviso || visible.Estado == EcoDelPasado.Fase.Sosteniendo, visible.Nombre);
            if (!Sesion.Protagonista.IsGrounded || Mathf.Abs(Pos.y - Y) > 1f || Mathf.Abs(Pos.x) > 8f) return;
            int s = Tramo(Pos);
            if (s == 1) Estado.Activar(C.A1Descanso1);
            else if (s == 2) Estado.Activar(C.A1Descanso2);
            else if (s == 3 && Pos.z < 135f) Estado.Activar(C.A1Orilla);
        }

        IEnumerator Estabilizar()
        {
            if (Completado) yield break;
            Sesion.EmpezarCinematica();
            Sesion.Hud.SetIndicacion(null);
            SonidosRuinas.Tocar("sello", 0.9f);
            Sesion.Encuadre.Mostrar(camLateral);
            yield return new WaitForSeconds(1.2f);
            // Los tres tramos pasan de recuerdo a piedra, uno tras otro, de sur a norte.
            for (int k = 0; k < 3; k++)
            {
                Tramos[k].Restaurar(false);
                yield return new WaitForSeconds(0.7f);
            }
            Estado.Activar(C.A1, C.PuntoSeguro("CP_Z02_CabezaNorte"));
            yield return new WaitForSeconds(1.6f);
            Sesion.Encuadre.Soltar();
            PuertaBarrio?.Abrir(false);
            Sesion.TerminarCinematica();
            Sesion.Hud.Avisar("El puente queda en piedra. Elian, desde el estribo: «Lo veo entero otra vez.» La puerta del Barrio Perdido se ha abierto.");
        }

        public override string Objetivo()
        {
            if (Completado) return "Cruza la puerta del Barrio Perdido y sigue la senda del acantilado.";
            Vector3 p = Pos;
            bool enPuente = p.z > 50f && p.y > Y - 3f;
            if (!Estado.Tiene(C.A1Elian) && (!enPuente || p.z < TramoZ0[0])) return "Habla con Elian, en el estribo sur del puente.";
            int s = enPuente ? Tramo(p) : 0;
            if (s < 0) return "Sigue cruzando: el descanso siguiente es firme.";
            if (s == 3) return "Pon la mano sobre el sello de Elian, en la orilla norte.";
            if (Tramos[s].Solido) return s == 2 ? "Cruza el tercer tramo hasta la orilla norte." : "Cruza el tramo recordado hasta el descanso firme.";
            return $"Recuerda el {Ordinal[s]} tramo desde su estela.";
        }

        public override Vector3? Destino()
        {
            if (Completado) return new Vector3(-31f, 12f, 141.5f);
            Vector3 p = Pos;
            bool enPuente = p.z > 50f && p.y > Y - 3f;
            if (!Estado.Tiene(C.A1Elian) && (!enPuente || p.z < TramoZ0[0])) return elian.Find("PuntoDialogo").position;
            int s = enPuente ? Tramo(p) : 0;
            if (s < 0) s = -s - 1;   // sobre el tramo k: hacia el siguiente suelo firme
            else if (s == 3) return Sello.Punto;
            else if (!Tramos[s].Solido) return Anclas[s].Punto;
            return s == 2 ? CabezaNorte : Descanso(s);
        }

        public override string[] Pistas()
        {
            if (Tramo(Pos) == 3) return new[]
            {
                "El sello de Elian es el altar redondo de la orilla norte.",
                "Acércate al disco con el símbolo del puente y pulsa [E].",
                "El sello fija en piedra los tres tramos y abre la puerta del Barrio.",
            };
            return new[]
            {
                Pista,
                "Cada estela con el símbolo del puente recuerda un solo tramo. Despiértala, cruza, y busca la estela del descanso siguiente.",
                "Si el tramo parpadea, no te detengas: te sostendrá hasta el descanso. Si se apaga antes de cruzar, vuelve a tocar su estela.",
            };
        }
    }
}
