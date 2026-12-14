using UnityEngine;

namespace HuellasDeLuz.Reino
{
    /// <summary>
    /// Un perrito del Reino: comportamiento sencillo y animación procedural de sus piezas (patas, cabeza, orejas, cola).
    /// No hay física ni navegación: camina sobre el relieve determinista (MundoReino.Suelo) y solo elige destinos pisables
    /// y secos alrededor de su sitio. Estados: quieto, caminar, correr, jugar (con su compañero), descansar, olfatear y
    /// saludar a la protagonista. La perrita del reencuentro usa el mismo componente en modo «guion» (lo dirige el
    /// reencuentro: IrA, Postura, Cola).
    ///
    /// Jerarquía (ReinoPerros): Cuerpo / Cabeza / Oreja_I, Oreja_D · Cola · Pata_DI, Pata_DD, Pata_TI, Pata_TD.
    /// </summary>
    public class PerritoReino : MonoBehaviour
    {
        public enum Modo { Paseo, Juego, Siesta, Olfateo, Guion }
        public enum Postura { DePie, Sentada, Tumbada, Reverencia }

        [Header("Carácter")]
        public Modo modo = Modo.Paseo;
        public float tamano = 1f;
        public float radio = 10f;
        public Vector3 centro;
        public PerritoReino companero;
        [Range(0, 1)] public float curiosidad = 0.5f;
        public int semilla = 1;
        [Tooltip("Orejas caídas (doblan) o de punta (casi no se mueven).")]
        public bool orejasCaidas = true;
        [Tooltip("Respeta la altura que se le da (sobre una cama, una camilla) en vez de posarse en el suelo del Reino. Solo la usa la introducción.")]
        public bool alturaPropia;

        // Piezas.
        Transform cuerpo, cabeza, orejaI, orejaD, cola;
        readonly Transform[] patas = new Transform[4];
        Quaternion[] patasRot0 = new Quaternion[4];
        Quaternion cabezaRot0, colaRot0, orejaIRot0, orejaDRot0, cuerpoRot0;
        Vector3 cuerpoPos0;

        // Estado.
        enum Estado { Quieto, Caminar, Correr, Jugar, Descansar, Olfatear, Saludar }
        Estado estado = Estado.Quieto;
        float hasta, fasePaso, velocidad, colaFase, colaFuerza = 0.4f, bajada, cabezaBaja, giroCabeza, orejasVuelo;
        Vector3 destino, velPlano;
        Postura postura = Postura.DePie;
        float pesoPostura;
        System.Random azar;
        Transform protagonista;
        float ultimoSaludo = -99f;
        float ladoJuego = 1f;

        // Guion (perrita).
        Vector3? guionDestino;
        float guionVelocidad = 1.5f;
        Vector3? guionMirar;
        public float ColaGuion { get; set; } = -1f;
        public bool Llego { get; private set; }
        public Vector3 Velocidad => velPlano;

        float R() => (float)azar.NextDouble();

        void Awake()
        {
            azar = new System.Random(semilla * 7919 + 13);
            cuerpo = transform.Find("Cuerpo");
            if (cuerpo == null) { enabled = false; return; }
            cabeza = cuerpo.Find("Cabeza");
            orejaI = cabeza != null ? cabeza.Find("Oreja_I") : null;
            orejaD = cabeza != null ? cabeza.Find("Oreja_D") : null;
            cola = cuerpo.Find("Cola");
            string[] nombres = { "Pata_DI", "Pata_DD", "Pata_TI", "Pata_TD" };
            for (int i = 0; i < 4; i++) { patas[i] = cuerpo.Find(nombres[i]); if (patas[i] != null) patasRot0[i] = patas[i].localRotation; }
            cuerpoPos0 = cuerpo.localPosition;
            cuerpoRot0 = cuerpo.localRotation;
            if (cabeza != null) cabezaRot0 = cabeza.localRotation;
            if (cola != null) colaRot0 = cola.localRotation;
            if (orejaI != null) orejaIRot0 = orejaI.localRotation;
            if (orejaD != null) orejaDRot0 = orejaD.localRotation;
            if (centro == Vector3.zero) centro = transform.position;
            fasePaso = R() * 6.28f;
            colaFase = R() * 6.28f;
            hasta = Time.time + 1f + R() * 3f;
            if (modo == Modo.Siesta) { estado = Estado.Descansar; postura = Postura.Tumbada; pesoPostura = 1f; hasta = Time.time + 20f + R() * 40f; }
        }

