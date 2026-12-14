using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    [Serializable] public class ValorRescoldo { public string id; public int valor; }
    [Serializable] public class EstadoRescoldo
    {
        public int version = 1;
        public string escena = "Mundo2_Rescoldo";
        public List<string> banderas = new List<string>();
        public List<ValorRescoldo> valores = new List<ValorRescoldo>();
        public string puntoSeguro = "";
    }

    /// <summary>Estado exclusivo de Rescoldo. Nunca escribe partida.json ni consulta el guion de otro mundo.</summary>
    [DefaultExecutionOrder(-200)]
    public class ProgresoRescoldo : MonoBehaviour
    {
        EstadoRescoldo estado = new EstadoRescoldo();
        public event Action<string> Cambio;
        public event Action Restaurado;
        public event Action<string> Error;
        public EstadoRescoldo Estado => estado;
        public string UltimoError { get; private set; }
        public bool EscrituraPermitida { get; private set; } = true;
        public bool CargaDesdeCopia { get; private set; }
        public static bool EnPrueba => Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-ui-test") >= 0;
        public string Ruta => Path.Combine(Application.persistentDataPath,
            Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-final-test") >= 0 ? "rescoldo_final_autotest.json" :
            Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-a23-test") >= 0 ? "rescoldo_a23_autotest.json" :
            Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-a1-test") >= 0 ? "rescoldo_a1_autotest.json" :
            Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-a0-test") >= 0 ? "rescoldo_a0_autotest.json" :
            EnPrueba ? "rescoldo_ui_autotest.json" : "rescoldo_estado_v1.json");
        public bool Pendiente { get; private set; }

        void Awake() => Cargar();
        static void ValidarId(string id)
        {
            if (string.IsNullOrWhiteSpace(id) || !id.StartsWith("rescoldo.", StringComparison.Ordinal))
                throw new ArgumentException("El identificador debe comenzar por rescoldo.", nameof(id));
        }
        public bool Tiene(string id) => estado.banderas.Contains(id);
        public int Valor(string id, int porDefecto = 0) => estado.valores.Find(v => v.id == id)?.valor ?? porDefecto;
        public bool Activar(string id) => Activar(id, null);

        public bool Activar(string id, string puntoSeguro)
        {
            ValidarId(id);
            if (Tiene(id)) return false;
            if (puntoSeguro != null)
            {
                ValidarId(puntoSeguro);
                estado.puntoSeguro = puntoSeguro;
            }
            estado.banderas.Add(id);
            Pendiente = true;
            Cambio?.Invoke(id);
            return true;
        }
        public void PonerValor(string id, int valor)
        {
            ValidarId(id);
            ValorRescoldo entrada = estado.valores.Find(v => v.id == id);
            if (entrada != null && entrada.valor == valor) return;
            if (entrada == null) estado.valores.Add(new ValorRescoldo { id = id, valor = valor });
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
        bool Leer(string ruta, out EstadoRescoldo leido)
        {
            leido = null;
            try
            {
                if (!File.Exists(ruta)) return false;
                string json = File.ReadAllText(ruta);
                if (!json.Contains("\"version\"") || !json.Contains("\"escena\"") ||
                    !json.Contains("\"banderas\"") || !json.Contains("\"valores\"")) return false;
                var e = JsonUtility.FromJson<EstadoRescoldo>(json);
                if (e == null || e.version != 1 || e.escena != "Mundo2_Rescoldo" || e.banderas == null || e.valores == null)
                    return false;
                var ids = new HashSet<string>();
                foreach (string id in e.banderas) { ValidarId(id); if (!ids.Add(id)) return false; }
                ids.Clear();
                foreach (ValorRescoldo v in e.valores) { if (v == null) return false; ValidarId(v.id); if (!ids.Add(v.id)) return false; }
                if (!string.IsNullOrEmpty(e.puntoSeguro)) ValidarId(e.puntoSeguro);
                leido = e;
                return true;
            }
            catch (Exception) { return false; }
        }
        public bool Cargar()
        {
            UltimoError = null;
            CargaDesdeCopia = false;
            EscrituraPermitida = true;
            bool principal = File.Exists(Ruta), copia = File.Exists(Ruta + ".bak");
            if (!Leer(Ruta, out EstadoRescoldo leido))
            {
                if (Leer(Ruta + ".bak", out leido))
                {
                    CargaDesdeCopia = true;
                    UltimoError = "Se recuperó el estado de El Rescoldo desde la copia de seguridad.";
                }
                else if (principal || copia)
                {
                    EscrituraPermitida = false;
                    UltimoError = "No se pudo leer el estado de El Rescoldo. Se conservan los archivos originales; esta sesión no los sobrescribirá.";
                }
            }
            estado = leido ?? new EstadoRescoldo();
            // A0, etapa anterior: «completado» se activaba al hablar con Amparo. Una partida así ya tuvo la conversación.
            if (estado.banderas.Contains("rescoldo.a0.completado") && !estado.banderas.Contains("rescoldo.a0.conversacion"))
            {
                estado.banderas.Remove("rescoldo.a0.completado");
                if (!estado.banderas.Contains(ContenidoRescoldo.AmparoDescubierta))
                    estado.banderas.Add(ContenidoRescoldo.AmparoDescubierta);
                estado.banderas.Add("rescoldo.a0.conversacion");
            }
            Pendiente = false;
            Restaurado?.Invoke();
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
                    // No sustituir una copia valida por un principal dañado.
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
                UltimoError = "No se pudo guardar El Rescoldo: " + e.Message;
                Error?.Invoke(UltimoError);
                return false;
            }
        }
        /// <summary>
        /// Empieza El Rescoldo de nuevo: borra el estado propio (principal, copia y temporal) y deja datos nuevos en memoria.
        /// Si el archivo era ilegible no se borra nada: se conserva para poder recuperarlo.
        /// </summary>
        public bool Reiniciar()
        {
            if (!EscrituraPermitida) return false;
            try
            {
                foreach (string sufijo in new[] { "", ".bak", ".tmp" })
                    if (File.Exists(Ruta + sufijo)) File.Delete(Ruta + sufijo);
                estado = new EstadoRescoldo();
                Pendiente = false;
                return true;
            }
            catch (Exception e)
            {
                UltimoError = "No se pudo reiniciar El Rescoldo: " + e.Message;
                Error?.Invoke(UltimoError);
                return false;
            }
        }
        void OnApplicationPause(bool pausa) { if (pausa && Pendiente) Guardar(); }
        void OnApplicationQuit() { if (Pendiente) Guardar(); }
    }
}
