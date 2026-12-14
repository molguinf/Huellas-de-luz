using System.Collections;
using HuellasDeLuz.Interaction;
using HuellasDeLuz.Player;
using HuellasDeLuz.Quests;
using HuellasDeLuz.Save;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>La Escalera de luz: al pisarla, la protagonista sube sola hacia el Umbral. El mundo se queda abajo, encendido.</summary>
    public class SubidaFinal : Interactable
    {
        [SerializeField] Vector3[] peldanos = null;
        [SerializeField] float duracion = 16f;

        bool subiendo;
        public override bool CanInteract => base.CanInteract && !subiendo && peldanos != null && peldanos.Length > 1;
        public override string Prompt => "Subir por la Escalera de luz";

        public override void Interact(PlayerInteractor interactor) => StartCoroutine(Subir(interactor));

        IEnumerator Subir(PlayerInteractor interactor)
        {
            subiendo = true;
            interactor.Suspended = true;
            PlayerController p = interactor.Player;
            p.Guiar(true);
            var levitacion = AnimacionProtagonista.IniciarLevitacion(p);
            var recorrido = (Vector3[])peldanos.Clone();
            recorrido[0] = p.transform.position;
            int final = recorrido.Length - 1;
            if (Physics.Raycast(recorrido[final] + Vector3.up, Vector3.down, out RaycastHit suelo, 3f, ~0,
                QueryTriggerInteraction.Ignore) && suelo.normal.y > 0.7f)
                recorrido[final] = suelo.point + Vector3.up * 0.04f;
            float largo = 0f;
            for (int i = 0; i + 1 < recorrido.Length; i++)
                largo += Vector3.Distance(recorrido[i], recorrido[i + 1]);
            for (int i = 0; i + 1 < recorrido.Length; i++)
            {
                float tramo = Vector3.Distance(recorrido[i], recorrido[i + 1]);
                for (float t = 0f; t < tramo; t += largo / duracion * Time.deltaTime)
                {
                    Vector3 cara = Vector3.ProjectOnPlane(recorrido[i + 1] - recorrido[i], Vector3.up);
                    p.transform.SetPositionAndRotation(Vector3.Lerp(recorrido[i], recorrido[i + 1], t / tramo),
                        cara.sqrMagnitude > 0.001f ? Quaternion.LookRotation(cara) : p.transform.rotation);
                    yield return null;
                }
            }
            // El punto final queda delante del arco. Fija los pies durante el fundido de salida.
            p.transform.position = recorrido[final];
            p.VelocidadGuiada(Vector3.zero);
            if (levitacion != null) levitacion.TerminarLevitacion();
            GameState.Set(Ids.Completo);
            GameState.Save();
        }
    }
}
