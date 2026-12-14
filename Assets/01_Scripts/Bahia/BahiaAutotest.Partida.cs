using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HuellasDeLuz.Checkpoints;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>La partida completa, de la playa a la Escalera de luz, como la jugaría alguien que ya sabe las soluciones, y equivocándose a propósito.</summary>
    public partial class BahiaAutotest
    {
        static bool Has(string f) => GameState.Has(f);
        MareaDeNubes Marea => MareaDeNubes.Instancia;

        /// <summary>Pulsa E sobre lo que esté enfocado y lee todo lo que diga.</summary>
        IEnumerator Pulsar(string contiene = null, float espera = 6f)
        {
            float limite = Time.time + espera;
            while (Time.time < limite)
            {
                Interactable f = interactor.Focused;
                if (f != null && f.CanInteract && (contiene == null || f.Prompt.Contains(contiene)))
                {
                    interactor.AutomationPress();
                    yield return new WaitForSeconds(0.2f);
                    float tope = Time.time + 40f;
                    while (hud.IsDialogueOpen)
                    {
                        if (Time.time > tope)
                        {
                            // Un diálogo que no se deja cerrar sería un bloqueo para quien juega: se describe y se sigue.
                            string textos = string.Join(" | ", hud.GetComponentsInChildren<UnityEngine.UI.Text>()
                                .Where(t => t.isActiveAndEnabled && !string.IsNullOrEmpty(t.text)).Select(t => t.text.Replace("\n", " ")));
                            Fallo($"Un diálogo no se cierra tras pulsar «{contiene}»: {textos}; interactor {interactor.isActiveAndEnabled}, " +
                                  $"escena {(CinematicDirector.Instance != null && CinematicDirector.Instance.IsPlaying)}, huds {FindObjectsByType<GameHUD>(FindObjectsSortMode.None).Length}");
                            yield break;
                        }
                        interactor.AutomationPress();
                        yield return new WaitForSeconds(0.12f);
                    }
                    yield return new WaitForSeconds(0.15f);
                    yield break;
                }
                yield return null;
            }
            Interactable g = interactor.Focused;
            Fallo($"No se puede interactuar con «{contiene}» en {player.transform.position}; enfocado: {(g != null ? g.Prompt : "nada")}");
        }

        /// <summary>Espera a que terminen las escenas.</summary>
        IEnumerator Escenas()
        {
            yield return new WaitForSeconds(0.2f);
            while (CinematicDirector.Instance != null && CinematicDirector.Instance.IsPlaying)
                yield return null;
            yield return new WaitForSeconds(0.2f);
        }

        IEnumerator Ir(Vector3 p, string nombre, float tolerancia = 1.6f) => Andar(new[] { p }, nombre, true, tolerancia);

        /// <summary>Salta de punto en punto: la misma entrada que un jugador. Comprueba que llega cada vez.</summary>
        IEnumerator Saltos(IList<Vector3> puntos, string nombre)
        {
            int fallidos = 0;
            for (int i = 0; i < puntos.Count; i++)
            {
                Vector3 meta = puntos[i];
                int regresos = regreso.Regresos;
                for (int intento = 0; intento < 3; intento++)
                {
                    while (!player.IsGrounded)
                        yield return null;
                    yield return new WaitForSeconds(0.08f);
                    float t0 = Time.time;
                    Vector3 d = meta - player.transform.position;
                    d.y = 0f;
                    player.AutomationSprint = true;
                    if (d.magnitude > 1.1f)
                    {
                        player.AutomationMove = new Vector2(d.normalized.x, d.normalized.z);
                        yield return new WaitForSeconds(0.14f);
                        player.AutomationJump();
                        yield return new WaitForSeconds(0.12f);
                        while (!player.IsGrounded && Time.time - t0 < 3f)
                        {
                            Vector3 r = meta - player.transform.position;
                            r.y = 0f;
                            player.AutomationMove = r.magnitude > 1.0f ? new Vector2(r.normalized.x, r.normalized.z) : Vector2.zero;
                            yield return null;
                        }
                        player.AutomationMove = Vector2.zero;
                    }
                    yield return new WaitForSeconds(0.12f);
                    Vector3 e = meta - player.transform.position;
                    if (new Vector2(e.x, e.z).magnitude < 1.8f && Mathf.Abs(e.y) < 0.8f)
                        break;
                    if (regreso.Regresos != regresos)
                    {
                        yield return new WaitForSeconds(1.7f);
                        regresos = regreso.Regresos;
                    }
                    fallidos++;
                }
                Vector3 g = meta - player.transform.position;
                if (new Vector2(g.x, g.z).magnitude > 1.8f || Mathf.Abs(g.y) > 0.8f)
                {
                    // Como una jugadora: tras caer se sigue desde la piedra en la que se está.
                    if (fallidos > 14)
                    {
                        Fallo($"{nombre}: no se alcanza la piedra {i} {meta}; está en {player.transform.position}");
                        yield break;
                    }
                    int cerca = -1;
                    float mejor = 2.4f;
                    for (int k = 0; k < puntos.Count; k++)
                    {
                        float dk = (puntos[k] - player.transform.position).magnitude;
                        if (dk < mejor)
                        {
                            mejor = dk;
                            cerca = k;
                        }
                    }
                    i = Mathf.Min(cerca, i - 1);
                }
            }
            Say($"{nombre}: {puntos.Count} saltos, reintentos {fallidos}");
        }

        IEnumerator EsperarHora(int hora, string nombre)
        {
            // El ciclo real ya se ha medido: al repetir una zona no hace falta esperarlo otra vez.
            if (rapido && Marea.HoraActual != hora)
                Marea.Fijar(hora);
            float limite = Time.time + 420f;
            while (Time.time < limite && !(Marea.HoraActual == hora && !Marea.Cambiando))
                yield return null;
            Comprobar(Marea.HoraActual == hora, $"{nombre}: la marea llega a la hora {hora}, nivel {Marea.Nivel:0.0}");
        }

        IEnumerator Partida()
        {
            float comienzo = Time.time;
            yield return Escenas();
            if (prueba == "revision")
            {
                yield return Revision();
                yield break;
            }
            if (prueba == "grieta" || prueba == "levitacion")
            {
                GameState.Set(BahiaIds.RelojMarcha);
                Marea.Fijar(1);
                NichoAscua nicho = GameObject.Find("Nicho_Ilen").GetComponent<NichoAscua>();
                Ascua.Instancia.Tomar(nicho);
                yield return Teletransporte(BahiaMapa.Grieta + new Vector3(0f, -2f, 3f));
                yield return EncenderGrietaYSubir();
                if (prueba == "levitacion")
                {
                    GameState.Set(BahiaIds.EscaleraAbierta);
                    var escalera = FindAnyObjectByType<SubidaFinal>();
                    yield return Teletransporte(escalera.transform.position - Vector3.forward);
                    yield return Pulsar("Escalera");
                    yield return ComprobarLevitacion("Escalera de luz");
                    yield return new WaitForSeconds(16f);
                    Comprobar(Has(Ids.Completo), "la Escalera completa Bahía");
                    Comprobar(player.GetComponent<AnimacionProtagonista>().Actual == AnimacionProtagonista.Postura.Normal,
                        "la postura vuelve a normal al completar la Escalera");
                }
                yield break;
            }
            if (prueba == "huella")
            {
                GameState.Set(Ids.RitoTres);
                RitualMirror huella = FindObjectsByType<RitualMirror>(FindObjectsSortMode.None)
                    .First(m => m.DisplayName == "espejo de la huella");
                var lente = FindAnyObjectByType<RitualLens>();
                Vector3 orientacion = (BahiaMapa.Terraza - huella.transform.position).normalized;
                yield return Teletransporte(huella.transform.position + orientacion * 1.5f);
                Comprobar(BahiaGuion.Objective().Contains("constelación del este"), "la Huella indica el destino antes de girar");
                for (int giro = 0; giro < 8 && !huella.Aligned; giro++)
                {
                    yield return Pulsar("Girar");
                    yield return new WaitForSeconds(0.65f);
                }
                Comprobar(huella.Aligned && huella.Prompt.Contains("constelación del este"), "el espejo confirma que apunta a la Huella");
                Comprobar(BahiaGuion.Objective().Contains("pedestal iluminado"), "el objetivo lleva al pedestal al alinear la Huella");
                Vector3 alrededor = (lente.transform.position - BahiaMapa.Terraza).normalized;
                yield return Teletransporte(lente.transform.position + alrededor * 1.5f);
                yield return Pulsar("lente");
                Comprobar(Has(Ids.FaroEncendido), "se enciende el faro en el pedestal");
                yield break;
            }
            if (prueba == "partida")
            {
                yield return PrepararEtapa();
                System.Func<IEnumerator>[] etapas = { Orilla, Marisma, Villa, Jardines, Campanario, Reloj, Puerto, Galerias, Faro };
                // Tras el Reloj (antes del Puerto) se sale y se vuelve a entrar: el guardado debe devolverlo todo.
                int recargaTras = 5;
                for (int i = desde; i < etapas.Length; i++)
                {
                    yield return etapas[i]();
                    if (i == recargaTras && desde <= recargaTras && fallos.Count == 0)
                        yield return Recargar();
                    // Un fallo arrastra a los siguientes: se corrige primero y luego se sigue.
                    if (fallos.Count > 0)
                    {
                        Say($"Se detiene tras la etapa {i}: {fallos.Count} fallos");
                        yield break;
                    }
                }
                Comprobar(Has(Ids.Completo), "la partida llega al final");
                Say($"Tiempo de la partida automática: {(Time.time - comienzo) / 60f:0.0} min");
            }
            yield return Viajes();
        }

        /// <summary>Para repetir una zona sin jugar lo anterior: deja el estado tal como quedaría.</summary>
        IEnumerator PrepararEtapa()
        {
            string[][] banderas =
            {
                new[] { BahiaIds.GuardianInicio, BahiaIds.TadeoMet, "checkpoint.orilla", "checkpoint.paso" },
                new[] { BahiaIds.PasoCruzado },
                new[] { BahiaIds.ArcoVisto, BahiaIds.EloyMet, BahiaIds.Carillon, BahiaIds.Mesa, BahiaIds.Pagina3, "checkpoint.villa" },
                new[] { BahiaIds.AlbaMet, BahiaIds.AlbaRuta, "alba.cuenta", BahiaIds.AguaLlega, BahiaIds.AlbaFlor },
                new[] { BahiaIds.NoaMet, BahiaIds.Campana1, BahiaIds.Campana2, BahiaIds.Campana3, BahiaIds.Campana4, BahiaIds.Cancion, BahiaIds.NoaCinta, BahiaIds.NoaParte, BahiaIds.Pagina5 },
                new[] { BahiaIds.EloyCede, BahiaIds.RelojMarcha },
                new[] { BahiaIds.MuralMarea, BahiaIds.EcoEstibadores, BahiaIds.CartaIlen, BahiaIds.BarcaAmarrada, BahiaIds.RejaAbierta },
                new[] { BahiaIds.AscuaTomada, BahiaIds.GrietaEncendida, BahiaIds.Verdad, BahiaIds.CaboLlegada, BahiaIds.BrumaHallada, BahiaIds.BrumaLuz },
            };
            Vector3[] inicio = { BahiaMapa.Despertar, BahiaMapa.Marisma_Entrada, BahiaMapa.Subida_Villa[0], BahiaMapa.Eloy + new Vector3(-3f, 0f, -3f), BahiaMapa.Subida_Jardines[6], BahiaMapa.Escala_Cima + new Vector3(3f, 0f, -3f), BahiaMapa.Bajada_Puerto[0], BahiaMapa.Bajada_Puerto[BahiaMapa.Bajada_Puerto.Length - 1], BahiaMapa.Salida_Grieta };
            if (desde <= 0)
                yield break;
            for (int i = 0; i < desde && i < banderas.Length; i++)
                foreach (string f in banderas[i])
                    GameState.Set(f);
            yield return Escenas();
            yield return Teletransporte(inicio[desde]);
            if (desde == 7 && Marea.HoraActual != 0)
            {
                Marea.Fijar(0);
                yield return new WaitForSeconds(0.4f);
            }
            if (desde == 8)
                Ascua.Instancia.Soltar();
        }

        IEnumerator Orilla()
        {
            Etapa("Orilla");
            Comprobar(player.transform.position.y > 0f, "se despierta sobre la playa");
            yield return Ir(BahiaMapa.Guardian_Inicio + new Vector3(1.5f, 0f, -1.5f), "Al Guardián");
            yield return Pulsar("figura");
            Comprobar(Has(BahiaIds.GuardianInicio), "habla con el Guardián");
            yield return Escenas();
            var llamada = FindAnyObjectByType<Llamada>();
            llamada.Pedida = true;
            yield return new WaitForSeconds(4f);
            Comprobar(llamada.UltimasEstelas == 1 && llamada.UltimoRecorrido > 20f, $"la Llamada traza una estela de {llamada.UltimoRecorrido:0} m");
            yield return Ir(BahiaMapa.Piedra_Orilla + Vector3.forward * 3f, "A la Piedra");
            Comprobar(Has("checkpoint.orilla"), "la Piedra de la Orilla despierta");
            yield return Andar(BahiaMapa.Paso, "Paso de los Caminantes");
            yield return Ir(BahiaMapa.Tadeo + new Vector3(1.8f, 0f, 1.4f), "A Tadeo", 0.8f);
            yield return Pulsar("caminante");
            Comprobar(Has(BahiaIds.TadeoMet), "habla con Tadeo");
        }

        IEnumerator Marisma()
        {
            Etapa("Marisma");
            yield return Ir(BahiaMapa.Marisma_Entrada, "Al rellano");
            var firmes = FindObjectsByType<SueloFirme>(FindObjectsSortMode.None).Select(s => s.transform.position).OrderBy(p => p.x).ToList();
            var falsas = FindObjectsByType<PiedraMarisma>(FindObjectsSortMode.None);
            Comprobar(firmes.Count == 23 && falsas.Length > 30, $"hay {firmes.Count} piedras firmes y {falsas.Length} falsas");
            // Equivocarse a propósito: una piedra falsa cede y la niebla devuelve a suelo firme.
            int antes = regreso.Regresos;
            Vector3 falsa = falsas.OrderBy(f => (f.transform.position - firmes[0]).sqrMagnitude).First().transform.position;
            yield return Saltos(new[] { firmes[0] }, "Primera firme");
            player.AutomationActive = true;
            Vector3 d = falsa - player.transform.position;
            d.y = 0f;
            player.AutomationMove = new Vector2(d.normalized.x, d.normalized.z);
            yield return new WaitForSeconds(0.14f);
            player.AutomationJump();
            yield return new WaitForSeconds(1.1f);
            player.AutomationMove = Vector2.zero;
            yield return new WaitForSeconds(4.5f);
            Comprobar(regreso.Regresos > antes, "la piedra falsa cede y la niebla devuelve a salvo");
            Say($"tras caer está en {player.transform.position}");
            int cerca = firmes.FindIndex(p => (p - player.transform.position).magnitude < 3.5f);
            if (cerca < 0)
                yield return Ir(BahiaMapa.Marisma_Entrada, "De vuelta al rellano");
            yield return Saltos(firmes.Skip(Mathf.Max(cerca, 0)).ToList(), "Piedras firmes");
            yield return Saltos(new[] { BahiaMapa.Marisma_Salida }, "Salida");
            yield return Ir(BahiaMapa.Marisma_Salida, "Al rellano de salida");
            Comprobar(Has(BahiaIds.PasoCruzado), "cruza la marisma");
        }

        IEnumerator Villa()
        {
            Etapa("Villa");
            yield return Andar(BahiaMapa.Subida_Villa, "Subida a la Villa");
            Comprobar(Has(BahiaIds.ArcoVisto), "pasa el Gran Arco");
            yield return Ir(BahiaMapa.Eloy + new Vector3(-1.6f, 0f, -1.6f), "A Eloy");
            yield return Pulsar("relojero");
            Comprobar(Has(BahiaIds.EloyMet), "habla con Eloy");
            yield return Ir(BahiaMapa.Carillon + new Vector3(0f, 0f, -2f), "Al carillón");
            yield return Pulsar("carillón");
            yield return new WaitForSeconds(3f);
            Comprobar(Has(BahiaIds.Carillon), "escucha el carillón");
            yield return Ir(BahiaMapa.Mesa + new Vector3(0f, 0f, -1.6f), "A la mesa", 0.6f);
            yield return Pulsar("Mirar la mesa");
            yield return Pulsar("página");
            Comprobar(Has(BahiaIds.Mesa) && Has(BahiaIds.Pagina3), "encuentra la mesa puesta y la página");
        }

        IEnumerator Jardines()
        {
            Etapa("Jardines");
            yield return Andar(new[] { BahiaMapa.Ronda_Sur[0] }, "Hacia la ronda");
            yield return Andar(BahiaMapa.Ronda_Sur, "Ronda sur");
            yield return Andar(BahiaMapa.Subida_Jardines, "Subida a los Jardines");
            yield return Andar(BahiaMapa.Paseo_Jardines, "Paseo de los Jardines");
            yield return Ir(BahiaMapa.Alba + new Vector3(-1.6f, 0f, -1f), "A Alba");
            yield return Pulsar("jardinera");
            Comprobar(Has(BahiaIds.AlbaMet), "habla con Alba");
            // Caminar con ella: no hay atajo, y va a su ritmo.
            yield return Ir(new Vector3(600f, 0f, 342f), "Con Alba 1");
            yield return Ir(new Vector3(530f, 0f, 344f), "Con Alba 2");
            yield return Ir(BahiaMapa.Arbol_Rocio + new Vector3(3f, 0f, -3f), "Al árbol");
            var almas = FindObjectsByType<TalkingSoul>(FindObjectsSortMode.None);
            Transform alba = almas.First(a => a.Prompt.Contains("jardinera")).transform;
            // Ella va a su ritmo: se la espera junto al árbol.
            float tope = Time.time + 80f;
            while (Plano(alba.position - BahiaMapa.Arbol_Rocio) > 7f && Time.time < tope)
                yield return null;
            yield return new WaitForSeconds(1f);
            Comprobar(Has(BahiaIds.AlbaRuta) && Plano(alba.position - BahiaMapa.Arbol_Rocio) <= 7f, "camina con Alba hasta el árbol");
            yield return Ir(alba.position + new Vector3(1.4f, 0f, 1.4f), "Junto a Alba");
            yield return Pulsar("jardinera");
            Comprobar(Has("alba.cuenta"), "Alba cuenta lo de Rocío");

            var red = FindAnyObjectByType<RedDeAgua>();
            var p = red.Partidores;
            // Primer error: el agua directa al árbol.
            red.Recalcular();
            yield return Esperar(() => Has("agua.solo.arbol"), 60f, "el agua directa al árbol no resuelve nada");
            var arbol = FindAnyObjectByType<ArbolQueRevive>();
            Comprobar(arbol.Progreso == 0f, "con un hilo de agua el árbol sigue seco");
            yield return Girar(p[0], BahiaMapa.Partidor_P1);
            yield return Esperar(() => red.Nivel("Cascada_P2") > 0.98f, 60f, "el agua se pierde por el desagüe del segundo partidor");
            yield return Girar(p[1], BahiaMapa.Partidor_P2);
            // Segundo error: directo al acueducto.
            yield return Esperar(() => Has("agua.solo.reloj"), 60f, "el agua directa al acueducto olvida el árbol");
            Comprobar(!Has(BahiaIds.AguaLlega), "el acertijo sigue sin resolver");
            yield return Ir(BahiaMapa.Partidor_P4 + new Vector3(1.4f, 0f, 0f), "Al cuarto partidor");
            yield return Girar(p[3], BahiaMapa.Partidor_P4);
            yield return Girar(p[2], BahiaMapa.Partidor_P3);
            yield return Esperar(() => Has(BahiaIds.AguaLlega), 90f, "el agua llega por el camino largo");
            yield return Escenas();
            yield return Esperar(() => arbol.Progreso >= 1f, 20f, "el árbol de Rocío termina de brotar");
            yield return Ir(alba.position + new Vector3(1.4f, 0f, 1.4f), "Junto a Alba");
            yield return Pulsar("jardinera");
            Comprobar(Has(BahiaIds.AlbaFlor), "Alba da la flor");
        }

        IEnumerator Girar(Partidor p, Vector3 donde)
        {
            yield return Ir(donde + new Vector3(1.6f, 0f, -1.2f), "Al partidor");
            yield return Pulsar("partidor");
            yield return new WaitForSeconds(1f);
        }

        IEnumerator Campanario()
        {
            Etapa("Campanario");
            yield return Andar(BahiaMapa.Subida_Jardines.Reverse().ToArray(), "Vuelta a la ronda");
            yield return Andar(new[] { BahiaMapa.Escala_Pie, BahiaMapa.Escala_Cima, BahiaMapa.Escala_Cima + new Vector3(3f, 0f, -3f) }, "Escala de Noa");
            yield return Ir(BahiaMapa.Noa + new Vector3(1.6f, 0f, -1.2f), "A Noa");
            yield return Pulsar("campanera");
            Comprobar(Has(BahiaIds.NoaMet), "habla con Noa");

            yield return Ir(BahiaMapa.Cadena_Uno[0] + new Vector3(-2.2f, 0f, -1.7f), "Hacia el peñasco uno", 0.7f);
            yield return Saltos(BahiaMapa.Cadena_Uno, "Peñascos de la campana 1");
            yield return Saltos(new[] { BahiaMapa.Campana_1 }, "Campana 1");
            yield return Pulsar("Soltar");
            yield return Saltos(BahiaMapa.Cadena_Uno.Reverse().ToArray(), "Vuelta de la campana 1");
            yield return Saltos(new[] { BahiaMapa.Isla_Noa + new Vector3(9f, 0f, 7f) }, "De vuelta en la isla");
            yield return Ir(BahiaMapa.Cadena_Dos[0] + new Vector3(-0.9f, 0f, 2.0f), "Hacia el peñasco dos", 0.5f);
            yield return Saltos(BahiaMapa.Cadena_Dos, "Peñascos de la campana 2");
            yield return Saltos(new[] { BahiaMapa.Campana_2 }, "Campana 2");
            yield return Pulsar("Soltar");
            yield return Ir(BahiaMapa.Cadena_Tres[0] + (BahiaMapa.Campana_2 - BahiaMapa.Cadena_Tres[0]).normalized * 2.8f, "Al borde 2", 0.6f);
            yield return Saltos(BahiaMapa.Cadena_Tres, "Peñascos de la campana 3");
            yield return Saltos(new[] { BahiaMapa.Campana_3 }, "Campana 3");
            yield return Pulsar("Soltar");
            yield return Ir(BahiaMapa.Cadena_Cuatro[0] + (BahiaMapa.Campana_3 - BahiaMapa.Cadena_Cuatro[0]).normalized * 2.8f, "Al borde 3", 0.6f);
            yield return Saltos(BahiaMapa.Cadena_Cuatro, "Peñascos de la campana 4");
            yield return Saltos(new[] { BahiaMapa.Campana_4 }, "Campana 4");
            yield return Pulsar("Soltar");
            yield return Ir(BahiaMapa.Pagina_Campanario, "A la página");
            yield return Pulsar("página");
            Comprobar(Has(BahiaIds.CampanasLibres) && Has(BahiaIds.Pagina5), "suelta las cuatro campanas y encuentra la página");
            // De vuelta al puesto de Noa saltando de peñasco en peñasco, sin atajos.
            yield return Saltos(BahiaMapa.Cadena_Cuatro.Reverse().ToArray(), "Vuelta de la campana 4");
            yield return Saltos(new[] { BahiaMapa.Campana_3 }, "De nuevo en la campana 3");
            yield return Saltos(BahiaMapa.Cadena_Tres.Reverse().ToArray(), "Vuelta de la campana 3");
            yield return Saltos(new[] { BahiaMapa.Campana_2 }, "De nuevo en la campana 2");
            yield return Saltos(BahiaMapa.Cadena_Dos.Reverse().ToArray(), "Vuelta de la campana 2");
            yield return Saltos(new[] { BahiaMapa.Isla_Noa + new Vector3(9f, 0f, -7f) }, "De vuelta en la isla");
            Comprobar(BahiaGuion.Objective().Contains(Has(BahiaIds.Carillon) ? "canción entera" : "carillón"), $"objetivo con las cuerdas de vuelta: «{BahiaGuion.Objective()}»");
            yield return Ir(BahiaMapa.Cuerdas + new Vector3(-3f, 0f, -3f), "Al puesto de Noa");

            var cuerdas = FindObjectsByType<CuerdaCampana>(FindObjectsSortMode.None).OrderBy(c => c.transform.position.x).ToArray();
            Comprobar(cuerdas.Length == 4, "las cuatro cuerdas han vuelto");
            // Melodía equivocada.
            yield return Tocar(cuerdas, new[] { 3, 2 });
            Comprobar(!Has(BahiaIds.Cancion), "una melodía equivocada no resuelve");
            yield return Tocar(cuerdas, CancionDeNoa.Melodia);
            yield return new WaitForSeconds(2f);
            Comprobar(Has(BahiaIds.Cancion), "la canción completa devuelve el viento");
            // La piedra de la partitura (3,6 m) está entre las cuerdas y Noa: se rodea por el este.
            yield return Andar(new[] { BahiaMapa.Cuerdas + new Vector3(3.6f, 0f, -2.6f) }, "Rodeando la partitura", false, 1.0f);
            yield return Ir(BahiaMapa.Noa + new Vector3(1.6f, 0f, -1.2f), "A Noa");
            yield return Pulsar("campanera");
            Comprobar(Has(BahiaIds.NoaCinta) && Has(BahiaIds.NoaParte), "Noa se despide");
            yield return new WaitForSeconds(19f);
            Comprobar(FindObjectsByType<TalkingSoul>(FindObjectsSortMode.None).All(a => !a.Prompt.Contains("campanera")), "Noa ha subido");
        }

        IEnumerator Tocar(CuerdaCampana[] cuerdas, IList<int> notas)
        {
            foreach (int n in notas)
            {
                yield return Ir(cuerdas[n].transform.position + new Vector3(0f, 0f, -0.9f), "A la cuerda", 0.5f);
                yield return Pulsar("Tirar");
                yield return new WaitForSeconds(0.4f);
            }
        }

        IEnumerator Reloj()
        {
            Etapa("Reloj");
            Comprobar(BahiaGuion.Objective().Contains("Eloy"), $"tras ayudar a las dos, el objetivo lleva a Eloy: «{BahiaGuion.Objective()}»");
            yield return Andar(new[] { BahiaMapa.Escala_Cima + new Vector3(3f, 0f, -3f), BahiaMapa.Escala_Cima, BahiaMapa.Escala_Pie }, "Bajada de la escala de Noa");
            yield return Andar(BahiaMapa.Ronda_Sur.Reverse().ToArray(), "Ronda sur hacia la plaza");
            yield return Ir(BahiaMapa.Eloy + new Vector3(-1.6f, 0f, -1.6f), "A Eloy");
            yield return Pulsar("relojero");
            Comprobar(Has(BahiaIds.EloyCede), "Eloy cede la llave");
            yield return Ir(BahiaMapa.Cerradura + new Vector3(-1.2f, 0f, -1.2f), "A la cerradura");
            yield return Pulsar("cuerda");
            yield return Escenas();
            Comprobar(Has(BahiaIds.RelojMarcha), "el reloj vuelve a andar");
            Comprobar(Marea.EnMarcha, "la marea está en marcha");
        }

        IEnumerator Puerto()
        {
            Etapa("Puerto");
            Comprobar(BahiaGuion.Objective().Contains("Puerta del Viento"), $"con el reloj en marcha, el objetivo lleva a la Puerta del Viento: «{BahiaGuion.Objective()}»");
            // Por la Puerta del Viento: el descenso es parte de la partida.
            var descenso = FindAnyObjectByType<DescensoDelViento>();
            DescensoDelViento.PermitirEnPruebas = true;
            yield return Andar(new[] { BahiaMapa.Bajada_Puerto[0] + (BahiaMapa.Bajada_Puerto[0] - BahiaMapa.Bajada_Puerto[1]).normalized * 4f }, "A la Puerta del Viento");
            // Cruzar la puerta andando, como un jugador: el descenso debe empezar solo. Al empezar, se suelta el mando
            // (la protagonista ya no obedece). No se exige llegar al punto: el viento la lleva antes.
            player.AutomationActive = true;
            player.AutomationSprint = false;
            float limite = Time.time + 25f;
            while (descenso.Descensos == 0 && !descenso.Deslizando && Time.time < limite)
            {
                Vector3 r = BahiaMapa.Bajada_Puerto[1] - player.transform.position;
                r.y = 0f;
                player.AutomationMove = r.magnitude > 0.8f ? new Vector2(r.normalized.x, r.normalized.z) : Vector2.zero;
                yield return null;
            }
            player.AutomationMove = Vector2.zero;
            Comprobar(descenso.Deslizando || descenso.Descensos > 0, $"al cruzar la Puerta del Viento el descenso empieza solo (en {player.transform.position})");
            float tope = Time.time + 80f;
            while ((descenso.Deslizando || player.Guiada) && Time.time < tope)
                yield return null;
            DescensoDelViento.PermitirEnPruebas = false;
            Comprobar(descenso.Descensos == 1 && !player.Guiada && Plano(player.transform.position - descenso.Final) < 4f, $"el descenso lleva al puerto en {descenso.Duracion:0.0} s y devuelve el control");
            Comprobar(Has(BahiaIds.PuertoLlegada), "llega al puerto");
            yield return Andar(new[] { new Vector3(392f, 4f, 204f), AccesoGalerias.FrenteMural }, "Al mural", true, 1.2f);
            yield return Pulsar("mural");
            yield return Ir(new Vector3(408f, 4f, 201f), "Al eco de los estibadores");
            yield return Pulsar("eco");
            Comprobar(Has(BahiaIds.MuralMarea) && Has(BahiaIds.EcoEstibadores), "lee el mural y escucha el eco");

            // Marea baja: el muelle hundido.
            yield return EsperarHora(0, "Bajamar");
            yield return Andar(new[] { BahiaMapa.Muelle_Cabeza, new Vector3(398f, -5f, 150f), BahiaMapa.Carta + new Vector3(0f, 0f, 1.6f) }, "Muelle hundido", true, 0.8f);
            yield return Pulsar("caja");
            Comprobar(Has(BahiaIds.CartaIlen), "encuentra la carta en el muelle hundido");
            // Por el muelle hasta pisar el puerto y solo entonces girar: en diagonal se sale por el costado del muelle.
            yield return Andar(new[] { BahiaMapa.Muelle_Cabeza, BahiaMapa.Muelle_Cabeza + new Vector3(0f, 0f, 4f) }, "Vuelta del muelle", true, 0.8f);
            yield return Andar(new[] { new Vector3(413f, 4f, 200f) }, "Al puerto");

            // La argolla solo se alcanza desde la barca con marea alta.
            yield return EsperarHora(2, "Marea alta");
            yield return Ir(new Vector3(414.5f, 4f, 200f), "Al borde del muelle", 0.5f);
            yield return Saltos(new[] { new Vector3(418.4f, 2.7f, 200f), new Vector3(421.5f, 2.6f, 200f), new Vector3(426.5f, 2.6f, 200f) }, "A la barca");
            yield return Pulsar("Amarrar");
            Comprobar(Has(BahiaIds.BarcaAmarrada), "amarra la barca a la argolla");

            // Con la marea aún alta se vuelve saltando por las piedras; si ya baja, por la escala de la dársena (solo con
            // marea baja). Así lo haría quien juega: las piedras bajan con la marea y la escala evita quedarse en la barca.
            if (Marea.Nivel > 0.5f && !Marea.Cambiando)
                yield return Saltos(new[] { new Vector3(421.5f, 2.6f, 200f), new Vector3(418.4f, 2.7f, 200f), new Vector3(414.5f, 4f, 200f) }, "Vuelta al muelle");
            else
            {
                var escala = FindAnyObjectByType<EscalaBarca>();
                float limiteEscala = Time.time + 300f;
                while (!escala.CanInteract && Time.time < limiteEscala)
                    yield return null;
                yield return Pulsar("escala");
                yield return new WaitForSeconds(0.5f);
                Comprobar(player.transform.position.y > 3.5f, $"con la marea bajando se sube al muelle por la escala (está en {player.transform.position})");
            }
            yield return EsperarHora(0, "Marea baja");
            yield return new WaitForSeconds(1f);
            Comprobar(Has(BahiaIds.RejaAbierta), "al bajar la marea, la cadena levanta la reja");
        }

        IEnumerator Galerias()
        {
            Etapa("Galerías");
            yield return Andar(new[] { new Vector3(406f, 4f, 205f), new Vector3(408f, 4f, 213f) }, "Rodeando la dársena");
            if (desde == 7 && rapido)
            {
                // Reproduce la recuperación percibida por la jugadora sin tener que esperar el ciclo entero.
                yield return Andar(BahiaMapa.Bajamar.Take(4).ToArray(), "Bajamar antes de la crecida", false, 1.2f, false);
                int vueltas = regreso.Regresos;
                Marea.Fijar(1);
                yield return new WaitForSeconds(1.7f);
                Comprobar(regreso.Regresos == vueltas + 1 && player.transform.position.y > Marea.Nivel,
                    "la marea devuelve a tierra firme");
                Comprobar(BahiaGuion.Objective().Contains("Espera") && BahiaGrafo.Destinos().Contains(BahiaMapa.Bajamar[0]),
                    "con el paso cubierto, objetivo y medallón indican dónde esperar");
                // Retoma desde el punto seguro donde lo dejó la marea.
                if (Plano(player.transform.position - BahiaMapa.Piedra_Puerto) < 8f)
                    yield return Andar(AccesoGalerias.VueltaDarsena.Skip(1).ToArray(), "De la piedra al inicio", false, 1.2f, false);
                Marea.Fijar(0);
                yield return new WaitForSeconds(2.6f);
                Comprobar(BahiaGrafo.Destinos().Contains(AccesoGalerias.PieDeReja),
                    "al bajar otra vez, el medallón indica la reja");
            }

            int regresosAntes = regreso.Regresos;
            yield return Andar(BahiaMapa.Bajamar, "Bajamar", false, 1.2f, false);
            yield return Andar(BahiaMapa.Galeria.Take(6).ToArray(), "Entrada a las Galerías", false, 1.2f, false);
            Comprobar(player.transform.position.y < -30f && regreso.Regresos == regresosAntes, "baja a las Galerías sin caídas");
            Comprobar(BahiaGuion.Objective().Contains("ascua de Ilen") && BahiaGrafo.Destinos().Contains(BahiaMapa.Nicho_Ascua),
                "en la galería, objetivo y medallón señalan el ascua");
            yield return Ir(BahiaMapa.Nicho_Ascua + new Vector3(-1.5f, 0f, 1f), "Al nicho");
            yield return Pulsar("ascua");
            Comprobar(Has(BahiaIds.AscuaTomada) && Ascua.Instancia.Encendida, "toma el ascua de Ilen");
            yield return Ir(new Vector3(692f, -41f, 268f), "Al primer relieve");
            yield return Pulsar("relieve");

            // Andar sin mirar el aire apaga el ascua.
            var corrientes = FindObjectsByType<CorrienteCueva>(FindObjectsSortMode.None).OrderByDescending(c => c.Zona.center.z).ToArray();
            yield return Andar(new[] { BahiaMapa.Galeria[6], BahiaMapa.Galeria[7] }, "Hacia la primera corriente");
            int apagones = Ascua.Instancia.Apagones;
            while (!corrientes[0].Soplando) yield return null;
            yield return Andar(new[] { BahiaMapa.Galeria[8] }, "Sin mirar el aire");
            yield return new WaitForSeconds(2.5f);
            Comprobar(Ascua.Instancia.Apagones > apagones, "la corriente apaga el ascua a quien no lee el aire");
            NichoAscua vuelta = Ascua.Instancia.Ultimo;
            Comprobar(BahiaGuion.Objective().Contains("último nicho") && BahiaGrafo.Destinos().Contains(vuelta.transform.position),
                "al apagarse, el objetivo y Q llevan al nicho donde recuperar el ascua");
            yield return Andar(new[] { BahiaMapa.Galeria[7], BahiaMapa.Galeria[6], BahiaMapa.Galeria[5] }, "Vuelta por la galería");
            yield return Ir(vuelta.transform.position + new Vector3(-1.4f, 0f, 1f), "Vuelta al nicho");
            yield return Pulsar("ascua");
            Comprobar(Ascua.Instancia.Encendida, "el ascua sigue viva en su nicho");

            Vector3[] refugios = { new Vector3(705f, -56f, 214f), new Vector3(706.2f, -56f, 150f), new Vector3(709.6f, -56f, 100f) };
            yield return Andar(new[] { new Vector3(697f, -43.5f, 249f) }, "Vuelta a la corriente", true, 1.2f);
            // Con calma se cruza, de refugio en refugio.
            yield return EsperarCalma(corrientes[0]);
            yield return Andar(new[] { BahiaMapa.Galeria[6], refugios[0] }, "Primer tramo", true, 1.2f);
            Comprobar(Ascua.Instancia.Encendida, "cruza el primer tramo en calma");
            yield return EsperarCalma(corrientes[0]);
            yield return Andar(new[] { BahiaMapa.Galeria[8], BahiaMapa.Galeria[9] }, "Sala bajo la bahía");

            // Bruma, en su ramal.
            int antesDeBruma = regreso.Regresos;
            yield return Andar(BahiaGrafo.RamalBruma.Take(4).Append(BahiaMapa.Cueva_Bruma + new Vector3(1.8f, -2f, 0.6f)).ToArray(),
                "Ramal de Bruma", false, 0.8f, false);
            Comprobar(regreso.Regresos == antesDeBruma, "llega a Bruma caminando sin caer");
            yield return Pulsar("niña");
            yield return Pulsar("niña");
            Comprobar(Has(BahiaIds.BrumaHallada) && Has(BahiaIds.BrumaLuz), "Bruma decide seguir la luz");
            yield return Andar(BahiaGrafo.RamalBruma.Reverse().Skip(1).ToArray(), "Vuelta del ramal", false, 1f, false);
            yield return Ir(new Vector3(706f, -56f, 183f), "Al segundo relieve");
            yield return Pulsar("relieve");

            yield return EsperarCalma(corrientes[1]);
            yield return Andar(new[] { BahiaMapa.Galeria[10], refugios[1] }, "Segundo tramo");
            yield return EsperarCalma(corrientes[1]);
            yield return Andar(new[] { BahiaMapa.Galeria[11], BahiaMapa.Galeria[12] }, "Tras el segundo tramo");
            yield return Ir(new Vector3(709f, -56f, 118f), "Al tercer relieve");
            yield return Pulsar("relieve");
            Comprobar(Has(BahiaIds.Verdad), "lee la verdad sobre Ilen");
            yield return EsperarCalma(corrientes[2]);
            yield return Andar(new[] { refugios[2] }, "Tercer tramo");
            yield return EsperarCalma(corrientes[2]);
            yield return Andar(new[] { BahiaMapa.Galeria[13], BahiaMapa.Galeria[14], BahiaMapa.Grieta + new Vector3(0f, -2f, 3f) }, "A la grieta");
            Comprobar(Ascua.Instancia.Encendida, "llega con el ascua encendida");
            yield return EncenderGrietaYSubir();
        }

        IEnumerator ComprobarLevitacion(string nombre)
        {
            yield return new WaitForSeconds(0.75f);
            var animacion = player.GetComponent<AnimacionProtagonista>();
            Comprobar(animacion != null && animacion.Actual == AnimacionProtagonista.Postura.Levitar && animacion.Peso > 0.8f,
                $"se mezcla la postura de levitación en {nombre}");
            if (animacion == null) yield break;
            Transform modelo = animacion.GetComponentInChildren<Animator>().transform;
            float baja = modelo.localPosition.y, alta = baja;
            for (float fin = Time.time + 1.1f; Time.time < fin;)
            {
                yield return null;
                baja = Mathf.Min(baja, modelo.localPosition.y);
                alta = Mathf.Max(alta, modelo.localPosition.y);
            }
            Comprobar(alta - baja > 0.01f, $"el cuerpo se mece en {nombre}");
        }

        IEnumerator EncenderGrietaYSubir()
        {
            int antesDeSubir = regreso.Regresos;
            yield return Pulsar("grieta");
            Comprobar(Has(BahiaIds.GrietaEncendida), "el ascua enciende la grieta");
            if (prueba == "levitacion")
                yield return ComprobarLevitacion("la columna de la Grieta");
            yield return new WaitForSeconds(11f);
            Comprobar(player.transform.position.y > 100f, $"la columna de luz sube al Cabo; está en {player.transform.position}");
            yield return new WaitForSeconds(1f);
            Comprobar(Has(BahiaIds.CaboLlegada), "llega al Cabo del Faro");
            Comprobar(regreso.Regresos == antesDeSubir, "la columna atraviesa el nivel de las nubes sin activar el retorno");
        }

        /// <summary>Por la terraza se rodea la torre: no se puede ir en línea recta.</summary>
        IEnumerator IrTerraza(Vector3 destino, string nombre, float tolerancia = 1.6f, bool radial = false)
        {
            Vector3 c = BahiaMapa.Terraza;
            float a0 = Mathf.Atan2(player.transform.position.z - c.z, player.transform.position.x - c.x);
            float a1 = Mathf.Atan2(destino.z - c.z, destino.x - c.x);
            float d = Mathf.DeltaAngle(a0 * Mathf.Rad2Deg, a1 * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            var ruta = new List<Vector3>();
            int n = Mathf.CeilToInt(Mathf.Abs(d) / 0.45f);
            // Hasta el ángulo del destino por fuera (r = 21) y luego hacia dentro: los pináculos del balcón están en
            // r = 19,5, junto a los espejos, y una diagonal directa se los llevaba por delante. Un jugador los rodea.
            for (int i = 1; i < (radial ? n + 1 : n); i++)
                ruta.Add(new Vector3(c.x + Mathf.Cos(a0 + d * i / n) * 21f, c.y, c.z + Mathf.Sin(a0 + d * i / n) * 21f));
            if (ruta.Count > 0)
                yield return Andar(ruta, nombre + " (rodeo)");
            yield return Ir(destino, nombre, tolerancia);
        }

        IEnumerator EsperarCalma(CorrienteCueva c)
        {
            // Se sale al empezar la calma, como quien ha leído el polvo.
            while (!c.Soplando)
                yield return null;
            while (c.Soplando)
                yield return null;
            yield return null;
        }

        IEnumerator Faro()
        {
            Etapa("Faro");
            yield return Andar(BahiaMapa.Cabo, "Por el Cabo");
            // Rampa_Inicio (r = 30) queda dentro del muro inclinado de la torre: la escalera desemboca en el borde exterior de
            // la rampa (bahia_zonas.zona_cabo, r = 34,4). Se sube hasta pisar la rampa, ya sobre ella (r = 33,5).
            Vector3 eje = BahiaMapa.Terraza, arranque = BahiaMapa.Rampa_Inicio;
            for (float k = 0f; k <= 1f; k += 0.0025f)
            {
                Vector3 q = Vector3.Lerp(BahiaMapa.Rampa_Pie, BahiaMapa.Rampa_Inicio, k);
                if (new Vector2(q.x - eje.x, q.z - eje.z).magnitude <= 33.5f) { arranque = q; break; }
            }
            // Altura de la rampa en ese ángulo (bahia_hitos.faro: z = Z_CABO - 3 + 30 + 106 t).
            float angulo = Mathf.Repeat(Mathf.Atan2(arranque.z - eje.z, arranque.x - eje.x), Mathf.PI * 2f);
            arranque.y = 109f + 30f + 106f * (angulo - 0.6f) / (Mathf.PI * 2f * 2.6f);
            yield return Andar(new[] { BahiaMapa.Rampa_Pie, arranque }, "Escalera al arranque de la rampa");
            var rampa = new List<Vector3>();
            for (float t = 0.04f; t <= 1.001f; t += 0.02f)
            {
                float a = t * Mathf.PI * 2f * 2.6f + 0.6f;
                // Centro de la franja transitable: al pie, la falda de la torre cubre el borde interior (r - 1 .. r + 1).
                float r = 31f - 16f * Mathf.Pow(t, 0.75f) + 3f;
                rampa.Add(new Vector3(722f + Mathf.Cos(a) * r, 139f + 106f * t, -58f + Mathf.Sin(a) * r));
            }
            yield return Andar(rampa, "Rampa en espiral");
            Comprobar(player.transform.position.y > 235f, $"sube la rampa; altura {player.transform.position.y:0}");
            var tramo = new List<Vector3>();
            const float entrada = 5.6f;
            float inicio2 = Mathf.PI * 2f * 2.6f + 0.6f, fin = entrada + Mathf.PI * 4f;
            for (int i = 1; i <= 17; i += 2)
            {
                float a1 = inicio2 + i * (fin - inicio2) / 18f;
                float r1 = Mathf.Min(18f + 1.3f * i, 31f);
                tramo.Add(new Vector3(722f + Mathf.Cos(a1) * r1, 245f + 13f * i / 18f, -58f + Mathf.Sin(a1) * r1));
            }
            foreach (float r2 in new[] { 31f, 27f, 22f })
                tramo.Add(new Vector3(722f + Mathf.Cos(entrada) * r2, 258f, -58f + Mathf.Sin(entrada) * r2));
            foreach (Vector3 punto in tramo)
                yield return Andar(new[] { punto }, "Tramo final " + punto, true, 1.2f);
            Comprobar(player.transform.position.y > 254f, $"llega a la terraza; altura {player.transform.position.y:0}");

            var espejos = FindObjectsByType<RitualMirror>(FindObjectsSortMode.None).ToDictionary(m => m.DisplayName);
            var braseros = FindObjectsByType<RitualBrazier>(FindObjectsSortMode.None).ToDictionary(b => b.Mirror.DisplayName);
            var ritual = FindAnyObjectByType<LighthouseRitual>();

            // Encender sin orientar: se apaga y explica.
            yield return Encender(braseros["espejo de quien espera"]);
            yield return Encender(braseros["espejo de quien vuelve"]);
            yield return Encender(braseros["espejo de quien parte"]);
            yield return new WaitForSeconds(3.5f);
            Comprobar(ritual.Failures == 1 && !Has(Ids.RitoTres), "el rito falla con los espejos sin orientar");
            foreach (string n in new[] { "espejo de quien espera", "espejo de quien vuelve", "espejo de quien parte" })
            {
                RitualMirror m = espejos[n];
                yield return IrTerraza(m.transform.position + (BahiaMapa.Terraza - m.transform.position).normalized * 1.5f, "Al espejo");
                int vueltas = 0;
                while (!m.Aligned && vueltas++ < 10)
                {
                    yield return Pulsar("Girar");
                    yield return new WaitForSeconds(0.7f);
                }
                Comprobar(m.Aligned, n + " apunta a su hogar");
            }
            // Orden equivocado.
            yield return Encender(braseros["espejo de quien parte"]);
            yield return Encender(braseros["espejo de quien vuelve"]);
            yield return Encender(braseros["espejo de quien espera"]);
            yield return new WaitForSeconds(3.5f);
            Comprobar(ritual.Failures == 2, "el rito falla si la llama no sigue a la noche");
            yield return Encender(braseros["espejo de quien espera"]);
            yield return Encender(braseros["espejo de quien vuelve"]);
            yield return Encender(braseros["espejo de quien parte"]);
            yield return new WaitForSeconds(2.5f);
            Comprobar(Has(Ids.RitoTres), "las tres luces arden");

            RitualMirror huella = espejos["espejo de la huella"];
            yield return IrTerraza(huella.transform.position + (BahiaMapa.Terraza - huella.transform.position).normalized * 1.5f, "Al cuarto espejo", 1.6f, true);
            int giros = 0;
            while (!huella.Aligned && giros++ < 10)
            {
                yield return Pulsar("Girar");
                yield return new WaitForSeconds(0.7f);
            }
            yield return IrTerraza(BahiaMapa.Terraza + new Vector3(15f, 0f, 2f), "A la lente");
            yield return Pulsar("lente");
            yield return Escenas();
            Comprobar(Has(Ids.FaroEncendido), "el faro se enciende");
            Comprobar(Has(Ids.Despedidas), "las almas llegan a despedirse");
            Comprobar(Shader.GetGlobalFloat("_OR_Faro") >= 0f, "la bahía se templa");

            yield return IrTerraza(BahiaMapa.Terraza + new Vector3(-15f, 0f, 12f), "A Eloy");
            yield return Pulsar("Eloy");
            yield return IrTerraza(BahiaMapa.Guardian_Final + new Vector3(-1.6f, 0f, -1.6f), "Al Guardián");
            yield return Pulsar("Guardián");
            yield return Escenas();
            Comprobar(Has(BahiaIds.GuardianFinal) && Has(BahiaIds.EscaleraAbierta), "el verdadero encuentro con el Guardián abre la Escalera");
            yield return Ir(BahiaMapa.Guardian_Final + new Vector3(4f, 0f, 3f), "A la Escalera");
            yield return Pulsar("Escalera");
            yield return new WaitForSeconds(19f);
        }

        IEnumerator Encender(RitualBrazier b)
        {
            yield return IrTerraza(b.transform.position + (BahiaMapa.Terraza - b.transform.position).normalized * -1.2f, "Al brasero");
            yield return Pulsar("brasero");
        }

        IEnumerator Viajes()
        {
            Etapa("Comprobaciones");
            var llamada = FindAnyObjectByType<Llamada>();
            var tramos = new[] { (BahiaMapa.Despertar, BahiaMapa.Tadeo), (BahiaMapa.Tadeo, BahiaMapa.Eloy), (BahiaMapa.Eloy, BahiaMapa.Alba), (BahiaMapa.Eloy, BahiaMapa.Noa), (BahiaMapa.Eloy, BahiaMapa.Mural), (BahiaMapa.Mural, BahiaMapa.Reja), (BahiaMapa.Reja, BahiaMapa.Grieta), (BahiaMapa.Piedra_Cabo, BahiaMapa.Terraza) };
            foreach ((Vector3 a, Vector3 b) in tramos)
                Comprobar(llamada.Camino(a, b).Count > 1, $"la Llamada encuentra camino de {a} a {b}");
            yield break;
        }
    }
}
