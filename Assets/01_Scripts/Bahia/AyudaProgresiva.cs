using HuellasDeLuz.Interaction;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Ayuda que crece despacio cuando alguien lleva mucho rato sin avanzar: primero el medallón se entibia y se
    /// recuerda que existe [Q]; si sigue sin avanzar, el medallón traza su estela por sí solo una vez. Nunca resuelve
    /// nada: solo dice adónde ir. Se reinicia con cada bandera nueva del guion.
    /// </summary>
    public class AyudaProgresiva : MonoBehaviour
    {
        [SerializeField] GameHUD hud = null;
        [SerializeField] Llamada llamada = null;
        [SerializeField] float primerAviso = 150f;
        [SerializeField] float estelaSola = 300f;

        float desde;
        int nivel;
        int llamadasUsadas;
        string objetivoMarea;

        public int Avisos { get; private set; }

        void Start()
        {
            desde = Time.time;
            GameState.FlagSet += AlMarcar;
        }

        void OnDestroy() => GameState.FlagSet -= AlMarcar;

        void AlMarcar(string f)
        {
            desde = Time.time;
            nivel = 0;
        }

        void Update()
        {
            if (hud == null || llamada == null || !GameState.Has(BahiaIds.GuardianInicio) || GameState.Has(Ids.Completo))
                return;
            if (hud.IsDialogueOpen || (CinematicDirector.Instance != null && CinematicDirector.Instance.IsPlaying))
            {
                desde += Time.deltaTime;
                return;
            }
            string actual = AccesoGalerias.EnCurso ? AccesoGalerias.Objetivo : null;
            if (actual != objetivoMarea)
            {
                objetivoMarea = actual;
                AlMarcar(null);
            }
            // Usar el medallón también es avanzar: quien lo usa ya sabe pedir ayuda.
            if (llamada.Usos != llamadasUsadas)
            {
                llamadasUsadas = llamada.Usos;
                desde = Time.time;
                nivel = Mathf.Max(nivel, 1);
            }
            float quieto = Time.time - desde;
            if (nivel == 0 && quieto > primerAviso)
            {
                nivel = 1;
                Avisos++;
                hud.ShowToast(objetivoMarea != null ? AccesoGalerias.Pista : "El medallón está tibio contra tu pecho. [Q] para que te muestre el camino.", 6f);
            }
            else if (nivel == 1 && quieto > estelaSola)
            {
                nivel = 2;
                Avisos++;
                hud.ShowToast("El medallón late solo, y señala.", 4f);
                llamada.Pedida = true;
            }
        }
    }
}
