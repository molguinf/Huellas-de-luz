using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HuellasDeLuz.Jardines
{
    [Serializable] public class ValorJardines { public string id; public int valor; }

    [Serializable] public class EstadoJardines
    {
        public int version = 1;
        public string escena = ProgresoJardines.Escena;
        public List<string> banderas = new List<string>();
        public List<ValorJardines> valores = new List<ValorJardines>();
        public string puntoSeguro = "";
    }

    /// <summary>
    /// Estado exclusivo de Los Jardines de las Almas (mismo formato y mismas garantías que ProgresoRescoldo, en su propio
    /// archivo). Nunca escribe partida.json ni el estado de otros mundos. Solo guarda identificadores «jardines.*».
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class ProgresoJardines : MonoBehaviour
    {
        public const string Escena = "Mundo4_JardinesDeLasAlmas";
        public const string Prefijo = "jardines.";
        public const string ArgumentoPrueba = "-jardines-autotest";

        EstadoJardines estado = new EstadoJardines();
        public event Action<string> Cambio;
        public event Action<string> Error;
        public EstadoJardines Estado => estado;
        public string UltimoError { get; private set; }
        public bool EscrituraPermitida { get; private set; } = true;
        public bool Pendiente { get; private set; }

        /// <summary>Las pruebas automáticas usan otro archivo: nunca tocan la partida real.</summary>
        public static bool EnPrueba => Array.IndexOf(Environment.GetCommandLineArgs(), ArgumentoPrueba) >= 0 || PruebaForzada;
        public static bool PruebaForzada;
        public static string Ruta => Path.Combine(Application.persistentDataPath, EnPrueba ? "jardines_autotest.json" : "jardines_estado_v1.json");

        void Awake() => Cargar();

        static void ValidarId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || !id.StartsWith(Prefijo, StringComparison.Ordinal))
                throw new ArgumentException("El identificador debe comenzar por " + Prefijo, nameof(id));
        }

        public bool Tiene(string id) => estado.banderas.Contains(id);
        public int Valor(string id, int porDefecto = 0) => estado.valores.Find(v => v.id == id)?.valor ?? porDefecto;

        /// <summary>Activa una bandera (idempotente). Si se da un punto seguro, se fija a la vez.</summary>
        public bool Activar(string id, string puntoSeguro = null)
        {
            ValidarId(id);
            if (Tiene(id)) return false;
            if (puntoSeguro != null) { ValidarId(puntoSeguro); estado.puntoSeguro = puntoSeguro; }
            estado.banderas.Add(id);
            Pendiente = true;
            Cambio?.Invoke(id);
            return true;
        }

        public void PonerValor(string id, int valor)
        {
            ValidarId(id);
            ValorJardines entrada = estado.valores.Find(v => v.id == id);
            if (entrada != null && entrada.valor == valor) return;
            if (entrada == null) estado.valores.Add(new ValorJardines { id = id, valor = valor });
            else entrada.valor = valor;
            Pendiente = true;
            Cambio?.Invoke(id);
        }

        public void FijarPuntoSeguro(string id)
        {
            ValidarId(id);
            if (estado.puntoSeguro == id) return;
            estado.puntoSeguro = id;
            Pendiente = true;
            Cambio?.Invoke(id);
        }

        static bool Leer(string ruta, out EstadoJardines leido)
        {
            leido = null;
            try
            {
                if (!File.Exists(ruta)) return false;
                string json = File.ReadAllText(ruta);
                if (!json.Contains("\"version\"") || !json.Contains("\"banderas\"")) return false;
                var e = JsonUtility.FromJson<EstadoJardines>(json);
                if (e == null || e.version != 1 || e.escena != Escena || e.banderas == null) return false;
                e.valores ??= new List<ValorJardines>();
                var ids = new HashSet<string>();
                foreach (string id in e.banderas) { ValidarId(id); if (!ids.Add(id)) return false; }
                ids.Clear();
                foreach (ValorJardines v in e.valores) { if (v == null) return false; ValidarId(v.id); if (!ids.Add(v.id)) return false; }
                if (!string.IsNullOrEmpty(e.puntoSeguro)) ValidarId(e.puntoSeguro);
                leido = e;
                return true;
            }
            catch (Exception) { return false; }
        }

        public bool Cargar()
        {
            UltimoError = null;
            EscrituraPermitida = true;
            bool principal = File.Exists(Ruta), copia = File.Exists(Ruta + ".bak");
            if (!Leer(Ruta, out EstadoJardines leido))
            {
                if (Leer(Ruta + ".bak", out leido))
                    UltimoError = "Se recuperó el estado de Las Jardines desde la copia de seguridad.";
                else if (principal || copia)
                {
                    EscrituraPermitida = false;
                    UltimoError = "No se pudo leer el estado de Los Jardines. Se conservan los archivos; esta sesión no los sobrescribirá.";
                }
            }
            estado = leido ?? new EstadoJardines();
            Pendiente = false;
            if (UltimoError != null) Error?.Invoke(UltimoError);
            return leido != null || (!principal && !copia);
        }

        public bool Guardar()
        {
            if (!EscrituraPermitida) return false;
            try
            {
                Directory.CreateDirectory(Application.persistentDataPath);
                File.WriteAllText(Ruta + ".tmp", JsonUtility.ToJson(estado, true));
                if (File.Exists(Ruta))
                {
                    bool principalValido = Leer(Ruta, out _);
                    File.Replace(Ruta + ".tmp", Ruta, principalValido ? Ruta + ".bak" : null);
                }
                else File.Move(Ruta + ".tmp", Ruta);
                Pendiente = false;
                UltimoError = null;
                return true;
            }
            catch (Exception e)
            {
                UltimoError = "No se pudo guardar Las Jardines: " + e.Message;
                Error?.Invoke(UltimoError);
                return false;
            }
        }

        /// <summary>Empieza Los Jardines de nuevo (solo su propio archivo). Si estaba ilegible no se borra nada.</summary>
        public bool Reiniciar()
        {
            if (!EscrituraPermitida) return false;
            try
            {
                BorrarArchivos();
                estado = new EstadoJardines();
                Pendiente = false;
                return true;
            }
            catch (Exception e)
            {
                UltimoError = "No se pudo reiniciar Las Jardines: " + e.Message;
                Error?.Invoke(UltimoError);
                return false;
            }
        }

        public static void BorrarArchivos()
        {
            foreach (string sufijo in new[] { "", ".bak", ".tmp" })
                if (File.Exists(Ruta + sufijo)) File.Delete(Ruta + sufijo);
        }

        void OnApplicationPause(bool pausa) { if (pausa && Pendiente) Guardar(); }
        void OnApplicationQuit() { if (Pendiente) Guardar(); }
    }
}
