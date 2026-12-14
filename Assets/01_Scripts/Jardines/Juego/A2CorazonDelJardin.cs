using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.Jardines
{
    /// <summary>
    /// A2 · El Corazón del Jardín. Un Árbol antiguo y monumental en un jardín dormido (desaturado: el frente _JA_Corazon
    /// todavía no ha salido del tronco). Tres semillas antiguas (oeste junto al estanque, loma del este, norte camino del
    /// promontorio): cada una, al despertarla, se enciende, abre flores y manda su raíz de luz al tronco, donde las venas
    /// se encienden un tercio. Con las tres, cinemática corta: la luz sube por el tronco, el color vuelve en una ola desde el
    /// Árbol, la copa florece, el jardín crece, caen pétalos y el sol atraviesa la copa. Después, Olmo espera en el
    /// promontorio para la última conversación (sin reencuentro: eso pertenece a otro mundo).
    /// Todo lo resuelto se restaura al cargar (AplicarEstadoGuardado) sin cinemática.
    /// </summary>
    public class A2CorazonDelJardin : AcertijoJardines
    {
        class Semilla
        {
            public Transform raiz, semilla, punto;
            public List<Material> luz, raizLuz, flores, halo;
            public Light lampara;
            public bool despierta;
        }

        public const float RadioDespierto = 420f;

        readonly Semilla[] semillas = new Semilla[3];
        readonly Transform[] camSemilla = new Transform[3];
        List<Material> tronco, floracion, jardin, rayos, almaOlmo;
        Light luzArbol;
        Transform arbol, celia, olmoFinal, camaras, particulas;
        bool despertando;
        float vetas;

        public override string Id => "A2";
        public override string Bandera => ContenidoJardines.A2;
        public int Despiertas { get { int n = 0; for (int i = 1; i <= 3; i++) if (Estado.Tiene(ContenidoJardines.A2Semilla(i))) n++; return n; } }
        public bool Despertando => despertando;
        public Transform OlmoFinal => olmoFinal;

        public override string ClaveAyuda => Id + ":" + Objetivo() + ":" + Estado.Tiene(ContenidoJardines.Final);

        public override void Preparar()
        {
            Transform z4 = Sesion.Zona("Z4_Corazon");
            Transform acertijos = Buscar(z4, "Acertijos");
            camaras = Buscar(z4, "Camaras");
            for (int i = 0; i < 3; i++)
            {
                int n = i + 1;
                var s = new Semilla { raiz = Buscar(acertijos, "A2_Semilla" + n) };
                s.semilla = s.raiz.Find("Semilla");
                s.punto = s.raiz.Find("PuntoInteraccion");
                s.luz = Propios(s.semilla, "_Encendido");
                s.raizLuz = Propios(s.raiz.Find("Raiz"), "_Avance");
                s.flores = Propios(s.raiz.Find("Flores"), "_Crecimiento");
                s.halo = Propios(s.raiz.Find("Halo"), "_Encendido");
                Transform l = s.raiz.Find("Luz");
                s.lampara = l != null ? l.GetComponent<Light>() : null;
                semillas[i] = s;
                camSemilla[i] = camaras.Find("A2_CAM_Semilla" + n);
                Dormida(s);

                var accion = s.raiz.gameObject.AddComponent<AccionJardines>();
                accion.PuntoInteraccion = s.punto;
                accion.Objeto = s.semilla;
                accion.Radio = 2.6f;
                accion.Texto = () => "Despertar la semilla antigua";
                accion.Condicion = ses => !Estado.Tiene(ContenidoJardines.A2Semilla(n)) && !ses.EnCinematica && !despertando;
                accion.Accion = ses => StartCoroutine(Despertar(n));
            }

            arbol = Buscar(acertijos, "A2_Arbol");
            tronco = Propios(arbol.Find("Tronco"), "_Encendido");
            floracion = Propios(arbol.Find("Floracion"), "_Crecimiento");
            Transform la = arbol.Find("Luz_Arbol");
            luzArbol = la != null ? la.GetComponent<Light>() : null;
            jardin = Propios(acertijos.Find("A2_Jardin"), "_Crecimiento");
            rayos = Propios(acertijos.Find("A2_Rayos"), "_Presencia");
            particulas = acertijos.Find("A2_Particulas");
            Fijar(tronco, "_Encendido", 0f);
            Fijar(floracion, "_Crecimiento", 0f);
            Fijar(jardin, "_Crecimiento", 0f);
            Fijar(rayos, "_Presencia", 0f);
            Encender(luzArbol, 0f);
            Particulas(false);
            Dormir();

            Transform personajes = Buscar(z4, "Personajes");
            celia = Buscar(personajes, "Celia");
            Personaje(celia, "Celia", LineasCelia, () => Estado.Activar(ContenidoJardines.A2Celia));
            olmoFinal = Buscar(personajes, "Olmo_Final");
            almaOlmo = Propios(olmoFinal, "_Presencia");
            Personaje(olmoFinal, "Olmo", LineasOlmoFinal, Despedida);
            olmoFinal.gameObject.SetActive(false);
        }

        void Dormir()
        {
            AtmosferaJardines a = Sesion.Atmosfera;
            if (a == null) return;
            a.radioVida = -20f;
            a.corazonDespierto = 0f;
        }

        void Particulas(bool activas)
        {
            if (particulas == null) return;
            foreach (Transform h in particulas)
            {
                h.gameObject.SetActive(activas);
                var ps = h.GetComponent<ParticleSystem>();
                if (ps != null && activas) ps.Play();
            }
        }

        void Dormida(Semilla s)
        {
            Fijar(s.luz, "_Encendido", 0f);
            Fijar(s.raizLuz, "_Avance", 0f);
            Fijar(s.flores, "_Crecimiento", 0f);
            Fijar(s.halo, "_Encendido", 0.5f);
            Encender(s.lampara, 0.3f);
        }

        void Abierta(Semilla s)
        {
            s.despierta = true;
            Fijar(s.luz, "_Encendido", 1f);
            Fijar(s.raizLuz, "_Avance", 1f);
            Fijar(s.flores, "_Crecimiento", 1f);
            Fijar(s.halo, "_Encendido", 1f);
            Encender(s.lampara, 1.6f);
        }

        void Despierto()
        {
            Fijar(tronco, "_Encendido", 1f);
            Fijar(floracion, "_Crecimiento", 1f);
            Fijar(jardin, "_Crecimiento", 1f);
            Fijar(rayos, "_Presencia", 1f);
            Encender(luzArbol, 2.2f);
            Particulas(true);
            AtmosferaJardines a = Sesion.Atmosfera;
            if (a != null) { a.radioVida = RadioDespierto; a.corazonDespierto = 1f; a.brilloFlores = Mathf.Max(a.brilloFlores, 0.6f); }
            olmoFinal.gameObject.SetActive(true);
            Fijar(almaOlmo, "_Presencia", 1f);
        }

        public override void AplicarEstadoGuardado()
        {
            for (int i = 0; i < 3; i++)
                if (Estado.Tiene(ContenidoJardines.A2Semilla(i + 1))) Abierta(semillas[i]);
            vetas = Despiertas / 3f * 0.45f;
            Fijar(tronco, "_Encendido", vetas);
            if (Completado) Despierto();
            else if (Despiertas == 3) StartCoroutine(DespertarArbol());
        }

        // ---------------------------------------------------------------- semillas y despertar

        IEnumerator Despertar(int n)
        {
            int i = n - 1;
            Semilla s = semillas[i];
            if (s.despierta) yield break;
            s.despierta = true;
            Estado.Activar(ContenidoJardines.A2Semilla(n));
            Sesion.EmpezarCinematica();
            Encuadrar(camSemilla[i]);
            SonidosJardines.Tocar("semilla", 0.9f);
            yield return Animar(1.2f, k => { Fijar(s.luz, "_Encendido", k); Encender(s.lampara, Mathf.Lerp(0.3f, 2.4f, k)); Fijar(s.halo, "_Encendido", Mathf.Lerp(0.5f, 1.3f, k)); });
            SonidosJardines.Tocar("crecer", 0.5f);
            yield return Animar(2.6f, k =>
            {
                Fijar(s.flores, "_Crecimiento", k);
                Fijar(s.raizLuz, "_Avance", Mathf.Clamp01(k * 1.15f));
            });
            // Las venas del tronco se encienden un tercio más.
            float desde = vetas, hasta = Despiertas / 3f * 0.45f;
            vetas = hasta;
            yield return Animar(1f, k => { Fijar(tronco, "_Encendido", Mathf.Lerp(desde, hasta, k)); Encender(s.lampara, Mathf.Lerp(2.4f, 1.6f, k)); });
            Sesion.Encuadre.Soltar();
            Sesion.TerminarCinematica();
            int quedan = 3 - Despiertas;
            if (quedan > 0)
                Sesion.Hud.Avisar(quedan == 2 ? "Una raíz de luz llega al tronco. El Árbol se estremece. Quedan dos semillas." : "Otra raíz de luz llega al tronco. Queda una semilla.");
            else StartCoroutine(DespertarArbol());
        }

        IEnumerator DespertarArbol()
        {
            if (despertando || Completado) yield break;
            despertando = true;
            yield return Esperar(0.8f);
            Sesion.EmpezarCinematica();
            Sesion.Hud.SetIndicacion(null);
            AtmosferaJardines a = Sesion.Atmosfera;
            float flores0 = a != null ? a.brilloFlores : 0f;
            SonidosJardines.Tocar("despertar", 1f);

            // 1 · La luz sube por el tronco.
            Encuadrar(camaras.Find("A2_CAM_Final1"));
            float v0 = vetas;
            yield return Animar(3.6f, k =>
            {
                Fijar(tronco, "_Encendido", Mathf.Lerp(v0, 1f, k));
                Encender(luzArbol, 2.6f * k);
                if (a != null) a.radioVida = Mathf.Lerp(-20f, 34f, k);
            });

            // 2 · El color vuelve en una ola desde el Árbol, la copa florece y el sol atraviesa la copa.
            Encuadrar(camaras.Find("A2_CAM_Final2"));
            Particulas(true);
            SonidosJardines.Tocar("crecer", 0.8f);
            yield return Animar(6.5f, k =>
            {
                if (a != null) { a.radioVida = Mathf.Lerp(34f, 160f, k); a.corazonDespierto = k; a.brilloFlores = Mathf.Lerp(flores0, 0.6f, k); }
                Fijar(floracion, "_Crecimiento", k);
                Fijar(jardin, "_Crecimiento", Mathf.Clamp01(k * 1.25f));
                Fijar(rayos, "_Presencia", Mathf.Clamp01(k * 1.4f - 0.3f));
            });

            // 3 · Mirada hacia arriba: pétalos y luz entre las ramas.
            Encuadrar(camaras.Find("A2_CAM_Final3"));
            Estado.Activar(ContenidoJardines.A2, "jardines.cp.corazon");
            olmoFinal.gameObject.SetActive(true);
            Fijar(almaOlmo, "_Presencia", 0f);
            yield return Animar(4.5f, k =>
            {
                if (a != null) a.radioVida = Mathf.Lerp(160f, RadioDespierto, k);
                Encender(luzArbol, Mathf.Lerp(2.6f, 2.2f, k));
                Fijar(almaOlmo, "_Presencia", k);
            });
            Despierto();
            Sesion.Encuadre.Soltar();
            Sesion.TerminarCinematica();
            despertando = false;
            Sesion.Hud.Avisar("El jardín despierta. En el promontorio del norte, alguien te espera.");
        }

        void Despedida()
        {
            // Correcciones 2026-12-14: si el final ya estaba guardado pero el viaje al Reino no llegó a hacerse (se salió
            // durante el paso, o el Reino aún no estaba en la compilación), la partida quedaba encerrada aquí. Volver a
            // hablar con Olmo lanza otra vez el paso al mundo siguiente.
            if (Viaje.ViajeEntreMundos.EnCurso) return;
            if (!Estado.Tiene(ContenidoJardines.Final))
                Estado.Activar(ContenidoJardines.Final, "jardines.cp.contemplacion");
            StartCoroutine(Contemplar());
        }

        IEnumerator Contemplar()
        {
            Sesion.EmpezarCinematica();
            Encuadrar(camaras.Find("A2_CAM_Contemplacion"));
            Sesion.Progreso.Guardar();
            yield return Esperar(4.5f);
            // El paso común a todos los mundos: «Fin del mundo: Los Jardines de las Almas», la luz sube y empieza el siguiente.
            Viaje.ViajeEntreMundos.Terminar(Viaje.Mundos.Jardines);
            while (Viaje.ViajeEntreMundos.EnCurso) yield return null;
            Sesion.Encuadre.Soltar();
            Sesion.TerminarCinematica();
        }

        // ---------------------------------------------------------------- objetivo y ayuda

        public override string Objetivo()
        {
            if (Estado.Tiene(ContenidoJardines.Final)) return "Habla con Olmo en el promontorio para seguir el camino.";
            if (Completado) return "Sube al promontorio del norte: Olmo te espera.";
            int n = Despiertas;
            if (!Estado.Tiene(ContenidoJardines.A2Celia) && n == 0) return "Cruza el claro hasta el Árbol antiguo. Alguien espera a su sombra.";
            return $"Despierta las tres semillas antiguas del Corazón del Jardín ({n}/3).";
        }

        public override Vector3? Destino()
        {
            if (Completado || Estado.Tiene(ContenidoJardines.Final)) return olmoFinal.Find("PuntoDialogo").position;
            if (!Estado.Tiene(ContenidoJardines.A2Celia) && Despiertas == 0) return celia.Find("PuntoDialogo").position;
            Vector3? mejor = null;
            float d = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                if (Estado.Tiene(ContenidoJardines.A2Semilla(i + 1))) continue;
                float dist = DistanciaPlana(semillas[i].punto.position, Pos);
                if (dist < d) { d = dist; mejor = semillas[i].punto.position; }
            }
            return mejor;
        }

        public override string[] Pistas()
        {
            if (Estado.Tiene(ContenidoJardines.Final)) return new[] { "No queda nada por resolver aquí. Cuando quieras seguir, vuelve a hablar con Olmo en el promontorio." };
            if (Completado) return new[] { "El promontorio está al norte del Árbol, siguiendo el camino del anillo.", "Sigue la estela dorada hasta Olmo." };
            if (!Estado.Tiene(ContenidoJardines.A2Celia) && Despiertas == 0)
                return new[] { "Celia está junto al camino de llegada, antes del anillo que rodea el Árbol.", "Sigue la estela: Celia sostiene una maceta vacía." };
            return new[]
            {
                "Las semillas laten con luz dorada dentro de cuencos de raíces. Pulsa E junto a una.",
                "Una está al oeste, junto al estanque y la cascada. Otra en la loma del este. La tercera, al norte, camino del promontorio.",
                "Sigue la estela dorada: lleva a la semilla dormida más cercana.",
            };
        }

        // ---------------------------------------------------------------- conversaciones

        LineaJardines[] LineasCelia()
        {
            const string C = "Celia", T = HudJardines.Protagonista;
            if (Completado)
                return new[]
                {
                    new LineaJardines("", "La maceta de Celia ya no está vacía: tiene tierra y un brote diminuto, casi invisible."),
                    new LineaJardines(C, "Al final no elegí. Planté lo primero que cayó del Árbol. Ya veremos qué es."),
                    new LineaJardines(C, "Me gusta no saberlo todavía."),
                };
            if (Estado.Tiene(ContenidoJardines.A2Celia))
                return new[]
                {
                    new LineaJardines(C, "Junto al estanque del oeste, en la loma del este y al norte, camino del promontorio."),
                    new LineaJardines(C, $"Llevas {Despiertas} de tres. El Árbol ya lo nota: mira cómo le brillan las venas."),
                };
            return new[]
            {
                new LineaJardines("", "Una mujer sostiene una maceta vacía entre las manos, a la sombra del Árbol dormido."),
                new LineaJardines(C, "La traje vacía a propósito. Quería plantar algo cuando todo esto despertara, y no quería elegir antes de tiempo."),
                new LineaJardines(T, "¿Y si no despierta?"),
                new LineaJardines(C, "Entonces la seguiré sosteniendo. También es una forma de esperar."),
                new LineaJardines(C, "El Árbol bebe la luz de tres semillas antiguas: una junto al estanque del oeste, otra en la loma del este y otra al norte, camino del promontorio."),
                new LineaJardines(C, "Despiértalas. Yo me quedo a ver qué crece."),
            };
        }

        LineaJardines[] LineasOlmoFinal()
        {
            const string O = "Olmo", T = HudJardines.Protagonista;
            if (Estado.Tiene(ContenidoJardines.Final))
                return new[] { new LineaJardines(O, "Quédate lo que quieras. El jardín no tiene prisa, y hoy tú tampoco.") };
            return new[]
            {
                new LineaJardines("", "Olmo está en el promontorio, como si hubiera llegado por un atajo que solo conocen los jardineros."),
                new LineaJardines(O, "Mira. Desde aquí se ve todo lo que has recorrido: el bosque, el sendero, el cañón. Y el Árbol."),
                new LineaJardines(O, "La belleza que vuelve no borra lo que pasó. Las cicatrices de los troncos siguen ahí. El agua corre por el mismo cauce que estuvo seco."),
                new LineaJardines(O, "Pero ahora crece algo encima. Y lo que crece encima de una herida no la esconde: la abraza."),
                new LineaJardines(T, "¿Y ahora?"),
                new LineaJardines(O, "Ahora descansa un poco. Más allá del valle hay más camino, y esa luz sigue llamándote. Irás cuando quieras."),
            };
        }
    }
}
