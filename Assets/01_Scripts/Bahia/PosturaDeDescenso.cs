using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Postura propia del descenso al puerto, solo en la Bahía (se añade en la escena, no en el prefab): de lado, como
    /// quien se desliza sobre la nieve, las rodillas dobladas, un brazo adelante y otro atrás abiertos al viento, la
    /// cabeza mirando adonde va. Sustituye todo el cuerpo, así que no se ve el ciclo de andar debajo. Inclina el cuerpo
    /// en las curvas, amortigua con las rodillas y apoya los pies en el suelo real (ni flotan ni lo atraviesan).
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class PosturaDeDescenso : MonoBehaviour
    {
        [SerializeField] Animator animator = null;
        [SerializeField] float entrada = 0.8f;
        [Tooltip("Giro del cuerpo respecto a la dirección de avance: de lado, el pie izquierdo delante.")]
        [SerializeField] float deLado = 52f;

        HumanPoseHandler poses;
        HumanPose pose;
        Transform modelo, pieI, pieD;
        Vector3 modelo0;
        Quaternion giro0;
        float peso, objetivo;
        readonly Dictionary<string, int> indice = new Dictionary<string, int>();

        /// <summary>-1 a 1: hacia dónde se inclina en las curvas.</summary>
        public float Inclinacion { get; set; }
        /// <summary>0 a 1: lo rápido que va, para el balanceo de las rodillas.</summary>
        public float Fuerza { get; set; }
        public float Peso => peso;
        public bool Activa => objetivo > 0f;
        /// <summary>Altura del pie más bajo sobre el suelo en el último fotograma (para las pruebas).</summary>
        public float HuecoPies { get; private set; }

        public void Activar(bool si) => objetivo = si ? 1f : 0f;

        /// <summary>Vuelve a la postura normal sin transición (al reiniciar o interrumpir).</summary>
        public void Cortar()
        {
            objetivo = peso = 0f;
            if (modelo != null)
            {
                modelo.localPosition = modelo0;
                modelo.localRotation = giro0;
            }
        }

        void Awake()
        {
            if (animator == null)
                animator = GetComponentInChildren<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman)
            {
                enabled = false;
                return;
            }
            modelo = animator.transform;
            modelo0 = modelo.localPosition;
            giro0 = modelo.localRotation;
            pieI = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            pieD = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            poses = new HumanPoseHandler(animator.avatar, animator.transform);
            string[] nombres = HumanTrait.MuscleName;
            for (int i = 0; i < nombres.Length; i++)
                indice[nombres[i]] = i;
        }

        void OnDisable() => Cortar();
        void OnDestroy() => poses?.Dispose();

        void LateUpdate()
        {
            float antes = peso;
            peso = Mathf.MoveTowards(peso, objetivo, Time.deltaTime / Mathf.Max(entrada, 0.01f));
            if (peso <= 0f)
            {
                if (antes > 0f)
                {
                    modelo.localPosition = modelo0;
                    modelo.localRotation = giro0;
                }
                return;
            }
            float k = Mathf.SmoothStep(0f, 1f, peso);
            poses.GetHumanPose(ref pose);
            Postura(k);
            poses.SetHumanPose(ref pose);

            // De lado y algo inclinada hacia la curva.
            float l = Mathf.Clamp(Inclinacion, -1f, 1f);
            modelo.localRotation = giro0 * Quaternion.Euler(0f, deLado * k, 0f) * Quaternion.Euler(l * 4f * k, 0f, -l * 10f * k);

            // Los pies en el suelo: se mide el pie más bajo y se coloca el modelo a ras.
            modelo.localPosition = modelo0;
            float pie = Mathf.Min(pieI != null ? pieI.position.y : transform.position.y, pieD != null ? pieD.position.y : transform.position.y) - 0.07f;
            float suelo = Suelo();
            HuecoPies = pie - suelo;
            float ajuste = Mathf.Clamp(suelo - pie, -0.6f, 0.4f) * k;
            modelo.position += Vector3.up * ajuste;
            HuecoPies = pie + ajuste - suelo;
        }

        float Suelo()
        {
            float mejor = transform.position.y;
            Vector3 o = transform.position + Vector3.up * 1.2f;
            RaycastHit[] hits = Physics.RaycastAll(o, Vector3.down, 3f, ~(1 << 2), QueryTriggerInteraction.Ignore);
            float d = float.MaxValue;
            foreach (RaycastHit h in hits)
                if (h.collider.transform.root != transform.root && h.distance < d)
                {
                    d = h.distance;
                    mejor = h.point.y;
                }
            return mejor;
        }

        void M(string musculo, float valor, float k)
        {
            if (indice.TryGetValue(musculo, out int i))
                pose.muscles[i] = Mathf.Lerp(pose.muscles[i], valor, k);
        }

        void Postura(float k)
        {
            float t = Time.time, l = Mathf.Clamp(Inclinacion, -1f, 1f), f = Mathf.Clamp01(Fuerza);
            // Las rodillas absorben el terreno: un balanceo suave que crece con la velocidad.
            float rebote = Mathf.Sin(t * 7.3f) * 0.05f * f + Mathf.Sin(t * 2.1f) * 0.03f;
            float agacha = 0.12f + f * 0.12f;

            // Piernas: abiertas a lo ancho del cuerpo, rodillas dobladas. Todo el ciclo de andar queda sustituido.
            foreach (string lado in new[] { "Left", "Right" })
            {
                bool izq = lado == "Left";
                M(lado + " Upper Leg Front-Back", 0.45f + agacha + rebote + (izq ? 0.08f : -0.04f), k);
                M(lado + " Upper Leg In-Out", 0.32f, k);
                M(lado + " Upper Leg Twist In-Out", izq ? 0.15f : -0.1f, k);
                M(lado + " Lower Leg Stretch", -0.5f - agacha * 1.6f - rebote * 1.5f, k);
                M(lado + " Lower Leg Twist In-Out", 0f, k);
                M(lado + " Foot Up-Down", 0.25f + agacha, k);
                M(lado + " Foot Twist In-Out", izq ? 0.2f : -0.2f, k);
                M(lado + " Toes Up-Down", 0f, k);
            }
            // Tronco: inclinado hacia delante y girado hacia donde va (el cuerpo está de lado).
            M("Spine Front-Back", 0.32f + agacha * 0.5f, k);
            M("Spine Left-Right", -l * 0.35f, k);
            M("Spine Twist Left-Right", -0.32f, k);
            M("Chest Front-Back", 0.12f, k);
            M("Chest Left-Right", -l * 0.2f, k);
            M("Chest Twist Left-Right", -0.3f, k);
            M("UpperChest Front-Back", 0.05f, k);
            M("UpperChest Twist Left-Right", -0.15f, k);
            M("Neck Nod Down-Up", -0.05f, k);
            M("Neck Turn Left-Right", -0.3f, k);
            M("Head Nod Down-Up", -0.05f, k);
            M("Head Turn Left-Right", -0.45f, k);
            M("Head Tilt Left-Right", l * 0.2f, k);
            // Brazos: el de delante señala el camino, el de detrás se abre al viento. Se mecen un poco.
            float brisa = Mathf.Sin(t * 3.3f) * 0.05f + Mathf.Sin(t * 5.1f) * 0.03f * f;
            M("Left Shoulder Down-Up", 0.1f, k);
            M("Left Arm Down-Up", 0.25f + l * 0.25f + brisa, k);
            M("Left Arm Front-Back", 0.55f, k);
            M("Left Arm Twist In-Out", 0.1f, k);
            M("Left Forearm Stretch", 0.6f, k);
            M("Left Forearm Twist In-Out", 0f, k);
            M("Left Hand Down-Up", 0.1f, k);
            M("Right Shoulder Down-Up", 0.15f, k);
            M("Right Arm Down-Up", 0.42f - l * 0.25f - brisa, k);
            M("Right Arm Front-Back", -0.55f, k);
            M("Right Arm Twist In-Out", -0.1f, k);
            M("Right Forearm Stretch", 0.85f, k);
            M("Right Forearm Twist In-Out", 0f, k);
            M("Right Hand Down-Up", -0.15f, k);
        }
    }
}
