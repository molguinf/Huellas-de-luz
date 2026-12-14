using System.Collections.Generic;
using HuellasDeLuz.Player;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Posturas que no tienen clip propio (sentada en un banco, sentada en el suelo, deslizándose en el viento).
    /// Se mezclan sobre lo que ya hace el Animator: andar, correr, saltar y respirar vienen de los clips de
    /// AC_Protagonista. La postura se escribe en músculos del avatar Humanoid, así que no depende de los ejes
    /// de cada hueso y sirve para cualquier modelo con avatar humanoide.
    /// </summary>
    public class AnimacionProtagonista : MonoBehaviour
    {
        /// <summary>Posturas que no salen de andar: se mezclan poco a poco con la animación normal.</summary>
        public enum Postura { Normal, Banco, Suelo, Deslizar, Levitar }

        [SerializeField] PlayerController control = null;
        [SerializeField] Animator animator = null;
        [Tooltip("Segundos que tarda en entrar o salir de una postura.")]
        [SerializeField] float transicion = 0.7f;
        [Tooltip("Cuánto baja el modelo en cada postura, en metros a la escala del personaje: Banco, Suelo, Deslizar.")]
        [SerializeField] Vector3 bajada = new Vector3(0.24f, 0.5f, 0.12f);

        HumanPoseHandler poses;
        HumanPose pose;
        Transform modelo;
        Vector3 modelo0;
        Postura postura, anterior;
        float peso;
        readonly Dictionary<string, int> indice = new Dictionary<string, int>();

        /// <summary>Inclinación al deslizarse: -1 izquierda, 1 derecha.</summary>
        public float Inclinacion { get; set; }
        public Postura Actual => postura;
        public float Peso => peso;

        public void Poner(Postura p)
        {
            if (p == postura)
                return;
            if (postura != Postura.Normal && p != Postura.Normal)
                anterior = postura;
            postura = p;
        }

        /// <summary>Inicia el vuelo en el avatar visible sin tocar la trayectoria ni la física.</summary>
        public static AnimacionProtagonista IniciarLevitacion(PlayerController protagonista)
        {
            if (!protagonista.TryGetComponent(out AnimacionProtagonista animacion))
            {
                Animator avatar = protagonista.GetComponentInChildren<Animator>();
                if (avatar == null || !avatar.isHuman) return null;
                animacion = protagonista.gameObject.AddComponent<AnimacionProtagonista>();
            }
            animacion.Poner(Postura.Levitar);
            return animacion;
        }

        public void TerminarLevitacion()
        {
            if (postura == Postura.Levitar)
                Poner(Postura.Normal);
        }

        void Awake()
        {
            if (control == null)
                control = GetComponent<PlayerController>();
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman)
            {
                Debug.LogError("AnimacionProtagonista: hace falta un Animator con avatar Humanoid en el modelo.", this);
                enabled = false;
                return;
            }
            modelo = animator.transform;
            modelo0 = modelo.localPosition;
            poses = new HumanPoseHandler(animator.avatar, animator.transform);
            string[] nombres = HumanTrait.MuscleName;
            for (int i = 0; i < nombres.Length; i++)
                indice[nombres[i]] = i;
        }

        void OnDestroy() => poses?.Dispose();

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            peso = Mathf.MoveTowards(peso, postura == Postura.Normal ? 0f : 1f, dt / Mathf.Max(transicion, 0.01f));
            if (peso <= 0f)
            {
                modelo.localPosition = modelo0;
                return;
            }
            Postura p = postura == Postura.Normal ? anterior : postura;
            if (postura != Postura.Normal)
                anterior = postura;
            float k = Mathf.SmoothStep(0f, 1f, peso);

            poses.GetHumanPose(ref pose);
            float bajar = 0f;
            switch (p)
            {
                case Postura.Banco: bajar = bajada.x; Banco(k); break;
                case Postura.Suelo: bajar = bajada.y; Suelo(k); break;
                case Postura.Deslizar: bajar = bajada.z; Deslizar(k); break;
                case Postura.Levitar: Levitar(k); break;
            }
            poses.SetHumanPose(ref pose);
            modelo.localPosition = p == Postura.Levitar
                ? modelo0 + Vector3.up * ((0.043f + 0.033f * Mathf.Sin(Time.time * 2.25f)) * k)
                : modelo0 + Vector3.down * bajar * k * modelo.localScale.y;
        }

        void M(string musculo, float valor, float k)
        {
            if (indice.TryGetValue(musculo, out int i))
                pose.muscles[i] = Mathf.Lerp(pose.muscles[i], valor, k);
        }

        void Ambos(string musculo, float valor, float k)
        {
            M("Left " + musculo, valor, k);
            M("Right " + musculo, valor, k);
        }

        /// <summary>Sentada en el borde del banco, las manos en las rodillas, mirando a lo lejos.</summary>
        void Banco(float k)
        {
            float t = Time.time, respira = Mathf.Sin(t * 1.2f);
            Ambos("Upper Leg Front-Back", 0.95f, k);
            Ambos("Upper Leg In-Out", -0.05f, k);
            Ambos("Lower Leg Stretch", -0.9f, k);
            Ambos("Foot Up-Down", 0f, k);
            Ambos("Arm Down-Up", -0.45f, k);
            Ambos("Arm Front-Back", 0.55f, k);
            Ambos("Forearm Stretch", 0.35f, k);
            M("Spine Front-Back", 0.12f + respira * 0.02f, k);
            M("Chest Front-Back", 0.05f, k);
            M("Head Nod Down-Up", -0.05f + Mathf.Sin(t * 0.21f) * 0.06f, k);
        }

        /// <summary>En el suelo, las rodillas recogidas y los brazos alrededor.</summary>
        void Suelo(float k)
        {
            float t = Time.time, respira = Mathf.Sin(t * 1.2f);
            Ambos("Upper Leg Front-Back", 1f, k);
            Ambos("Lower Leg Stretch", -1f, k);
            Ambos("Arm Down-Up", -0.3f, k);
            Ambos("Arm Front-Back", 0.8f, k);
            Ambos("Forearm Stretch", -0.2f, k);
            M("Spine Front-Back", 0.35f + respira * 0.02f, k);
            M("Head Nod Down-Up", -0.15f + Mathf.Sin(t * 0.21f) * 0.06f, k);
        }

        /// <summary>Brazos relajados, rodillas asimétricas y un balanceo leve del torso.</summary>
        void Levitar(float k)
        {
            float fase = Time.time * 2.25f;
            float vaiven = Mathf.Sin(fase);
            Ambos("Upper Leg In-Out", 0.07f, k);
            M("Left Upper Leg Front-Back", 0.19f + vaiven * .07f, k);
            M("Right Upper Leg Front-Back", 0.07f - vaiven * .06f, k);
            M("Left Lower Leg Stretch", -.29f + vaiven * .06f, k);
            M("Right Lower Leg Stretch", -.18f - vaiven * .05f, k);
            Ambos("Foot Up-Down", -.13f, k);
            M("Left Arm Down-Up", -.16f + vaiven * .05f, k);
            M("Right Arm Down-Up", -.14f - vaiven * .05f, k);
            Ambos("Arm Front-Back", .13f, k);
            Ambos("Forearm Stretch", .39f, k);
            M("Spine Front-Back", -.06f + Mathf.Cos(fase) * .035f, k);
            M("Spine Left-Right", vaiven * .055f, k);
            M("Chest Twist Left-Right", vaiven * .04f, k);
            M("Head Nod Down-Up", -.11f + Mathf.Cos(fase) * .045f, k);
        }

        /// <summary>Deslizándose: agachada, una pierna adelantada, los brazos abiertos al viento.</summary>
        void Deslizar(float k)
        {
            float t = Time.time, l = Inclinacion;
            M("Left Upper Leg Front-Back", 0.6f, k);
            M("Right Upper Leg Front-Back", 0.15f, k);
            Ambos("Lower Leg Stretch", -0.55f, k);
            M("Left Arm Down-Up", 0.15f + l * 0.25f + Mathf.Sin(t * 3.1f) * 0.03f, k);
            M("Right Arm Down-Up", 0.15f - l * 0.25f + Mathf.Sin(t * 3.4f) * 0.03f, k);
            Ambos("Arm Front-Back", 0.1f, k);
            Ambos("Forearm Stretch", 0.8f, k);
            M("Spine Front-Back", 0.4f, k);
            M("Spine Left-Right", -l * 0.4f, k);
            M("Chest Twist Left-Right", -l * 0.3f, k);
            M("Head Nod Down-Up", 0.2f, k);
        }
    }
}
