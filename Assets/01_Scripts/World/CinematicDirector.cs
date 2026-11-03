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

        /// <summary>Reproduce planos y vuelve a la cámara del jugador.</summary>
        public IEnumerator Shots(IList<CameraShot> shots, bool cut = false)
        {
            foreach (CameraShot shot in shots)
            {
                bool first = !cinematicCamera.gameObject.activeSelf;
                Transform t = cinematicCamera.transform;
                t.SetPositionAndRotation(shot.from, Quaternion.LookRotation(shot.lookFrom - shot.from));
                if (first)
                {
                    cinematicCamera.gameObject.SetActive(true);
                    if (!cut)
                        yield return new WaitForSeconds(blendTime);
                }
                if (!string.IsNullOrEmpty(shot.caption))
                    hud.ShowToast(shot.caption, Mathf.Max(2f, shot.seconds - 1f));

                for (float e = 0f; e < shot.seconds; e += Time.deltaTime)
                {
                    float k = Mathf.SmoothStep(0f, 1f, e / shot.seconds);
                    Vector3 position = Vector3.Lerp(shot.from, shot.to, k);
                    t.SetPositionAndRotation(position, Quaternion.LookRotation(Vector3.Lerp(shot.lookFrom, shot.lookTo, k) - position));
                    yield return null;
                }
            }
            cinematicCamera.gameObject.SetActive(false);
            yield return new WaitForSeconds(blendTime);
        }

        public IEnumerator Talk(string speakerKey)
        {
            Quests.Speaker speaker = Quests.Mundo1Guion.Speakers[speakerKey];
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
