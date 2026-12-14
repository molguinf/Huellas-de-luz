using UnityEngine;
using UnityEngine.Rendering;

namespace HuellasDeLuz.Rescoldo
{
    /// <summary>
    /// Animación propia de Amparo (A0). No usa Animator ni toca las animaciones de la protagonista.
    /// - Barrer: la escoba describe un arco a ras de suelo delante de ella; las dos manos van sujetas al palo por
    ///   cinemática inversa de dos segmentos, así que la escoba y las manos se mueven juntas. El torso se inclina y gira
    ///   con cada pasada, la cabeza sigue las ramas. Avanza despacio por la senda y da la vuelta al final del tramo:
    ///   alguien que lleva muchísimo tiempo haciendo lo mismo.
    /// - Atender: apoya la escoba a su lado, con las dos manos en lo alto del palo, y se vuelve hacia quien le habla.
    /// - Gestos breves: asentir, mirar hacia un punto (la senda, una costra que cede), bajar la vista a la escoba.
    /// Cada pasada hacia fuera levanta un poco de ceniza y suena la escoba sobre la piedra.
    /// </summary>
    public class AmparoAnimacion : MonoBehaviour
    {
        public enum Modo { Barrer, Atender }

        [SerializeField] float periodo = 2.4f;
        [SerializeField] float amplitud = 0.34f;
        [SerializeField] float velocidadPaso = 0.11f;
        [SerializeField] Material materialCeniza = null;

        Transform cuerpo, torso, cuello, escoba, brazoI, antebrazoI, brazoD, antebrazoD;
        ParticleSystem polvo;
        AudioSource fuente;
        static AudioClip[] escobazos;

        public Modo ModoActual { get; private set; } = Modo.Barrer;
        public int Pasadas { get; private set; }
        /// <summary>Tramo de senda que barre (distancias desde el Ojo). Lo fija AmparoRescoldo.</summary>
        public float DesdeSenda { get; set; } = SendaRescoldo.DistanciaAmparo - 3f;
        public float HastaSenda { get; set; } = SendaRescoldo.DistanciaAmparo + 3f;
        public float LateralSenda { get; set; } = 1.3f;
        public bool Detenida { get; set; }

        float fase, mezcla, dSenda = -1f, sentido = 1f, girando, asentir = -1f, haciaAbajo;
        float mirarHasta;
        Vector3 mirarPunto;
        Vector3 atenderA;
        bool atenderValido;
        float yawActual;
        float ultimoSeno;

        void Awake()
        {
            cuerpo = transform.Find("Cuerpo");
            torso = cuerpo != null ? cuerpo.Find("Torso") : null;
            cuello = torso != null ? torso.Find("Cuello") : null;
            escoba = transform.Find("Escoba");
            brazoI = transform.Find("Brazo_Izquierdo"); antebrazoI = transform.Find("Antebrazo_Izquierdo");
            brazoD = transform.Find("Brazo_Derecho"); antebrazoD = transform.Find("Antebrazo_Derecho");
            yawActual = transform.eulerAngles.y;
            CrearPolvo();
            fuente = gameObject.AddComponent<AudioSource>();
            fuente.playOnAwake = false; fuente.spatialBlend = 1f; fuente.rolloffMode = AudioRolloffMode.Linear;
            fuente.minDistance = 3f; fuente.maxDistance = 48f; fuente.volume = 0.55f; fuente.dopplerLevel = 0f;
            escobazos ??= new[] { Escobazo(3), Escobazo(5), Escobazo(8) };
        }

        public bool Completa => cuerpo != null && torso != null && cuello != null && escoba != null && brazoI != null && antebrazoI != null && brazoD != null && antebrazoD != null;

        // ------------------------------------------------------------ órdenes

        public void Atender(Vector3 punto) { ModoActual = Modo.Atender; atenderA = punto; atenderValido = true; }
        public void Barrer() { ModoActual = Modo.Barrer; atenderValido = false; }
        public void Asentir() => asentir = 0f;
        public void Mirar(Vector3 punto, float segundos) { mirarPunto = punto; mirarHasta = Time.time + segundos; }
        public void BajarLaVista(float segundos) => haciaAbajo = Time.time + segundos;

        // ------------------------------------------------------------ ciclo

