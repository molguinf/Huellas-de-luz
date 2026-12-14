using System.Collections;
using HuellasDeLuz.Reino;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HuellasDeLuz.Intro
{
    /// <summary>
    /// Las cinco escenas de la introducción. Coordenadas en el espacio local de cada decorado (IntroDecorados las
    /// construye con las mismas medidas): Pradera (prado abierto, el sol bajo hacia +z), Habitación (6 × 5 m, la cama
    /// contra la pared del fondo bajo la ventana) y Clínica (6 × 5 m, la camilla en el centro, ventana a +x).
    /// La protagonista solo usa las animaciones que tiene (quieta, andar, correr) y la caricia (CariciaIntro: un brazo
    /// que pasa la mano por la cabeza y el cuello de la perrita). Duración total ≈ 85 s.
    /// </summary>
    public partial class IntroHistoria
    {
        // ---------------------------------------------------------------- escena 1: los días felices (≈ 21 s)

        IEnumerator EscenaDiasFelices()
        {
            EscenaActual = 1;
            Ambiente(Clima.Dia);
            Transform s = pradera;
            ProtaEn(s, new Vector3(0f, 0f, 0f), 0f);
            PerritaEn(s, new Vector3(1.2f, 0f, 13f), 180f, PerritoReino.Postura.DePie, 1f);
            if (collarPerrita != null) collarPerrita.SetActive(true);
            if (collarEnMano != null) collarEnMano.SetActive(false);

            // La perrita llega corriendo desde el sol y se tumba delante de ella, moviendo la cola.
            Encuadre(Plano(s, new Vector3(-3.1f, 1.15f, -2.5f), new Vector3(-2.5f, 1.05f, -1.7f), new Vector3(0.4f, 0.8f, 5.5f), new Vector3(0.2f, 0.7f, 2.6f), 38f, 35f, 6.5f, 5f));
            StartCoroutine(Alfa(fundido, 0f, 2.2f));
            yield return Esperar(0.4f);
            perrita.IrA(s.TransformPoint(new Vector3(0.05f, 0f, 0.75f)), 4.2f);
            perrita.Mirar(protagonista.position + Vector3.up * 1.1f);
            yield return Esperar(0.9f);
            Decir(IntroNarracion.Inseparables(nombres), 5.6f);
            yield return Esperar(2.4f);
            perrita.FijarPostura(PerritoReino.Postura.Tumbada);
            perrita.ColaGuion = 1.35f;
            yield return Esperar(2.8f);

            // De cerca: las dos, mirándose.
            Encuadre(Plano(s, new Vector3(1.9f, 0.95f, 0.15f), new Vector3(1.7f, 0.92f, 0.55f), new Vector3(0f, 0.78f, 0.35f), new Vector3(0f, 0.74f, 0.45f), 34f, 31f, 6f, 1.9f));
            yield return Esperar(1.4f);
            Decir(IntroNarracion.Aventura, 4.4f);
            yield return Esperar(3.9f);
            // Echan a correr juntas.
            perrita.FijarPostura(PerritoReino.Postura.DePie);
            yield return Esperar(0.5f);
            ProtaHacia(s.TransformPoint(new Vector3(19f, 0f, 1.5f)), 4.3f);
            perrita.Mirar(null);
            perrita.IrA(s.TransformPoint(new Vector3(19.8f, 0f, 2.4f)), 4.5f);
            yield return Esperar(0.3f);

            Encuadre(Seguir(protagonista, new Vector3(-1.2f, 1.25f, -5.2f), new Vector3(1.8f, 0.7f, 0.6f), 40f, 4.6f, 5.3f));
            yield return Esperar(4.6f);

            // Miran juntas el atardecer: ella de pie, la perrita tumbada a su lado.
            Encuadre(Plano(s, new Vector3(18.6f, 0.95f, -2.2f), new Vector3(18.75f, 0.9f, -1.4f), new Vector3(19.1f, 0.85f, 5f), new Vector3(19.05f, 0.8f, 4f), 36f, 33f, 7f, 3.2f));
            yield return Llegar(1.5f);
            yield return Girar(Quaternion.Euler(0f, s.eulerAngles.y, 0f), 0.6f);
            perrita.IrA(s.TransformPoint(new Vector3(19.55f, 0f, 1.75f)), 1.2f);
            Decir(IntroNarracion.LugarMasHermoso, 5.8f);
            yield return Esperar(1.4f);
            perrita.Mirar(s.TransformPoint(new Vector3(19.5f, 0.6f, 8f)));
            perrita.FijarPostura(PerritoReino.Postura.Tumbada);
            perrita.ColaGuion = 0.6f;
            yield return Esperar(4.8f);
            yield return Alfa(fundido, 1f, 1.1f);
        }

        // ---------------------------------------------------------------- escena 2: en casa (≈ 13 s)

        IEnumerator EscenaEnCasa()
        {
            EscenaActual = 2;
            Ambiente(Clima.Tarde);
            Transform s = habitacion;
            // Duerme en la cama, de cara a ella, con la cabeza en el borde; ella, de pie junto a la cama, la acaricia.
            PerritaCabezaEn(s, new Vector3(-1.6f, Decorado.CamaAltura, Decorado.CamaBorde - 0.03f), 180f, PerritoReino.Postura.Tumbada, 0.1f);
            Vector3 cabeza = s.InverseTransformPoint(CabezaPerrita());
            ProtaEn(s, new Vector3(cabeza.x - 0.1f, 0f, Decorado.CamaBorde - 0.34f), 0f);
            yield return Esperar(0.4f);
            caricia.Empezar(perrita.transform);

            Encuadre(Plano(s, new Vector3(1.4f, 1.6f, -1.6f), new Vector3(1.1f, 1.5f, -1.35f), new Vector3(-1.55f, 0.85f, 0.45f), new Vector3(-1.6f, 0.85f, 0.5f), 42f, 40f, 6f, 3.2f));
            yield return Alfa(fundido, 0f, 1.4f);
            yield return Esperar(4.6f);
            Encuadre(Plano(s, new Vector3(-0.6f, 1.15f, -0.35f), new Vector3(-0.75f, 1.1f, -0.25f), new Vector3(-1.62f, 0.88f, 0.55f), new Vector3(-1.64f, 0.86f, 0.6f), 31f, 29f, 6.5f, 1.3f));
            yield return Esperar(5.4f);
            yield return Alfa(fundido, 1f, 1.1f);
            caricia.Parar();
        }

        // ---------------------------------------------------------------- escena 3: algo ha cambiado (≈ 14 s)

        IEnumerator EscenaAlgoHaCambiado()
        {
            EscenaActual = 3;
            Ambiente(Clima.Atardecer);
            Transform s = pradera;
            // Empieza la parte triste: entra Intro2 y la feliz se retira.
            if (musica2.clip != null) musica2.Play();
            StartCoroutine(Volumen(musica2, nivelMusica, 4f));
            StartCoroutine(Volumen(musica1, 0f, 5f));

            ProtaEn(s, new Vector3(-5.3f, 0f, -8.3f), -20f);
            PerritaEn(s, new Vector3(-5.6f, 0f, -2.6f), 200f, PerritoReino.Postura.DePie, 0.2f);
            yield return Esperar(0.4f);

            Encuadre(Plano(s, new Vector3(-1.4f, 1.2f, -9.6f), new Vector3(-2.0f, 1.15f, -9.0f), new Vector3(-6.4f, 0.55f, -4.6f), new Vector3(-6.6f, 0.5f, -4.8f), 40f, 38f, 7.2f, 5.5f));
            StartCoroutine(Alfa(fundido, 0f, 1.5f));
            // Ya no corre: camina despacio, se para y se tumba.
            perrita.IrA(s.TransformPoint(new Vector3(-7f, 0f, -4.65f)), 0.55f);
            yield return Esperar(1.2f);
            Decir(IntroNarracion.DejoDeCorrer(nombres), 5f);
            yield return Esperar(2.6f);
            perrita.Detener();
            perrita.FijarPostura(PerritoReino.Postura.Tumbada);
            perrita.Mirar(s.TransformPoint(new Vector3(-8.2f, 0.1f, -4.65f)));
            perrita.ColaGuion = 0.05f;
            // Ella lo nota y se acerca despacio; se queda a su lado, de pie.
            ProtaHacia(s.TransformPoint(new Vector3(-7f, 0f, -5.45f)), 1.1f);
            yield return Esperar(3.2f);

            Encuadre(Plano(s, new Vector3(-8.3f, 1.0f, -3.6f), new Vector3(-8.15f, 0.97f, -3.75f), new Vector3(-7f, 0.75f, -5.1f), new Vector3(-7f, 0.72f, -5.1f), 34f, 32f, 7f, 1.9f));
            yield return Llegar(2f);
            yield return Girar(Quaternion.Euler(0f, s.eulerAngles.y, 0f), 0.4f);
            Decir(IntroNarracion.DiasSilenciosos, 5.4f);
            yield return Esperar(6f);
            yield return Alfa(fundido, 1f, 1.1f);
        }

        // ---------------------------------------------------------------- escena 4: el veterinario (≈ 13 s + negro)

        IEnumerator EscenaVeterinario()
        {
            EscenaActual = 4;
            Ambiente(Clima.Clinica);
            Transform s = clinica;
            // Tumbada en la camilla, de cara a ella; ella, de pie al lado, le acaricia la cabeza.
            PerritaCabezaEn(s, new Vector3(0.05f, Decorado.CamillaAltura, Decorado.CamillaBorde - 0.03f), 180f, PerritoReino.Postura.Tumbada, 0.15f);
            Vector3 cabeza = s.InverseTransformPoint(CabezaPerrita());
            ProtaEn(s, new Vector3(cabeza.x - 0.1f, 0f, Decorado.CamillaBorde - 0.34f), 0f);
            yield return Esperar(0.4f);
            caricia.Empezar(perrita.transform);

            Encuadre(Plano(s, new Vector3(-2.3f, 1.75f, -2.1f), new Vector3(-2.0f, 1.65f, -1.85f), new Vector3(0f, 0.8f, 0.6f), new Vector3(0f, 0.8f, 0.65f), 44f, 42f, 6f, 3.2f));
            yield return Alfa(fundido, 0f, 1.4f);
            Decir(IntroNarracion.Buscaron, 4.6f);
            yield return Esperar(4.6f);

            Encuadre(Plano(s, new Vector3(0.95f, 1.1f, -0.25f), new Vector3(0.82f, 1.07f, -0.12f), new Vector3(0f, 0.85f, 0.6f), new Vector3(0f, 0.83f, 0.62f), 31f, 29f, 7.5f, 1.2f));
            yield return Esperar(0.5f);
            Decir(IntroNarracion.Inevitable, 6.2f);
            // La música se rompe en fragmentos (Intro2) y la escena se funde a negro, despacio.
            yield return Esperar(5.4f);
            StartCoroutine(Volumen(musica2, nivelMusica * 0.75f, 3f));
            yield return Alfa(fundido, 1f, 2.6f);
            caricia.Parar();
            yield return Esperar(2f);
        }

        // ---------------------------------------------------------------- escena 5: el silencio (≈ 22 s)

        IEnumerator EscenaSilencio()
        {
            EscenaActual = 5;
            Ambiente(Clima.Noche);
            Transform s = habitacion;
            perrita.gameObject.SetActive(false);
            // Sola, de pie junto a la cama; el collar, sobre la manta, donde dormía la perrita.
            ProtaEn(s, new Vector3(-1.7f, 0f, Decorado.CamaBorde - 0.36f), 0f);
            if (collarEnMano != null)
            {
                collarEnMano.SetActive(true);
                collarEnMano.transform.SetPositionAndRotation(s.TransformPoint(new Vector3(-1.62f, Decorado.CamaAltura + 0.012f, Decorado.CamaBorde + 0.22f)),
                    Quaternion.Euler(0f, s.eulerAngles.y + 20f, 0f));
            }
            yield return Esperar(0.5f);

            // Casi en silencio: la música sigue bajando hasta apagarse con la escena.
            StartCoroutine(Volumen(musica2, nivelMusica * 0.32f, 20f));
            Encuadre(Plano(s, new Vector3(1.9f, 1.8f, -2.1f), new Vector3(1.55f, 1.7f, -1.85f), new Vector3(-1.4f, 0.85f, 0.4f), new Vector3(-1.45f, 0.85f, 0.4f), 46f, 44f, 10f, 3.6f));
            yield return Alfa(fundido, 0f, 2.2f);
            Decir(IntroNarracion.Silencio, 4.4f);
            yield return Esperar(5f);
            // Desde los pies de la cama: ella, de pie y sola, y en primer término el collar sobre la manta vacía.
            Encuadre(Plano(s, new Vector3(0.15f, 1.32f, 0.05f), new Vector3(-0.05f, 1.28f, 0.12f), new Vector3(-1.62f, 1.12f, 0.48f), new Vector3(-1.64f, 1.1f, 0.5f), 40f, 36f, 14f, 1.8f));
            Decir(IntroNarracion.SinSentido(nombres), 5.8f);
            yield return Esperar(5.8f);
            // Pausa.
            yield return Esperar(2.2f);
            Decir(IntroNarracion.Dolor, 5.4f);
            yield return Esperar(5.8f);
        }

        // ---------------------------------------------------------------- cámara

        void Encuadre(IEnumerator plano)
        {
            if (rutinaCamara != null) StopCoroutine(rutinaCamara);
            rutinaCamara = StartCoroutine(plano);
        }

        void Pon(Vector3 posicion, Vector3 mira, float fov)
        {
            camara.transform.SetPositionAndRotation(posicion, Quaternion.LookRotation(mira - posicion));
            camara.fieldOfView = fov;
        }

        /// <summary>Un plano con desplazamiento lento de cámara y de mirada, en coordenadas del decorado.</summary>
        IEnumerator Plano(Transform set, Vector3 desde, Vector3 hasta, Vector3 miraDesde, Vector3 miraHasta, float fovDesde, float fovHasta, float segundos, float foco)
        {
            Foco(foco);
            for (float t = 0f; ; t += Time.deltaTime)
            {
                float u = Mathf.Clamp01(t / segundos);
                float k = Mathf.Lerp(u, Mathf.SmoothStep(0f, 1f, u), 0.5f);
                Pon(set.TransformPoint(Vector3.Lerp(desde, hasta, k)), set.TransformPoint(Vector3.Lerp(miraDesde, miraHasta, k)), Mathf.Lerp(fovDesde, fovHasta, k));
                if (u >= 1f) yield break;
                yield return null;
            }
        }

        /// <summary>Travelín que acompaña a alguien que se mueve (desplazamientos en el mundo).</summary>
        IEnumerator Seguir(Transform objetivo, Vector3 desplazamiento, Vector3 mira, float fov, float segundos, float foco)
        {
            Foco(foco);
            Vector3 pos = objetivo.position + desplazamiento;
            Vector3 punto = objetivo.position + mira;
            for (float t = 0f; t < segundos; t += Time.deltaTime)
            {
                float a = 1f - Mathf.Exp(-Time.deltaTime * 3f);
                pos = Vector3.Lerp(pos, objetivo.position + desplazamiento, a);
                punto = Vector3.Lerp(punto, objetivo.position + mira, a);
                Pon(pos, punto, fov);
                yield return null;
            }
        }

        // ---------------------------------------------------------------- reparto

        void ProtaEn(Transform set, Vector3 local, float giro)
        {
            if (rutinaProta != null) { StopCoroutine(rutinaProta); rutinaProta = null; }
            protagonista.SetPositionAndRotation(set.TransformPoint(local), Quaternion.Euler(0f, set.eulerAngles.y + giro, 0f));
            velocidadProta = 0f;
            if (animator != null) animator.SetFloat(ParamVelocidad, 0f);
            if (caricia != null) caricia.Parar();
        }

        void ProtaHacia(Vector3 destino, float velocidad)
        {
            if (rutinaProta != null) StopCoroutine(rutinaProta);
            rutinaProta = StartCoroutine(Andar(destino, velocidad));
        }

        IEnumerator Andar(Vector3 destino, float velocidad)
        {
            while (true)
            {
                Vector3 d = destino - protagonista.position;
                d.y = 0f;
                float dist = d.magnitude;
                if (dist < 0.03f) break;
                float v = velocidad * Mathf.Clamp01(dist / 0.7f + 0.25f);
                protagonista.position += d / dist * Mathf.Min(dist, v * Time.deltaTime);
                protagonista.rotation = Quaternion.Slerp(protagonista.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-Time.deltaTime * 7f));
                velocidadProta = v;
                yield return null;
            }
            velocidadProta = 0f;
            rutinaProta = null;
        }

        /// <summary>Espera a que la protagonista llegue a donde iba (como mucho <paramref name="maximo"/> s).</summary>
        IEnumerator Llegar(float maximo)
        {
            for (float t = 0f; rutinaProta != null && t < maximo; t += Time.deltaTime)
                yield return null;
            if (rutinaProta != null) { StopCoroutine(rutinaProta); rutinaProta = null; }
            velocidadProta = 0f;
        }

        IEnumerator Girar(Quaternion hacia, float segundos)
        {
            Quaternion de = protagonista.rotation;
            for (float t = 0f; t < segundos; t += Time.deltaTime)
            {
                protagonista.rotation = Quaternion.Slerp(de, hacia, Mathf.SmoothStep(0f, 1f, t / segundos));
                yield return null;
            }
            protagonista.rotation = hacia;
        }

        void PerritaEn(Transform set, Vector3 local, float giro, PerritoReino.Postura postura, float cola)
        {
            perrita.gameObject.SetActive(true);
            perrita.Colocar(set.TransformPoint(local), Quaternion.Euler(0f, set.eulerAngles.y + giro, 0f));
            perrita.Detener();
            perrita.Mirar(null);
            perrita.FijarPostura(postura);
            perrita.ColaGuion = cola;
        }

        /// <summary>Coloca a la perrita de modo que el centro de su cabeza quede (en planta) en el punto dado.</summary>
        void PerritaCabezaEn(Transform set, Vector3 cabezaLocal, float giro, PerritoReino.Postura postura, float cola)
        {
            Vector3 donde = set.TransformPoint(cabezaLocal);
            PerritaEn(set, cabezaLocal, giro, postura, cola);
            Vector3 d = donde - CabezaPerrita();
            d.y = 0f;
            perrita.Colocar(perrita.transform.position + d, perrita.transform.rotation);
        }

        Vector3 CabezaPerrita()
        {
            foreach (Transform t in perrita.GetComponentsInChildren<Transform>(true))
                if (t.name == "Cabeza" && t.TryGetComponent(out Renderer r)) return r.bounds.center;
            return perrita.transform.position + perrita.transform.forward * 0.25f;
        }

        // ---------------------------------------------------------------- luz y color de cada escena

        struct Clima
        {
            public Vector3 Sol;
            public Color SolColor;
            public float SolFuerza;
            public Color Cielo, Horizonte, Suelo;
            public bool Niebla;
            public Color NieblaColor;
            public float NieblaInicio, NieblaFin;
            public int Cielos; // 0 día, 1 atardecer, 2 noche
            public float Exposicion, Contraste, Saturacion, Vineta;
            public Color Filtro;
            public int Luces; // 0 pradera, 1 tarde, 2 clínica, 3 noche

            static Color C(float r, float g, float b) => new Color(r, g, b);

            public static readonly Clima Dia = new Clima
            {
                Sol = new Vector3(13f, 185f, 0f), SolColor = C(1f, 0.82f, 0.62f), SolFuerza = 1.55f,
                Cielo = C(0.56f, 0.58f, 0.82f), Horizonte = C(0.86f, 0.72f, 0.70f), Suelo = C(0.32f, 0.30f, 0.26f),
                Niebla = true, NieblaColor = C(0.95f, 0.82f, 0.78f), NieblaInicio = 28f, NieblaFin = 170f, Cielos = 0,
                Exposicion = 0.1f, Contraste = 6f, Saturacion = 6f, Vineta = 0.28f, Filtro = C(1f, 0.97f, 0.94f), Luces = 0,
            };

            public static readonly Clima Tarde = new Clima
            {
                Sol = new Vector3(30f, 196f, 0f), SolColor = C(1f, 0.78f, 0.55f), SolFuerza = 2.3f,
                Cielo = C(0.36f, 0.32f, 0.36f), Horizonte = C(0.34f, 0.27f, 0.24f), Suelo = C(0.16f, 0.12f, 0.10f),
                Niebla = false, Cielos = 0,
                Exposicion = 0.05f, Contraste = 8f, Saturacion = 4f, Vineta = 0.32f, Filtro = C(1f, 0.95f, 0.9f), Luces = 1,
            };

            public static readonly Clima Atardecer = new Clima
            {
                Sol = new Vector3(5f, 212f, 0f), SolColor = C(0.95f, 0.6f, 0.52f), SolFuerza = 0.95f,
                Cielo = C(0.38f, 0.40f, 0.58f), Horizonte = C(0.56f, 0.46f, 0.52f), Suelo = C(0.20f, 0.18f, 0.20f),
                Niebla = true, NieblaColor = C(0.62f, 0.55f, 0.66f), NieblaInicio = 18f, NieblaFin = 130f, Cielos = 1,
                Exposicion = -0.12f, Contraste = 4f, Saturacion = -18f, Vineta = 0.34f, Filtro = C(0.93f, 0.93f, 1f), Luces = 0,
            };

            public static readonly Clima Clinica = new Clima
            {
                Sol = new Vector3(30f, 270f, 0f), SolColor = C(0.86f, 0.91f, 1f), SolFuerza = 1.35f,
                Cielo = C(0.44f, 0.49f, 0.58f), Horizonte = C(0.40f, 0.43f, 0.50f), Suelo = C(0.20f, 0.20f, 0.24f),
                Niebla = false, Cielos = 0,
                Exposicion = -0.05f, Contraste = 5f, Saturacion = -22f, Vineta = 0.33f, Filtro = C(0.94f, 0.98f, 1.02f), Luces = 2,
            };

            public static readonly Clima Noche = new Clima
            {
                Sol = new Vector3(36f, 172f, 0f), SolColor = C(0.48f, 0.58f, 0.95f), SolFuerza = 0.6f,
                Cielo = C(0.08f, 0.10f, 0.20f), Horizonte = C(0.06f, 0.07f, 0.14f), Suelo = C(0.03f, 0.03f, 0.06f),
                Niebla = false, Cielos = 2,
                Exposicion = -0.3f, Contraste = 6f, Saturacion = -32f, Vineta = 0.44f, Filtro = C(0.80f, 0.87f, 1.05f), Luces = 3,
            };
        }

        void Ambiente(Clima c)
        {
            sol.transform.rotation = Quaternion.Euler(c.Sol);
            sol.color = c.SolColor;
            sol.intensity = c.SolFuerza;
            RenderSettings.sun = sol;
            RenderSettings.skybox = c.Cielos == 2 ? cieloNoche : c.Cielos == 1 ? cieloAtardecer : cieloDia;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = c.Cielo;
            RenderSettings.ambientEquatorColor = c.Horizonte;
            RenderSettings.ambientGroundColor = c.Suelo;
            RenderSettings.fog = c.Niebla;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = c.NieblaColor;
            RenderSettings.fogStartDistance = c.NieblaInicio;
            RenderSettings.fogEndDistance = c.NieblaFin;
            DynamicGI.UpdateEnvironment();

            if (lucesPradera != null) lucesPradera.SetActive(c.Luces == 0);
            if (lucesTarde != null) lucesTarde.SetActive(c.Luces == 1);
            if (lucesClinica != null) lucesClinica.SetActive(c.Luces == 2);
            if (lucesNoche != null) lucesNoche.SetActive(c.Luces == 3);

            if (volumen != null && volumen.profile != null)
            {
                if (volumen.profile.TryGet(out ColorAdjustments ca))
                {
                    ca.postExposure.Override(c.Exposicion);
                    ca.contrast.Override(c.Contraste);
                    ca.saturation.Override(c.Saturacion);
                    ca.colorFilter.Override(c.Filtro);
                }
                if (volumen.profile.TryGet(out Vignette vi))
                    vi.intensity.Override(c.Vineta);
            }
        }

        /// <summary>Profundidad de campo suave: lo que está a la distancia del foco, nítido; el fondo se deshace.</summary>
        void Foco(float distancia)
        {
            if (volumen == null || volumen.profile == null || !volumen.profile.TryGet(out DepthOfField dof)) return;
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(distancia * 1.5f + 0.6f);
            dof.gaussianEnd.Override(distancia * 4f + 6f);
            dof.gaussianMaxRadius.Override(1.1f);
            dof.highQualitySampling.Override(false);
        }
    }

    /// <summary>Medidas que comparten los decorados (IntroDecorados) y la dirección (IntroHistoria).</summary>
    public static class Decorado
    {
        /// <summary>Altura de la manta de la cama y del acolchado de la camilla: a la altura de la mano de la
        /// protagonista de pie (sus brazos son cortos), para que pueda acariciar a la perrita sin agacharse.</summary>
        public const float CamaAltura = 0.75f;
        public const float CamillaAltura = 0.75f;
        /// <summary>Borde delantero (z) de la cama y de la camilla, del lado en que se pone ella.</summary>
        public const float CamaBorde = 0.55f;
        public const float CamillaBorde = 0.55f;
        public static readonly Vector3 Pradera = Vector3.zero;
        public static readonly Vector3 Habitacion = new Vector3(200f, 0f, 0f);
        public static readonly Vector3 Clinica = new Vector3(400f, 0f, 0f);
    }
}
