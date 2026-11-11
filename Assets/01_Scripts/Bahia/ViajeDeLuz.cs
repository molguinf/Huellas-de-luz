using System.Collections;
using System.Collections.Generic;
using HuellasDeLuz.Audio;
using HuellasDeLuz.Checkpoints;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Las Piedras de Luz despiertas están unidas entre sí: la duración del mundo viene de lo que hay en él, no de andar otra vez lo andado.
    /// Solo lleva a piedras que ya se hayan despertado; cada pulsación viaja a la siguiente.
    /// </summary>
    public class ViajeDeLuz : Interactable
    {
        static readonly List<ViajeDeLuz> todas = new List<ViajeDeLuz>();

        [SerializeField] string id = "";
        [SerializeField] string nombre = "";
        [SerializeField] GameHUD hud = null;

        bool viajando;

        string Bandera => "checkpoint." + id;

        ViajeDeLuz Siguiente()
        {
            int yo = todas.IndexOf(this);
            for (int i = 1; i < todas.Count; i++)
            {
                ViajeDeLuz v = todas[(yo + i) % todas.Count];
                if (GameState.Has(v.Bandera))
                    return v;
            }
            return null;
        }

        public override string Prompt => $"Viajar a {Siguiente()?.nombre}";
        public override bool CanInteract => base.CanInteract && !viajando && GameState.Has(Bandera) && Siguiente() != null;

        protected override void OnEnable()
        {
            base.OnEnable();
            todas.Add(this);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            todas.Remove(this);
        }

        public override void Interact(PlayerInteractor interactor)
        {
            ViajeDeLuz destino = Siguiente();
            if (destino != null)
                StartCoroutine(Viajar(interactor, destino));
        }

        IEnumerator Viajar(PlayerInteractor interactor, ViajeDeLuz destino)
        {
            viajando = true;
            AudioDirector.Sfx("pista", 0.7f);
            interactor.Suspended = true;
            yield return hud.FadeTo(1f, 0.5f, new Color(1f, 0.9f, 0.7f));
            Checkpoint c = Checkpoint.Find(destino.id);
            interactor.Player.Teleport(c.SpawnPosition, c.SpawnRotation);
            yield return new WaitForSeconds(0.25f);
            yield return hud.FadeTo(0f, 0.7f);
            interactor.Suspended = false;
            viajando = false;
        }
    }
}