        void Start()
        {
            var p = FindAnyObjectByType<HuellasDeLuz.Player.PlayerController>();
            if (p != null) protagonista = p.transform;
            Asentar(transform.position);
        }

        // ---------------------------------------------------------------- guion (perrita del reencuentro)

        public void IrA(Vector3 p, float vel) { modo = Modo.Guion; guionDestino = p; guionVelocidad = vel; Llego = false; }
        public void Detener() { guionDestino = null; Llego = true; }
        public void Mirar(Vector3? p) => guionMirar = p;
        public void FijarPostura(Postura p) { postura = p; }
        public void Colocar(Vector3 p, Quaternion giro) { transform.SetPositionAndRotation(p, giro); Asentar(p); velPlano = Vector3.zero; }

        // ---------------------------------------------------------------- decisiones

        bool Seco(Vector3 p)
        {
            if (MundoReino.Pisable(p.x, p.z) < 1.5f) return false;
            if (MundoReino.DistRio(p.x, p.z) < 5f) return false;
            if (MundoReino.D(p.x, p.z, MundoReino.Lago) < 12f) return false;
            if (MundoReino.D(p.x, p.z, MundoReino.PozaEste1) < 8f || MundoReino.D(p.x, p.z, MundoReino.PozaEste2) < 8f) return false;
            if (MundoReino.DistPolilinea(MundoReino.ArroyoOeste, p.x, p.z, out _) < 3.5f) return false;
            if (MundoReino.DistPolilinea(MundoReino.ArroyoCentral, p.x, p.z, out _) < 3.5f && Mathf.Abs(p.x - MundoReino.PuenteArroyo.x) > 4f) return false;
            return true;
        }

        Vector3 DestinoCerca(float r)
        {
            for (int i = 0; i < 12; i++)
            {
                float a = R() * Mathf.PI * 2f, d = Mathf.Sqrt(R()) * r;
                Vector3 p = centro + new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                if (Seco(p)) return MundoReino.Suelo(p.x, p.z);
            }
            return MundoReino.Suelo(centro.x, centro.z);
        }

        void Decidir()
        {
            postura = Postura.DePie;
            float t = R();
            switch (modo)
            {
                case Modo.Juego:
                    if (companero != null && t < 0.55f) { estado = Estado.Jugar; hasta = Time.time + 4f + R() * 5f; ladoJuego = R() < 0.5f ? -1f : 1f; return; }
                    if (t < 0.8f) { estado = Estado.Correr; destino = DestinoCerca(radio); hasta = Time.time + 8f; return; }
                    estado = Estado.Quieto; postura = R() < 0.5f ? Postura.Sentada : Postura.DePie; hasta = Time.time + 2f + R() * 3f; return;
                case Modo.Siesta:
                    if (t < 0.8f) { estado = Estado.Descansar; postura = Postura.Tumbada; hasta = Time.time + 15f + R() * 30f; return; }
                    estado = Estado.Caminar; destino = DestinoCerca(radio * 0.5f); hasta = Time.time + 12f; return;
                case Modo.Olfateo:
                    if (t < 0.6f) { estado = Estado.Olfatear; destino = DestinoCerca(radio); hasta = Time.time + 14f; return; }
                    if (t < 0.8f) { estado = Estado.Quieto; postura = Postura.Sentada; hasta = Time.time + 3f + R() * 4f; return; }
                    estado = Estado.Caminar; destino = DestinoCerca(radio); hasta = Time.time + 14f; return;
                default:
                    if (t < 0.45f) { estado = Estado.Caminar; destino = DestinoCerca(radio); hasta = Time.time + 16f; return; }
                    if (t < 0.6f) { estado = Estado.Olfatear; destino = DestinoCerca(radio * 0.5f); hasta = Time.time + 10f; return; }
                    if (t < 0.72f) { estado = Estado.Correr; destino = DestinoCerca(radio); hasta = Time.time + 8f; return; }
                    if (t < 0.85f) { estado = Estado.Descansar; postura = Postura.Tumbada; hasta = Time.time + 8f + R() * 10f; return; }
                    estado = Estado.Quieto; postura = R() < 0.5f ? Postura.Sentada : Postura.DePie; hasta = Time.time + 2f + R() * 4f; return;
            }
        }