        void Update()
        {
            if (!Completa) return;
            float dt = Time.deltaTime;
            mezcla = Mathf.MoveTowards(mezcla, ModoActual == Modo.Atender ? 1f : 0f, dt / 0.6f);
            float m = Mathf.SmoothStep(0f, 1f, mezcla);

            // Desplazamiento lento por su tramo de senda mientras barre; media vuelta al llegar al extremo.
            if (dSenda < 0f) dSenda = Mathf.Clamp(SendaRescoldo.Proyectar(transform.position, out _), DesdeSenda, HastaSenda);
            float yawObjetivo = yawActual;
            if (ModoActual == Modo.Barrer && !Detenida && mezcla < 0.05f)
            {
                if (girando > 0f) girando -= dt;
                else
                {
                    dSenda += sentido * velocidadPaso * dt;
                    if (dSenda > HastaSenda || dSenda < DesdeSenda) { sentido = -sentido; girando = 1.6f; dSenda = Mathf.Clamp(dSenda, DesdeSenda, HastaSenda); }
                }
                Vector3 p = SendaRescoldo.PuntoApoyado(dSenda, transform, LateralSenda);
                transform.position = Vector3.Lerp(transform.position, p, dt * 3f);
                Vector3 dir = SendaRescoldo.Direccion(dSenda) * sentido;
                yawObjetivo = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            }
            else if (atenderValido)
            {
                Vector3 hacia = atenderA - transform.position; hacia.y = 0f;
                if (hacia.sqrMagnitude > 0.04f) yawObjetivo = Mathf.Atan2(hacia.x, hacia.z) * Mathf.Rad2Deg;
            }
            yawActual = Mathf.MoveTowardsAngle(yawActual, yawObjetivo, dt * 110f);
            transform.rotation = Quaternion.Euler(0f, yawActual, 0f);

            // Fase de la pasada: se detiene suavemente al atender.
            fase += dt / periodo * (1f - m) * (girando > 0f ? 0.4f : 1f);
            float s = Mathf.Sin(fase * Mathf.PI * 2f);
            float c = Mathf.Cos(fase * Mathf.PI * 2f);
            bool haciaFuera = c > 0f; // la mitad de la pasada que arrastra ceniza
            float respira = Mathf.Sin(Time.time * 1.7f);

            // Escoba: punta (ramas) y lo alto del palo, en el espacio local de Amparo.
            Vector3 puntaBarre = new Vector3(amplitud * s, haciaFuera ? 0.005f : 0.06f * c * c + 0.02f, 0.6f + 0.05f * c);
            Vector3 altoBarre = new Vector3(0.1f + 0.07f * s, 1.02f, 0.08f);
            Vector3 puntaApoyo = new Vector3(0.3f, 0.0f, 0.2f);
            Vector3 altoApoyo = new Vector3(0.24f, 1.3f, 0.22f);
            Vector3 punta = Vector3.Lerp(puntaBarre, puntaApoyo, m);
            Vector3 alto = Vector3.Lerp(altoBarre, altoApoyo, m);
            Vector3 eje = (alto - punta).normalized;
            Vector3 puntaMundo = transform.TransformPoint(punta);
            Vector3 ejeMundo = transform.TransformDirection(eje);
            escoba.SetPositionAndRotation(puntaMundo, Quaternion.FromToRotation(Vector3.up, ejeMundo) * Quaternion.Euler(0f, yawActual, 0f));

            // Cuerpo y torso: se inclina hacia la escoba y gira con ella; al atender, se yergue un poco.
            float inclinacion = Mathf.Lerp(16f + 3f * c, 7f, m) + 1.2f * respira;
            float giro = Mathf.Lerp(12f * s, 0f, m);
            cuerpo.localPosition = new Vector3(0f, -0.012f * Mathf.Abs(s) * (1f - m), 0f);
            cuerpo.localRotation = Quaternion.Euler(0f, giro * 0.35f, 0f);
            torso.localRotation = Quaternion.Euler(inclinacion, giro * 0.65f, -2f * s * (1f - m));

            // Cabeza: sigue las ramas al barrer; al atender, mira a quien habla. Los gestos se suman encima.
            Vector3 mirar = Time.time < mirarHasta ? mirarPunto
                : ModoActual == Modo.Atender && atenderValido ? atenderA + Vector3.up * 1.4f
                : puntaMundo;
            if (Time.time < haciaAbajo) mirar = puntaMundo;
            Vector3 local = torso.InverseTransformPoint(mirar) - cuello.localPosition;
            float yawCabeza = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -65f, 65f);
            float pitchCabeza = Mathf.Clamp(-Mathf.Atan2(local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -25f, 50f);
            if (asentir >= 0f)
            {
                asentir += dt;
                pitchCabeza += Mathf.Sin(Mathf.Clamp01(asentir / 0.7f) * Mathf.PI * 2f) * 12f;
                if (asentir > 0.7f) asentir = -1f;
            }
            Quaternion objetivoCabeza = Quaternion.Euler(pitchCabeza, yawCabeza, 3f * m);
            cuello.localRotation = Quaternion.Slerp(cuello.localRotation, objetivoCabeza, dt * 5f);

            // Manos sobre el palo: la derecha abajo, la izquierda arriba (al atender, las dos juntas en lo alto).
            float largo = ModeloAmparo.LargoEscoba;
            Vector3 agarreD = puntaMundo + ejeMundo * (largo * Mathf.Lerp(0.66f, 0.80f, m));
            Vector3 agarreI = puntaMundo + ejeMundo * (largo * Mathf.Lerp(0.88f, 0.86f, m));
            Vector3 lado = transform.right, atras = -transform.forward;
            Brazo(torso.TransformPoint(ModeloAmparo.HombroDerecho), agarreD, brazoD, antebrazoD, transform.position + lado * 0.6f + atras * 0.3f + Vector3.up * 0.5f);
            Brazo(torso.TransformPoint(ModeloAmparo.HombroIzquierdo), agarreI, brazoI, antebrazoI, transform.position - lado * 0.6f + atras * 0.3f + Vector3.up * 0.5f);

            // Ceniza y sonido: al empezar cada pasada que arrastra.
            if (m < 0.2f && girando <= 0f && ultimoSeno <= 0f && c > 0f)
            {
                Pasadas++;
                fuente.pitch = Random.Range(0.92f, 1.08f);
                fuente.PlayOneShot(escobazos[Pasadas % escobazos.Length], Random.Range(0.75f, 1f));
            }
            if (m < 0.2f && haciaFuera && polvo != null && Random.value < dt * 26f)
            {
                var e = new ParticleSystem.EmitParams
                {
                    position = puntaMundo + Vector3.up * 0.04f,
                    velocity = transform.TransformDirection(new Vector3(Mathf.Sign(s) * 0.5f, 0.25f, 0.15f)) + Random.insideUnitSphere * 0.12f
                };
                polvo.Emit(e, 1);
            }
            ultimoSeno = c;
        }

