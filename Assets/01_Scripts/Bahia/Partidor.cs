using System.Collections;
using HuellasDeLuz.Audio;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Quests;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>Rueda de piedra con una ranura: su boca apunta al canal por el que sale el agua. Se ve antes de tocarla.</summary>
    public class Partidor : Interactable
    {
        [SerializeField] RedDeAgua red = null;
        [SerializeField] Transform rueda = null;
        [SerializeField] Vector3[] salidas = null;
        [SerializeField] int salida = 0;
        [SerializeField] int solucion = 1;

        bool girando;

        public int Salida => salida;
        public override string Prompt => "Girar el partidor";
        public override bool CanInteract => base.CanInteract && !girando && !red.Resuelto;

        void Start() => rueda.rotation = Hacia(salida);

        Quaternion Hacia(int i)
        {
            Vector3 d = salidas[i] - transform.position;
            d.y = 0f;
            return Quaternion.LookRotation(d) * Quaternion.Euler(0f, 90f, 0f);
        }

        public void FijarSolucion()
        {
            salida = solucion;
            rueda.rotation = Hacia(salida);
        }

        public override void Interact(PlayerInteractor interactor)
        {
            salida = (salida + 1) % salidas.Length;
            StartCoroutine(Girar());
        }

        IEnumerator Girar()
        {
            girando = true;
            AudioDirector.Sfx("muros", 0.4f);
            Quaternion a = rueda.rotation, b = Hacia(salida);
            for (float t = 0f; t < 0.7f; t += Time.deltaTime)
            {
                rueda.rotation = Quaternion.Slerp(a, b, Mathf.SmoothStep(0f, 1f, t / 0.7f));
                yield return null;
            }
            rueda.rotation = b;
            girando = false;
            red.Recalcular();
        }
    }
}