        // ---------------------------------------------------------------- bucle

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;
            Vector3 pos = transform.position;
            Vector3 mirar = Vector3.zero;
            bool hayMirar = false;
            float velObjetivo = 0f;
            float colaObjetivo = 0.35f;
            cabezaBaja = Mathf.MoveTowards(cabezaBaja, 0f, dt * 2f);

            if (modo == Modo.Guion)
            {
                if (guionDestino.HasValue)
                {
                    Vector3 d = guionDestino.Value - pos; d.y = 0f;
                    if (d.magnitude < 0.25f) { Llego = true; guionDestino = null; }
                    else { velObjetivo = guionVelocidad; destino = guionDestino.Value; }
                }
                colaObjetivo = ColaGuion >= 0f ? ColaGuion : 0.6f;
                if (guionMirar.HasValue) { mirar = guionMirar.Value; hayMirar = true; }
            }
            else
            {
                // Saludo: cuando ella se acerca, la mira, mueve la cola y a veces se acerca un poco.
                float dProta = protagonista != null ? Vector3.Distance(protagonista.position, pos) : 999f;
                if (protagonista != null && dProta < 7f + 4f * curiosidad && estado != Estado.Saludar && Time.time - ultimoSaludo > 25f && estado != Estado.Jugar)
                {
                    estado = Estado.Saludar;
                    postura = Postura.DePie;
                    hasta = Time.time + 5f + R() * 3f;
                    ultimoSaludo = Time.time;
                    Vector3 hacia = protagonista.position - pos; hacia.y = 0f;
                    destino = R() < curiosidad ? MundoReino.Suelo(pos.x + hacia.x * 0.6f, pos.z + hacia.z * 0.6f) : pos;
                    if (!Seco(destino)) destino = pos;
                }
                if (Time.time > hasta) Decidir();

                switch (estado)
                {
                    case Estado.Caminar: velObjetivo = 1.1f; colaObjetivo = 0.45f; break;
                    case Estado.Olfatear: velObjetivo = 0.45f; cabezaBaja = 1f; colaObjetivo = 0.5f; break;
                    case Estado.Correr: velObjetivo = 4.2f; colaObjetivo = 0.9f; break;
                    case Estado.Descansar: velObjetivo = 0f; colaObjetivo = 0.12f; break;
                    case Estado.Quieto: velObjetivo = 0f; colaObjetivo = 0.35f; break;
                    case Estado.Saludar:
                        velObjetivo = Vector3.Distance(destino, pos) > 1.2f ? 1.3f : 0f;
                        colaObjetivo = 1.2f;
                        if (protagonista != null) { mirar = protagonista.position + Vector3.up * 1.2f; hayMirar = true; }
                        if (protagonista != null && Vector3.Distance(protagonista.position, pos) > 14f) hasta = 0f;
                        break;
                    case Estado.Jugar:
                        if (companero == null) { hasta = 0f; break; }
                        // Dan vueltas uno alrededor del otro y se paran a hacer la reverencia de juego.
                        Vector3 c = companero.transform.position;
                        float ang = Time.time * 1.6f * ladoJuego + semilla;
                        destino = c + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * 2.4f * tamano;
                        if (!Seco(destino)) destino = centro;
                        bool reverencia = Mathf.Sin(Time.time * 0.9f + semilla) > 0.75f;
                        postura = reverencia ? Postura.Reverencia : Postura.DePie;
                        velObjetivo = reverencia ? 0f : 3.4f;
                        colaObjetivo = 1.3f;
                        if (reverencia) { mirar = c + Vector3.up * 0.4f; hayMirar = true; }
                        break;
                }
                if (estado != Estado.Jugar && estado != Estado.Saludar && velObjetivo > 0f && Vector3.Distance(Plano(destino), Plano(pos)) < 0.6f)
                {
                    velObjetivo = 0f;
                    if (estado != Estado.Olfatear) hasta = Mathf.Min(hasta, Time.time + 0.5f);
                    else destino = DestinoCerca(radio * 0.4f);
                }
            }