        /// <summary>Dos segmentos de hombro a mano; el codo se dobla hacia <paramref name="polo"/>.</summary>
        static void Brazo(Vector3 hombro, Vector3 mano, Transform superior, Transform inferior, Vector3 polo)
        {
            float a = ModeloAmparo.LargoBrazo, b = ModeloAmparo.LargoAntebrazo;
            Vector3 hacia = mano - hombro;
            float d = Mathf.Clamp(hacia.magnitude, 0.05f, a + b - 0.002f);
            Vector3 dir = hacia.normalized;
            float cosA = Mathf.Clamp((a * a + d * d - b * b) / (2f * a * d), -1f, 1f);
            Vector3 perp = Vector3.ProjectOnPlane(polo - hombro, dir);
            if (perp.sqrMagnitude < 1e-6f) perp = Vector3.ProjectOnPlane(Vector3.down, dir);
            perp.Normalize();
            Vector3 codo = hombro + dir * (a * cosA) + perp * (a * Mathf.Sqrt(1f - cosA * cosA));
            Vector3 alcanzado = codo + (mano - codo).normalized * b;
            superior.SetPositionAndRotation(hombro, Quaternion.LookRotation(codo - hombro, -perp));
            inferior.SetPositionAndRotation(codo, Quaternion.LookRotation(alcanzado - codo, -perp));
        }

        void CrearPolvo()
        {
            var go = new GameObject("Polvo_Escoba");
            go.transform.SetParent(transform, false);
            polvo = go.AddComponent<ParticleSystem>();
            polvo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = polvo.main;
            main.loop = false; main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.8f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.16f);
            main.startColor = new Color(0.84f, 0.80f, 0.80f, 0.55f);
            main.gravityModifier = -0.02f;
            main.maxParticles = 120;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emision = polvo.emission; emision.enabled = false;
            var forma = polvo.shape; forma.enabled = false;
            var color = polvo.colorOverLifetime; color.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
            color.color = g;
            var tam = polvo.sizeOverLifetime; tam.enabled = true; tam.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.8f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = materialCeniza;
            r.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Roce de ramas sobre piedra: ruido filtrado con un ataque suave y granos de ceniza.</summary>
        static AudioClip Escobazo(int semilla)
        {
            const int n = 22050;
            var m = new float[n];
            var rnd = new System.Random(semilla);
            float bajo = 0f, alto = 0f;
            for (int i = 0; i < n; i++)
            {
                float r = (float)rnd.NextDouble() * 2f - 1f;
                bajo = bajo * 0.82f + r * 0.18f;
                alto = r - bajo;
                float t = i / (float)n;
                float env = Mathf.Sin(Mathf.Clamp01(t * 1.25f) * Mathf.PI) * (0.85f + 0.15f * Mathf.Sin(t * 70f));
                float grano = rnd.NextDouble() < 0.004 ? ((float)rnd.NextDouble() - 0.5f) * 0.6f : 0f;
                m[i] = (alto * 0.32f + bajo * 0.5f) * env * 0.6f + grano * env;
            }
            var clip = AudioClip.Create("Rescoldo_Escoba_" + semilla, n, 1, 44100, false);
            clip.SetData(m, 0);
            return clip;
        }
    }
}
