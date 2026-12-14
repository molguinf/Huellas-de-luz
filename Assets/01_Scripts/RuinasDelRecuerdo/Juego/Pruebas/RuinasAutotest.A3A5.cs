#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using C = HuellasDeLuz.Ruinas.ContenidoRuinas;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>
    /// Segunda etapa de la prueba en modo juego: A3, A4 y A5 con «-ruinas-a3a5». Parte de la partida que deja la prueba de
    /// A0–A2 (ruinas_autotest.json, en el centro de la plaza) y la continúa andando de verdad con el teclado virtual:
    ///  · A3: estela bloqueada antes de Nerea, canales, agua al desagüe, desviadores, recarga a mitad, fuente con un error,
    ///        corrección sin reiniciar, ecos de canal sin caducidad, cierre y atajo a la plaza;
    ///  · A4: Silas, atril vacío, tres nichos con su escena y su página, recarga con páginas puestas, orden equivocado,
    ///        retirar sin perder, orden correcto y puertas del Palacio;
    ///  · A5: estela fuera de orden, relieves, tramos en orden, recarga a mitad, contemplación, recarga en un descanso
    ///        (vuelta al pie), «Conservar el recuerdo», escalinata en piedra, Puerta del Perdón y salida.
    /// «-ruinas-a3a5 -ruinas-recarga» abre lo que dejó la anterior y comprueba que todo vuelve resuelto.
    /// Informe y capturas: Docs/Revisiones/Ruinas/A3_A5/.
    /// </summary>
    public sealed partial class RuinasAutotest
    {
        public const string ArgumentoSegundaEtapa = "-ruinas-a3a5";
        static bool SegundaEtapa => Array.IndexOf(Environment.GetCommandLineArgs(), ArgumentoSegundaEtapa) >= 0;

        IEnumerator ProbarA3A5()
        {
            Comprobar(Estado.Tiene(C.A0) && Estado.Tiene(C.A1) && Estado.Tiene(C.A2) && !Estado.Tiene(C.A3),
                "Partida de partida: A0–A2 resueltos (la deja la prueba de A0–A2), A3 sin empezar");
            if (fallo) yield break;
            Comprobar(sesion.AcertijoActual == sesion.A3, "El objetivo pasa al Acueducto: «" + sesion.Hud.TextoObjetivo + "»");
            RevisarAristas();
            yield return ProbarA3();
            if (!fallo) yield return ProbarA4();
            if (!fallo) yield return ProbarA5();
            if (!fallo) yield return ProbarGuardadoA3A5();
        }

        /// <summary>Informativo: aristas llanas del grafo de la guía que una línea a media altura choca con algo.</summary>
        void RevisarAristas()
        {
            int total = 0, chocan = 0;
            foreach ((Vector3 a, Vector3 b) in sesion.Guia.Aristas())
            {
                if (Mathf.Abs(a.y - b.y) > 0.3f || Vector3.Distance(a, b) < 0.5f) continue;
                total++;
                foreach (float h in new[] { 0.6f, 1.4f })
                {
                    if (!Physics.Linecast(a + Vector3.up * h, b + Vector3.up * h, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (hit.transform.IsChildOf(sesion.Protagonista.transform)) continue;
                    chocan++;
                    Nota($"Arista {a} → {b} choca a {h} m con «{hit.collider.name}» en {hit.point}");
                    break;
                }
            }
            Nota($"Aristas llanas revisadas: {total}; con choque: {chocan} (puertas cerradas y ecos apagados cuentan como choque).");
        }

        /// <summary>Cuando una indicación no aparece: qué hay cerca, si está disponible y qué tapa la vista.</summary>
        void DiagnosticoInteraccion()
        {
            Vector3 pie = Pos, ojos = pie + Vector3.up * 1.3f;
            foreach (InteractuableRuinas c in InteractuableRuinas.Activos)
            {
                if (c == null) continue;
                Vector3 d = c.Punto - pie;
                float plano = new Vector2(d.x, d.z).magnitude;
                if (plano > 6f) continue;
                string tapa = "nada";
                Vector3 meta = c.Centro;
                foreach (RaycastHit h in Physics.RaycastAll(ojos, (meta - ojos).normalized, Vector3.Distance(ojos, meta), ~0, QueryTriggerInteraction.Ignore))
                    if (!h.transform.IsChildOf(sesion.Protagonista.transform) && !h.transform.IsChildOf(c.transform) && h.distance < Vector3.Distance(ojos, meta) - 0.6f)
                    { tapa = $"«{h.collider.name}» a {h.distance:F2} m en {h.point}"; break; }
                Nota($"Cerca: {c.name} «{c.Indicacion}» disponible={c.Disponible(sesion)} plano={plano:F2}/{c.Radio:F1} dy={d.y:F2} centro={meta} tapa={tapa}");
            }
        }

        // ================================================================ A3

        IEnumerator ProbarA3()
        {
            A3AguaQueRecuerda a3 = sesion.A3;
            Comprobar(a3.Posicion(1) == 1 && a3.Posicion(2) == 1 && a3.Posicion(3) == 1, "Los tres desviadores empiezan hacia el desagüe");
            Comprobar(!a3.DepositoA.LLeno && !a3.AguaEnJardin, "Depósitos vacíos y jardín seco al empezar");

            // La estela de la gota no responde antes de hablar con Nerea.
            yield return Ruta(a3.Anclas[0].Punto, true);
            Comprobar(sesion.Guia.Camino(Pos, a3.Anclas[0].Punto).Count > 0, "De la plaza al acueducto por la puerta de A2");
            yield return Interactuar("Recordar el primer canal");
            yield return new WaitForSeconds(0.3f);
            Comprobar(!a3.Canales[0].Recordado && sesion.Hud.TextoAviso.Contains("canal"), "La estela no responde antes de hablar con Nerea: «" + sesion.Hud.TextoAviso + "»");
            yield return Captura("A3_01_estela_sin_nerea");

            Transform pdNerea = sesion.Zona("Z04_Acueducto").Find("Personajes/Nerea/PuntoDialogo");
            yield return Ruta(pdNerea.position, true);
            yield return Interactuar("Hablar");
            Comprobar(sesion.Hud.HablanteActual == "Nerea", "Conversación con Nerea");
            yield return Captura("A3_02_nerea");
            yield return Dialogo();
            Comprobar(Estado.Tiene(C.A3Nerea) && Estado.Tiene(C.A3Pista), "Nerea registra su pista en el Cuaderno");
            Comprobar(sesion.Hud.TextoObjetivo.Contains("primer tramo"), "Objetivo: «" + sesion.Hud.TextoObjetivo + "»");

            // Canal 1 → el agua llega a D1, que apunta al desagüe: se ve caer al valle.
            yield return Ruta(a3.Anclas[0].Punto, true);
            yield return Interactuar("Recordar el primer canal");
            yield return Esperar(() => a3.Canales[0].Solido, "El primer canal aparece", 3f);
            Comprobar(Estado.Tiene(C.A3Canal1), "Primer canal anotado");
            yield return Esperar(() => !sesion.EnCinematica, "El encuadre del canal termina", 6f);
            yield return Esperar(() => a3.Aguas["A3_AGUA_D1_Desague"].Llena, "El agua cruza el canal recordado y cae por el desagüe de D1", 10f);
            yield return Esperar(() => sesion.Hud.TextoAviso.Contains("desagüe"), "Aviso del agua perdida por el desagüe", 3f);
            Comprobar(!a3.Aguas["A3_AGUA_Cascada_C1Roto"].Corre, "Con el canal recordado, ya no se derrama por la rotura 1");
            yield return Captura("A3_03_desague_D1");

            // Girar D1: el agua cambia de salida al momento y llena el depósito A.
            yield return Ruta(a3.Desviadores[0].Accion.Punto, true);
            yield return Interactuar("Girar el primer desviador");
            Comprobar(a3.HaciaMeta(1) && Estado.Valor(C.Desviador(1), 1) == 0, "D1 gira hacia el primer cuenco (guardado)");
            yield return Esperar(() => !a3.Aguas["A3_AGUA_D1_Desague"].Corre && a3.Aguas["A3_AGUA_D1_Norte"].Llena, "El agua deja el desagüe y sale por la boca norte", 4f);
            yield return Esperar(() => Mathf.Abs(a3.Desviadores[0].Mostrado) < 0.01f, "La corona de D1 termina de girar", 3f);
            yield return Esperar(() => a3.DepositoA.LLeno, "El depósito A se llena", 10f);
            Comprobar(Estado.Tiene(C.A3DepositoA), "Depósito A anotado");
            yield return Captura("A3_04_deposito_A");

            // Recarga a mitad: los desviadores se guardan; el canal (eco) no.
            Nota("Se recarga la escena con D1 girado, el depósito A lleno y el primer canal recordado.");
            yield return RecargarEscena();
            if (fallo) yield break;
            a3 = sesion.A3;
            Transform ps = sesion.PuntoSeguroActual();
            Comprobar(ps != null && Vector3.Distance(Pos, ps.position) < 1.2f && !EcoDelPasado.EsTemporal(SueloBajo()),
                $"Reaparece en su punto seguro sobre piedra ({Estado.Estado.puntoSeguro}, {Pos})");
            Comprobar(a3.Posicion(1) == 0 && a3.Posicion(2) == 1, "D1 sigue girado hacia el cuenco; D2 sigue en el desagüe");
            Comprobar(!a3.Canales[0].Recordado && a3.Canales[0].Estado == EcoDelPasado.Fase.Presente, "El canal recordado no se guarda: vuelve a estar roto");
            Comprobar(!a3.DepositoA.LLeno && a3.Aguas["A3_AGUA_Cascada_C1Roto"].Llena, "Sin canal, el agua vuelve a derramarse por la rotura y el cuenco se vacía");
            Comprobar(Estado.Tiene(C.A3Nerea) && !sesion.Hud.DialogoAbierto, "Nerea no repite su presentación");

            yield return Ruta(a3.Anclas[0].Punto, true);
            yield return Interactuar("Recordar el primer canal");
            yield return Esperar(() => a3.Canales[0].Solido && !sesion.EnCinematica, "El primer canal se recuerda otra vez, sin repetir el encuadre", 3f);
            yield return Esperar(() => a3.DepositoA.LLeno, "Con D1 ya girado, el depósito A se vuelve a llenar", 14f);
            yield return Esperar(() => a3.Aguas["A3_AGUA_Cascada_C2Roto"].Llena, "El agua sigue y se derrama por el segundo tramo roto", 6f);
            yield return Esperar(() => sesion.Hud.TextoAviso.Contains("segundo tramo roto"), "Aviso de la segunda rotura", 3f);
            yield return Captura("A3_05_rotura_2");

            // Canal 2 → D2 (desagüe) → girar → depósito B.
            yield return Ruta(a3.Anclas[1].Punto, true);
            yield return Interactuar("Recordar el segundo canal");
            yield return Esperar(() => a3.Canales[1].Solido, "El segundo canal aparece", 3f);
            yield return Esperar(() => !sesion.EnCinematica, "El encuadre del segundo canal termina", 6f);
            Comprobar(a3.Canales[0].Solido, "El primer canal sigue en pie mientras dura la prueba");
            yield return Esperar(() => a3.Aguas["A3_AGUA_D2_Desague"].Llena, "El agua llega a D2 y cae por su desagüe", 10f);
            yield return Ruta(a3.Desviadores[1].Accion.Punto, true);
            yield return Interactuar("Girar el segundo desviador");
            yield return Esperar(() => a3.DepositoB.LLeno, "D2 hacia el segundo cuenco: el depósito B se llena", 12f);
            yield return Esperar(() => a3.Aguas["A3_AGUA_D3_Desague"].Llena, "El agua del cuenco B baja a D3 y cae por su desagüe", 6f);
            Comprobar(Estado.Tiene(C.A3DepositoB), "Depósito B anotado");
            yield return Captura("A3_06_deposito_B");

            // Error en la fuente: D3 todavía al desagüe.
            yield return Ruta(a3.Fuente.Punto, true);
            Comprobar(Mathf.Abs(Pos.y - 63.4f) < 0.6f, "Bajada por la rampa hasta la primera terraza de los Jardines");
            yield return Interactuar("Poner las manos en la fuente");
            yield return new WaitForSeconds(0.3f);
            Comprobar(!Estado.Tiene(C.A3) && a3.Intentos == 1 && sesion.Hud.TextoAviso.Contains("no baja hasta el jardín"),
                "La fuente sigue seca y explica qué falla: «" + sesion.Hud.TextoAviso + "»");
            yield return Captura("A3_07_fuente_seca");

            // Se corrige sin reiniciar: de vuelta a D3, girar, comprobar que también se puede deshacer.
            yield return Ruta(a3.Desviadores[2].Accion.Punto, true);
            yield return Interactuar("Girar el tercer desviador");
            yield return Esperar(() => a3.AguaEnJardin, "D3 hacia la hoja: el agua baja hasta el jardín", 14f);
            yield return Interactuar("Girar el tercer desviador");
            yield return Esperar(() => !a3.AguaEnJardin && a3.Aguas["A3_AGUA_D3_Desague"].Llena, "Volver a girarlo devuelve el agua al desagüe y el jardín se seca", 8f);
            yield return Interactuar("Girar el tercer desviador");
            yield return Esperar(() => a3.AguaEnJardin, "Y girarlo otra vez la devuelve al jardín: nada se pierde", 14f);
            Comprobar(a3.DepositoA.LLeno && a3.DepositoB.LLeno, "Los dos cuencos siguen llenos tras los cambios");

            // Los ecos de canal no caducan durante la prueba de flujo.
            foreach (EcoDelPasado c in a3.Canales) c.AdelantarTiempo(900f);
            yield return new WaitForSeconds(0.5f);
            Comprobar(a3.Canales[0].Solido && a3.Canales[1].Solido && a3.Canales[0].SinLimite, "Los canales recordados no caducan (15 min adelantados)");

            yield return Ruta(a3.Fuente.Punto, true);
            yield return Interactuar("Poner las manos en la fuente");
            Comprobar(sesion.EnCinematica, "La fuente responde con un encuadre");
            yield return Esperar(() => Estado.Tiene(C.A3) && !sesion.EnCinematica, "A3 resuelto al terminar el encuadre", 12f);
            yield return new WaitForSeconds(1.5f);
            Comprobar(a3.Canales[0].Estado == EcoDelPasado.Fase.Restaurado && a3.Canales[1].Estado == EcoDelPasado.Fase.Restaurado,
                "Los dos canales quedan en piedra para siempre");
            Comprobar(a3.Atajo.Estado == EcoDelPasado.Fase.Restaurado, "La escalera del atajo queda restaurada");
            Comprobar(a3.PuertaArchivo.Completamente && a3.PuertaAtajo.Completamente, "Se abren el interior del Archivo y la puerta del atajo");
            Comprobar(Estado.Estado.puntoSeguro == C.PuntoSeguro("CP_Z07_Fuente"), "Punto seguro: la fuente");
            Comprobar(sesion.AcertijoActual == sesion.A4, "El objetivo pasa al Archivo: «" + sesion.Hud.TextoObjetivo + "»");
            Comprobar(!a3.Fuente.Disponible(sesion), "La fuente ya no se ofrece");
            yield return Captura("A3_08_jardin_florecido");

            // Atajo de vuelta a la plaza (solo existe con A3).
            yield return Ruta(new Vector3(30f, 48f, 383f), true);
            Comprobar(Mathf.Abs(Pos.y - 48f) < 0.6f && Pos.z < 386f, $"Por el atajo se baja del jardín a la plaza ({Pos})");
            yield return Captura("A3_09_atajo");
        }

        // ================================================================ A4

        IEnumerator ProbarA4()
        {
            A4PaginasPerdidas a4 = sesion.A4;
            Transform pdSilas = sesion.Zona("Z06_Archivo").Find("Personajes/Silas/PuntoDialogo");
            yield return Ruta(pdSilas.position, true);
            Comprobar(Mathf.Abs(Pos.y - 65f) < 0.6f, "Por la puerta interior del Archivo (abierta por A3) hasta Silas");
            yield return Interactuar("Hablar");
            Comprobar(sesion.Hud.HablanteActual == "Silas", "Conversación con Silas");
            yield return Captura("A4_01_silas");
            yield return Dialogo();
            Comprobar(Estado.Tiene(C.A4Silas) && Estado.Tiene(C.A4Pista), "Silas registra su pista");
            Comprobar(Estado.Estado.puntoSeguro == C.PuntoSeguro("CP_Z06_Atril"), "Punto seguro: ante el atril");

            // El atril sin páginas: se abre, explica lo que falta y se cierra con Esc.
            yield return Ruta(a4.Atril.Punto);
            yield return Interactuar("Mirar el atril");
            yield return Esperar(() => a4.Panel.Abierto && sesion.Hud.Modal, "Se abre el panel del atril", 2f);
            yield return Tecla(Key.Enter);
            Comprobar(a4.Panel.Respuesta.Contains("Faltan páginas"), "Sin páginas, comprobar explica qué falta: «" + a4.Panel.Respuesta + "»");
            yield return Captura("A4_02_atril_vacio");
            yield return Tecla(Key.Escape);
            yield return new WaitForSeconds(0.3f);
            Comprobar(!a4.Panel.Abierto && !sesion.Hud.Modal && !sesion.EnCinematica && Time.timeScale == 1f, "Esc deja el atril y devuelve el control");

            // Casa vacía (planta baja, ábside) y nube (planta baja oeste).
            foreach (int n in new[] { 3, 1 })
            {
                yield return Pagina(a4, n);
                if (fallo) yield break;
            }
            Comprobar(a4.Recogidas == 2 && a4.Recogida(1) && a4.Recogida(3), "Dos páginas recogidas, en orden libre");

            // Colocar dos páginas (en mal orden) y recargar: se guarda dónde está cada una.
            yield return Ruta(a4.Atril.Punto);
            yield return Interactuar("Ordenar las páginas");
            yield return Esperar(() => a4.Panel.Abierto, "Se abre el atril con dos páginas en la mano", 2f);
            yield return Tecla(Key.Digit1);
            Comprobar(a4.EnRanura(1) == 1, $"[1] pone la nube en la primera ranura ({a4.EnRanura(1)})");
            yield return Tecla(Key.Digit1);
            Comprobar(a4.EnRanura(1) == 3, $"[1] otra vez la cambia por la casa vacía ({a4.EnRanura(1)})");
            yield return Tecla(Key.Digit2);
            Comprobar(a4.EnRanura(2) == 1 && a4.EnRanura(1) == 3, "[2] pone la nube en la segunda sin tocar la primera");
            yield return Tecla(Key.Digit2);
            Comprobar(a4.EnRanura(2) == 0 && a4.EnRanura(1) == 3 && a4.Recogidas == 2, "[2] otra vez la retira a la mano: no se pierde");
            yield return Tecla(Key.Digit2);
            Comprobar(a4.EnRanura(2) == 1, "Y vuelve a la segunda ranura");
            yield return Captura("A4_04_atril_dos");
            yield return Tecla(Key.Escape);
            yield return new WaitForSeconds(0.3f);

            Nota("Se recarga la escena con dos páginas recogidas y colocadas (casa vacía, nube).");
            yield return RecargarEscena();
            if (fallo) yield break;
            a4 = sesion.A4;
            Comprobar(a4.Recogida(1) && a4.Recogida(3) && !a4.Recogida(2), "Tras recargar, siguen recogidas la nube y la casa vacía");
            Comprobar(a4.EnRanura(1) == 3 && a4.EnRanura(2) == 1 && a4.EnRanura(3) == 0, "Las páginas siguen en sus ranuras");
            Comprobar(a4.Paginas[2].Objeto.gameObject.activeSelf && Vector3.Distance(a4.Paginas[2].Objeto.position, a4.Ranuras[0].position) < 0.01f,
                "La página de la casa vacía se ve en la primera ranura");
            Comprobar(!a4.Paginas[1].Objeto.gameObject.activeSelf, "La página de la puerta sigue sin aparecer (eco no visto)");
            Comprobar(Estado.Tiene(C.A3) && sesion.A3.PuertaArchivo.Completamente, "A3 sigue resuelto y el Archivo abierto");

            // La puerta, arriba en la galería este.
            yield return Pagina(a4, 2);
            if (fallo) yield break;
            Comprobar(Estado.Estado.puntoSeguro == C.PuntoSeguro("CP_Z06_Galeria") || Pos.y > 72f, "En la galería este (y = " + Pos.y.ToString("F1") + ")");

            // Cuaderno: las tres páginas.
            yield return Tecla(Key.Tab);
            sesion.Hud.SeleccionarCategoria("Páginas");
            yield return null;
            Comprobar(sesion.Hud.DiarioAbierto && sesion.Hud.NotasVisibles >= 3, $"El Cuaderno guarda las tres páginas ({sesion.Hud.NotasVisibles} entradas)");
            yield return Captura("A4_06_cuaderno_paginas");
            yield return Tecla(Key.Tab);
            yield return new WaitForSeconds(0.2f);

            // Orden equivocado → respuesta de Silas, las páginas se quedan; retirar todas; orden correcto.
            yield return Ruta(a4.Atril.Punto, true);
            yield return Interactuar("Ordenar las páginas");
            yield return Esperar(() => a4.Panel.Abierto, "Se abre el atril con las tres páginas", 2f);
            yield return Tecla(Key.Digit3);
            Comprobar(a4.EnRanura(3) == 2 && a4.Colocadas == 3, "[3] pone la puerta en la tercera ranura");
            yield return Tecla(Key.Enter);
            Comprobar(!Estado.Tiene(C.A4) && a4.Intentos == 1 && a4.Panel.Respuesta.Contains("aviso precedió"),
                "Orden equivocado: Silas recuerda que el aviso fue primero: «" + a4.Panel.Respuesta + "»");
            Comprobar(a4.EnRanura(1) == 3 && a4.EnRanura(2) == 1 && a4.EnRanura(3) == 2, "Las páginas se quedan donde estaban");
            yield return Captura("A4_07_orden_equivocado");
            a4.RetirarTodas();   // lo que hace el botón «Retirar todas» del panel
            yield return null;
            Comprobar(a4.Colocadas == 0 && a4.Recogidas == 3, "Retirar todas: las tres vuelven a la mano, ninguna se pierde");
            foreach (int r in new[] { 1, 2, 3 })
            {
                Key k = r == 1 ? Key.Digit1 : r == 2 ? Key.Digit2 : Key.Digit3;
                for (int i = 0; i < 4 && a4.EnRanura(r) != r; i++) yield return Tecla(k);
            }
            Comprobar(a4.EnRanura(1) == 1 && a4.EnRanura(2) == 2 && a4.EnRanura(3) == 3, "Nube, puerta y casa vacía, en ese orden");
            yield return Captura("A4_08_orden_correcto");
            yield return Tecla(Key.Enter);
            yield return Esperar(() => Estado.Tiene(C.A4) && !a4.Panel.Abierto, "A4 resuelto: el panel se cierra", 3f);
            yield return Esperar(() => !sesion.EnCinematica, "El encuadre de la nave termina", 8f);
            yield return new WaitForSeconds(1.5f);
            Comprobar(a4.PuertaPalacio.Completamente && a4.PuertaJardin.Completamente, "Se abren las dos puertas del Palacio");
            Comprobar(a4.Intentos == 2, $"Intentos registrados: {a4.Intentos}");
            Comprobar(sesion.AcertijoActual == sesion.A5, "El objetivo pasa al Palacio: «" + sesion.Hud.TextoObjetivo + "»");
            Comprobar(!a4.Atril.Disponible(sesion), "El atril ya no se ofrece");
            yield return Captura("A4_09_puerta_palacio");
        }

        IEnumerator Pagina(A4PaginasPerdidas a4, int n)
        {
            A4PaginasPerdidas.Pagina p = a4.Paginas[n - 1];
            string simbolo = A4PaginasPerdidas.Simbolos[n - 1];
            yield return Ruta(p.Eco.Punto, true);
            yield return Interactuar("Despertar el eco de " + simbolo);
            yield return Esperar(() => sesion.Hud.DialogoAbierto, $"El eco de {simbolo} reproduce su escena", 5f);
            yield return new WaitForSeconds(0.3f);
            Comprobar(p.Escena == null || p.Escena.gameObject.activeSelf, "Se ven las figuras del recuerdo");
            yield return Captura($"A4_03_eco_{p.Clave}");
            yield return Dialogo();
            yield return Esperar(() => Estado.Tiene(C.A4Eco(p.Clave)) && !sesion.EnCinematica, $"Página de {simbolo} anotada en el Cuaderno", 5f);
            Comprobar(p.Escena == null || !p.Escena.gameObject.activeSelf, "La escena vuelve a ocultarse");
            Comprobar(p.Objeto.gameObject.activeSelf, "Aparece la página sobre el atril del nicho");
            yield return Ruta(p.Recoger.Punto);
            yield return Interactuar("Recoger la página de " + simbolo);
            yield return null;
            Comprobar(a4.Recogida(n) && !p.Objeto.gameObject.activeSelf, $"Página de {simbolo} recogida ({a4.Recogidas} de 3)");
        }

        // ================================================================ A5

        IEnumerator ProbarA5()
        {
            A5PalacioDeLosEcos a5 = sesion.A5;
            // Desde el Archivo: galería norte, puerta del Palacio, mirador y escaleras hasta el salón.
            yield return Ruta(new Vector3(-58f, 100f, 579f), true);
            Comprobar(Mathf.Abs(Pos.y - 100f) < 0.6f, "Del Archivo al salón del Palacio por la galería norte");
            yield return Esperar(() => Estado.Tiene(C.A5Palacio), "Entrada al Palacio anotada", 3f);
            yield return Captura("A5_01_salon");

            // Fuera de orden: la hoja antes que el puente.
            yield return Ruta(a5.Anclas[1].Punto, true);
            yield return Interactuar("Recordar el cuidado");
            yield return new WaitForSeconds(0.3f);
            Comprobar(!a5.Tramos[1].Recordado && a5.ErroresOrden == 1 && sesion.Hud.TextoAviso.Contains("relieves"),
                "Fuera de orden, la estela no despierta su tramo y recuerda los relieves: «" + sesion.Hud.TextoAviso + "»");
            yield return Captura("A5_02_fuera_de_orden");

            yield return Ruta(a5.Relieves.Punto, true);
            yield return Interactuar("Contemplar los relieves");
            yield return Esperar(() => sesion.Hud.DialogoAbierto, "Los relieves se contemplan con su encuadre", 3f);
            yield return Captura("A5_03_relieves");
            yield return Dialogo();
            yield return Esperar(() => Estado.Tiene(C.A5Relieves) && !sesion.EnCinematica, "Relieves anotados", 3f);

            yield return Tramo(a5, 0);
            yield return Tramo(a5, 1);
            if (fallo) yield break;

            Nota("Se recarga la escena con dos tramos de la escalinata despiertos.");
            yield return RecargarEscena();
            if (fallo) yield break;
            a5 = sesion.A5;
            Comprobar(a5.Despertados == 0 && a5.Tramos[0].Estado == EcoDelPasado.Fase.Presente, "Los tramos no se guardan: la escalinata vuelve a estar rota");
            Comprobar(Estado.Tiene(C.A5Relieves) && Estado.Tiene(C.A4) && Estado.Tiene(C.A3), "Relieves, A3 y A4 siguen anotados");
            Comprobar(Mathf.Abs(Pos.y - 100f) < 0.6f && !EcoDelPasado.EsTemporal(SueloBajo()), $"Reaparece en el salón, sobre piedra ({Estado.Estado.puntoSeguro})");

            yield return Tramo(a5, 0);
            yield return Tramo(a5, 1);
            yield return Tramo(a5, 2);
            if (fallo) yield break;
            foreach (EcoDelPasado t in a5.Tramos) t.AdelantarTiempo(900f);
            yield return new WaitForSeconds(0.5f);
            Comprobar(Array.TrueForAll(a5.Tramos, t => t.Solido && t.SinLimite), "Los tres tramos aguantan sin caducar (15 min adelantados)");

            // Anillo de contemplación: el recuerdo de la perrita, vivo; sin alma ni reencuentro.
            yield return Ruta(a5.PuntoContemplacion, true);
            yield return Esperar(() => sesion.Hud.DialogoAbierto, "Al pisar el anillo, aparece el recuerdo de la perrita", 5f);
            yield return new WaitForSeconds(0.4f);
            yield return Captura("A5_05_recuerdo_perrita");
            yield return Dialogo();
            yield return Esperar(() => a5.RecuerdoVisible && !sesion.EnCinematica && Estado.Tiene(C.A5Recuerdo), "El recuerdo se queda en el suelo", 5f);
            Comprobar(sesion.Enfocado != null && sesion.Enfocado.Indicacion.StartsWith("Conservar el recuerdo"), "La única acción es «Conservar el recuerdo»");

            // Subir por los tramos hasta el descanso 2 y recargar allí: se vuelve al pie, nunca encima de un eco.
            yield return Caminar(new Vector3(0f, 110f, 651f));
            Comprobar(Mathf.Abs(Pos.y - 110f) < 0.6f, $"Subida por los tramos recordados hasta el descanso 1 ({Pos})");
            yield return Caminar(new Vector3(0f, 120f, 675f));
            Comprobar(Mathf.Abs(Pos.y - 120f) < 0.6f, $"Hasta el descanso 2 ({Pos})");
            yield return new WaitForSeconds(0.3f);
            Nota($"Se recarga la escena en el descanso 2 (punto seguro {Estado.Estado.puntoSeguro}).");
            yield return RecargarEscena();
            if (fallo) yield break;
            a5 = sesion.A5;
            Comprobar(Estado.Estado.puntoSeguro == C.PuntoSeguro("CP_Z08_Escalinata") && Mathf.Abs(Pos.y - 100f) < 0.6f,
                $"Sin tramos, reaparece al pie de la escalinata ({Pos})");
            Comprobar(a5.RecuerdoVisible && !sesion.EnCinematica && !sesion.Hud.DialogoAbierto, "El recuerdo sigue en el suelo, sin repetir la escena");

            yield return Ruta(a5.PuntoContemplacion);
            yield return Interactuar("Conservar el recuerdo");
            yield return Esperar(() => sesion.Hud.DialogoAbierto, "La protagonista conserva el recuerdo", 3f);
            yield return Dialogo();
            yield return Esperar(() => Estado.Tiene(C.A5) && !sesion.EnCinematica, "A5 resuelto al terminar la transformación", 15f);
            yield return new WaitForSeconds(1.5f);
            Comprobar(Array.TrueForAll(a5.Tramos, t => t.Estado == EcoDelPasado.Fase.Restaurado), "La escalinata queda en piedra");
            Comprobar(a5.PuertaPerdon.Completamente, "La Puerta del Perdón se abre");
            Comprobar(!a5.RecuerdoVisible, "El recuerdo se recoge en luz");
            Comprobar(sesion.AcertijoActual == null || sesion.AcertijoActual == a5, "No queda ningún acertijo pendiente: «" + sesion.Hud.TextoObjetivo + "»");
            yield return Captura("A5_06_palacio_transformado");

            yield return Ruta(new Vector3(0f, 130f, 726f), true);
            Comprobar(Mathf.Abs(Pos.y - 130f) < 0.8f, $"Por la escalinata de piedra hasta la Puerta del Perdón ({Pos})");
            yield return Captura("A5_07_puerta_perdon");
            yield return Caminar(new Vector3(0f, 130.57f, 733.5f));
            yield return Esperar(() => a5.Saliendo && Estado.Tiene(C.Salida), "Cruzar el velo cierra el mundo", 4f);
            yield return Esperar(() => !sesion.EnCinematica, "El cierre termina (en la prueba no se cambia de escena)", 30f);
            Comprobar((HuellasDeLuz.Viaje.ViajeEntreMundos.UltimoTitulo ?? "").StartsWith("Fin del mundo"), "Se mostró «Fin del mundo» al salir de las Ruinas: " + HuellasDeLuz.Viaje.ViajeEntreMundos.UltimoTitulo);
        }

        IEnumerator Tramo(A5PalacioDeLosEcos a5, int k)
        {
            string[] textos = { "Recordar la pérdida", "Recordar el cuidado", "Recordar la comprensión" };
            yield return Ruta(a5.Anclas[k].Punto, true);
            yield return Interactuar(textos[k]);
            yield return Esperar(() => a5.Tramos[k].Solido, $"Tramo {k + 1} de la escalinata despierto", 3f);
            if (sesion.Hud.DialogoAbierto)
            {
                if (k == 0) yield return Captura("A5_04_arco_puente");
                yield return Dialogo();
            }
            yield return Esperar(() => !sesion.EnCinematica, $"El recuerdo del arco {k + 1} termina", 8f);
            Comprobar(a5.Despertados == k + 1, $"Tramos despiertos en orden: {a5.Despertados}");
        }

        // ================================================================ guardado y recarga

        IEnumerator ProbarGuardadoA3A5()
        {
            yield return null;
            string json = File.Exists(ProgresoRuinas.Ruta) ? File.ReadAllText(ProgresoRuinas.Ruta) : "";
            foreach (string id in new[] { C.A3, C.A3Nerea, C.A3Canal1, C.A3Canal2, C.Desviador(1), C.A4, C.A4Pagina("evacuacion"), C.A4Ranura(3), C.A5, C.A5Recuerdo, C.Salida })
                Comprobar(json.Contains("\"" + id + "\""), "Guardado en disco: " + id);
        }

        IEnumerator ComprobarRecargaA3A5()
        {
            A3AguaQueRecuerda a3 = sesion.A3;
            A4PaginasPerdidas a4 = sesion.A4;
            A5PalacioDeLosEcos a5 = sesion.A5;
            Comprobar(Estado.Tiene(C.A3) && Estado.Tiene(C.A4) && Estado.Tiene(C.A5), "La partida vuelve con A3, A4 y A5 resueltos");
            Comprobar(!sesion.EnCinematica && !sesion.Hud.DialogoAbierto, "Ninguna cinemática se repite al cargar");
            Comprobar(a3.Canales[0].Estado == EcoDelPasado.Fase.Restaurado && a3.Canales[1].Estado == EcoDelPasado.Fase.Restaurado &&
                a3.Atajo.Estado == EcoDelPasado.Fase.Restaurado, "A3: canales y atajo siguen en piedra");
            Comprobar(a3.DepositoA.LLeno && a3.DepositoB.LLeno && a3.AguaEnJardin, "A3: el agua vuelve a correr hasta el jardín sin animación");
            Comprobar(a3.PuertaArchivo.Completamente && a3.PuertaAtajo.Completamente, "A3: las puertas siguen abiertas");
            Comprobar(a4.EnRanura(1) == 1 && a4.EnRanura(2) == 2 && a4.EnRanura(3) == 3 && a4.Paginas.TrueForAll(p => p.Objeto.gameObject.activeSelf),
                "A4: las tres páginas siguen en el atril, en orden");
            Comprobar(a4.PuertaPalacio.Completamente && a4.PuertaJardin.Completamente, "A4: las puertas del Palacio siguen abiertas");
            Comprobar(Array.TrueForAll(a5.Tramos, t => t.Estado == EcoDelPasado.Fase.Restaurado && t.Restaurado.activeSelf), "A5: la escalinata sigue en piedra");
            Comprobar(a5.PuertaPerdon.Completamente && !a5.RecuerdoVisible, "A5: la Puerta del Perdón sigue abierta");
            Comprobar(sesion.A0.Arcada.Estado == EcoDelPasado.Fase.Restaurado && Array.TrueForAll(sesion.A1.Tramos, t => t.Estado == EcoDelPasado.Fase.Restaurado),
                "A0 y A1 siguen restaurados");
            Comprobar(sesion.PuntoSeguroActual() != null && Vector3.Distance(Pos, sesion.PuntoSeguroActual().position) < 1.2f,
                $"Reaparece en su punto seguro ({Estado.Estado.puntoSeguro}, {Pos})");
            yield return Captura("R_01_cima_recargada");

            // Bajar a pie por la escalinata de piedra hasta el salón y salir por el ala este hacia los Jardines.
            yield return Ruta(new Vector3(0f, 100f, 604f), true);
            Comprobar(Mathf.Abs(Pos.y - 100f) < 0.6f, "Se baja a pie por la escalinata restaurada hasta el salón");
            yield return Ruta(new Vector3(86f, 81f, 516f), true);
            Comprobar(Mathf.Abs(Pos.y - 81f) < 0.8f, $"Del salón a la terraza alta de los Jardines por la puerta este ({Pos})");
            yield return Captura("R_02_jardines_desde_palacio");
        }
    }
}
#endif
