using HuellasDeLuz.Audio;
using HuellasDeLuz.Player;
using UnityEngine;

namespace HuellasDeLuz.Bahia
{
    /// <summary>
    /// Animación por código sobre el esqueleto de la protagonista: caminar, correr, saltar y respirar.
    /// Provisional hasta tener clips de animación. Se aplica después del Animator, hueso por hueso.
    /// </summary>
    public class AnimacionProtagonista : MonoBehaviour
    {
        /// <summary>Posturas que no salen de andar: se mezclan poco a poco con la animación normal.</summary>
        public enum Postura { Normal, Banco, Suelo, Deslizar }

        [SerializeField] PlayerController control = null;
        [SerializeField] Transform muslo_I = null, muslo_D = null, rodilla_I = null, rodilla_D = null, brazo_I = null, brazo_D = null, codo_I = null, codo_D = null, pecho = null, cabeza = null, cadera = null;
        [SerializeField] float zancada = 1.5f;

        Quaternion mI, mD, rI, rD, bI, bD, cI, cD, p0, c0;
        Vector3 cadera0, modelo0;
        float fase, mezcla, ultimoPaso;
        Transform modelo;
        Postura postura, anterior;
        float peso;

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

        void Awake()
        {
            mI = muslo_I.localRotation; mD = muslo_D.localRotation; rI = rodilla_I.localRotation; rD = rodilla_D.localRotation;
            bI = brazo_I.localRotation; bD = brazo_D.localRotation; cI = codo_I.localRotation; cD = codo_D.localRotation;
            p0 = pecho.localRotation; c0 = cabeza.localRotation; cadera0 = cadera.localPosition;
            modelo = transform.Find("Modelo");
            if (modelo != null)
                modelo0 = modelo.localPosition;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            float v = control.HorizontalSpeed;
            bool suelo = control.IsGrounded;
            float carrera = Mathf.Clamp01((v - control.WalkSpeed) / (control.RunSpeed - control.WalkSpeed));
            mezcla = Mathf.MoveTowards(mezcla, suelo ? Mathf.Clamp01(v / 1.4f) : 0f, dt * 7f);
            fase += v / zancada * Mathf.PI * dt;
            float s = Mathf.Sin(fase), c = Mathf.Cos(fase);
            float pierna = s * (30f + 14f * carrera) * mezcla;
            float aire = suelo ? 0f : 1f;
            float vy = Mathf.Clamp(control.VerticalVelocity / 8f, -1f, 1f);

            muslo_I.localRotation = mI * Quaternion.Euler(-pierna - aire * (vy > 0f ? 40f : 16f), 0f, 0f);
            muslo_D.localRotation = mD * Quaternion.Euler(pierna + aire * (vy > 0f ? 14f : 8f), 0f, 0f);
            rodilla_I.localRotation = rI * Quaternion.Euler(Mathf.Max(0f, -c) * 46f * mezcla + aire * 46f, 0f, 0f);
            rodilla_D.localRotation = rD * Quaternion.Euler(Mathf.Max(0f, c) * 46f * mezcla + aire * 22f, 0f, 0f);

            // Brazos bajados: la pose de modelado los tiene abiertos en T.
            float brazo = s * (22f + 16f * carrera) * mezcla;
            brazo_I.localRotation = bI * Quaternion.Euler(brazo - aire * 18f, 0f, -68f + aire * 34f);
            brazo_D.localRotation = bD * Quaternion.Euler(-brazo - aire * 18f, 0f, 68f - aire * 34f);
            codo_I.localRotation = cI * Quaternion.Euler(-(12f + 20f * carrera) * mezcla, 0f, 0f);
            codo_D.localRotation = cD * Quaternion.Euler(-(12f + 20f * carrera) * mezcla, 0f, 0f);

            float respira = Mathf.Sin(Time.time * 1.5f) * 0.9f;
            pecho.localRotation = p0 * Quaternion.Euler(carrera * 8f * mezcla + respira, s * 5f * mezcla, 0f);
            cabeza.localRotation = c0 * Quaternion.Euler(-carrera * 4f * mezcla, 0f, 0f);
            cadera.localPosition = cadera0 + Vector3.up * (Mathf.Abs(c) * 0.035f * mezcla);

            AplicarPostura(dt);

            if (suelo && v > 1f && Mathf.Abs(s) > 0.94f && Time.time - ultimoPaso > 0.24f && peso < 0.1f)
            {
                ultimoPaso = Time.time;
                AudioDirector.Sfx(Random.value < 0.5f ? "paso_a" : "paso_b", 0.3f + carrera * 0.2f);
            }
        }

