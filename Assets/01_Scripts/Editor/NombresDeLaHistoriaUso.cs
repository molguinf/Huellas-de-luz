using System;
using System.IO;
using System.Linq;
using System.Text;
using HuellasDeLuz.Save;
using UnityEditor;
using UnityEngine;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>
    /// Vigila que los nombres de la historia sigan reservados al inicio y al reencuentro final: ningún script fuera de la
    /// lista puede leerlos. También prueba la validación y la lectura de partidas antiguas sin nombres.
    /// Por línea de comandos: -executeMethod HuellasDeLuz.EditorTools.NombresDeLaHistoriaUso.ComprobarDesdeConsola
    /// </summary>
    public static class NombresDeLaHistoriaUso
    {
        static readonly string[] Marcas = { "NombresDeLaHistoria", "nombreJugador", "nombrePerrita" };

        /// <summary>
        /// Los únicos archivos que pueden nombrarlos. Al construir la cinemática del reencuentro, añadir aquí su script
        /// (y solo ese) siguiendo Docs/NOMBRES_DE_LA_HISTORIA.md.
        /// </summary>
        static readonly string[] Permitidos =
        {
            "Save/NombresDeLaHistoria.cs",   // los datos y su validación
            "Save/SaveSystem.cs",            // los campos de partida.json
            "Save/GameState.cs",             // conservarlos al reiniciar el mundo
            "UI/PantallaNombre.cs",          // escribirlos
            "UI/MainMenu.cs",                // guardarlos al empezar una partida nueva
            "Bahia/BahiaSecuencias.cs",      // inicio: el Despertar
            "Intro/IntroNarracion.cs",       // inicio: la introducción (frases con y sin nombres)
            "Intro/IntroAutotest.cs",        // pruebas de la introducción: comprueban que los nombres llegan y persisten
            "Editor/NombresDeLaHistoriaUso.cs",
        };

        [MenuItem("Huellas de Luz/Comprobar uso de los nombres")]
        public static void ComprobarDesdeMenu()
        {
            bool ok = Comprobar(out string informe);
            if (ok) Debug.Log(informe); else Debug.LogError(informe);
        }

        public static void ComprobarDesdeConsola()
        {
            bool ok = Comprobar(out string informe);
            Debug.Log(informe);
            EditorApplication.Exit(ok ? 0 : 1);
        }

        public static bool Comprobar(out string informe)
        {
            var sb = new StringBuilder("Nombres de la historia\n");
            int fallos = 0;
            void Comprobar(bool condicion, string que)
            {
                sb.AppendLine((condicion ? "  OK    " : "  FALLO ") + que);
                if (!condicion) fallos++;
            }

            string raiz = Path.Combine(Application.dataPath, "01_Scripts");
            int ajenos = 0;
            foreach (string ruta in Directory.GetFiles(raiz, "*.cs", SearchOption.AllDirectories))
            {
                string relativa = ruta.Substring(raiz.Length + 1).Replace('\\', '/');
                if (Permitidos.Contains(relativa))
                    continue;
                string texto = File.ReadAllText(ruta);
                string marca = Marcas.FirstOrDefault(m => texto.IndexOf(m, StringComparison.Ordinal) >= 0);
                if (marca != null)
                {
                    sb.AppendLine($"          {relativa} usa «{marca}» y no es un momento reservado");
                    ajenos++;
                }
            }
            Comprobar(ajenos == 0, "ningún otro script lee los nombres");

            Comprobar(NombresDeLaHistoria.Validar("  María   José ", out string a, out _) && a == "María José", "se limpian los espacios: «María José»");
            Comprobar(NombresDeLaHistoria.Validar("Begoña", out _, out _) && NombresDeLaHistoria.Validar("Ángela", out _, out _)
                && NombresDeLaHistoria.Validar("Güera", out _, out _) && NombresDeLaHistoria.Validar("Ana-Lía O'Neill", out _, out _),
                "se aceptan tildes, ñ, ü, guiones y apóstrofos");
            Comprobar(NombresDeLaHistoria.Validar("María", out string b, out _) && b == "María" && b.Length == 5, "una tilde suelta se une a su letra");
            Comprobar(!NombresDeLaHistoria.Validar("", out _, out _) && !NombresDeLaHistoria.Validar("    ", out _, out _)
                && !NombresDeLaHistoria.Validar("- . '", out _, out _), "no vale un nombre vacío o sin letras");
            Comprobar(!NombresDeLaHistoria.Validar(new string('a', NombresDeLaHistoria.Maximo + 1), out _, out _)
                && NombresDeLaHistoria.Validar(new string('a', NombresDeLaHistoria.Maximo), out _, out _), $"límite de {NombresDeLaHistoria.Maximo} caracteres");
            Comprobar(!NombresDeLaHistoria.Validar("<b>Ana</b>", out _, out _) && !NombresDeLaHistoria.Validar("Ana2", out _, out _), "sin etiquetas ni cifras");

            // Una partida guardada antes de esta función (sin los campos) carga con los nombres vacíos.
            var antigua = JsonUtility.FromJson<SaveData>("{\"version\":1,\"scene\":\"Mundo1_Bahia\",\"checkpointId\":\"villa\",\"worldSeed\":7,\"flags\":[\"bahia.intro\"],\"playSeconds\":12.5,\"savedAt\":\"2026-12-01 10:00:00\"}");
            Comprobar(antigua != null && antigua.nombreJugador == "" && antigua.nombrePerrita == "" && antigua.checkpointId == "villa",
                "una partida antigua carga igual, sin nombres");
            var nueva = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(new SaveData { scene = "Mundo1_Bahia", nombreJugador = "Inés", nombrePerrita = "Luna" }));
            Comprobar(nueva.nombreJugador == "Inés" && nueva.nombrePerrita == "Luna", "los nombres sobreviven a guardar y leer");

            informe = sb.ToString() + (fallos == 0 ? "Todo correcto." : $"{fallos} fallo(s).");
            return fallos == 0;
        }
    }
}
