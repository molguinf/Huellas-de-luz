using HuellasDeLuz.Audio;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using HuellasDeLuz.World;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// La marea es la máquina. Amarrada con marea alta, al bajar las nubes la barca queda colgando de la cadena
    /// y su peso levanta la reja de las Galerías, al otro lado de la bahía. Hay que dejar pasar el tiempo para que se abra.
    /// </summary>
    public class ArgollaBarca : Interactable
    {
        [SerializeField] PlataformaMarea barca = null;
        [SerializeField] GameObject cadena = null;
        [SerializeField] GameHUD hud = null;

        public override string Prompt => "Amarrar la barca a la argolla";

        public override bool CanInteract => base.CanInteract && !GameState.Has(BahiaIds.BarcaAmarrada) && barca.JugadorEncima;

        void Start()
        {
            bool amarrada = GameState.Has(BahiaIds.BarcaAmarrada);
            cadena.SetActive(amarrada);
            if (GameState.Has(BahiaIds.RejaAbierta))
                barca.alturaMinima = -8f;
        }

        public override void Interact(PlayerInteractor interactor)
        {
            AudioDirector.Sfx("muros", 0.6f);
            GameState.Set(BahiaIds.BarcaAmarrada);
            cadena.SetActive(true);
            interactor.Hud.ShowToast("La cadena corre por el muro y se pierde bajo las nubes, hacia el este.", 4.5f);
        }

        void Update()
        {
            MareaDeNubes marea = MareaDeNubes.Instancia;
            if (marea == null || !GameState.Has(BahiaIds.BarcaAmarrada) || GameState.Has(BahiaIds.RejaAbierta))
                return;
            // Bajo la hora media la cadena ya sostiene la barca: desde ahí, todo el peso tira de la reja.
            if (marea.Nivel < -8f)
            {
                barca.alturaMinima = -8f;
                if (marea.HoraActual == 0 && !marea.Cambiando)
                {
                    AudioDirector.Sfx("muros", 1f);
                    GameState.Set(BahiaIds.RejaAbierta);
                    hud.ShowBanner("La cadena se tensa. Muy lejos, algo de hierro se levanta", 4.5f);
                }
            }
        }
    }
}
