using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HuellasDeLuz.Audio;
using HuellasDeLuz.Player;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Revisión en partida de los momentos tranquilos y bellos: sin bancos, las cuerdas que vuelven solas con su escena, el acertijo de la canción
    /// y el descenso en el viento. Las fotos de estas partes son las de la cámara del juego tal cual la ve quien juega.
    /// </summary>
    public partial class BahiaAutotest
    {
        // ------------------------------------------------------------------ Sin bancos

        /// <summary>Los bancos se retiraron (pulido 2026-11-27): no debe quedar ni el banco ni su indicación.</summary>
        IEnumerator RevisarSinBancos()
        {
            Etapa("Sin bancos");
            var restos = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.StartsWith("Banco_") || t.name.StartsWith("Prop_Banco")).Select(t => t.name).ToList();
            Comprobar(restos.Count == 0, "no queda ningún banco en la escena" + (restos.Count > 0 ? ": " + string.Join(", ", restos) : ""));
            Comprobar(!Interaction.Interactable.Active.Any(i => i.Prompt.Contains("Sentarte a mirar")), "nada ofrece «Sentarte a mirar» (Musgo, que invita a sentarse a su lado, es una conversación)");
            yield break;
        }

        /// <summary>Un sitio libre junto a un punto, con suelo firme debajo, donde quepa de pie.</summary>
        Vector3 Junto(Vector3 p)
        {
            foreach (float r in new[] { 1.3f, 1.8f, 2.4f })
                for (int a = 0; a < 360; a += 30)
                {
                    Vector3 q = p + Quaternion.Euler(0f, a, 0f) * Vector3.forward * r;
                    if (!Physics.Raycast(q + Vector3.up * 1.5f, Vector3.down, out RaycastHit h, 2.5f, ~0, QueryTriggerInteraction.Ignore) || h.normal.y < 0.85f)
                        continue;
                    q = h.point;
                    if (!Physics.CheckCapsule(q + Vector3.up * 0.5f, q + Vector3.up * 1.5f, 0.35f, ~0, QueryTriggerInteraction.Ignore))
                        return q;
                }
            return p + Vector3.up * 0.6f;
        }

        /// <summary>Nombre de lo que tapa a la protagonista desde la cámara del juego, o null si se la ve.</summary>
        string CamaraVe(out float distancia)
        {
            Vector3 c = Camera.main.transform.position, cab = player.transform.position + Vector3.up * 1.1f;
            distancia = Vector3.Distance(c, cab);
            foreach (var (a, b) in new[] { (c, cab), (cab, c) })
                foreach (RaycastHit h in Physics.RaycastAll(a, b - a, Vector3.Distance(a, b), ~0, QueryTriggerInteraction.Ignore))
                    if (h.collider.GetComponentInParent<PlayerController>() == null)
                        return h.collider.name;
            return null;
        }

        // ------------------------------------------------------------------ Cuerdas de las campanas

        IEnumerator RevisarCampanas()
        {
            Etapa("Cuerdas de las campanas");
            GameState.Set(BahiaIds.EloyMet);
            GameState.Set(BahiaIds.NoaMet);
            Comprobar(BahiaGuion.Objective().Contains("(0/4)"), $"objetivo antes de soltar: «{BahiaGuion.Objective()}»");
            Comprobar(BahiaGrafo.Destinos().Contains(BahiaMapa.Campana_1), "el medallón señala la primera campana");
            var hilos = FindObjectsByType<CuerdaDeLuz>().OrderBy(h => h.name).ToList();
            var cuerdas = FindObjectsByType<CuerdaCampana>().OrderBy(c => c.name).ToList();
            Comprobar(hilos.Count == 4 && hilos.All(h => !h.Llegada), "cuatro hilos, ninguno ha llegado");
            // Mismo nombre en todas partes: cuerda, campana del peñasco, guion y cuaderno.
            for (int i = 0; i < 4; i++)
                Comprobar(cuerdas[i].Prompt.Contains(CancionDeNoa.Nombres[cuerdas[i].Nota]), $"la cuerda {i} se llama por su campana: «{cuerdas[i].Prompt}»");
            var sueltas = FindObjectsByType<AccionSimple>().Where(a => a.Prompt.Contains("Soltar")).ToList();
            Comprobar(sueltas.Count == 4 && CancionDeNoa.Nombres.All(n => sueltas.Any(a => a.Prompt.Contains("campana " + n))), "las cuatro campanas de los peñascos usan los mismos nombres");
            string cuaderno = string.Join(" ", BahiaGuion.Journal.Select(j => j.Text));
            Comprobar(cuaderno.Contains("la diminuta, la grande, la mediana") && cuaderno.Contains("la grande, la mediana, la pequeña"), "el cuaderno guarda principio y final con las mismas palabras");
            Comprobar(!string.Join(" ", Guion.Speakers["noa"].Branches.SelectMany(b => b.Lines)).Contains("grave, media, aguda"), "Noa ya no usa «grave, media, aguda» sin nombrar las campanas");
            var senales = FindObjectsByType<SenalDeInteres>().Count(x => x.name.StartsWith("Soltar_Campana") && x.Activa);
            Comprobar(senales == 4, $"las cuatro campanas relucen y suenan mientras esperan ({senales})");

            // Con escenas: la cámara de cada campana nunca se mete en la geometría y se ve lo que pasa.
            Mundo1Sequences.SkipPresentation = false;
            string[] resto = { BahiaIds.Campana2, BahiaIds.Campana3, BahiaIds.Campana4 };
            for (int i = 0; i < 4; i++)
            {
                if (i == 0)
                {
                    yield return Teletransporte(BahiaMapa.Campana_1 + new Vector3(1.6f, 0.2f, 1.2f));
                    yield return new WaitForSeconds(0.6f);
                    yield return Pulsar("Soltar");
                }
                else
                {
                    // Como quien juega: junto a la campana al soltarla.
                    Vector3[] rocas = { BahiaMapa.Campana_1, BahiaMapa.Campana_2, BahiaMapa.Campana_3, BahiaMapa.Campana_4 };
                    yield return Teletransporte(rocas[i] + new Vector3(1.6f, 0.2f, 1.2f));
                    yield return new WaitForSeconds(0.6f);
                    GameState.Set(resto[i - 1]);
                }
                yield return new WaitForSeconds(0.3f);
                int choques = 0, muestras = 0, ciega = 0, foto = 0;
                float t0 = Time.time;
                while (CinematicDirector.Instance.IsPlaying && Time.time - t0 < 20f)
                {
                    muestras++;
                    Collider[] dentro = Physics.OverlapSphere(Camera.main.transform.position, 0.3f, ~(1 << 2), QueryTriggerInteraction.Ignore);
                    if (dentro.Length > 0)
                    {
                        choques++;
                        Say($"    cámara dentro de {dentro[0].name} en {Camera.main.transform.position}");
                    }
                    float e = Time.time - t0;
                    if (i < 2 && foto < 3 && e > 2.4f + foto * 2.4f)
                    {
                        foto++;
                        yield return FotoJuego($"campana{i + 1}_plano{foto}");
                        continue;
                    }
                    yield return new WaitForSeconds(0.1f);
                }
                CameraShot[] planos = hilos[i].UltimosPlanos;
                if (planos != null)
                {
                    Vector3 bell = hilos[i].Origen + Vector3.up * 0.6f;
                    ciega += EncuadreSeguro.Libre(planos[0].from, new[] { bell }) ? 0 : 1;
                    ciega += EncuadreSeguro.Libre(planos[1].from, new[] { hilos[i].Destino }) ? 0 : 1;
                }
                yield return new WaitForSeconds(1.5f);
                Comprobar(planos != null && choques == 0 && ciega == 0, $"campana {i + 1}: {muestras} muestras de cámara, {choques} dentro de la geometría, {ciega} planos sin ver su objetivo");
                Comprobar(hilos[i].Llegada && cuerdas[i].CanInteract, $"campana {i + 1}: la cuerda llega al puesto de Noa");
            }
            Mundo1Sequences.SkipPresentation = true;
            Comprobar(Has(BahiaIds.CampanasLibres), "la regla de las cuatro campanas se cumple");
            string obj = BahiaGuion.Objective();
            Comprobar(obj.Contains("carillón"), $"con las cuerdas de vuelta y sin el final, el objetivo lleva al carillón: «{obj}»");
            Comprobar(BahiaGrafo.Destinos().Contains(BahiaMapa.Carillon), "el medallón señala el carillón");
            var carillon = FindAnyObjectByType<Carillon>();
            Comprobar(carillon != null && carillon.Llama, "el carillón reluce y suena mientras falta su final");
            Branch rama = Guion.Speakers["noa"].Pick();
            Comprobar(rama != null && rama.Lines.Any(l => l.Contains("carillón")), $"Noa dice dónde está el final: «{rama?.Lines[0]}»");
            yield return Foto("cuerdas_en_el_puesto", BahiaMapa.Noa + new Vector3(-2f, 2.6f, -4f), BahiaMapa.Cuerdas + new Vector3(0f, 1.6f, -1.5f), 58f);
            yield return Foto("hilos_hasta_las_campanas", new Vector3(430f, 118f, 222f), new Vector3(490f, 108f, 240f), 62f);

            yield return Teletransporte(BahiaMapa.Carillon + new Vector3(0f, 0f, -2.4f));
            yield return Foto("carillon_llama", BahiaMapa.Carillon + new Vector3(4f, 2.4f, -7f), BahiaMapa.Carillon + Vector3.up * 3.5f, 55f);
            yield return Pulsar("carillón");
            yield return new WaitForSeconds(3.5f);
            Comprobar(Has(BahiaIds.Carillon) && !carillon.Llama, "el carillón da el final y deja de llamar");
            Comprobar(BahiaGuion.Objective().Contains("canción entera"), $"objetivo tras el carillón: «{BahiaGuion.Objective()}»");

            // En el puesto: una nota equivocada apaga la partitura; tras dos intentos fallidos, Noa ayuda sin dar la solución.
            var cancion = FindAnyObjectByType<CancionDeNoa>();
            yield return Teletransporte(BahiaMapa.Cuerdas + new Vector3(-3f, 0f, -3f));
            var porNota = cuerdas.OrderBy(c => c.Nota).ToArray();
            yield return Tocar(porNota, new[] { 0, 1, 3 });
            yield return Tocar(porNota, new[] { 0, 2 });
            Comprobar(cancion.IntentosFallidos >= 2 && !Has(BahiaIds.Cancion), $"dos intentos equivocados no resuelven ({cancion.IntentosFallidos} fallidos)");
            yield return Tocar(porNota, new[] { 0, 1, 2 });
            Comprobar(cancion.Progreso == 3, $"el principio se ilumina en la partitura ({cancion.Progreso}/6)");
            yield return Foto("partitura_a_medias", BahiaMapa.Cuerdas + new Vector3(0.3f, 2.6f, -6.5f), BahiaMapa.Cuerdas + new Vector3(0f, 1.1f, -2.6f), 45f);
            yield return Tocar(porNota, new[] { 3, 0, 1 });
            yield return new WaitForSeconds(2f);
            Comprobar(Has(BahiaIds.Cancion), "la canción completa (grande, mediana, pequeña, diminuta, grande, mediana) devuelve el viento");
        }

        // ------------------------------------------------------------------ Descenso

        IEnumerator RevisarDescenso()
        {
            Etapa("Descenso al puerto");
            DescensoDelViento.PermitirEnPruebas = true;
            var d = FindAnyObjectByType<DescensoDelViento>();
            var postura = player.GetComponent<PosturaDeDescenso>();
            var puerta = FindAnyObjectByType<PuertaDelViento>();
            Vector3[] r = BahiaMapa.Bajada_Puerto;
            Vector3 atras = r[0] - r[1];
            atras.y = 0f;

            // Con el reloj parado la puerta duerme y la bajada se camina.
            // La revisión empieza con el reloj parado.
            yield return new WaitForSeconds(0.5f);
            Comprobar(!d.Abierta && puerta != null && !puerta.Viva, "antes del reloj, la Puerta del Viento está quieta");
            yield return Foto("puerta_quieta", r[0] + atras.normalized * 16f + Vector3.up * 3f, r[0] + Vector3.up * 2f, 58f);
            yield return Teletransporte(r[0] + atras.normalized * 5f);
            yield return Andar(new[] { r[0], r[1] }, "Bajada a pie con el reloj parado", false);
            Comprobar(d.Descensos == 0, "sin el reloj en marcha no hay descenso");

            GameState.Set(BahiaIds.RelojMarcha);
            yield return new WaitForSeconds(3f);
            Comprobar(d.Abierta && puerta.Viva, "con el reloj en marcha la puerta se abre al viento");
            yield return Foto("puerta_viva", r[0] + atras.normalized * 16f + Vector3.up * 3f, r[0] + Vector3.up * 2f, 58f);
            yield return Teletransporte(r[0] + atras.normalized * 5f);
            yield return new WaitForSeconds(0.8f);
            int regresos = regreso.Regresos;
            float tope = Time.time + 12f;
            while (!d.Deslizando && Time.time < tope)
            {
                Vector3 haciaAbajo = r[1] - player.transform.position;
                haciaAbajo.y = 0f;
                haciaAbajo.Normalize();
                player.AutomationMove = new Vector2(haciaAbajo.x, haciaAbajo.z);
                player.AutomationSprint = false;
                yield return null;
            }
            player.AutomationMove = Vector2.zero;
            Comprobar(d.Deslizando, "al cruzar la puerta, el viento la lleva");
            float inicio = Time.time;
            yield return new WaitForSeconds(1.5f);
            Comprobar(AudioDirector.MusicaActual == "descenso" && postura.Activa && postura.Peso > 0.9f && interactor.Suspended && player.Guiada,
                $"suena la música del descenso ({AudioDirector.MusicaActual}), se pone de lado y el control queda en pausa");
            int foto = 0, dentro = 0, muestras = 0;
            var anim = player.GetComponentInChildren<Animator>();
            float velAnim = 0f;
            while (d.Deslizando && Time.time - inicio < 75f)
            {
                float t = Time.time - inicio;
                player.AutomationMove = new Vector2(Mathf.Sin(t * 0.9f) * 0.6f, 0f);
                muestras++;
                if (Physics.CheckSphere(Camera.main.transform.position, 0.25f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                    dentro++;
                if (t > 2f)
                    velAnim = Mathf.Max(velAnim, anim.GetFloat("Velocidad"));
                if (foto < 7 && t > 2.5f + foto * 3.2f)
                {
                    foto++;
                    Say($"  deslizándose: {t:0.0} s, en {player.transform.position}, pies a {postura.HuecoPies:+0.00;-0.00} m del suelo");
                    yield return FotoJuego($"descenso_{foto}");
                }
                yield return null;
            }
            player.AutomationMove = Vector2.zero;
            yield return new WaitForSeconds(2.5f);
            Vector3 fin = d.Final;
            Comprobar(!d.Deslizando && Plano(player.transform.position - fin) < 4f && !player.Guiada && player.IsGrounded && !interactor.Suspended,
                $"llega al puerto de pie en {d.Duracion:0.0} s y vuelve el control; está a {Plano(player.transform.position - fin):0.0} m del final");
            Comprobar(d.Duracion > 12f && d.Duracion < 45f, $"el descenso dura {d.Duracion:0.0} s");
            Comprobar(d.VelocidadMaxima > 9f && d.VelocidadMaxima <= 14.5f, $"velocidad máxima {d.VelocidadMaxima:0.0} m/s");
            Comprobar(dentro == 0, $"la cámara no atraviesa nada ({muestras} muestras, {dentro} dentro; se acercó por obstáculo {d.CamaraTapada} fotogramas)");
            Comprobar(d.PeorHuecoPies < 0.2f, $"los pies apoyan en el suelo (peor hueco {d.PeorHuecoPies:0.00} m)");
            Comprobar(velAnim < 0.5f, $"debajo de la postura no corre ningún ciclo de andar (velocidad del Animator {velAnim:0.00})");
            Comprobar(regreso.Regresos == regresos, "la marea no la devuelve durante el descenso");
            Comprobar(Has(BahiaIds.PuertoLlegada), "llegar al puerto se apunta para el objetivo");
            Comprobar(postura.Peso < 0.05f, "vuelve a la postura normal");
            yield return Andar(r.Reverse().ToArray(), "Subida a pie desde el puerto");
            Comprobar(d.Descensos == 1 && !d.Deslizando, "subir andando no dispara el descenso");
            DescensoDelViento.PermitirEnPruebas = false;
        }

        // ------------------------------------------------------------------ Interfaz

        IEnumerator RevisarInterfaz()
        {
            Etapa("Interfaz");
            var interfaz = FindAnyObjectByType<InterfazBahia>();
            Comprobar(interfaz != null && interfaz.Aplicada, "la interfaz propia de la Bahía está aplicada");
            yield return Teletransporte(BahiaMapa.Eloy + new Vector3(-1.6f, 0f, -1.6f));
            yield return new WaitForSeconds(1f);
            hud.SetObjective("Jardines: haz llegar el agua del estanque al árbol de Rocío · Campanario: toca la canción entera con las cuerdas de Noa (0/2)");
            yield return new WaitForSeconds(1f);
            yield return FotoConInterfaz("ui_indicacion_y_objetivo");
            hud.ShowDialogue("Eloy", new[] { "Este reloj movía la marea de toda la bahía. Lo paré yo, con estas manos. A la hora en que se fue mi hermana." });
            yield return new WaitForSeconds(3.5f);
            yield return FotoConInterfaz("ui_dialogo");
            while (hud.IsDialogueOpen) { interactor.AutomationPress(); yield return new WaitForSeconds(0.2f); }
            hud.ShowToast("La cuerda de la campana grande ha llegado al puesto de Noa (1/4).", 4f);
            hud.ShowBanner("La canción vuelve a oírse en toda la bahía", 4f);
            yield return new WaitForSeconds(1.8f);
            yield return FotoConInterfaz("ui_mensajes");
            StartCoroutine(hud.ShowTitle("El Puerto", "donde la marea trabaja", 2f));
            yield return new WaitForSeconds(1.5f);
            yield return FotoConInterfaz("ui_titulo");
        }

        /// <summary>Foto con la interfaz: los lienzos pasan un momento a dibujarse con la cámara.</summary>
        IEnumerator FotoConInterfaz(string nombre)
        {
            var lienzos = FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay).ToList();
            foreach (Canvas c in lienzos)
            {
                c.renderMode = RenderMode.ScreenSpaceCamera;
                c.worldCamera = Camera.main;
                c.planeDistance = 0.5f;
            }
            Canvas.ForceUpdateCanvases();
            yield return FotoJuego(nombre);
            foreach (Canvas c in lienzos)
                c.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        IEnumerator FotoJuego(string nombre)
        {
            yield return null;
            Camera cam = Camera.main;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(Path.Combine(dirFotos, nombre + ".png"), tex.EncodeToPNG());
            RenderTexture.active = null;
            cam.targetTexture = null;
            Destroy(tex);
            rt.Release();
            Destroy(rt);
        }
    }
}
