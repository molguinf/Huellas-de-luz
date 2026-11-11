using HuellasDeLuz.Interaction;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>Nicho de piedra: guarda el ascua. El primero es el que dejó Ilen; los demás se encienden al pasar con ella y ya no se apagan.</summary>
    public class NichoAscua : Interactable
    {
        [SerializeField] bool primero = false;
        [SerializeField] GameObject brasa = null;
        [SerializeField] float radioPaso = 4f;

        bool vivo;
        Transform jugador;

        public override string Prompt => "Tomar el ascua";
        public override bool CanInteract => base.CanInteract && vivo && !Ascua.Instancia.Encendida;

        void Start()
        {
            vivo = primero;
            jugador = GameObject.FindWithTag("Player").transform;
            brasa.SetActive(vivo);
        }

        public override void Interact(PlayerInteractor interactor) => Ascua.Instancia.Tomar(this);

        void Update()
        {
            Ascua a = Ascua.Instancia;
            if (!a.Encendida || (jugador.position - transform.position).sqrMagnitude > radioPaso * radioPaso)
                return;
            if (!vivo)
            {
                vivo = true;
                brasa.SetActive(true);
                Audio.AudioDirector.Sfx("brasero", 0.4f);
            }
            a.Marcar(this);
        }
    }
}
