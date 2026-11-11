using System.Collections;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>Carillón de la plaza: guarda el final de la canción. Noa recuerda el principio; hay que juntar las dos mitades.</summary>
    public class Carillon : Interactable
    {
        [SerializeField] Material particulas = null;
        [SerializeField] Transform[] campanillas = null;

        bool sonando;

        public override string Prompt => "Tocar el carillón";
        public override bool CanInteract => base.CanInteract && !sonando;

        public override void Interact(PlayerInteractor interactor)
        {
            if (!sonando)
                StartCoroutine(Sonar());
        }

        IEnumerator Sonar()
        {
            sonando = true;
            int[] m = CancionDeNoa.Melodia;
            for (int i = m.Length - 3; i < m.Length; i++)
            {
                CancionDeNoa.Sonar(m[i], campanillas[m[i]].position, particulas, 0.6f);
                yield return new WaitForSeconds(0.85f);
            }
            GameState.Set(BahiaIds.Carillon);
            sonando = false;
        }
    }
}
