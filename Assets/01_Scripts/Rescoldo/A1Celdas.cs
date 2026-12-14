using System;
using System.Collections;
using System.Collections.Generic;
using HuellasDeLuz.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace HuellasDeLuz.Rescoldo
{
    [DefaultExecutionOrder(-75)]
    public sealed class A1Celdas : MonoBehaviour
    {
        public const string EstadoCestas = "rescoldo.a1.cargas";
        public const string CpGaleria = "rescoldo.cp.celdas.alta";
        static readonly float[] Alturas = { 6.24f, 22f, 40f, 60f, 80f };
        static readonly string[] Nombres = { "I", "II", "III" };
        static readonly int[] Pesos = { 1, 3, 9 };
        static readonly Vector3 Origen = RescoldoMapa.Celdas_Pie;
        static readonly Color Dorado = new Color(1f, 0.68f, 0.33f);

        [SerializeField] RescoldoSesion sesion;
        [SerializeField] Material piedra, hierro, madera, ceniza, alma;
        [SerializeField] AudioClip ambienteCuerdas, recompensaMusical;

        sealed class Ascensor
        {
            public int indice, parada;
            public float z;
            public Transform piso, cesta, carga, polea;
            public LineRenderer cablePiso, cableCesta;
            public Renderer[,] marcas = new Renderer[3, 2];
        }

        readonly Ascensor[] ascensores = new Ascensor[3];
        readonly Light[] faroles = new Light[5];
        readonly Renderer[] brasas = new Renderer[5];
        readonly int[] cargas = new int[3];
        readonly Dictionary<(Mesh, Material), Mesh> mallasConColor = new Dictionary<(Mesh, Material), Mesh>();
        readonly List<Mesh> mallasProcedurales = new List<Mesh>();
        PlayerController protagonista;
        RegresoDeCeniza regreso;
        ProgresoRescoldo progreso;
        Transform puerta, rejaSalida, lia, torso;
        Transform eco;
        readonly Transform[] aldeanos = new Transform[2];
        AudioSource mecanismo, ambiente;
        AudioClip palada, cadena, campana;
        ParticleSystem polvo;
        CinemachineCamera vista;
        bool lleva, ocupado, presentada;
        int nivelObjetivo = -1, pasoAyuda;
        float relojAyuda, pasoLia;
        Vector3 posicionLia;
        string objetivoAnterior;

        public bool Activo => progreso.Tiene(ContenidoRescoldo.PieCeldas);
        bool Resuelto => progreso.Tiene(ContenidoRescoldo.A1);
        bool EnZona => Contiene(protagonista.transform.position);
        public static bool Contiene(Vector3 p) =>
            p.x > Origen.x - 15f && p.x < Origen.x + 42f &&
            p.z > Origen.z - 34f && p.z < Origen.z + 32f;
        static Vector3 Punto(float x, float y, float z) => new Vector3(Origen.x + x, y, Origen.z + z);
        public static Vector3 DescansoAcceso => Punto(23f, 6.24f, -10f);
        float Z(int i) => i * 8f;

        void Awake()
        {
            protagonista = sesion.Protagonista;
            progreso = sesion.Progreso;
            regreso = protagonista.GetComponent<RegresoDeCeniza>();
            Construir();
            Restaurar();
            progreso.Restaurado += Restaurar;
            Physics.SyncTransforms();
        }

        void OnDestroy()
        {
            if (progreso != null) progreso.Restaurado -= Restaurar;
            foreach (var clip in new[] { palada, cadena, campana }) if (clip != null) Destroy(clip);
            foreach (var malla in mallasConColor.Values) Destroy(malla);
            foreach (var malla in mallasProcedurales) Destroy(malla);
        }

        void Construir()
        {
            // Rellanos y pasarelas de los mecanismos, delante de las arcadas existentes.
            for (int i = 0; i < Alturas.Length; i++)
            {
                float y = Alturas[i];
                Bloque(transform, "Rellano " + y, Punto(-3f, y - 0.35f, 8f), new Vector3(6f, 0.7f, 22f), piedra);
                if (i == Alturas.Length - 1)
                {
                    Bloque(transform, "Baranda antes de la celda", Punto(-6f, y + .5f, 3.29f), new Vector3(.3f, 1f, 12.58f), hierro);
                    Bloque(transform, "Baranda tras la celda", Punto(-6f, y + .5f, 15.98f), new Vector3(.3f, 1f, 6.04f), hierro);
                }
                else
                    Bloque(transform, "Baranda", Punto(-6f, y + 0.5f, 8f), new Vector3(0.3f, 1f, 22f), hierro);
                var brasa = Bloque(transform, "Farol de galería", Punto(-5.5f, y + 1.1f, 8f), Vector3.one * 0.3f, alma, false);
                brasas[i] = brasa.GetComponent<Renderer>();
                faroles[i] = brasa.gameObject.AddComponent<Light>();
                faroles[i].color = Dorado;
                faroles[i].range = 14f;
                for (int apoyo = 0; apoyo < 3; apoyo++)
                {
                    float z = apoyo * 8f;
                    Tramo("Ménsula de piedra", Punto(-29f, y - 6f, z), Punto(-5.9f, y - 0.6f, z), 1.15f, piedra, false);
                }
            }

            Vector3 arriba = Punto(-3f, Alturas[0], -1.9f), pie = SendaRescoldo.Punto(SendaRescoldo.DistanciaPieCeldas + 0.8f);
            if (SendaRescoldo.Suelo(pie, protagonista.transform, out Vector3 suelo)) pie.y = suelo.y - 0.04f;
            Bloque(transform, "Descanso de acceso", Punto(-3f, Alturas[0] - 0.34f, -4.5f), new Vector3(6f, 0.68f, 3f), piedra);
            Vector3 descanso = DescansoAcceso;
            Vector3 direccion = Vector3.ProjectOnPlane(descanso - pie, Vector3.up).normalized;
            Vector3 borde = descanso - direccion * 1.5f;
            var rellano = Bloque(transform, "Descanso del camino", descanso - Vector3.up * 0.24f, new Vector3(7.5f, 0.48f, 3f), piedra);
            rellano.rotation = Quaternion.LookRotation(direccion);
            Tramo("Acceso de piedra", pie, borde, 7.5f, piedra);
            Tramo("Pasarela sobre el talud", descanso, arriba - Vector3.up * 0.06f, 6.4f, piedra);
            IluminarAcceso(pie, borde, 3.15f);
            IluminarAcceso(descanso, arriba, 2.7f);
            // La salida mira al paso oriental. El puente hacia la Fragua queda como hito a distancia.
            Vector3 salidaA = Punto(-3f, 80f, 18.8f), salidaB = Punto(-3f, 80f, 28.4f);
            Tramo("Salida hacia el paso oriental", salidaA, salidaB, 6f, piedra);
            Tramo("Pretil de salida", salidaA + new Vector3(-2.99f, 0.8f, 0f), salidaB + new Vector3(-2.99f, 0.8f, 0f), 0.21f, hierro);
            rejaSalida = Bloque(transform, "Cierre del mirador", Punto(-3f, 81f, 19.3f), new Vector3(6f, 2f, 0.26f), hierro);

            for (int i = 0; i < ascensores.Length; i++) CrearAscensor(i);
            Vector3 baseCeniza = Punto(-4f, Alturas[0], 4f);
            Monticulo(transform, "Montón de ceniza", baseCeniza, new Vector3(1.10f, 0.48f, 0.68f));
            Monticulo(transform, "Ceniza dispersa", baseCeniza + new Vector3(0.78f, 0.008f, -0.17f), new Vector3(0.49f, 0.074f, 0.36f));
            var pala = Bloque(transform, "Mango de pala", baseCeniza + new Vector3(0.48f, 0.64f, 0.46f), new Vector3(0.055f, 1.12f, 0.055f), madera, false);
            pala.rotation = Quaternion.Euler(12f, 0f, -19f);
            var hoja = Bloque(transform, "Hoja de pala", baseCeniza + new Vector3(0.29f, 0.14f, 0.36f), new Vector3(0.26f, 0.32f, 0.042f), hierro, false);
            hoja.rotation = pala.rotation;
            Accion("Palear", Punto(-3.4f, Alturas[0] + 1f, 4f), () => lleva ? "Devolver palada al montón" : "Recoger una palada de ceniza", Monton, () => !Resuelto);
            Vector3 reservaSuperior = Punto(-4.6f, Alturas[2], 14.2f);
            Monticulo(transform, "Reserva superior de ceniza", reservaSuperior, new Vector3(0.93f, 0.44f, 0.64f));
            Accion("Palear en la galería superior", reservaSuperior + new Vector3(0.8f, 1f, 0f),
                () => lleva ? "Devolver palada al montón" : "Recoger una palada de ceniza",
                () => Monton(reservaSuperior + Vector3.up * .42f), () => !Resuelto);
            PlacaGaleria(Punto(-5.8f, Alturas[2] + 1.9f, 14.2f), "Reserva de ceniza");
            PlacaGaleria(Punto(-5.8f, Alturas[2] + 1.95f, 16f), "I y II llenas\npara tensar III");
            Accion("Eco", Punto(-3.9f, Alturas[0] + 1f, 6.7f), () => "Escuchar el eco de los aldeanos", OirEco);
            CrearEco();
            CrearLia();
            Accion("Lía", Punto(-4f, 81.15f, 11.5f), () => "Hablar con Lía", HablarLia, () => !Resuelto && presentada);
            CrearPuntoSeguro();
            CrearSonido();
            var camara = new GameObject("CM Las Celdas");
            camara.transform.SetParent(transform);
            vista = camara.AddComponent<CinemachineCamera>();
            vista.Priority = -20;
        }

        void CrearAscensor(int i)
        {
            var a = new Ascensor { indice = i, z = Z(i) };
            ascensores[i] = a;
            float lado = 2.1f + i * 0.23f;
            a.piso = new GameObject("Plataforma " + Nombres[i]).transform;
            a.piso.SetParent(transform);
            a.piso.position = Punto(lado * 0.5f, Alturas[i], a.z);
            var tablero = Bloque(a.piso, "Tablones", a.piso.position - Vector3.up * 0.22f, new Vector3(lado, 0.44f, lado + 0.25f), madera);
            tablero.gameObject.AddComponent<MarcaSueloRescoldo>().PermiteHuella = false;
            for (int signo = -1; signo <= 1; signo += 2)
                Bloque(a.piso, "Pretil", a.piso.position + new Vector3(0, 0.48f, signo * lado * 0.5f), new Vector3(lado, 0.96f, 0.15f), hierro);
            Bloque(a.piso, "Pretil exterior", a.piso.position + new Vector3(lado * 0.48f, 0.48f, 0), new Vector3(0.16f, 0.96f, lado), hierro);

            a.cesta = new GameObject("Cesta de contrapeso " + Nombres[i]).transform;
            a.cesta.SetParent(transform);
            a.cesta.position = Punto(4.6f, Alturas[i + 2], a.z);
            Bloque(a.cesta, "Fondo de cesta", a.cesta.position, new Vector3(1.65f, 0.25f, 1.65f), madera, false);
            for (int signo = -1; signo <= 1; signo += 2)
            {
                Bloque(a.cesta, "Costado", a.cesta.position + new Vector3(0, 0.57f, signo * 0.8f), new Vector3(1.65f, 1.16f, 0.13f), madera, false);
                Bloque(a.cesta, "Costado", a.cesta.position + new Vector3(signo * 0.8f, 0.57f, 0), new Vector3(0.13f, 1.16f, 1.65f), madera, false);
            }
            for (int bordeCesta = -1; bordeCesta <= 1; bordeCesta += 2)
            {
                Bloque(a.cesta, "Refuerzo de la boca", a.cesta.position + new Vector3(bordeCesta * .81f, 1.17f, 0),
                    new Vector3(.19f, .16f, 1.75f), hierro, false);
                Bloque(a.cesta, "Remate cálido del contrapeso", a.cesta.position + new Vector3(bordeCesta * .89f, .79f, 0),
                    new Vector3(.06f, .13f, .46f), alma, false);
            }
            a.carga = Monticulo(a.cesta, "Ceniza en cesta", a.cesta.position, new Vector3(0.71f, 0.29f, 0.69f));
            for (int marca = 1; marca <= 2; marca++)
                Bloque(a.cesta, marca == 1 ? "Marca de media carga" : "Marca de carga completa",
                    a.cesta.position + new Vector3(-0.873f, 0.29f + 0.35f * marca, 0f),
                    new Vector3(0.04f, 0.035f, 0.62f), alma, false);
            float alturaPolea = Alturas[i + 2] + 5.2f;
            var eje = Bloque(transform, "Viga " + Nombres[i], Punto(0f, alturaPolea + 0.65f, a.z), new Vector3(10.8f, 0.45f, 0.58f), madera, false);
            eje.rotation = Quaternion.identity;
            a.polea = Cilindro("Polea " + Nombres[i], Punto(2.9f, alturaPolea, a.z), hierro);
            a.cablePiso = Cable("Cadena de plataforma", a, alturaPolea);
            a.cableCesta = Cable("Cadena de cesta", a, alturaPolea);

            for (int j = 0; j < 3; j++)
            {
                int local = j;
                float y = Alturas[i + j];
                Vector3 muelle = Punto(-1.25f, y, a.z);
                Bloque(transform, "Mando de carga", muelle + new Vector3(-1.15f, 0.43f, 1.75f), new Vector3(0.5f, 0.86f, 0.5f), hierro, false);
                Bloque(transform, "Mando de descarga", muelle + new Vector3(-1.15f, 0.38f, -1.75f), new Vector3(0.42f, 0.76f, 0.42f), hierro, false);
                PlacaGaleria(muelle + new Vector3(-1.38f, 1.18f, 1.75f), Nombres[i]);
                Vector3 placa = muelle + new Vector3(-1.15f, 0.90f, 1.75f);
                Bloque(transform, "Placa del contrapeso", placa, new Vector3(0.48f, 0.055f, 0.47f), madera, false);
                for (int raya = 0; raya <= i; raya++)
                    Bloque(transform, "Número de cesta grabado", placa + new Vector3(-0.11f, 0.03f, (raya - i * 0.5f) * 0.065f),
                        new Vector3(0.12f, 0.015f, 0.023f), hierro, false);
                for (int raya = 0; raya < 2; raya++)
                {
                    Vector3 marca = placa + new Vector3(0.10f, 0.031f, (raya - 0.5f) * 0.115f);
                    Vector3 tam = new Vector3(0.14f, 0.012f, 0.058f);
                    Bloque(transform, "Ranura de carga", marca, tam, hierro, false);
                    a.marcas[j, raya] = Bloque(transform, "Brasa de carga", marca + Vector3.up * 0.007f,
                        tam, alma, false).GetComponent<Renderer>();
                }
                Accion("Cargar cesta " + Nombres[i], muelle + new Vector3(-1.15f, 1.05f, 1.85f), () => "Depositar en cesta " + Nombres[i] + " · " + EstadoCarga(i), () => CambiarCarga(a, 1), () => !Resuelto);
                Accion("Vaciar cesta " + Nombres[i], muelle + new Vector3(-1.15f, 1.05f, -1.85f), () => "Retirar de cesta " + Nombres[i] + " · " + EstadoCarga(i), () => CambiarCarga(a, -1), () => !Resuelto);
                Accion("Llamar ascensor " + Nombres[i], muelle + Vector3.up, () => "Llamar ascensor " + Nombres[i],
                    () => IniciarViaje(a, local, false), () => a.parada != local);
            }

            var subir = Accion("Subir " + Nombres[i], a.piso.position + new Vector3(0f, 1f, 0.74f),
                () => "Subir un tramo", () => IniciarViaje(a, a.parada + 1, true), () => ABordo(a) && a.parada < 2);
            var bajar = Accion("Bajar " + Nombres[i], a.piso.position + new Vector3(0f, 1f, -0.74f),
                () => "Bajar un tramo", () => IniciarViaje(a, a.parada - 1, true), () => ABordo(a) && a.parada > 0);
            subir.transform.SetParent(a.piso);
            bajar.transform.SetParent(a.piso);
        }

        bool ABordo(Ascensor a)
        {
            Vector3 d = protagonista.transform.position - a.piso.position;
            return Mathf.Abs(d.y) < 0.35f && Mathf.Abs(d.x) < 1.05f + a.indice * 0.12f && Mathf.Abs(d.z) < 1.18f + a.indice * 0.12f;
        }

        int PuedeSubir(Ascensor a) => Resuelto ? 2 : a.indice == 2 && (cargas[0] != 2 || cargas[1] != 2) ? 0 : cargas[a.indice];

        void Monton() => Monton(Punto(-4f, Alturas[0] + 0.46f, 4f));

        void Monton(Vector3 centro)
        {
            lleva = !lleva;
            GuardarCargas();
            EfectoPalada(centro);
            sesion.Hud.Avisar(lleva ? "Llevas una palada. Deposítala en una cesta." : "Devolviste la ceniza al montón.");
        }

        void CambiarCarga(Ascensor a, int delta)
        {
            int i = a.indice;
            if (i == 2 && (cargas[0] != 2 || cargas[1] != 2) && delta > 0)
            { sesion.Hud.Avisar("Las dos cestas pequeñas deben estar llenas para tensar la cadena del ascensor grande."); return; }
            if (delta > 0 && !lleva) { sesion.Hud.Avisar("Recoge ceniza del montón de esta galería o del rellano inferior."); return; }
            if (delta < 0 && lleva) { sesion.Hud.Avisar("Tienes una palada en las manos. Deposítala o devuélvela primero."); return; }
            int nueva = cargas[i] + delta;
            if (nueva < 0 || nueva > 2) { sesion.Hud.Avisar(nueva < 0 ? "La cesta está vacía." : "La cesta está llena."); return; }
            cargas[i] = nueva;
            lleva = delta < 0;
            ActualizarMarcas();
            GuardarCargas();
            EfectoPalada(a.cesta.position + Vector3.up);
            if (a.parada != nueva) StartCoroutine(Viajar(a, nueva, false));
            relojAyuda = 0f;
        }

        void IniciarViaje(Ascensor a, int destino, bool subirABordo)
        {
            if (ocupado || destino < 0 || destino > 2 || destino == a.parada) return;
            bool descenso = destino < a.parada;
            // Una llamada desde un rellano alto permite recuperar la cabina y bajar si antes se retiró peso.
            if (subirABordo && !descenso && destino > PuedeSubir(a))
            {
                sesion.Hud.Avisar(a.indice == 2 && PuedeSubir(a) == 0
                    ? "El ascensor grande necesita las dos cestas pequeñas llenas y una carga propia."
                    : "Añade una palada para que el contrapeso alcance la siguiente marca.");
                return;
            }
            if (!subirABordo && ABordo(a)) return;
            StartCoroutine(Viajar(a, destino, subirABordo));
        }

        IEnumerator Viajar(Ascensor a, int destino, bool conPasajera)
        {
            ocupado = true;
            if (conPasajera)
            {
                regreso.RegistroSuspendido = true;
                protagonista.Guiar(true);
            }
            Vector3 relativo = protagonista.transform.position - a.piso.position;
            float inicio = a.piso.position.y;
            float fin = Alturas[a.indice + destino];
            float duracion = Mathf.Abs(fin - inicio) / 6f + 0.55f;
            mecanismo.PlayOneShot(cadena, 0.55f);
            for (float t = 0f; t < duracion; t += Time.deltaTime)
            {
                Mover(a, Mathf.SmoothStep(inicio, fin, t / duracion));
                if (conPasajera) protagonista.transform.position = a.piso.position + relativo;
                yield return null;
            }
            Mover(a, fin);
            a.parada = destino;
            if (conPasajera)
            {
                protagonista.transform.position = a.piso.position + relativo + Vector3.up * 0.04f;
                protagonista.Guiar(false);
                regreso.RegistroSuspendido = false;
            }
            ocupado = false;
            mecanismo.PlayOneShot(campana, 0.2f);
            sesion.RecordarObjetivo();
        }

        void Mover(Ascensor a, float altura)
        {
            float anterior = a.piso.position.y;
            a.piso.SetPositionAndRotation(Punto(a.piso.position.x - Origen.x, altura, a.z), Quaternion.identity);
            a.cesta.position = Punto(4.6f, Alturas[a.indice] + Alturas[a.indice + 2] - altura, a.z);
            a.polea.Rotate(Vector3.forward, (altura - anterior) * 60f, Space.World);
            a.cablePiso.SetPosition(1, a.piso.position + Vector3.up * 0.18f);
            a.cableCesta.SetPosition(1, a.cesta.position + Vector3.up);
        }

        void GuardarCargas()
        {
            int valor = lleva ? 27 : 0;
            for (int i = 0; i < cargas.Length; i++) valor += cargas[i] * Pesos[i];
            progreso.PonerValor(EstadoCestas, valor);
        }

        void Restaurar()
        {
            int valor = Mathf.Clamp(progreso.Valor(EstadoCestas), 0, 53);
            lleva = !Resuelto && valor >= 27;
            for (int i = 0; i < cargas.Length; i++)
            {
                cargas[i] = Resuelto ? 2 : valor / Pesos[i] % 3;
                ascensores[i].parada = 0;
                Mover(ascensores[i], Alturas[i]);
            }
            ActualizarMarcas();
            for (int i = 0; i < faroles.Length; i++) Iluminar(i, Resuelto);
            presentada = Resuelto;
            puerta.localRotation = Resuelto ? Quaternion.Euler(0f, -98f, 0f) : Quaternion.identity;
            rejaSalida.gameObject.SetActive(!Resuelto);
            if (Resuelto) ColocarLiaAlPie();
            else
            {
                lia.SetPositionAndRotation(posicionLia, Quaternion.LookRotation(Vector3.right));
                lia.gameObject.SetActive(false);
            }
        }

        string EstadoCarga(int i) => cargas[i] == 2 ? "llena" : cargas[i] == 1 ? "media" : "vacía";

        void ActualizarMarcas()
        {
            foreach (var a in ascensores)
            {
                int carga = cargas[a.indice];
                a.carga.gameObject.SetActive(carga > 0);
                a.carga.localPosition = new Vector3(0f, carga == 1 ? 0.26f : 0.68f, 0f);
                for (int parada = 0; parada < 3; parada++)
                    for (int raya = 0; raya < 2; raya++)
                        a.marcas[parada, raya].enabled = raya < carga;
            }
            sesion.RecordarObjetivo();
        }

        void OirEco()
        {
            var lineas = new[]
            {
                new LineaRescoldo("Lía · desde arriba", "No subas. Todo lo que sube por aquí se cae."),
                new LineaRescoldo("Eco de una aldeana", "Una palada. ¿Ves la raya? La cesta baja y la plataforma sube un tramo."),
                new LineaRescoldo("Eco de un aldeano", "Dos paladas para el segundo tramo. Guarda las dos cestas pequeñas llenas o la grande queda floja.")
            };
            if (sesion.Hud.AbrirConversacion(lineas, () =>
            {
                eco.gameObject.SetActive(false);
                progreso.Activar(ContenidoRescoldo.ReglasCeldas);
            })) eco.gameObject.SetActive(true);
        }

        void CrearEco()
        {
            eco = new GameObject("Eco de los aldeanos").transform;
            eco.SetParent(transform);
            for (int i = 0; i < aldeanos.Length; i++)
            {
                Vector3 p = Punto(-4.65f, Alturas[0], 5.2f + i * 1.05f);
                aldeanos[i] = new GameObject(i == 0 ? "Eco de una aldeana" : "Eco de un aldeano").transform;
                aldeanos[i].SetParent(eco);
                aldeanos[i].SetPositionAndRotation(p, Quaternion.LookRotation(new Vector3(0.4f, 0f, i == 0 ? 1f : -1f)));
                var figura = new ModeloAmparo.Malla();
                Color memoria = new Color(0.31f, 0.43f, 0.52f);
                figura.Revolucion(Vector3.zero, Quaternion.identity, new[] {
                    new Vector2(0.19f, 0.02f), new Vector2(0.16f, 0.8f),
                    new Vector2(0.21f, 1.22f), new Vector2(0.12f, 1.35f)
                }, memoria, 9, 0.16f);
                figura.Elipsoide(new Vector3(0f, 1.49f, 0.02f), new Vector3(0.105f, 0.14f, 0.103f), memoria, 9, 6, 0.2f);
                figura.Tubo(new Vector3(-0.18f, 1.23f, 0f), new Vector3(-0.09f, 0.92f, 0.27f), 0.051f, 0.042f, memoria);
                figura.Tubo(new Vector3(0.18f, 1.23f, 0f), new Vector3(0.11f, 0.79f, 0.28f), 0.051f, 0.038f, memoria);
                figura.Tubo(new Vector3(0f, 0.23f, 0.49f), new Vector3(0f, 1.2f, 0.25f), 0.023f, 0.023f, memoria, 6, 0.14f);
                figura.Elipsoide(new Vector3(0f, 0.22f, 0.49f), new Vector3(0.135f, 0.12f, 0.036f), memoria);
                Malla(aldeanos[i], figura, "Silueta del eco");
            }
            eco.gameObject.SetActive(false);
        }

        void IluminarAcceso(Vector3 a, Vector3 b, float semiancho)
        {
            Vector3 lado = Vector3.Cross(Vector3.up, b - a).normalized * semiancho;
            int intervalos = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(a, b) / 9f));
            for (int i = 0; i < intervalos; i++)
                foreach (float signo in new[] { -1f, 1f })
                {
                    Vector3 p = Vector3.Lerp(a, b, (i + 0.5f) / intervalos) + lado * signo;
                    Bloque(transform, "Jamba del acceso", p + Vector3.up * .44f, new Vector3(.36f, .95f, .36f), piedra, false);
                    var l = Bloque(transform, "Brasa del acceso", p + Vector3.up * .99f, new Vector3(.24f, .19f, .24f), alma, false);
                    Light luz = l.gameObject.AddComponent<Light>();
                    luz.color = Dorado;
                    luz.range = 9f;
                    luz.intensity = 1.6f;
                }
        }

        void PlacaGaleria(Vector3 centro, string texto)
        {
            var rotulo = new GameObject(texto).AddComponent<TextMesh>();
            rotulo.transform.SetParent(transform, false);
            rotulo.transform.SetPositionAndRotation(centro, Quaternion.LookRotation(Vector3.left));
            rotulo.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            rotulo.GetComponent<MeshRenderer>().sharedMaterial = rotulo.font.material;
            rotulo.text = texto;
            rotulo.anchor = TextAnchor.MiddleCenter;
            rotulo.alignment = TextAlignment.Center;
            rotulo.fontSize = 60;
            rotulo.characterSize = .043f;
            rotulo.color = Dorado;
        }

        void CrearLia()
        {
            Bloque(transform, "Suelo de la celda de Lía", Punto(-7.9f, 79.68f, 11.25f), new Vector3(4.05f, .64f, 3.4f), piedra);
            Bloque(transform, "Fondo de la celda de Lía", Punto(-9.83f, 81.5f, 11.25f), new Vector3(.36f, 3.2f, 3.5f), piedra);
            foreach (float z in new[] { 9.63f, 12.87f })
                Bloque(transform, "Pared de la celda de Lía", Punto(-7.85f, 81.52f, z), new Vector3(4f, 3.25f, .36f), piedra);
            Bloque(transform, "Dintel de la celda de Lía", Punto(-7.85f, 83.24f, 11.25f), new Vector3(4f, .42f, 3.57f), piedra);
            var hogar = Bloque(transform, "Brasa de la celda de Lía", Punto(-8.65f, 80.68f, 11.55f), Vector3.one * .26f, alma, false);
            Light luz = hogar.gameObject.AddComponent<Light>();
            luz.color = Dorado;
            luz.range = 6f;
            luz.intensity = 1.15f;
            puerta = new GameObject("Puerta de Lía").transform;
            puerta.SetParent(transform);
            puerta.position = Punto(-5.9f, 80f, 9.9f);
            Bloque(puerta, "Hoja de hierro", puerta.position + new Vector3(0f, 1.38f, 1.35f), new Vector3(0.24f, 2.76f, 2.7f), hierro);
            posicionLia = Punto(-5.15f, 80f, 11.15f);
            lia = new GameObject("Lía, alma humana").transform;
            lia.SetParent(transform);
            lia.SetPositionAndRotation(posicionLia, Quaternion.LookRotation(Vector3.right));
            var manto = new ModeloAmparo.Malla();
            var ciruela = new Color(0.19f, 0.13f, 0.22f);
            manto.Revolucion(Vector3.zero, Quaternion.identity, new[]
            {
                new Vector2(0.27f, 0.03f), new Vector2(0.25f, 0.28f), new Vector2(0.18f, 0.7f), new Vector2(0.15f, 0.96f)
            }, ciruela, 12, ovalZ: 0.72f);
            Malla(lia, manto, "Falda de Lía");
            torso = new GameObject("Postura de Lía").transform;
            torso.SetParent(lia, false);
            torso.localPosition = Vector3.up * 0.92f;
            var cuerpo = new ModeloAmparo.Malla();
            cuerpo.Elipsoide(new Vector3(0, 0.18f, 0f), new Vector3(0.19f, 0.28f, 0.125f), ciruela * 1.2f, 10, 6);
            cuerpo.Elipsoide(new Vector3(0, 0.54f, 0.035f), new Vector3(0.115f, 0.148f, 0.12f), ModeloAmparo.Rostro);
            cuerpo.Elipsoide(new Vector3(0f, 0.61f, -0.037f), new Vector3(0.135f, 0.19f, 0.095f), ciruela * 0.55f);
            for (int signo = -1; signo <= 1; signo += 2)
            {
                cuerpo.Elipsoide(new Vector3(signo * 0.041f, 0.55f, 0.147f), new Vector3(0.012f, 0.007f, 0.006f), ModeloAmparo.Ojos, 8, 4, 0.52f);
                cuerpo.Tubo(new Vector3(signo * 0.16f, 0.34f, 0f), new Vector3(signo * 0.16f, 0.11f, 0.105f), 0.056f, 0.048f, ciruela);
                cuerpo.Tubo(new Vector3(signo * 0.16f, 0.11f, 0.105f), new Vector3(-signo * 0.085f, 0.23f, 0.17f), 0.046f, 0.032f, ciruela);
            }
            for (int i = 0; i < 8; i++)
            {
                float x = (i - 3.5f) * 0.041f, y = 0.17f + Mathf.Sin(i * 0.5f) * 0.028f;
                cuerpo.Elipsoide(new Vector3(x, y, 0.18f), new Vector3(0.031f, 0.016f, 0.013f), new Color(0.43f, 0.38f, 0.37f), 8, 4,
                    giro: Quaternion.Euler(0, 0, i % 2 == 0 ? 32f : -22f));
            }
            Malla(torso, cuerpo, "Lía y la cadena de su madre");
            lia.gameObject.SetActive(false);
        }

        void Malla(Transform padre, ModeloAmparo.Malla malla, string nombre)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(padre, false);
            Mesh resultado = malla.Crear(nombre);
            mallasProcedurales.Add(resultado);
            go.AddComponent<MeshFilter>().sharedMesh = resultado;
            go.AddComponent<MeshRenderer>().sharedMaterial = alma;
        }

        void HablarLia()
        {
            if (ocupado || !presentada) return;
            sesion.Hud.AbrirConversacion(new[]
            {
                new LineaRescoldo("Lía", "No quise soltar la cadena de mi madre. La llevaba cuando cedió el escalón."),
                new LineaRescoldo(RescoldoHUD.Protagonista, "Volví a poner en marcha las poleas. Puedes bajar cuando estés lista."),
                new LineaRescoldo("Lía", "Pensé que había roto la escalera de todos. Voy al pie de la Escala… a ver si la veo desde abajo."),
                new LineaRescoldo("Lía", "Desde el mirador encontrarás el camino hacia la Cantera de Obsidiana.")
            }, () => StartCoroutine(Completar()));
        }

        IEnumerator AbrirPuerta()
        {
            ocupado = true;
            presentada = true;
            EnfocarPuerta();
            mecanismo.PlayOneShot(cadena, 0.32f);
            for (int i = 0; i < Alturas.Length; i++)
            {
                Iluminar(i, true);
                mecanismo.PlayOneShot(campana, 0.13f + i * 0.035f);
                yield return new WaitForSeconds(0.26f);
            }
            for (float t = 0f; t < 1.4f; t += Time.deltaTime)
            {
                puerta.localRotation = Quaternion.Euler(0, Mathf.SmoothStep(0, -98f, t / 1.4f), 0);
                yield return null;
            }
            puerta.localRotation = Quaternion.Euler(0f, -98f, 0f);
            Vector3 interior = Punto(-7.65f, 80f, 11.15f);
            lia.position = interior;
            lia.gameObject.SetActive(true);
            for (float t = 0f; t < 1.25f; t += Time.deltaTime)
            {
                float k = Mathf.Clamp01(t / 1.25f);
                lia.position = Vector3.Lerp(interior, posicionLia, Mathf.SmoothStep(0f, 1f, k));
                torso.localPosition = Vector3.up * (.92f + Mathf.Abs(Mathf.Sin(k * Mathf.PI * 4f)) * .035f);
                yield return null;
            }
            lia.position = posicionLia;
            torso.localPosition = Vector3.up * .92f;
            vista.Priority = -20;
            sesion.EnCinematica = false;
            ocupado = false;
            sesion.Hud.Avisar("La puerta se ha abierto. Acércate a Lía.");
            sesion.RecordarObjetivo();
        }

        void EnfocarPuerta()
        {
            Vector3 foco = Punto(-4.9f, 81.5f, 10.9f);
            Vector3 delta = Punto(4.5f, 82.6f, 14.5f) - foco;
            float distancia = delta.magnitude;
            foreach (RaycastHit hit in Physics.SphereCastAll(foco, 0.26f, delta.normalized, distancia, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(puerta) || hit.transform.IsChildOf(protagonista.transform)) continue;
                distancia = Mathf.Min(distancia, Mathf.Max(0f, hit.distance - 0.3f));
            }
            if (distancia < 3f) return;
            vista.transform.position = foco + delta.normalized * distancia;
            vista.transform.rotation = Quaternion.LookRotation(foco - vista.transform.position);
            vista.Priority = 44;
            sesion.EnCinematica = true;
        }

        IEnumerator Completar()
        {
            ocupado = true;
            progreso.Activar(ContenidoRescoldo.A1, CpGaleria);
            ActualizarMarcas();
            mecanismo.PlayOneShot(recompensaMusical != null ? recompensaMusical : campana, 0.6f);
            sesion.Hud.Avisar("Las Celdas vuelven a tener luz. Los ascensores quedan en marcha.");
            Vector3 desde = lia.position;
            Vector3 final = Punto(-1.2f, 80f, 16f);
            lia.rotation = Quaternion.LookRotation(final - desde);
            for (float t = 0f; t < 3.8f; t += Time.deltaTime)
            {
                lia.position = Vector3.Lerp(desde, final, t / 3.8f);
                rejaSalida.position = Punto(-3f, 81f + Mathf.SmoothStep(0, 2.5f, Mathf.Clamp01(t / 1.8f)), 19.3f);
                yield return null;
            }
            rejaSalida.gameObject.SetActive(false);
            ColocarLiaAlPie();
            ocupado = false;
        }

        void ColocarLiaAlPie()
        {
            Vector3 pie = RescoldoMapa.Pie_Escala + Vector3.right * 1.1f;
            if (SendaRescoldo.Suelo(pie, protagonista.transform, out Vector3 apoyo)) pie = apoyo;
            Vector3 haciaEscala = RescoldoMapa.Escalon_Roto - pie;
            haciaEscala.y = 0f;
            lia.SetPositionAndRotation(pie, Quaternion.LookRotation(haciaEscala));
            torso.localRotation = Quaternion.Euler(-15f, 0f, 0f);
            lia.gameObject.SetActive(true);
        }

        void CrearPuntoSeguro()
        {
            var go = new GameObject("Checkpoint de la galería alta");
            go.transform.SetParent(transform);
            go.transform.SetPositionAndRotation(Punto(-3f, 80.08f, 14f), Quaternion.LookRotation(Vector3.forward));
            go.AddComponent<PuntoSeguroCeniza>().AsignarId(CpGaleria);
        }

        void Iluminar(int nivel, bool encendido)
        {
            faroles[nivel].intensity = encendido ? 3.3f : 0f;
            brasas[nivel].enabled = encendido;
        }

        public string Objetivo()
        {
            if (progreso.Tiene(ContenidoRescoldo.MiradorCeldas)) return "La Cantera de Obsidiana queda al este, más allá de la Fragua.";
            if (Resuelto) return "Sigue la galería alta hasta el mirador de la Cantera de Obsidiana.";
            if (presentada) return "Habla con Lía junto a su puerta.";
            if (protagonista.transform.position.y < 5.6f) return "Sube por la rampa de piedra hasta la galería inferior.";
            if (!progreso.Tiene(ContenidoRescoldo.ReglasCeldas)) return "Escucha el eco junto al montón de ceniza.";
            if (cargas[0] < 2 || cargas[1] < 2)
                return lleva ? "Deposita la palada en una de las cestas pequeñas." : "Llena I y II para tensar la cadena del ascensor III.";
            if (cargas[2] < 2)
                return lleva ? "Lleva la palada a la cesta del ascensor grande." : "Usa la reserva de ceniza de esta galería para llenar III.";
            return "Sube hasta la puerta de Lía en el ascensor grande.";
        }

        public Vector3 Destino()
        {
            Vector3 p = protagonista.transform.position;
            if (!Resuelto && p.y < 5.6f)
                return p.z < Origen.z - 21.5f ? SendaRescoldo.Punto(SendaRescoldo.DistanciaPieCeldas + 0.8f) :
                    DescansoAcceso;
            if (Resuelto) return Punto(-3f, 80f, 27f);
            if (presentada) return Punto(-4f, 80f, 11.5f);
            int nivel = 0;
            for (int i = 1; i < Alturas.Length; i++)
                if (Mathf.Abs(p.y - Alturas[i]) < Mathf.Abs(p.y - Alturas[nivel])) nivel = i;
            if (!progreso.Tiene(ContenidoRescoldo.ReglasCeldas)) return Punto(-3.9f, Alturas[0], 6.7f);
            int destino = cargas[0] < 2 ? 0 : cargas[1] < 2 ? 1 : 2;
            if (!lleva && cargas[2] < 2)
                return nivel == 0 ? Punto(-3.4f, Alturas[0], 4f) : Punto(-1.25f, Alturas[nivel], Z(nivel <= 2 ? 0 : nivel == 3 ? 1 : 2));
            if (nivel < destino) return Punto(-1.25f, Alturas[nivel], Z(nivel));
            int galeria = Mathf.Clamp(nivel, destino, destino + 2);
            return Punto(-2.4f, Alturas[galeria], Z(destino) + (cargas[2] == 2 ? 0f : 1.85f));
        }

        public bool PedirAyuda()
        {
            if (!Activo || Resuelto || !EnZona) return false;
            string[] pistas;
            if (presentada) pistas = new[] { "Mira la galería más alta.", "El farol señala la puerta abierta.", "Acércate a Lía y habla con ella [E]." };
            else if (!progreso.Tiene(ContenidoRescoldo.ReglasCeldas)) pistas = new[] { "Escucha cerca de la pala.", "Dos aldeanos dejaron un eco bajo el rótulo de ceniza.", "Acércate al eco y pulsa [E]." };
            else if (cargas[0] < 2 || cargas[1] < 2) pistas = new[] { "Compara las marcas de las dos cestas pequeñas.", "Una palada habilita un tramo. Dos paladas habilitan los dos.", "Lleva ceniza desde el montón hasta la cesta pequeña que aún no tenga las dos marcas encendidas." };
            else pistas = new[] { "Mira la cadena más ancha.", "Con las dos cestas pequeñas llenas, la grande puede trabajar.", "Llena la cesta III y sube hasta la cota 80 m." };
            sesion.Hud.Avisar(pistas[Mathf.Min(pasoAyuda++, 2)]);
            relojAyuda = 0;
            return true;
        }

        void Update()
        {
            if (!sesion.Lista) return;
            if (ambienteCuerdas != null)
                ambiente.volume = Mathf.MoveTowards(ambiente.volume, Activo && EnZona ? 0.28f : 0f, Time.deltaTime * 0.1f);
            if (!Activo || !EnZona) return;
            string objetivo = Objetivo();
            if (objetivo != objetivoAnterior)
            {
                objetivoAnterior = objetivo;
                sesion.RecordarObjetivo();
            }
            if (eco.gameObject.activeSelf)
                for (int i = 0; i < aldeanos.Length; i++)
                {
                    float inclinacion = 13f + Mathf.Sin(Time.time * 3.1f + i * 1.9f) * 11f;
                    aldeanos[i].localRotation = Quaternion.Euler(inclinacion, i == 0 ? 22f : 158f, 0f);
                }
            if (lia.gameObject.activeSelf && (!Resuelto || ocupado))
            {
                pasoLia += Time.deltaTime;
                torso.localRotation = Quaternion.Euler(8f + Mathf.Sin(pasoLia * 1.9f) * 2.2f, 0f, Mathf.Sin(pasoLia) * 1.1f);
                if (!ocupado && !Resuelto)
                {
                    Vector3 hacia = protagonista.transform.position - lia.position;
                    hacia.y = 0f;
                    if (hacia.sqrMagnitude > 0.1f && hacia.sqrMagnitude < 48f)
                        lia.rotation = Quaternion.RotateTowards(lia.rotation, Quaternion.LookRotation(hacia), 65f * Time.deltaTime);
                }
            }
            if (ocupado || sesion.Hud.Modal || regreso.Recuperando) return;
            Vector3 p = protagonista.transform.position;
            if (!presentada && !Resuelto && PuedeSubir(ascensores[2]) == 2 && p.y > 79.6f && protagonista.IsGrounded)
                StartCoroutine(AbrirPuerta());
            if (Resuelto && !progreso.Tiene(ContenidoRescoldo.MiradorCeldas) && Vector3.Distance(p, Punto(-3f, 80f, 27f)) < 2.5f)
            {
                progreso.Activar(ContenidoRescoldo.MiradorCeldas);
                sesion.Hud.Avisar("La Cantera queda al este, más allá de la Fragua.");
            }
            int etapa = !progreso.Tiene(ContenidoRescoldo.ReglasCeldas) ? 0 : cargas[0] < 2 || cargas[1] < 2 ? 1 : presentada ? 3 : 2;
            if (etapa != nivelObjetivo) { nivelObjetivo = etapa; pasoAyuda = 0; relojAyuda = 0; }
            relojAyuda += Time.deltaTime;
            if (relojAyuda > 40f && pasoAyuda < 3) PedirAyuda();
        }

        InteractuableCeldas Accion(string nombre, Vector3 p, Func<string> etiqueta, Action accion, Func<bool> visible = null)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(transform);
            go.transform.position = p;
            var interaccion = go.AddComponent<InteractuableCeldas>();
            interaccion.Conectar(etiqueta, accion,
                () => !ocupado && !regreso.Recuperando && (visible == null || visible()));
            return interaccion;
        }

        Transform Bloque(Transform padre, string nombre, Vector3 p, Vector3 escala, Material material, bool solido = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = nombre;
            go.transform.SetParent(padre);
            go.transform.position = p;
            go.transform.localScale = escala;
            Vestir(go, material);
            if (!solido) go.GetComponent<Collider>().enabled = false;
            return go.transform;
        }

        void Tramo(string nombre, Vector3 inicio, Vector3 fin, float ancho, Material material, bool solido = true)
        {
            Vector3 d = fin - inicio;
            var pieza = Bloque(transform, nombre, (inicio + fin) * 0.5f - Vector3.up * 0.17f,
                new Vector3(ancho, 0.34f, d.magnitude), material, solido);
            pieza.rotation = Quaternion.LookRotation(d);
        }

        Transform Cilindro(string nombre, Vector3 p, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = nombre;
            go.transform.SetParent(transform);
            go.transform.SetPositionAndRotation(p, Quaternion.Euler(90f, 0f, 0f));
            go.transform.localScale = new Vector3(3.48f, 0.24f, 3.48f);
            go.GetComponent<Collider>().enabled = false;
            Vestir(go, material);
            return go.transform;
        }

        void Vestir(GameObject go, Material material)
        {
            var filtro = go.GetComponent<MeshFilter>();
            var clave = (filtro.sharedMesh, material);
            if (!mallasConColor.TryGetValue(clave, out Mesh malla))
            {
                Color color = material == piedra ? new Color(0.35f, 0.31f, 0.33f) :
                    material == hierro ? new Color(0.20f, 0.17f, 0.18f) :
                    material == madera ? new Color(0.36f, 0.25f, 0.21f) :
                    material == alma ? Dorado : new Color(0.53f, 0.48f, 0.47f);
                malla = Instantiate(filtro.sharedMesh);
                var colores = new Color[malla.vertexCount];
                for (int i = 0; i < colores.Length; i++) colores[i] = color;
                malla.colors = colores;
                // Caldera lee UV2.x como emisión. Los UV de lightmap del cubo no son brasas.
                var emision = new Vector2[malla.vertexCount];
                if (material == alma)
                    for (int i = 0; i < emision.Length; i++) emision[i] = Vector2.right;
                malla.uv2 = emision;
                mallasConColor.Add(clave, malla);
            }
            filtro.sharedMesh = malla;
            go.GetComponent<Renderer>().sharedMaterial = material == ceniza ? piedra : material;
        }

        LineRenderer Cable(string nombre, Ascensor a, float alto)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(transform);
            var linea = go.AddComponent<LineRenderer>();
            linea.sharedMaterial = hierro;
            linea.startColor = linea.endColor = new Color(0.16f, 0.14f, 0.15f);
            linea.startWidth = linea.endWidth = 0.13f;
            linea.positionCount = 2;
            linea.SetPosition(0, Punto(nombre.EndsWith("cesta", StringComparison.Ordinal) ? 4.6f : a.piso.position.x - Origen.x, alto, a.z));
            return linea;
        }

        Transform Monticulo(Transform padre, string nombre, Vector3 posicion, Vector3 escala)
        {
            const int lados = 32, anillos = 7;
            var vertices = new Vector3[1 + lados * anillos];
            var colores = new Color[vertices.Length];
            var triangulos = new List<int>(lados * anillos * 6);
            var gris = new Color(0.37f, 0.35f, 0.37f);
            vertices[0] = new Vector3(-0.13f, 0.94f, 0.07f);
            colores[0] = gris;
            for (int anillo = 0; anillo < anillos; anillo++)
            {
                float r = (anillo + 1f) / anillos;
                for (int i = 0; i < lados; i++)
                {
                    float a = i * Mathf.PI * 2f / lados;
                    float x = Mathf.Cos(a), z = Mathf.Sin(a);
                    float borde = 1f + 0.15f * Mathf.Sin(a * 3f + 1.2f) + 0.08f * Mathf.Cos(a * 7f);
                    float grano = Mathf.PerlinNoise(9f + x * r * 5f, 18f + z * r * 5f);
                    float altura = Mathf.Pow(1f - r, 1.45f) * (0.86f + 0.27f * grano);
                    int indice = 1 + anillo * lados + i;
                    int siguiente = 1 + anillo * lados + (i + 1) % lados;
                    vertices[indice] = new Vector3(x * r * borde - (1f - r) * 0.13f, altura, z * r * borde + (1f - r) * 0.07f);
                    colores[indice] = gris * (0.72f + 0.43f * grano);
                    colores[indice].a = 1f;
                    if (anillo == 0) triangulos.AddRange(new[] { 0, siguiente, indice });
                    else triangulos.AddRange(new[] { indice - lados, siguiente - lados, indice, siguiente - lados, siguiente, indice });
                }
            }
            var malla = new Mesh { name = nombre, vertices = vertices, colors = colores };
            malla.SetTriangles(triangulos, 0);
            malla.RecalculateNormals();
            malla.RecalculateBounds();
            mallasProcedurales.Add(malla);

            var objeto = new GameObject(nombre);
            objeto.transform.SetParent(padre);
            objeto.transform.position = posicion;
            objeto.transform.localScale = escala;
            objeto.AddComponent<MeshFilter>().sharedMesh = malla;
            var render = objeto.AddComponent<MeshRenderer>();
            render.sharedMaterial = piedra;
            var acabado = new MaterialPropertyBlock();
            acabado.SetFloat("_Sillares", 0f);
            acabado.SetFloat("_Ceniza", 0f);
            acabado.SetFloat("_Brillo", 0f);
            acabado.SetFloat("_Estratos", 0f);
            render.SetPropertyBlock(acabado);
            return objeto.transform;
        }
        void CrearSonido()
        {
            mecanismo = gameObject.AddComponent<AudioSource>();
            mecanismo.playOnAwake = false;
            mecanismo.spatialBlend = 0.12f;
            ambiente = gameObject.AddComponent<AudioSource>();
            ambiente.playOnAwake = false;
            ambiente.clip = ambienteCuerdas;
            ambiente.loop = true;
            ambiente.volume = 0f;
            if (ambienteCuerdas != null) ambiente.Play();
            palada = Generar("Palada de ceniza", 0.48f, 100f, true);
            cadena = Generar("Resonancia de cadena", 3.4f, 148f, true);
            campana = Generar("Farol de Las Celdas", 1.85f, 293.66f, false);
            var nube = new GameObject("Ceniza levantada");
            nube.transform.SetParent(transform);
            polvo = nube.AddComponent<ParticleSystem>();
            polvo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = polvo.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = 0.78f;
            main.startSpeed = 0.55f;
            main.startSize = 0.13f;
            main.startColor = new Color(0.58f, 0.52f, 0.50f, 0.4f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emision = polvo.emission;
            emision.enabled = false;
            polvo.GetComponent<ParticleSystemRenderer>().sharedMaterial = ceniza;
        }

        void EfectoPalada(Vector3 p)
        {
            mecanismo.PlayOneShot(palada, 0.6f);
            polvo.transform.position = p;
            polvo.Emit(13);
        }

        static AudioClip Generar(string nombre, float duracion, float frecuencia, bool asperidad)
        {
            const int tasa = 22050;
            var muestras = new float[Mathf.CeilToInt(tasa * duracion)];
            var azar = new System.Random(2184);
            for (int i = 0; i < muestras.Length; i++)
            {
                float t = i / (float)tasa;
                float vibracion = Mathf.Sin(t * frecuencia * 2f * Mathf.PI) * 0.14f +
                    Mathf.Sin(t * frecuencia * 4.12f * Mathf.PI) * 0.055f;
                float ruido = asperidad ? ((float)azar.NextDouble() - 0.5f) * 0.19f * Mathf.Abs(Mathf.Sin(t * 32f)) : 0f;
                muestras[i] = (vibracion + ruido) * Mathf.Min(t * 35f, 1f) * Mathf.Exp(-5.9f * t / duracion);
            }
            var clip = AudioClip.Create(nombre, muestras.Length, 1, tasa, false);
            clip.SetData(muestras, 0);
            return clip;
        }
    }
}
