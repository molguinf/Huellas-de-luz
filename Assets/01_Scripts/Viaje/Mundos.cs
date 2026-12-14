using System;
using System.IO;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Viaje
{
    /// <summary>Un mundo del viaje: su escena, su nombre y su lugar en la historia.</summary>
    public sealed class Mundo
    {
        public readonly int Numero;
        public readonly string Escena, Nombre, Clave;
        /// <summary>Archivo de progreso propio del mundo (vacío en la Bahía, que usa la partida común).</summary>
        public readonly string Archivo;

        public Mundo(int numero, string escena, string nombre, string clave, string archivo)
        {
            Numero = numero; Escena = escena; Nombre = nombre; Clave = clave; Archivo = archivo;
        }

        public bool Existe => !string.IsNullOrEmpty(Escena) && Application.CanStreamedLevelBeLoaded(Escena);
        /// <summary>Bandera de la partida común: la protagonista ha llegado a este mundo.</summary>
        public string Llegada => "viaje.llegada." + Clave;
        /// <summary>Bandera de la partida común: este mundo terminó y su final ya se mostró.</summary>
        public string Fin => "viaje.fin." + Clave;
    }

    /// <summary>
    /// El orden del viaje, compartido por el menú, los finales de cada mundo y las presentaciones. La historia tiene cinco
    /// mundos; el quinto y último es El Reino de los Perritos.
    /// El progreso común (partida.json) solo recibe dos banderas por mundo, «viaje.llegada.*» y «viaje.fin.*», y la escena
    /// donde continuar; el formato del guardado no cambia.
    /// </summary>
    public static class Mundos
    {
        public static readonly Mundo Bahia = new Mundo(1, "Mundo1_Bahia", "La Bahía del Faro", "bahia", "");
        public static readonly Mundo Rescoldo = new Mundo(2, "Mundo2_Rescoldo", "El Rescoldo", "rescoldo", "rescoldo_estado_v1.json");
        public static readonly Mundo Ruinas = new Mundo(3, "Mundo3_RuinasDelRecuerdo", "Las Ruinas del Recuerdo", "ruinas", "ruinas_estado_v1.json");
        public static readonly Mundo Jardines = new Mundo(4, "Mundo4_JardinesDeLasAlmas", "Los Jardines de las Almas", "jardines", "jardines_estado_v1.json");
        public static readonly Mundo Reino = new Mundo(5, "Mundo5_ReinoDeLosPerritos", "El Reino de los Perritos", "reino", "reino_estado_v1.json");

        public static readonly Mundo[] Todos = { Bahia, Rescoldo, Ruinas, Jardines, Reino };

        public static Mundo PorEscena(string escena) => Array.Find(Todos, m => m.Escena == escena);

        /// <summary>El siguiente mundo que existe en la compilación (null si este es el último).</summary>
        public static Mundo Siguiente(Mundo actual)
        {
            if (actual == null) return null;
            for (int i = Array.IndexOf(Todos, actual) + 1; i < Todos.Length; i++)
                if (Todos[i].Existe) return Todos[i];
            return null;
        }

        /// <summary>El mundo más avanzado al que ha llegado la partida común y que existe (null si ninguno).</summary>
        public static Mundo MasLejano()
        {
            for (int i = Todos.Length - 1; i >= 0; i--)
                if (GameState.Has(Todos[i].Llegada) && Todos[i].Existe) return Todos[i];
            return null;
        }

        /// <summary>Verdadero en cualquier prueba automática: nunca se toca la partida real.</summary>
        public static bool EnPrueba
        {
            get
            {
                foreach (string a in Environment.GetCommandLineArgs())
                    if (a.EndsWith("-autotest") || a.EndsWith("-test")) return true;
                return false;
            }
        }

        /// <summary>
        /// Partida nueva: el progreso propio de cada mundo se borra con ella (si no, al llegar a un mundo se encontraría
        /// resuelto lo de la partida anterior). Mismo criterio que cada mundo usa para empezar de nuevo: principal, copia y temporal.
        /// </summary>
        public static void BorrarProgresoDeMundos()
        {
            if (EnPrueba) return;
            foreach (Mundo m in Todos)
            {
                if (string.IsNullOrEmpty(m.Archivo)) continue;
                string ruta = Path.Combine(Application.persistentDataPath, m.Archivo);
                foreach (string sufijo in new[] { "", ".bak", ".tmp" })
                    try { if (File.Exists(ruta + sufijo)) File.Delete(ruta + sufijo); }
                    catch (Exception e) { Debug.LogWarning("No se pudo borrar " + ruta + sufijo + ": " + e.Message); }
            }
        }
    }
}
