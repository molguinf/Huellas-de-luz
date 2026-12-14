using System;
using System.Collections;
using System.Collections.Generic;
using HuellasDeLuz.Interaction;
using Unity.Cinemachine;
using UnityEngine;

namespace HuellasDeLuz.World
{
    /// <summary>Plano de cámara: se desplaza de un punto a otro mirando a un objetivo.</summary>
    [Serializable]
    public struct CameraShot
    {
        public Vector3 from, to;
        public Vector3 lookFrom, lookTo;
        public float seconds;
        public string caption;
    }

    /// <summary>
    /// Cámara narrativa. Las secuencias se ponen en cola para no solaparse. Mientras se reproducen, el protagonista
    /// no se mueve. Solo se usa en momentos importantes (GDD §6.2).
    /// </summary>
    public class CinematicDirector : MonoBehaviour
    {
        public static CinematicDirector Instance { get; private set; }

        [SerializeField] CinemachineCamera cinematicCamera = null;
        [SerializeField] PlayerInteractor interactor = null;
        [SerializeField] GameHUD hud = null;
        [Tooltip("Debe coincidir con la mezcla del CinemachineBrain.")]
        [SerializeField] float blendTime = 1.6f;

        readonly Queue<Func<IEnumerator>> queue = new Queue<Func<IEnumerator>>();
        bool running;

        public bool IsPlaying => running || queue.Count > 0;
        public GameHUD Hud => hud;

        void Awake()
        {
            Instance = this;
            cinematicCamera.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void Enqueue(Func<IEnumerator> sequence)
        {
            queue.Enqueue(sequence);
            if (!running)
                StartCoroutine(Pump());
        }

        IEnumerator Pump()
        {
            running = true;
            interactor.Suspended = true;
            while (queue.Count > 0)
                yield return queue.Dequeue()();
            interactor.Suspended = false;
            running = false;
        }

        const int MascaraEntorno = ~((1 << 2) | (1 << 31));

        /// <summary>
        /// La cámara nunca queda dentro de una montaña o detrás de una pared: si algo se interpone entre lo que mira y
        /// donde estaría, se acerca hasta quedar delante (como la cámara del jugador). Así no se ve el interior vacío.
        /// </summary>
        public static Vector3 Despejar(Vector3 mira, Vector3 camara)
        {
            Vector3 d = camara - mira;
            float largo = d.magnitude;
            if (largo < 0.5f)
                return camara;
            float libre = largo;
            foreach (RaycastHit h in Physics.SphereCastAll(mira, 0.35f, d / largo, largo, MascaraEntorno, QueryTriggerInteraction.Ignore))
            {
                if (h.distance <= 0f || h.collider.CompareTag("Player") || h.collider.GetComponentInParent<CharacterController>() != null)
                    continue;
                // Solo cuando la cámara está metida en la roca o pegada detrás de ella. Una colina lejana entre la cámara
                // y lo que mira no la mueve: antes el plano inicial de la Bahía saltaba de golpe hasta el farol.
                if (largo - h.distance > 6f)
                    continue;
                // Muros invisibles y volúmenes sin malla no tapan nada a la vista.
                if (h.collider.GetComponent<Renderer>() == null && h.collider.GetComponentInParent<Renderer>() == null)
                    continue;
                libre = Mathf.Min(libre, h.distance - 0.4f);
            }
            return mira + d / largo * Mathf.Max(libre, Mathf.Min(1.5f, largo));
        }

        /// <summary>Entre dos puntos hay montaña: una mezcla de cámara la atravesaría, mejor un corte.</summary>
        static bool Tapado(Vector3 a, Vector3 b) => Physics.Linecast(a, b, out RaycastHit h, MascaraEntorno, QueryTriggerInteraction.Ignore)
            && !h.collider.CompareTag("Player") && h.collider.GetComponentInParent<CharacterController>() == null
            && (h.collider.GetComponent<Renderer>() != null || h.collider.GetComponentInParent<Renderer>() != null);

        static IEnumerator ConCorte(Func<IEnumerator> paso)
        {
            Camera main = Camera.main;
            CinemachineBrain brain = main != null ? main.GetComponent<CinemachineBrain>() : null;
            if (brain == null)
            {
                yield return paso();
                yield break;
            }
            CinemachineBlendDefinition antes = brain.DefaultBlend;
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
            yield return paso();
            yield return null;
            brain.DefaultBlend = antes;
        }

        /// <summary>Reproduce planos y vuelve a la cámara del jugador.</summary>
        public IEnumerator Shots(IList<CameraShot> shots, bool cut = false)
        {
            foreach (CameraShot shot in shots)
            {
                bool first = !cinematicCamera.gameObject.activeSelf;
                Transform t = cinematicCamera.transform;
                Vector3 inicio = Despejar(shot.lookFrom, shot.from);
                t.SetPositionAndRotation(inicio, Quaternion.LookRotation(shot.lookFrom - inicio));
                if (first)
                {
                    Camera main = Camera.main;
                    bool tapado = !cut && main != null && Tapado(main.transform.position, inicio);
                    if (tapado)
                    {
                        // Fundido corto en vez de cruzar la montaña.
                        yield return hud.FadeTo(1f, 0.35f);
                        yield return ConCorte(() => Activar(true));
                        yield return hud.FadeTo(0f, 0.45f);
                    }
                    else
                    {
                        cinematicCamera.gameObject.SetActive(true);
                        if (!cut)
                            yield return new WaitForSeconds(blendTime);
                    }
                }
                if (!string.IsNullOrEmpty(shot.caption))
                    hud.ShowToast(shot.caption, Mathf.Max(2f, shot.seconds - 1f));

                for (float e = 0f; e < shot.seconds; e += Time.deltaTime)
                {
                    float k = Mathf.SmoothStep(0f, 1f, e / shot.seconds);
                    Vector3 mira = Vector3.Lerp(shot.lookFrom, shot.lookTo, k);
                    Vector3 position = Despejar(mira, Vector3.Lerp(shot.from, shot.to, k));
                    // Suaviza el acercamiento: la cámara no salta cuando una roca se cruza.
                    position = Vector3.Lerp(t.position, position, 1f - Mathf.Exp(-10f * Time.deltaTime));
                    t.SetPositionAndRotation(position, Quaternion.LookRotation(mira - position));
                    yield return null;
                }
            }
            Camera principal = Camera.main;
            Transform jugador = interactor != null ? interactor.transform : null;
            if (principal != null && jugador != null && Tapado(cinematicCamera.transform.position, jugador.position + Vector3.up * 1.4f))
            {
                yield return hud.FadeTo(1f, 0.35f);
                yield return ConCorte(() => Activar(false));
                yield return hud.FadeTo(0f, 0.45f);
                yield break;
            }
            cinematicCamera.gameObject.SetActive(false);
            yield return new WaitForSeconds(blendTime);
        }

        IEnumerator Activar(bool activa)
        {
            cinematicCamera.gameObject.SetActive(activa);
            yield return null;
            yield return null;
        }

        public IEnumerator Talk(string speakerKey)
        {
            Quests.Speaker speaker = Quests.Guion.Speakers[speakerKey];
            Quests.Branch branch = speaker.Pick();
            if (branch == null)
                yield break;
            bool talking = true;
            hud.ShowDialogue(speaker.Name, branch.Lines, () => talking = false);
            while (talking)
                yield return null;
            if (branch.SetFlags != null)
                foreach (string flag in branch.SetFlags)
                    Save.GameState.Set(flag);
        }
    }
}
