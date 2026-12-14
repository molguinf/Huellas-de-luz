using HuellasDeLuz.Audio;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// El ascua de Ilen: solo ilumina cerca y se apaga con las corrientes de aire. Si se apaga vuelve a su último nicho,
    /// sin castigo, y los nichos que ya ardieron siguen ardiendo. Llevar algo con cuidado es el acertijo.
    /// </summary>
    public class Ascua : MonoBehaviour
    {
        public static Ascua Instancia { get; private set; }

        [SerializeField] GameObject llama = null;
        [SerializeField] GameHUD hud = null;
        [SerializeField] float radio = 12f;
        [SerializeField] Color color = new Color(1f, 0.62f, 0.3f);
        [SerializeField] float aguante = 0.85f;

        float expuesta;
        NichoAscua ultimo;

        public bool Encendida { get; private set; }
        public int Apagones { get; private set; }
        public NichoAscua Ultimo => ultimo;
        public static Vector3 DestinoActual => Instancia != null && Instancia.Encendida
            ? HuellasDeLuz.World.BahiaMapa.Grieta + Vector3.down * 2f
            : Instancia != null && Instancia.Ultimo != null
                ? Instancia.Ultimo.transform.position
                : HuellasDeLuz.World.BahiaMapa.Nicho_Ascua;

        void Awake() => Instancia = this;

        public void Tomar(NichoAscua nicho)
        {
            ultimo = nicho;
            Encendida = true;
            expuesta = 0f;
            bool primera = !GameState.Has(BahiaIds.AscuaTomada);
            GameState.Set(BahiaIds.AscuaTomada);
            if (primera)
                hud.ShowToast("Cuando el polvo se calme, cruza hasta el siguiente nicho.", 5f);
            AudioDirector.Sfx("brasero", 0.7f);
        }

        public void Marcar(NichoAscua nicho) => ultimo = nicho;

        public void Soltar() => Encendida = false;

        /// <summary>Lo llaman las corrientes cada fotograma en que el aire alcanza a la protagonista.</summary>
        public void Viento(float dt)
        {
            if (!Encendida)
                return;
            expuesta += dt;
            if (expuesta < aguante)
                return;
            Encendida = false;
            Apagones++;
            AudioDirector.Sfx("error", 0.4f);
            hud.ShowToast("El viento apagó el ascua. Pulsa Q para volver al último nicho.", 3.5f);
        }

        void Update()
        {
            expuesta = Mathf.Max(0f, expuesta - Time.deltaTime * 0.35f);
            if (llama.activeSelf != Encendida)
                llama.SetActive(Encendida);
            FocoProtagonista.RadioExtra = Encendida ? radio : 0f;
            FocoProtagonista.ColorExtra = color;
        }
    }
}
