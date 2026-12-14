using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.Jardines
{
    /// <summary>
    /// A0 · El Sendero de la Luz. Un muro de raíces cierra el desfiladero (z = 214). Tres brotes de luz dormidos en el
    /// bosque (junto al camino, hacia el mirador y en la orilla pasado el puente): cada uno, al despertarlo con E, crece,
    /// abre flores a su alrededor y manda un hilo de luz por el suelo hasta el muro, donde enciende uno de sus tres nudos.
    /// Con los tres, las raíces se recogen hacia las paredes, florece el desfiladero y el sendero se ilumina.
    /// Objetos: Z2_Sendero/Acertijos/A0_BroteN y A0_MuroRaices (ver JardinesAcertijos). Olmo (Z1) lo explica; Bruno es opcional.
    /// </summary>
    public class A0SenderoDeLuz : AcertijoJardines
    {
        class Brote
        {
            public Transform raiz, capullo;
            public List<Material> luzCapullo, tallo, flores, hilo, halo;
            public Light luz;
            public bool despierto;
        }

        readonly Brote[] brotes = new Brote[3];
        readonly List<Transform> raices = new List<Transform>();
        readonly List<Vector3> escalaRaiz = new List<Vector3>();
        readonly List<Vector3> posRaiz = new List<Vector3>();
        readonly Transform[] nudoT = new Transform[3];
        readonly List<Material>[] nudos = new List<Material>[3];
        List<Material> floresMuro, floresSendero;
        Collider bloqueo;
        Light luzMuro;
        Transform muro, olmo, bruno, camMuro, camSendero;
        readonly Transform[] camBrote = new Transform[3];
        bool abriendo;

        public override string Id => "A0";
        public override string Bandera => ContenidoJardines.A0;
        public int Despiertos { get { int n = 0; for (int i = 1; i <= 3; i++) if (Estado.Tiene(ContenidoJardines.A0Brote(i))) n++; return n; } }
        public bool MuroAbierto => bloqueo != null && !bloqueo.enabled;
        public bool Abriendo => abriendo;

        public override void Preparar()
        {
            Transform z1 = Sesion.Zona("Z1_Bosque"), z2 = Sesion.Zona("Z2_Sendero");
            Transform acertijos = Buscar(z2, "Acertijos");
            Transform camaras = Buscar(z2, "Camaras");
            for (int i = 0; i < 3; i++)
            {
                int n = i + 1;
                var b = new Brote { raiz = Buscar(acertijos, "A0_Brote" + n) };
                b.capullo = b.raiz.Find("Capullo");
                b.luzCapullo = Propios(b.capullo, "_Encendido");
                b.tallo = Propios(b.raiz.Find("Tallo"), "_Crecimiento");
                b.flores = Propios(b.raiz.Find("Flores"), "_Crecimiento");
                b.hilo = Propios(b.raiz.Find("Hilo"), "_Avance");
                b.halo = Propios(b.raiz.Find("Halo"), "_Encendido");
                Transform l = b.raiz.Find("Luz");
                b.luz = l != null ? l.GetComponent<Light>() : null;
                brotes[i] = b;
                camBrote[i] = camaras.Find("A0_CAM_Brote" + n);

                var accion = b.raiz.gameObject.AddComponent<AccionJardines>();
                accion.PuntoInteraccion = b.raiz.Find("PuntoInteraccion");
                accion.Objeto = b.capullo;
                accion.Radio = 2.6f;
                accion.Texto = () => "Despertar el brote de luz";
                accion.Condicion = s => !Estado.Tiene(ContenidoJardines.A0Brote(n)) && !s.EnCinematica;
                accion.Accion = s => StartCoroutine(Despertar(n));
                Dormido(b);
            }

            muro = Buscar(acertijos, "A0_MuroRaices");
            foreach (Transform h in muro)
                if (h.name.StartsWith("Raiz_")) { raices.Add(h); escalaRaiz.Add(h.localScale); posRaiz.Add(h.position); }
            for (int i = 0; i < 3; i++) { nudoT[i] = muro.Find("Nudo_" + (i + 1)); nudos[i] = Propios(nudoT[i], "_Encendido"); Fijar(nudos[i], "_Encendido", 0f); }
            floresMuro = Propios(muro.Find("Flores"), "_Crecimiento");
            floresSendero = Propios(muro.Find("FloresSendero"), "_Crecimiento");
            Fijar(floresMuro, "_Crecimiento", 0f);
            Fijar(floresSendero, "_Crecimiento", 0f);
            Transform blq = muro.Find("Bloqueo");
            bloqueo = blq != null ? blq.GetComponent<Collider>() : null;
            Transform lm = muro.Find("Luz_Muro");
            luzMuro = lm != null ? lm.GetComponent<Light>() : null;
            Encender(luzMuro, 0f);
            camMuro = camaras.Find("A0_CAM_Muro");
            camSendero = camaras.Find("A0_CAM_Sendero");

            var mirar = muro.gameObject.AddComponent<AccionJardines>();
            mirar.PuntoInteraccion = muro.Find("PuntoInteraccion");
            mirar.Objeto = muro;
            mirar.Radio = 3.2f;
            mirar.Texto = () => "Tocar las raíces";
            mirar.Condicion = s => !Completado && !abriendo;
            mirar.Accion = s => s.Conversar(camMuro, LineasMuro(), () => Estado.Activar(ContenidoJardines.A0Muro));

            olmo = Buscar(Buscar(z1, "Personajes"), "Olmo");
            Personaje(olmo, "Olmo", LineasOlmo, () => Estado.Activar(ContenidoJardines.A0Olmo));
            bruno = Buscar(Buscar(z2, "Personajes"), "Bruno");
            Personaje(bruno, "Bruno", LineasBruno, () => Estado.Activar(ContenidoJardines.Bruno));
        }

        void Dormido(Brote b)
        {
            Fijar(b.luzCapullo, "_Encendido", 0f);
            Fijar(b.tallo, "_Crecimiento", 0f);
            Fijar(b.flores, "_Crecimiento", 0f);
            Fijar(b.hilo, "_Avance", 0f);
            Fijar(b.halo, "_Encendido", 0.55f);
            FijarEscala(b.capullo, 1f);
            Encender(b.luz, 0.35f);
        }

        void Abierto(Brote b, int i)
        {
            b.despierto = true;
            Fijar(b.luzCapullo, "_Encendido", 1f);
            Fijar(b.tallo, "_Crecimiento", 1f);
            Fijar(b.flores, "_Crecimiento", 1f);
            Fijar(b.hilo, "_Avance", 1f);
            Asentar(b.hilo, 1f);
            Fijar(b.halo, "_Encendido", 1f);
            FijarEscala(b.capullo, 0.0001f);
            Encender(b.luz, 1.6f);
            Fijar(nudos[i], "_Encendido", 1f);
        }

        /// <summary>Raíz i recogida en fracción k: se encoge hacia su ancla y se mete en su pared hasta desaparecer.</summary>
        void Recoger(int i, float k, float temblor = 1f)
        {
            Vector3 e = escalaRaiz[i];
            Transform r = raices[i];
            r.localScale = new Vector3(e.x * Mathf.Lerp(1f, 0.35f, k) * temblor, e.y * Mathf.Lerp(1f, 0.35f, k), e.z * Mathf.Lerp(1f, 0.02f, k));
            r.position = posRaiz[i] - r.forward * 2.2f * k;
            r.gameObject.SetActive(k < 0.999f);
        }

        /// <summary>Hilo que ya ha llegado: se queda como un rastro de luz tenue, no como una raya brillante.</summary>
        static void Asentar(List<Material> hilo, float k)
        {
            foreach (Material m in hilo) if (m != null) m.SetFloat("_Intensidad", Mathf.Lerp(3.2f, 0.9f, k));
        }

        void MuroFinal()
        {
            for (int i = 0; i < raices.Count; i++) Recoger(i, 1f);
            for (int i = 0; i < 3; i++) if (nudoT[i] != null) nudoT[i].gameObject.SetActive(false);
            if (bloqueo != null) bloqueo.enabled = false;
            Fijar(floresMuro, "_Crecimiento", 1f);
            Fijar(floresSendero, "_Crecimiento", 1f);
            for (int i = 0; i < 3; i++) Fijar(nudos[i], "_Encendido", 1f);
            Encender(luzMuro, 1.4f);
        }

        public override void AplicarEstadoGuardado()
        {
            for (int i = 0; i < 3; i++)
                if (Estado.Tiene(ContenidoJardines.A0Brote(i + 1))) Abierto(brotes[i], i);
            if (Completado) MuroFinal();
            else if (Despiertos == 3) StartCoroutine(AbrirMuro());   // guardado justo entre el tercer brote y el muro
        }

        // ---------------------------------------------------------------- despertar

        IEnumerator Despertar(int n)
        {
            int i = n - 1;
            Brote b = brotes[i];
            if (b.despierto) yield break;
            b.despierto = true;
            Estado.Activar(ContenidoJardines.A0Brote(n));
            Sesion.EmpezarCinematica();
            Encuadrar(camBrote[i]);
            SonidosJardines.Tocar("brote", 0.8f);
            // El capullo se enciende y se abre; el tallo y la flor crecen; alrededor se abren flores.
            yield return Animar(0.9f, k => { Fijar(b.luzCapullo, "_Encendido", k); FijarEscala(b.capullo, 1f + 0.35f * k); Encender(b.luz, Mathf.Lerp(0.35f, 2.4f, k)); Fijar(b.halo, "_Encendido", Mathf.Lerp(0.55f, 1.4f, k)); });
            SonidosJardines.Tocar("crecer", 0.6f);
            yield return Animar(2.4f, k =>
            {
                Fijar(b.tallo, "_Crecimiento", k);
                Fijar(b.flores, "_Crecimiento", Mathf.Clamp01(k * 1.3f - 0.2f));
                FijarEscala(b.capullo, Mathf.Lerp(1.35f, 0f, Mathf.Clamp01(k * 2f)));
                Encender(b.luz, Mathf.Lerp(2.4f, 1.6f, k));
                Fijar(b.halo, "_Encendido", Mathf.Lerp(1.4f, 1f, k));
            });
            Sesion.Encuadre.Soltar();
            Sesion.TerminarCinematica();
            // El hilo de luz viaja hasta el muro (sin detener a la protagonista) y enciende su nudo.
            yield return Animar(4.5f, k => Fijar(b.hilo, "_Avance", k));
            yield return Animar(0.8f, k => Fijar(nudos[i], "_Encendido", k));
            yield return Animar(2.5f, k => Asentar(b.hilo, k));
            int quedan = 3 - Despiertos;
            if (quedan > 0)
                Sesion.Hud.Avisar(quedan == 2 ? "Un hilo de luz corre hacia el desfiladero. Quedan dos brotes dormidos." : "Otro hilo de luz llega al muro. Queda un brote.");
            else if (!Completado && !abriendo) StartCoroutine(AbrirMuro());
        }

        IEnumerator AbrirMuro()
        {
            if (abriendo) yield break;
            abriendo = true;
            // Si los hilos todavía viajan, se espera a que lleguen.
            yield return Esperar(0.6f);
            Sesion.EmpezarCinematica();
            Sesion.Hud.SetIndicacion(null);
            Encuadrar(camMuro);
            for (int i = 0; i < 3; i++) Fijar(nudos[i], "_Encendido", 1f);
            yield return Animar(1.2f, k => Encender(luzMuro, 2.2f * k));
            SonidosJardines.Tocar("crecer", 0.9f);
            // Cada raíz se recoge hacia su pared, unas antes que otras.
            float duracion = 3.2f;
            for (float t = 0; t < duracion; t += Time.deltaTime)
            {
                for (int i = 0; i < raices.Count; i++)
                {
                    float retraso = (i % 6) * 0.08f;
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t / duracion - retraso) / 0.6f));
                    Recoger(i, k, 1f + 0.03f * Mathf.Sin(t * 30f + i) * (1f - k));
                }
                Fijar(floresMuro, "_Crecimiento", Mathf.Clamp01(t / duracion * 1.2f - 0.2f));
                for (int i = 0; i < 3; i++) if (nudoT[i] != null) nudoT[i].localScale = Vector3.one * Mathf.Max(0.001f, 1f - t / duracion * 1.5f);
                yield return null;
            }
            MuroFinal();
            Estado.Activar(ContenidoJardines.A0);
            Encuadrar(camSendero);
            SonidosJardines.Tocar("brote", 0.7f);
            yield return Animar(3.4f, k => Fijar(floresSendero, "_Crecimiento", k));
            yield return Esperar(0.6f);
            Sesion.Encuadre.Soltar();
            Sesion.TerminarCinematica();
            Encender(luzMuro, 1.4f);
            abriendo = false;
        }

        // ---------------------------------------------------------------- objetivo y ayuda

        public override string Objetivo()
        {
            int n = Despiertos;
            if (!Estado.Tiene(ContenidoJardines.A0Olmo) && n == 0) return "Habla con el jardinero que espera junto al camino.";
            if (n < 3) return $"Despierta los brotes de luz dormidos del bosque ({n}/3).";
            return "Las raíces se están recogiendo...";
        }

        public override Vector3? Destino()
        {
            if (!Estado.Tiene(ContenidoJardines.A0Olmo) && Despiertos == 0) return olmo.Find("PuntoDialogo").position;
            Vector3? mejor = null;
            float d = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                if (Estado.Tiene(ContenidoJardines.A0Brote(i + 1))) continue;
                Vector3 p = brotes[i].raiz.Find("PuntoInteraccion").position;
                float dist = DistanciaPlana(p, Pos);
                if (dist < d) { d = dist; mejor = p; }
            }
            return mejor ?? MundoJardines.Suelo(MundoJardines.MuroRaices) + Vector3.back * 3f;
        }

        public override string[] Pistas()
        {
            if (!Estado.Tiene(ContenidoJardines.A0Olmo) && Despiertos == 0)
                return new[] { "Un hombre mayor espera junto al camino, cerca de donde llegaste.", "El jardinero está a la derecha del sendero, a pocos pasos del inicio." };
            return new[]
            {
                "Los brotes laten con una luz dorada, como una gota cerrada. Acércate a uno y pulsa E.",
                "Uno está junto al camino, a la izquierda, antes del mirador. Otro al final del sendero del mirador, al este. El tercero, en la orilla del arroyo, al oeste, pasado el puente de tronco.",
                "Sigue la estela dorada: lleva al brote dormido más cercano.",
            };
        }

        // ---------------------------------------------------------------- conversaciones

        LineaJardines[] LineasOlmo()
        {
            const string O = "Olmo", T = HudJardines.Protagonista;
            if (Completado)
                return new[]
                {
                    new LineaJardines(O, "Lo noté desde aquí: las raíces se han soltado. No las forzaste; se acordaron."),
                    new LineaJardines(O, "Sigue el sendero hacia el cañón. Allí arriba alguien echa de menos el ruido del agua."),
                };
            if (Estado.Tiene(ContenidoJardines.A0Olmo))
                return new[]
                {
                    new LineaJardines(O, "Tres brotes: uno junto al camino, otro hacia el mirador del este y otro en la orilla del arroyo, pasado el puente."),
                    new LineaJardines(O, $"Llevas {Despiertos} de tres. No hay prisa. Lo que crece no se puede apurar... pero se puede acompañar."),
                };
            return new[]
            {
                new LineaJardines("", "Un hombre mayor se apoya en un bastón del que todavía brotan hojas. Te mira como si te esperara desde hace rato, sin ninguna impaciencia."),
                new LineaJardines(O, "Has llegado lejos. Respira un poco: aquí el aire pesa menos."),
                new LineaJardines(O, "Esto eran los Jardines. Las almas que llegaban cansadas se quedaban un tiempo, hasta que podían seguir. Luego el jardín se durmió, y con él muchas cosas."),
                new LineaJardines(O, "Más allá del puente de tronco, el sendero entra en un desfiladero. Las raíces lo cerraron cuando todo se apagó."),
                new LineaJardines(T, "¿Cómo se abre?"),
                new LineaJardines(O, "No se abre: se convence. Hay tres brotes de luz dormidos en el bosque. Uno junto al camino, otro hacia el mirador del este, otro en la orilla del arroyo, pasado el puente."),
                new LineaJardines(O, "Despiértalos. Cada uno mandará su luz hasta las raíces, y ellas recordarán que no están ahí para cerrar nada."),
                new LineaJardines(O, "Y no corras. Mira hacia arriba de vez en cuando. Para eso están los árboles grandes."),
            };
        }

        LineaJardines[] LineasBruno()
        {
            const string B = "Bruno", T = HudJardines.Protagonista;
            if (Estado.Tiene(ContenidoJardines.Bruno))
                return new[]
                {
                    new LineaJardines(B, Estado.Tiene(ContenidoJardines.A0Brote(2))
                        ? "¿Has visto? Desde que despertó el brote hay un dorado nuevo en el valle. No sé si sabré mezclarlo."
                        : "El brote de la piedra sigue latiendo. Como si tuviera algo que decir y no se atreviera."),
                    new LineaJardines(B, "Sigue. Yo me quedo un rato más con este verde."),
                };
            return new[]
            {
                new LineaJardines("", "Un hombre pinta frente al valle, con el caballete clavado entre helechos. En el lienzo hay más gris que verde."),
                new LineaJardines(B, "No te asustes por los colores. Durante mucho tiempo solo me salía gris. Pintaba este valle y parecía ceniza."),
                new LineaJardines(T, "¿Y ahora?"),
                new LineaJardines(B, "Ahora he mezclado este verde. Mira: todavía me tiembla la mano."),
                new LineaJardines(B, "Lo curioso es que el valle no se fue a ninguna parte mientras yo no podía mirarlo. Estuvo ahí, esperando a que volviera."),
                new LineaJardines(B, "Hay un brote en esa piedra, a dos pasos. Lleva días latiendo."),
            };
        }

        LineaJardines[] LineasMuro()
        {
            int n = Despiertos;
            return new[]
            {
                new LineaJardines("", "Una maraña de raíces cierra el desfiladero de pared a pared. Están frías, pero no muertas: bajo la corteza algo late, muy despacio."),
                new LineaJardines("", n == 0 ? "Tres nudos apagados asoman entre las raíces, como esperando algo."
                    : n == 1 ? "Uno de los tres nudos brilla ya. Los otros dos siguen apagados."
                    : "Dos nudos brillan. Falta uno."),
            };
        }
    }
}
