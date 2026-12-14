using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    public sealed class FuellesA3 : MonoBehaviour
    {
        internal const string DamianVisto = "rescoldo.a3.damian";
        const string Pulsos = "rescoldo.a3.pulsos";
        internal const float Ventana = .6f;
        internal static readonly float[] Periodos = { 3f, 4f, 6f };
        static readonly Vector3 O = PasoRescoldo.Taller;
        static readonly string[] Nombres = { "corto", "medio", "largo" };
        readonly Motor[] motores = new Motor[3];
        readonly int[] cuentas = new int[3];
        readonly float[] inicio = new float[3];
        readonly bool[] sono = new bool[3];
        readonly bool[] intento = new bool[3];
        PasoRescoldo paso;
        Transform damian, manta;
        AudioSource fuente;
        AudioClip golpe, aire, fallo;
        Material cuero, luzTenue, tela;
        GameObject ductos;
        int pista, etapaPista = -1;
        float proximaAyuda;
        bool preparando;

        sealed class Motor
        {
            public Vector3 Mando;
            public Transform Cuero, Palanca;
            public Renderer Fumarola;
            public Light Pulso;
            public Renderer[] Marcas = new Renderer[4];
            public AudioSource Sonido;
            public ParticleSystem Ceniza;
        }

        ProgresoRescoldo Estado => paso.Estado;
        RescoldoSesion Sesion => paso.Sesion;
        bool Conocio => Estado.Tiene(DamianVisto);
        bool Resuelto => Estado.Tiene(PasoRescoldo.A3);
        bool Afinados => cuentas[0] == 4 && cuentas[1] == 4 && cuentas[2] == 4;
        Vector3 pDamian => O + new Vector3(3, 0, 2);
        public Vector3 Salida => O + new Vector3(15, 0, 5);

        public void Conectar(PasoRescoldo enlace)
        {
            paso = enlace;
            cuero = paso.MaterialNuevo("Cuero de los fuelles", new Color(.24f,.105f,.079f), .15f);
            luzTenue = paso.MaterialNuevo("Fumarola en reposo", new Color(.23f,.11f,.07f), .35f,
                new Color(.09f,.024f,.008f));
            tela = paso.MaterialNuevo("Tela de los Fuelles", new Color(.31f,.12f,.17f), .15f);
            golpe = paso.Tono("Golpe de la caldera", 62f, .55f, .35f);
            aire = paso.Tono("Ducto de los Fuelles", 89f, 3.5f, .84f);
            fallo = paso.Tono("Ceniza en la válvula", 43f, .55f, 1.05f);
            fuente = gameObject.AddComponent<AudioSource>();
            paso.Plataforma(transform, "Terraza de las fumarolas", O + new Vector3(8,0,3), new Vector2(26,18));
            damian = paso.Figura(transform, "Damián", pDamian, new Color(.25f,.2f,.14f), false);
            damian.localScale = new Vector3(1.19f,1.1f,1.17f);
            for (int signo = -1; signo <= 1; signo += 2)
                paso.Pieza(damian, "Guante de Damián", pDamian + new Vector3(signo * .26f,.87f,.11f),
                    new Vector3(.18f,.21f,.19f), cuero, false, PrimitiveType.Sphere);
            paso.Accion(transform, pDamian + Vector3.back * .65f, () => "Hablar con Damián", Hablar, () => !Resuelto);
            for (int i = 0; i < 3; i++) CrearFuelle(i);
            ductos = new GameObject("Viento hacia la Fragua");
            ductos.transform.SetParent(transform, false);
            for (int i = 0; i < 7; i++)
            {
                Vector3 a = Vector3.Lerp(O + new Vector3(15,4,1), RescoldoMapa.Fragua_Norte, i / 7f);
                Vector3 b = Vector3.Lerp(O + new Vector3(15,4,1), RescoldoMapa.Fragua_Norte, (i + 1) / 7f);
                paso.Linea(ductos.transform, a, b, luzTenue, .4f);
            }
            ductos.SetActive(false);
            manta = paso.Pieza(transform, "Bandera del aire", O + new Vector3(8,2.25f,7f), new Vector3(1.82f,.55f,.085f), tela);
            paso.Linea(transform, manta.position - Vector3.right * .9f - Vector3.up * 2.25f,
                manta.position - Vector3.right * .9f + Vector3.up * .38f, paso.Hierro,.095f);
            paso.Accion(transform, Salida, () => "Bajar por el tobogán de los Fuelles",
                paso.BajarAlPie, () => Resuelto);
        }

        void CrearFuelle(int i)
        {
            var motor = new Motor { Mando = O + new Vector3(5f + i * 5.5f, 0, -2f) };
            motores[i] = motor;
            inicio[i] = Time.time + i * .37f;
            Vector3 p = motor.Mando;
            paso.Pieza(transform, "Base de bronce", p + new Vector3(0,.32f,2.7f),
                new Vector3(3.5f,.64f,3.8f), paso.Hierro);
            motor.Cuero = paso.Pieza(transform, "Pulmón de cuero", p + new Vector3(0,.77f,2.55f),
                new Vector3(3.22f,.78f,3.47f), cuero, false, PrimitiveType.Sphere);
            motor.Palanca = paso.Pieza(transform, "Palanca del fuelle", p + new Vector3(0,.41f,.45f),
                new Vector3(.18f,.22f,1.16f), paso.Hierro);
            motor.Fumarola = paso.Pieza(transform, "Boca de la fumarola", p + new Vector3(0,1.7f,3.3f),
                new Vector3(.67f,.49f,.64f), luzTenue, false, PrimitiveType.Sphere).GetComponent<Renderer>();
            motor.Pulso = motor.Fumarola.gameObject.AddComponent<Light>();
            motor.Pulso.color = new Color(1f,.43f,.12f);
            motor.Pulso.range = 5.5f;
            motor.Pulso.intensity = 0;
            motor.Sonido = motor.Fumarola.gameObject.AddComponent<AudioSource>();
            motor.Sonido.spatialBlend = .85f;
            motor.Sonido.minDistance = 2f;
            motor.Sonido.maxDistance = 16f;
            for (int j = 0; j < 4; j++)
                motor.Marcas[j] = paso.Pieza(transform, "Marca del pulso", p + new Vector3((j-1.5f)*.22f,.64f,1f),
                    new Vector3(.14f,.06f,.13f), paso.Hierro).GetComponent<Renderer>();
            var polvo = new GameObject("Tos de ceniza");
            polvo.transform.SetParent(transform);
            polvo.transform.position = p + new Vector3(0,1.45f,2.5f);
            motor.Ceniza = polvo.AddComponent<ParticleSystem>();
            motor.Ceniza.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = motor.Ceniza.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = .65f;
            main.startSize = .19f;
            main.startSpeed = 1.35f;
            main.startColor = new Color(.27f,.25f,.25f,.55f);
            var emision = motor.Ceniza.emission;
            emision.enabled = false;
            var render = polvo.GetComponent<ParticleSystemRenderer>();
            render.renderMode = ParticleSystemRenderMode.Mesh;
            render.mesh = motor.Cuero.GetComponent<MeshFilter>().sharedMesh;
            render.sharedMaterial = cuero;
            paso.Accion(transform, p, () => $"Pisar el fuelle {Nombres[i]} · {cuentas[i]}/4", () => Pulsar(i),
                () => Conocio && !Resuelto && cuentas[i] < 4);
        }

        public static bool Lleno(float fase, float periodo) => fase >= periodo - Ventana && fase < periodo;
        public static int Siguiente(int cuenta, bool acierto) => Mathf.Clamp(cuenta + (acierto ? 1 : -1), 0, 4);
        float Fase(int i) => Mathf.Repeat(Time.time - inicio[i], Periodos[i]);

        void Pulsar(int i)
        {
            if (Resuelto || cuentas[i] == 4) return;
            bool acierto = Lleno(Fase(i), Periodos[i]) && !intento[i];
            intento[i] = true;
            if (!acierto)
            {
                motores[i].Ceniza.Emit(15);
                motores[i].Sonido.PlayOneShot(fallo, .75f);
            }
            else motores[i].Sonido.PlayOneShot(golpe, .8f);
            cuentas[i] = Siguiente(cuentas[i], acierto);
            int total = cuentas[0] + cuentas[1] * 5 + cuentas[2] * 25;
            Estado.PonerValor(Pulsos, total);
            Sesion.Hud.Avisar(acierto ? (cuentas[i] == 4 ? "El fuelle mantiene la respiración." : $"Al compás · {cuentas[i]}/4") :
                $"El fuelle tosió ceniza · {cuentas[i]}/4. Espera a que la fumarola se llene de luz.");
        }

        void Hablar()
        {
            if (Afinados)
            {
                Sesion.Hud.AbrirConversacion(new[]
                {
                    new LineaRescoldo("Damián", "Otra vez tira el aire. Yo le grité a Lía que subiera. Después oí romperse el escalón."),
                    new LineaRescoldo("Damián", "Se lo conté a mi manera todo este tiempo. Voy al Pie. Se baja por el tobogán.")
                }, () => Estado.Activar(PasoRescoldo.A3));
            }
            else
            {
                Sesion.Hud.AbrirDialogo("Damián", Conocio ? new[] { "Mira el brillo. Pisa una vez por aliento. Si se te va el compás, vuelve a escuchar." }
                    : new[] { "¿Para qué? ¿Para que el santo del martillo vuelva a fallar?", "Ya. Mira las fumarolas. Cuando la boca se llene de luz, pisa. Una vez por respiración. Yo te marco el golpe." },
                    () => Estado.Activar(DamianVisto));
            }
        }

        public void Restaurar()
        {
            int total = Mathf.Clamp(Estado.Valor(Pulsos), 0, 124);
            for (int i = 0; i < 3; i++)
            {
                cuentas[i] = Resuelto ? 4 : total % 5;
                total /= 5;
                for (int j = 0; j < 4; j++)
                    motores[i].Marcas[j].sharedMaterial = j < cuentas[i] ? paso.Brasa : paso.Hierro;
            }
            if (Resuelto && !ductos.activeSelf)
            {
                fuente.clip = aire;
                fuente.loop = true;
                fuente.spatialBlend = .8f;
                fuente.maxDistance = 30f;
                fuente.volume = .16f;
                fuente.Play();
            }
            ductos.SetActive(Resuelto);
            if (Resuelto)
            {
                Vector3 p = PasoRescoldo.PieEscala + new Vector3(-2.25f,0,1.4f);
                damian.position = SendaRescoldo.Suelo(p, Sesion.Protagonista.transform, out Vector3 suelo) ? suelo : p;
            }
        }

        public Vector3 Destino()
        {
            if (!Conocio || Afinados) return pDamian + Vector3.back * .65f;
            for (int i = 0; i < 3; i++) if (cuentas[i] < 4) return motores[i].Mando;
            return Salida;
        }

        public string Objetivo()
        {
            if (!Conocio) return "Habla con Damián junto a las fumarolas.";
            if (Afinados) return "Los tres fuelles respiran. Vuelve con Damián.";
            int listos = (cuentas[0] == 4 ? 1 : 0) + (cuentas[1] == 4 ? 1 : 0) + (cuentas[2] == 4 ? 1 : 0);
            return $"Fuelles a punto {listos}/3 · Pulsa E cuando la fumarola esté llena de luz.";
        }

        public void Ayuda()
        {
            int etapa = cuentas[0] + cuentas[1] + cuentas[2];
            if (etapaPista != etapa) { etapaPista = etapa; pista = 0; }
            if (!Conocio) { Sesion.Hud.Avisar("Busca a Damián al entrar a la terraza."); return; }
            if (Afinados) { Sesion.Hud.Avisar("Los tres ductos están listos. Habla con Damián."); return; }
            string[] pistas = { "Las fumarolas se hinchan antes del golpe.", "Cuando la boca pase a ámbar vivo, pulsa E una sola vez.",
                "Una tos quita una marca. Deja pasar el aliento y vuelve a probar en el siguiente." };
            Sesion.Hud.Avisar(pistas[Mathf.Min(pista++, 2)]);
        }

        void Update()
        {
            if (paso == null || !Sesion.Lista || !Estado.Tiene(PasoRescoldo.A2)) return;
            float pulsoDamian = 0f;
            bool cerca = Vector3.Distance(Sesion.Protagonista.transform.position, O) < 31f;
            for (int i = 0; i < 3; i++)
            {
                var motor = motores[i];
                float fase = Fase(i), k = fase / Periodos[i];
                bool lleno = Lleno(fase, Periodos[i]);
                if (!lleno) { sono[i] = false; intento[i] = false; }
                bool apretar = lleno && intento[i];
                if (lleno && !sono[i])
                {
                    sono[i] = true;
                    if (cerca) motor.Sonido.PlayOneShot(golpe, .48f);
                }
                float volumen = apretar ? .55f : Mathf.Lerp(.61f, 1.53f, Mathf.SmoothStep(0f,1f,k));
                motor.Cuero.localScale = new Vector3(3.22f, volumen, 3.47f);
                motor.Fumarola.sharedMaterial = lleno || cuentas[i] == 4 ? paso.Brasa : luzTenue;
                motor.Pulso.intensity = lleno ? 4.8f : cuentas[i] == 4 ? 1.7f : Mathf.Pow(k,3f) * 1.5f;
                motor.Palanca.localRotation = Quaternion.Euler(apretar ? -27f : -6f,0,0);
                if (cuentas[i] < 4 && pulsoDamian == 0f) pulsoDamian = lleno ? 1f - Mathf.InverseLerp(Periodos[i] - Ventana, Periodos[i], fase) : .001f;
            }
            if (!Resuelto && cerca)
            {
                Vector3 d = Sesion.Protagonista.transform.position - damian.position;
                d.y = 0;
                if (d.sqrMagnitude > .25f) damian.rotation = Quaternion.RotateTowards(damian.rotation, Quaternion.LookRotation(d), 48f * Time.deltaTime);
                damian.position = pDamian + Vector3.up * (Conocio ? pulsoDamian * .053f : 0f);
                if (proximaAyuda == 0f) proximaAyuda = Time.time + 48f;
                else if (Time.time > proximaAyuda && !Sesion.Hud.Modal)
                { proximaAyuda = Time.time + 54f; Ayuda(); }
            }
            if (Resuelto)
            {
                manta.localRotation = Quaternion.Euler(10f * Mathf.Sin(Time.time * 5f), 16f * Mathf.Sin(Time.time * 3.2f), 19f);
                if (!preparando) { preparando = true; Sesion.Hud.Avisar(cerca ? "El aire vuelve a los ductos." : null); }
            }
        }
    }
}