        void AplicarPostura(float dt)
        {
            peso = Mathf.MoveTowards(peso, postura == Postura.Normal ? 0f : 1f, dt / 0.7f);
            if (peso <= 0f)
            {
                if (modelo != null)
                    modelo.localPosition = modelo0;
                return;
            }
            Postura p = postura == Postura.Normal ? anterior : postura;
            if (postura != Postura.Normal)
                anterior = postura;
            float k = Mathf.SmoothStep(0f, 1f, peso);
            float respira = Mathf.Sin(Time.time * 1.2f);
            float t = Time.time;

            // Ángulos de cada postura: muslos (negativo adelante), rodillas, brazos (x adelante negativo, z bajada), codos, pecho, cabeza.
            float muslo, rodilla, brazoX, brazoZ, codo, torso, cab, bajar, adelante, abrir = 0f, giroPecho = 0f;
            switch (p)
            {
                case Postura.Banco:
                    // Sentada en el borde del banco, las manos en las rodillas, mirando a lo lejos.
                    muslo = -86f; rodilla = 88f; brazoX = -38f; brazoZ = 66f; codo = -46f;
                    torso = 6f + respira * 1.2f; cab = -8f + Mathf.Sin(t * 0.21f) * 3f; bajar = 0.47f; adelante = 0.12f;
                    break;
                case Postura.Suelo:
                    // En el suelo, las rodillas recogidas y los brazos alrededor.
                    muslo = -62f; rodilla = 118f; brazoX = -62f; brazoZ = 54f; codo = -78f;
                    torso = 14f + respira * 1.2f; cab = -12f + Mathf.Sin(t * 0.21f) * 3f; bajar = 0.82f; adelante = 0.05f;
                    break;
                default:
                    // Deslizándose: agachada, una pierna adelantada, los brazos abiertos al viento.
                    float l = Inclinacion;
                    muslo = -34f; rodilla = 52f; brazoX = -8f + Mathf.Sin(t * 3.1f) * 3f; brazoZ = 14f; codo = -10f;
                    torso = 18f + Mathf.Sin(t * 2.3f) * 1.5f; cab = -10f; bajar = 0.2f; adelante = 0f;
                    abrir = l; giroPecho = -l * 12f;
                    break;
            }
            Quaternion Mezcla(Quaternion actual, Quaternion meta) => Quaternion.Slerp(actual, meta, k);
            bool desliza = p == Postura.Deslizar;
            muslo_I.localRotation = Mezcla(muslo_I.localRotation, mI * Quaternion.Euler(muslo - (desliza ? 14f : 0f), 0f, desliza ? -8f : 0f));
            muslo_D.localRotation = Mezcla(muslo_D.localRotation, mD * Quaternion.Euler(muslo + (desliza ? 22f : 0f), 0f, desliza ? 8f : 0f));
            rodilla_I.localRotation = Mezcla(rodilla_I.localRotation, rI * Quaternion.Euler(rodilla, 0f, 0f));
            rodilla_D.localRotation = Mezcla(rodilla_D.localRotation, rD * Quaternion.Euler(rodilla + (desliza ? 12f : 0f), 0f, 0f));
            brazo_I.localRotation = Mezcla(brazo_I.localRotation, bI * Quaternion.Euler(brazoX, 0f, -brazoZ - (desliza ? (8f + abrir * 18f) : 0f)));
            brazo_D.localRotation = Mezcla(brazo_D.localRotation, bD * Quaternion.Euler(brazoX, 0f, brazoZ + (desliza ? (8f - abrir * 18f) : 0f)));
            codo_I.localRotation = Mezcla(codo_I.localRotation, cI * Quaternion.Euler(codo, 0f, 0f));
            codo_D.localRotation = Mezcla(codo_D.localRotation, cD * Quaternion.Euler(codo, 0f, 0f));
            pecho.localRotation = Mezcla(pecho.localRotation, p0 * Quaternion.Euler(torso, giroPecho, -abrir * 10f));
            cabeza.localRotation = Mezcla(cabeza.localRotation, c0 * Quaternion.Euler(cab, -giroPecho * 0.5f, abrir * 6f));
            cadera.localPosition = Vector3.Lerp(cadera.localPosition, cadera0, k);
            if (modelo != null)
                modelo.localPosition = modelo0 + (Vector3.down * bajar + Vector3.forward * adelante) * k;
        }
    }
}