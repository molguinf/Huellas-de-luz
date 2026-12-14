using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.Reino
{
    /// <summary>
    /// Posturas del reencuentro que no tienen clip propio: arrodillarse, abrir los brazos, abrazar y acariciar.
    /// Mismo método que AnimacionProtagonista (Bahía), sin tocarla: la postura se escribe en los músculos del avatar
    /// Humanoid sobre lo que ya hace el Animator (respirar, andar), y el modelo baja lo justo para que las rodillas
    /// toquen el suelo sin atravesarlo. Se mezcla con transiciones lentas: nada de cortes.
    /// </summary>
    public class PoseReencuentro : MonoBehaviour
    {
        public enum Postura { Normal, Arrodillada, BrazosAbiertos, Abrazo, Caricia }

        [Tooltip("Cuánto baja el modelo arrodillada (m a escala 1).")]
        public float bajada = 0.46f;
        [Tooltip("Segundos de cada transición.")]
        public float transicion = 1.1f;

        Animator animator;
        HumanPoseHandler poses;
        HumanPose pose;
        Transform modelo;
        Vector3 modelo0;
        readonly Dictionary<string, int> indice = new Dictionary<string, int>();
        readonly Dictionary<Postura, float> pesos = new Dictionary<Postura, float>();
        Postura postura = Postura.Normal;

        /// <summary>Giro de la cabeza (−1 izquierda … 1 derecha) y cabeceo (−1 abajo … 1 arriba): seguir a la perrita con la mirada.</summary>
        public float GiroCabeza { get; set; }
        public float CabeceoCabeza { get; set; }
        public Postura Actual => postura;
        public bool Lista => poses != null;

        public void Poner(Postura p) => postura = p;

        public static PoseReencuentro En(Transform protagonista)
        {
            if (protagonista.TryGetComponent(out PoseReencuentro p)) return p;
            Animator a = protagonista.GetComponentInChildren<Animator>();
            if (a == null || a.avatar == null || !a.avatar.isHuman) return null;
            return protagonista.gameObject.AddComponent<PoseReencuentro>();
        }

        void Awake()
        {
            animator = GetComponentInChildren<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman)
            {
                Debug.LogWarning("PoseReencuentro: la protagonista no tiene avatar Humanoid; el reencuentro sigue sin posturas.");
                enabled = false;
                return;
            }
            modelo = animator.transform;
            modelo0 = modelo.localPosition;
            poses = new HumanPoseHandler(animator.avatar, animator.transform);
            string[] nombres = HumanTrait.MuscleName;
            for (int i = 0; i < nombres.Length; i++) indice[nombres[i]] = i;
            foreach (Postura p in System.Enum.GetValues(typeof(Postura))) pesos[p] = 0f;
        }

        void OnDestroy() => poses?.Dispose();

        void OnDisable()
        {
            if (modelo != null) modelo.localPosition = modelo0;
        }

        void LateUpdate()
        {
            if (poses == null) return;
            float dt = Time.deltaTime;
            float total = 0f;
            foreach (Postura p in new List<Postura>(pesos.Keys))
            {
                float meta = p == postura ? 1f : 0f;
                pesos[p] = Mathf.MoveTowards(pesos[p], meta, dt / Mathf.Max(0.05f, transicion));
                if (p != Postura.Normal) total += pesos[p];
            }
            if (total <= 0.0001f && Mathf.Abs(GiroCabeza) < 0.001f && Mathf.Abs(CabeceoCabeza) < 0.001f)
            {
                modelo.localPosition = modelo0;
                return;
            }

            poses.GetHumanPose(ref pose);
            float t = Time.time, respira = Mathf.Sin(t * 1.25f);
            // Las cuatro posturas comparten la base arrodillada.
            float rodillas = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(total));
            Arrodillar(rodillas, respira);
            Brazos(Mathf.SmoothStep(0f, 1f, pesos[Postura.BrazosAbiertos]), Abiertos);
            Brazos(Mathf.SmoothStep(0f, 1f, pesos[Postura.Abrazo]), Abrazar);
            Brazos(Mathf.SmoothStep(0f, 1f, pesos[Postura.Caricia]), Acariciar);
            M("Head Turn Left-Right", GiroCabeza, 1f, true);
            M("Head Nod Down-Up", CabeceoCabeza, 1f, true);
            poses.SetHumanPose(ref pose);
            modelo.localPosition = modelo0 + Vector3.down * bajada * rodillas * modelo.localScale.y;
        }

        void M(string musculo, float valor, float k, bool sumar = false)
        {
            if (!indice.TryGetValue(musculo, out int i)) return;
            pose.muscles[i] = sumar ? Mathf.Clamp(pose.muscles[i] + valor * k, -1f, 1f) : Mathf.Lerp(pose.muscles[i], valor, k);
        }

        void Ambos(string musculo, float valor, float k)
        {
            M("Left " + musculo, valor, k);
            M("Right " + musculo, valor, k);
        }

        /// <summary>De rodillas, el cuerpo erguido y un poco hacia delante, los empeines en el suelo.</summary>
        void Arrodillar(float k, float respira)
        {
            if (k <= 0f) return;
            Ambos("Upper Leg Front-Back", 0.18f, k);
            Ambos("Upper Leg In-Out", 0.05f, k);
            Ambos("Lower Leg Stretch", -1f, k);
            Ambos("Foot Up-Down", -0.6f, k);
            M("Spine Front-Back", 0.14f + respira * 0.02f, k);
            M("Chest Front-Back", 0.06f, k);
        }

        void Brazos(float k, System.Action<float> postura)
        {
            if (k > 0f) postura(k);
        }

        /// <summary>Los brazos abiertos, un poco hacia delante, esperando.</summary>
        void Abiertos(float k)
        {
            Ambos("Arm Down-Up", 0.15f, k);
            Ambos("Arm Front-Back", 0.45f, k);
            Ambos("Forearm Stretch", 0.75f, k);
            Ambos("Hand Down-Up", 0.2f, k);
            M("Head Nod Down-Up", -0.05f, k);
        }

        /// <summary>El abrazo: los brazos rodean a la perrita a la altura del pecho, la cabeza baja hacia ella.</summary>
        void Abrazar(float k)
        {
            float t = Time.time;
            Ambos("Arm Down-Up", -0.25f, k);
            Ambos("Arm Front-Back", 0.95f, k);
            Ambos("Forearm Stretch", -0.35f + 0.04f * Mathf.Sin(t * 1.1f), k);
            Ambos("Forearm Twist In-Out", 0.3f, k);
            Ambos("Hand In-Out", 0.25f, k);
            M("Spine Front-Back", 0.38f, k);
            M("Chest Front-Back", 0.2f, k);
            M("Head Nod Down-Up", -0.45f, k);
            M("Head Tilt Left-Right", 0.18f, k);
        }

        /// <summary>Una mano la sostiene; la otra le acaricia el lomo despacio.</summary>
        void Acariciar(float k)
        {
            float t = Time.time;
            float caricia = Mathf.Sin(t * 1.6f);
            M("Left Arm Down-Up", -0.3f, k);
            M("Left Arm Front-Back", 0.85f, k);
            M("Left Forearm Stretch", -0.2f, k);
            M("Right Arm Down-Up", -0.15f + 0.08f * caricia, k);
            M("Right Arm Front-Back", 0.7f + 0.12f * caricia, k);
            M("Right Forearm Stretch", 0.1f + 0.25f * caricia, k);
            M("Right Hand Down-Up", -0.3f, k);
            M("Spine Front-Back", 0.3f, k);
            M("Head Nod Down-Up", -0.35f, k);
            M("Head Tilt Left-Right", 0.12f * Mathf.Sin(t * 0.4f), k);
        }
    }
}
