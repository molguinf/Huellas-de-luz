using HuellasDeLuz.Audio;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>Al final de las Galerías, el ascua enciende la grieta: la primera vez que este mundo muestra tanto oro.</summary>
    public class GrietaDorada : Interactable
    {
        public override string Prompt => "Acercar el ascua a la grieta";
        public override bool CanInteract => base.CanInteract && Ascua.Instancia.Encendida;

        public override void Interact(PlayerInteractor interactor)
        {
            Ascua.Instancia.Soltar();
            AudioDirector.Sfx("restauracion", 0.9f);
            GameState.Set(BahiaIds.GrietaEncendida);
        }
    }
}