            // Movimiento.
            Vector3 dir = destino - pos; dir.y = 0f;
            if (postura != Postura.DePie && modo != Modo.Guion) velObjetivo = 0f;
            Vector3 deseada = dir.sqrMagnitude > 0.01f ? dir.normalized * velObjetivo : Vector3.zero;
            velPlano = Vector3.MoveTowards(velPlano, deseada, dt * (velObjetivo > 2.5f ? 9f : 4f));
            Vector3 nueva = pos + velPlano * dt;
            if (modo != Modo.Guion && velPlano.sqrMagnitude > 0.001f && !Seco(nueva)) { velPlano = Vector3.zero; nueva = pos; hasta = Mathf.Min(hasta, Time.time + 0.2f); }
            Asentar(nueva);
            if (velPlano.sqrMagnitude > 0.02f)
            {
                Quaternion giro = Quaternion.LookRotation(new Vector3(velPlano.x, 0f, velPlano.z));
                transform.rotation = Quaternion.Slerp(transform.rotation, giro, 1f - Mathf.Exp(-dt * 6f));
            }
            else if (hayMirar)
            {
                Vector3 h = mirar - transform.position; h.y = 0f;
                if (h.sqrMagnitude > 0.2f && Vector3.Angle(transform.forward, h) > 50f)
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(h), 1f - Mathf.Exp(-dt * 2.5f));
            }

