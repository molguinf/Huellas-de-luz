using System.Collections;
using HuellasDeLuz.Interaction;
using Unity.Cinemachine;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>
    /// Secuencia posterior al acertijo: la cámara enfoca las islas, la ruta se reordena y,
    /// al volver al protagonista, el guardián explica que en este lugar todo cambia.
    /// Mientras dura, el protagonista no se mueve ni interactúa.
    /// </summary>
    public class RouteShiftCinematic : MonoBehaviour
    {
        [SerializeField] ShiftingRoute route = null;
        [SerializeField] BridgeReconstruction bridge = null;
        [Tooltip("Cámara de la secuencia; empieza desactivada y tiene más prioridad que la cámara del jugador.")]
        [SerializeField] CinemachineCamera cinematicCamera = null;
        [Tooltip("Punto que mira la cámara; sigue el centro de las islas mientras cambian.")]
        [SerializeField] Transform focus = null;
        [SerializeField] PlayerInteractor interactor = null;
        [SerializeField] GameHUD hud = null;
        [SerializeField] GuardianNPC guardian = null;

        [Header("Tiempos")]
        [Tooltip("Debe coincidir aproximadamente con la mezcla del CinemachineBrain (2 s por defecto).")]
        [SerializeField] float blendTime = 2f;
        [SerializeField] float holdAfterShift = 1.2f;

        [Header("Textos")]
        [SerializeField] string shiftMessage = "Las islas cambian de lugar…";
        [SerializeField] string objectiveAfter = "Cruza las islas cambiantes hasta el gran cristal";

        public bool Finished { get; private set; }

        void Awake()
        {
            if (cinematicCamera != null)
                cinematicCamera.gameObject.SetActive(false);
        }

        /// <summary>Bloquea al protagonista desde el momento en que se resuelve el acertijo.</summary>
        public void LockPlayer()
        {
            if (interactor != null)
                interactor.Suspended = true;
        }

        public IEnumerator Play()
        {
            LockPlayer();
            while (bridge != null && !bridge.IsComplete)
                yield return null;

            bool hasCamera = cinematicCamera != null && focus != null && route != null;
            if (hasCamera)
            {
                focus.position = route.Centroid;
                cinematicCamera.gameObject.SetActive(true);
                yield return new WaitForSeconds(blendTime);
            }

            if (route != null && route.Reshape())
            {
                hud?.ShowToast(shiftMessage, 2.5f);
                while (route.IsShifting)
                {
                    if (hasCamera)
                        focus.position = Vector3.Lerp(focus.position, route.Centroid, Time.deltaTime * 2f);
                    yield return null;
                }
                yield return new WaitForSeconds(holdAfterShift);
            }

            if (hasCamera)
            {
                cinematicCamera.gameObject.SetActive(false);
                yield return new WaitForSeconds(blendTime);
            }

            bool talking = true;
            if (guardian != null && route != null && route.IsShifted)
                guardian.SpeakAboutChange(hud, () => talking = false);
            else
                talking = false;
            while (talking)
                yield return null;

            if (interactor != null)
                interactor.Suspended = false;
            hud?.SetObjective(route != null && route.IsShifted ? objectiveAfter : "Cruza el puente de luz y sigue el camino");
            Finished = true;
        }
    }
}
