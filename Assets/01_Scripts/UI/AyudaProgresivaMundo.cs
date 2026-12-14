using System;
using UnityEngine;

namespace HuellasDeLuz.UI
{
    /// <summary>
    /// La ayuda progresiva de la Bahía (AyudaProgresiva) en los mundos que la siguen, con los mismos tiempos y las mismas
    /// palabras: si alguien lleva mucho rato sin avanzar, primero el medallón se entibia y recuerda que existe [Q]; si sigue
    /// sin avanzar, traza su estela por sí solo una vez. Nunca resuelve nada: solo dice adónde ir. Avanzar (cambia la clave
    /// del progreso) o pedir la estela con Q reinicia la cuenta. El tiempo de cinemáticas, diálogos y menús no cuenta.
    /// Cada mundo la conecta con su HUD y su guía; no depende de ninguno.
    /// </summary>
    public class AyudaProgresivaMundo : MonoBehaviour
    {
        public const string PrimerAviso = "El medallón está tibio contra tu pecho. [Q] para que te muestre el camino.";
        public const string SegundoAviso = "El medallón late solo, y señala.";

        float primerAviso = 150f, estelaSola = 300f;
        Func<string> clave;
        Func<bool> ocupado, lista;
        Func<int> usos;
        Action<string> avisar;
        Func<bool> estela;
        string ultimaClave;
        int ultimosUsos, nivel;
        float desde;

        public int Avisos { get; private set; }

        public void Configurar(Func<bool> lista, Func<string> claveDeProgreso, Func<bool> ocupado, Func<int> usosDeQ,
            Action<string> avisar, Func<bool> pedirEstela)
        {
            this.lista = lista; clave = claveDeProgreso; this.ocupado = ocupado; usos = usosDeQ; this.avisar = avisar; estela = pedirEstela;
            desde = Time.time;
        }

        /// <summary>Solo para las pruebas: acorta los tiempos.</summary>
        public void Tiempos(float aviso, float sola) { primerAviso = aviso; estelaSola = sola; }

        void Update()
        {
            if (clave == null || lista == null || !lista()) return;
            if (ocupado != null && ocupado()) { desde += Time.deltaTime; return; }
            string c = clave();
            if (c != ultimaClave) { ultimaClave = c; desde = Time.time; nivel = 0; }
            int u = usos != null ? usos() : 0;
            // Usar el medallón también es avanzar: quien lo usa ya sabe pedir ayuda.
            if (u != ultimosUsos) { ultimosUsos = u; desde = Time.time; nivel = Mathf.Max(nivel, 1); }
            float quieto = Time.time - desde;
            if (nivel == 0 && quieto > primerAviso)
            {
                nivel = 1;
                Avisos++;
                avisar?.Invoke(PrimerAviso);
            }
            else if (nivel == 1 && quieto > estelaSola)
            {
                nivel = 2;
                Avisos++;
                avisar?.Invoke(SegundoAviso);
                if (estela != null) { estela(); if (usos != null) ultimosUsos = usos(); }
            }
        }
    }
}