            colaFuerza = Mathf.MoveTowards(colaFuerza, colaObjetivo, dt * 1.5f);
            Animar(dt, hayMirar ? mirar : (Vector3?)null);
        }

        static Vector3 Plano(Vector3 v) => new Vector3(v.x, 0f, v.z);

        void Asentar(Vector3 p)
        {
            if (alturaPropia) { transform.position = p; return; }
            Vector3 s = MundoReino.Suelo(p.x, p.z);
            transform.position = new Vector3(p.x, s.y, p.z);
        }

        // ---------------------------------------------------------------- animación procedural

        void Animar(float dt, Vector3? mirar)
        {
            float v = velPlano.magnitude;
            float trote = Mathf.InverseLerp(1.8f, 3.6f, v);
            // Paso: frecuencia según la velocidad y el tamaño (los pequeños dan pasitos rápidos).
            fasePaso += dt * (v / Mathf.Max(0.2f, tamano * 0.55f)) * Mathf.PI;
            float mueve = Mathf.Clamp01(v / 0.6f);
            pesoPostura = Mathf.MoveTowards(pesoPostura, postura == Postura.DePie ? 0f : 1f, dt * 1.6f);

            for (int i = 0; i < 4; i++)
            {
                if (patas[i] == null) continue;
                // Caminar: diagonales juntas. Correr: galope (delanteras juntas, traseras juntas).
                bool delantera = i < 2;
                float desfase = Mathf.Lerp((i == 0 || i == 3) ? 0f : Mathf.PI, delantera ? 0f : Mathf.PI * 0.85f, trote) + (i % 2) * 0.25f * trote;
                float amp = Mathf.Lerp(28f, 48f, trote) * mueve;
                float giro = Mathf.Sin(fasePaso + desfase) * amp;
                float pliegue = 0f;
                switch (postura)
                {
                    case Postura.Sentada: pliegue = delantera ? 24f : -55f; break;
                    case Postura.Tumbada: pliegue = delantera ? -80f : -85f; break;
                    case Postura.Reverencia: pliegue = delantera ? -70f : 5f; break;
                }
                patas[i].localRotation = patasRot0[i] * Quaternion.Euler(giro * (1f - pesoPostura) + pliegue * pesoPostura, 0f, 0f);
            }

            // Cuerpo: rebote al andar, inclinado al sentarse, bajo al tumbarse, el pecho abajo en la reverencia.
            float respira = Mathf.Sin(Time.time * (estado == Estado.Descansar ? 1.4f : 2.6f) + semilla) * 0.012f * tamano;
            float rebote = Mathf.Abs(Mathf.Sin(fasePaso)) * 0.035f * tamano * mueve * (1f + trote);
            float bajar = 0f, cabeceo = 0f;
            switch (postura)
            {
                case Postura.Sentada: bajar = 0.12f; cabeceo = -24f; break;
                case Postura.Tumbada: bajar = 0.24f; cabeceo = 0f; break;
                case Postura.Reverencia: bajar = 0.08f; cabeceo = 16f; break;
            }
            bajada = Mathf.Lerp(bajada, bajar * pesoPostura, 1f - Mathf.Exp(-dt * 6f));
            cuerpo.localPosition = cuerpoPos0 + Vector3.up * (rebote + respira - bajada * tamano);
            float galope = Mathf.Sin(fasePaso * 1f) * 6f * trote * mueve;
            cuerpo.localRotation = cuerpoRot0 * Quaternion.Euler(cabeceo * pesoPostura + galope, 0f, 0f);

            // Cabeza: mira a quien saluda, baja al olfatear (con el hocico que va y viene), se apoya al dormir.
            if (cabeza != null)
            {
                float nod = cabezaBaja * (32f + 6f * Mathf.Sin(Time.time * 7f + semilla));
                if (postura == Postura.Tumbada) nod = Mathf.Lerp(nod, 22f, pesoPostura * (estado == Estado.Descansar ? 1f : 0.3f));
                float giroY = 0f;
                if (mirar.HasValue)
                {
                    Vector3 local = transform.InverseTransformPoint(mirar.Value);
                    giroY = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -60f, 60f);
                    nod += Mathf.Clamp(-Mathf.Atan2(local.y - 0.5f * tamano, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg, -30f, 30f);
                }
                else if (estado == Estado.Quieto || estado == Estado.Descansar)
                    giroY = Mathf.Sin(Time.time * 0.37f + semilla) * 28f;
                giroCabeza = Mathf.Lerp(giroCabeza, giroY, 1f - Mathf.Exp(-dt * 4f));
                float ladea = estado == Estado.Saludar ? Mathf.Sin(Time.time * 0.8f + semilla) * 12f : 0f;
                cabeza.localRotation = cabezaRot0 * Quaternion.Euler(nod - (cabeceo * pesoPostura) * 0.6f, giroCabeza, ladea);
            }

            // Cola: el ánimo se ve en la cola.
            if (cola != null)
            {
                colaFase += dt * Mathf.Lerp(5f, 17f, Mathf.Clamp01(colaFuerza));
                float meneo = Mathf.Sin(colaFase) * Mathf.Lerp(10f, 42f, Mathf.Clamp01(colaFuerza));
                float alta = Mathf.Lerp(-30f, 18f, Mathf.Clamp01(colaFuerza));
                cola.localRotation = colaRot0 * Quaternion.Euler(-alta, meneo, 0f);
            }

            // Orejas: las caídas se balancean con el paso y vuelan un poco al correr.
            orejasVuelo = Mathf.Lerp(orejasVuelo, trote * mueve, 1f - Mathf.Exp(-dt * 5f));
            float rebOreja = Mathf.Sin(fasePaso * 2f) * 9f * mueve + Mathf.Sin(Time.time * 1.7f + semilla) * 2f;
            float fuerza = orejasCaidas ? 1f : 0.25f;
            if (orejaI != null) orejaI.localRotation = orejaIRot0 * Quaternion.Euler((rebOreja - 35f * orejasVuelo) * fuerza, 0f, 0f);
            if (orejaD != null) orejaD.localRotation = orejaDRot0 * Quaternion.Euler((rebOreja - 35f * orejasVuelo) * fuerza, 0f, 0f);
        }
    }
}
