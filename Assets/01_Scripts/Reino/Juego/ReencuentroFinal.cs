using System.Collections;
using HuellasDeLuz.UI;
using UnityEngine;
using UnityEngine.UI;

namespace HuellasDeLuz.Reino
{
    /// <summary>
    /// El reencuentro (Z5, El Prado del Reencuentro). No es un acertijo: es la última etapa del recorrido.
    /// 1. Ella llega sola al prado con el control de la cámara; suena el ambiente y, si existe, una variación suave.
    /// 2. Al llegar al claro (o quedarse quieta mirando), empieza la secuencia: el horizonte, una figura pequeña a lo lejos,
    ///    la cámara se acerca, es su perrita, la reconoce y echa a correr; ella se arrodilla y abre los brazos; el abrazo,
    ///    la caricia, la perrita se acurruca; luego corre un poco entre las flores, ella la sigue con la mirada, caminan
    ///    juntas, la cámara se aleja y se ve el reino entero; su nombre sobre la luz y los créditos.
    /// 3. Después de los créditos, el prado sigue abierto y la perrita la acompaña.
    /// Línea de tiempo y marcas para la música: Docs/Mundo6/SECUENCIA_FINAL.md.
    /// Objetos: Z5_Prado/Personajes/Perrita, Z5_Prado/Puntos/Reencuentro, Z5_Prado/Puntos/AparicionPerrita.
    /// </summary>
    public class ReencuentroFinal : AcertijoReino
    {
        PerritoReino perrita;
        Transform marca, aparicion, brilloMarca;
        System.Collections.Generic.List<Material> presencia;
        MusicaReencuentro musica;
        PoseReencuentro pose;
        bool enCurso, siguiendo;
        float quieta;
        Vector3 ultimaPos;

        public override string Id => "Reencuentro";
        public override string Bandera => ContenidoReino.Final;
        public bool EnCurso => enCurso;
        public bool PerritaVisible => perrita != null && perrita.gameObject.activeSelf;
        public PerritoReino Perrita => perrita;
        /// <summary>Fase actual de la secuencia (para las pruebas y las capturas).</summary>
        public string Paso { get; private set; } = "";

        public override void Preparar()
        {
            Transform z5 = Sesion.Zona("Z5_Prado");
            perrita = Buscar(z5, "Personajes/Perrita").GetComponent<PerritoReino>();
            presencia = Propios(perrita.transform, "_Presencia");
            marca = Buscar(z5, "Puntos/Reencuentro");
            aparicion = Buscar(z5, "Puntos/AparicionPerrita");
            brilloMarca = z5.Find("Acertijos/R_Claro");
            musica = gameObject.AddComponent<MusicaReencuentro>();
            perrita.gameObject.SetActive(false);
        }

        public override void AplicarEstadoGuardado()
        {
            if (Estado.Tiene(ContenidoReino.Reencuentro))
            {
                // Ya se encontraron: la perrita está con ella, sin repetir la secuencia.
                Vector3 p = Sesion.Protagonista.transform.position + Sesion.Protagonista.transform.right * 1.4f;
                perrita.gameObject.SetActive(true);
                Fijar(presencia, "_Presencia", 1f);
                perrita.Colocar(MundoReino.Suelo(p.x, p.z), Sesion.Protagonista.transform.rotation);
                siguiendo = true;
                if (brilloMarca != null) brilloMarca.gameObject.SetActive(false);
                if (!Completado) Estado.Activar(ContenidoReino.Final);
            }
        }

        public override string Objetivo()
        {
            if (Completado || Estado.Tiene(ContenidoReino.Reencuentro)) return "Quédate en el prado todo lo que quieras. Puedes volver al menú desde la pausa [Esc].";
            if (!Estado.Tiene(ContenidoReino.Prado)) return "Sigue el camino hacia el prado.";
            return "Camina por el prado.";
        }

        public override Vector3? Destino() => Completado ? (Vector3?)null : MundoReino.Suelo(MundoReino.Reencuentro);

        public override string[] Pistas() => new[] { "Camina hacia el centro del prado, donde la hierba brilla un poco." };

        void Update()
        {
            if (Sesion == null || !Sesion.Lista) return;
            if (siguiendo) { Acompanar(); return; }
            if (enCurso || !Sesion.Progreso.Tiene(ContenidoReino.A2) || Estado.Tiene(ContenidoReino.Reencuentro)) return;
            Vector3 p = Pos;
            if (!Estado.Tiene(ContenidoReino.Prado) && p.z > 812f)
            {
                Estado.Activar(ContenidoReino.Prado);
                musica.Ir(MusicaReencuentro.Fase.Llegada);
            }
            if (!Estado.Tiene(ContenidoReino.Prado) || Sesion.EnCinematica || Sesion.Hud.Modal) return;
            float d = DistanciaPlana(p, marca.position);
            quieta = (p - ultimaPos).sqrMagnitude < 0.0004f && d < 34f ? quieta + Time.deltaTime : 0f;
            ultimaPos = p;
            if (d < 7f || quieta > 6f) StartCoroutine(Secuencia());
        }

        /// <summary>Después del reencuentro: la perrita va a su lado, a veces se adelanta, nunca se aleja.</summary>
        void Acompanar()
        {
            if (!perrita.gameObject.activeSelf) return;
            Transform prota = Sesion.Protagonista.transform;
            Vector3 lado = prota.position + prota.right * 1.3f - prota.forward * 0.4f;
            float d = DistanciaPlana(perrita.transform.position, lado);
            if (d > 1.2f) perrita.IrA(MundoReino.Suelo(lado.x, lado.z), Mathf.Clamp(d * 1.2f, 1.2f, 6.5f));
            else if (perrita.Llego || d < 0.6f) perrita.Detener();
            perrita.Mirar(Sesion.Protagonista.HorizontalSpeed < 0.2f ? prota.position + Vector3.up * 1.4f : (Vector3?)null);
            perrita.ColaGuion = 0.9f;
            if (d > 40f) perrita.Colocar(MundoReino.Suelo(lado.x, lado.z), prota.rotation);
        }

        // ---------------------------------------------------------------- la secuencia

        void Camara(Vector3 pos, Vector3 mira, float fov = 50f)
        {
            Sesion.Encuadre.Mostrar(pos, mira);
            Sesion.Encuadre.Campo(fov);
        }

        IEnumerator Plano(float segundos, System.Func<float, (Vector3 pos, Vector3 mira, float fov)> plano)
        {
            for (float t = 0f; t < segundos; t += Time.deltaTime)
            {
                var c = plano(Mathf.Clamp01(t / segundos));
                Camara(c.pos, c.mira, c.fov);
                yield return null;
            }
        }

        static Vector3 Suave(Vector3 a, Vector3 b, float k) => Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, k));

        IEnumerator Secuencia()
        {
            enCurso = true;
            Sesion.EmpezarCinematica();
            Sesion.Hud.Habilitar(false);
            Sesion.Hud.OcultarObjetivo();
            var prota = Sesion.Protagonista;
            pose = PoseReencuentro.En(prota.transform);
            Vector3 punto = MundoReino.Suelo(marca.position.x, marca.position.z);
            Vector3 norte = Vector3.forward;
            Vector3 perritaFin = punto + norte * 0.62f;

            // 1. Ella camina sola hasta el claro y mira el horizonte.
            Paso = "llegada";
            prota.Guiar(true);
            Vector3 desde = prota.transform.position;
            Quaternion giro0 = prota.transform.rotation;
            float andar = Mathf.Max(1.5f, DistanciaPlana(desde, punto) / 1.3f);
            Vector3 camA = punto + new Vector3(4.5f, 1.9f, -6.5f);
            StartCoroutine(Plano(andar + 5f, k => (Suave(camA, punto + new Vector3(2.2f, 1.7f, -4.2f), k), punto + Vector3.up * 1.4f + norte * 30f, 46f)));
            for (float t = 0f; t < andar; t += Time.deltaTime)
            {
                float k = t / andar;
                Vector3 p = Vector3.Lerp(desde, punto, k);
                p.y = MundoReino.Suelo(p.x, p.z).y;
                Vector3 v = (punto - desde) / andar;
                prota.transform.SetPositionAndRotation(p, Quaternion.Slerp(giro0, Quaternion.LookRotation(norte), Mathf.SmoothStep(0, 1, k * 1.5f)));
                prota.VelocidadGuiada(v);
                yield return null;
            }
            prota.VelocidadGuiada(Vector3.zero);
            prota.transform.SetPositionAndRotation(punto, Quaternion.LookRotation(norte));
            yield return Esperar(5f);

            // 2. El horizonte. A lo lejos aparece una figura pequeña.
            Paso = "horizonte";
            Vector3 lejos = MundoReino.Suelo(aparicion.position.x, aparicion.position.z);
            perrita.gameObject.SetActive(true);
            perrita.Colocar(lejos, Quaternion.LookRotation(-norte));
            perrita.FijarPostura(PerritoReino.Postura.Sentada);
            perrita.Mirar(null);
            perrita.ColaGuion = 0.2f;
            Fijar(presencia, "_Presencia", 0f);
            musica.Ir(MusicaReencuentro.Fase.Aparicion);
            Vector3 hombro = punto + new Vector3(-0.9f, 1.75f, -1.6f);
            StartCoroutine(Animar(3f, k => Fijar(presencia, "_Presencia", k)));
            yield return Plano(6.5f, k => (hombro, Suave(punto + norte * 60f + Vector3.up * 3f, lejos + Vector3.up * 0.6f, k), Mathf.Lerp(42f, 24f, k)));

            // 3. La cámara se acerca despacio: es ella.
            Paso = "figura";
            yield return Plano(5.5f, k => (Suave(hombro + norte * 8f, lejos - norte * 9f + Vector3.up * 1.2f, k),
                lejos + Vector3.up * 0.5f, Mathf.Lerp(22f, 30f, k)));

            // 4. Reconoce a la protagonista: se pone de pie, levanta las orejas, la cola empieza a moverse.
            Paso = "reconoce";
            perrita.FijarPostura(PerritoReino.Postura.DePie);
            perrita.Mirar(punto + Vector3.up * 1.5f);
            Vector3 frente = lejos - norte * 3.2f + Vector3.up * 0.55f + Vector3.right * 0.8f;
            StartCoroutine(NombreEnElReencuentro.SusurrarPerrita(transform));
            yield return Plano(4.2f, k =>
            {
                perrita.ColaGuion = Mathf.Lerp(0.3f, 1.4f, k);
                return (Suave(frente, frente - norte * 0.6f, k), lejos + Vector3.up * 0.45f, 38f);
            });

            // 5. Echa a correr hacia ella. Ella se arrodilla y abre los brazos.
            Paso = "carrera";
            musica.Ir(MusicaReencuentro.Fase.Carrera);
            perrita.IrA(perritaFin, 7f);
            perrita.ColaGuion = 1.5f;
            float largo = DistanciaPlana(lejos, perritaFin) / 7f;
            float t0 = Time.time;
            bool arrodillada = false, brazos = false;
            while (!perrita.Llego && Time.time - t0 < largo + 6f)
            {
                float k = (Time.time - t0) / largo;
                Vector3 pp = perrita.transform.position;
                if (k < 0.45f)
                    Camara(pp + new Vector3(3.2f, 0.7f, 4.5f) + norte * 2f, pp + Vector3.up * 0.4f, 44f);
                else
                    Camara(punto + norte * 3.4f + new Vector3(1.6f, 1.05f, 0f), punto + Vector3.up * 1.05f - norte * 0.3f, 42f);
                if (!arrodillada && k > 0.45f) { pose.Poner(PoseReencuentro.Postura.Arrodillada); arrodillada = true; }
                if (!brazos && k > 0.7f) { pose.Poner(PoseReencuentro.Postura.BrazosAbiertos); brazos = true; }
                yield return null;
            }
            if (!brazos) pose.Poner(PoseReencuentro.Postura.BrazosAbiertos);
            perrita.Colocar(perritaFin, Quaternion.LookRotation(-norte));

            // 6. El abrazo.
            Paso = "abrazo";
            musica.Ir(MusicaReencuentro.Fase.Abrazo);
            pose.Poner(PoseReencuentro.Postura.Abrazo);
            perrita.FijarPostura(PerritoReino.Postura.DePie);
            perrita.Mirar(punto + Vector3.up * 1.2f);
            perrita.ColaGuion = 1.6f;
            Estado.Activar(ContenidoReino.Reencuentro);
            Vector3 lateral = punto + new Vector3(2.3f, 1.0f, 0.5f);
            yield return Plano(7.5f, k => (Suave(lateral, lateral + new Vector3(-0.5f, 0.05f, 0.35f), k), punto + Vector3.up * 0.75f + norte * 0.3f, 36f));

            // 7. La caricia. Se acurruca contra ella.
            Paso = "caricia";
            musica.Ir(MusicaReencuentro.Fase.Despues);
            pose.Poner(PoseReencuentro.Postura.Caricia);
            perrita.FijarPostura(PerritoReino.Postura.Tumbada);
            perrita.Colocar(punto + norte * 0.55f + Vector3.right * 0.25f, Quaternion.LookRotation(-norte + Vector3.right * 0.6f));
            perrita.ColaGuion = 0.9f;
            Vector3 cerca = punto + new Vector3(-1.6f, 0.75f, 1.6f);
            yield return Plano(8.5f, k => (Suave(cerca, cerca + new Vector3(0.25f, -0.05f, -0.25f), k), punto + Vector3.up * 0.5f + norte * 0.45f, 34f));

            // 8. Se levanta y corre un poco entre las flores; ella la sigue con la mirada.
            Paso = "juego";
            pose.Poner(PoseReencuentro.Postura.Arrodillada);
            perrita.FijarPostura(PerritoReino.Postura.DePie);
            perrita.Mirar(null);
            Vector3 c0 = punto + norte * 6f;
            float tj = 0f;
            Vector3 alto = punto + new Vector3(-5.5f, 2.6f, -4.5f);
            while (tj < 9f)
            {
                float a = tj / 9f * Mathf.PI * 2f - Mathf.PI * 0.5f;
                Vector3 meta = c0 + new Vector3(Mathf.Cos(a) * 5.5f, 0f, Mathf.Sin(a) * 4.5f);
                perrita.IrA(MundoReino.Suelo(meta.x, meta.z), 4.6f);
                perrita.ColaGuion = 1.4f;
                Vector3 local = prota.transform.InverseTransformPoint(perrita.transform.position);
                pose.GiroCabeza = Mathf.Lerp(pose.GiroCabeza, Mathf.Clamp(Mathf.Atan2(local.x, local.z) / 1.4f, -0.9f, 0.9f), Time.deltaTime * 3f);
                Camara(alto, Vector3.Lerp(punto, perrita.transform.position, 0.5f) + Vector3.up * 0.6f, 48f);
                tj += Time.deltaTime;
                yield return null;
            }
            perrita.IrA(punto + prota.transform.right * 1.2f + norte * 0.3f, 3f);
            yield return Plano(2.5f, k =>
            {
                pose.GiroCabeza = Mathf.Lerp(pose.GiroCabeza, 0.3f, k);
                return (alto, punto + Vector3.up * 0.8f, 48f);
            });

            // 9. Se levanta y caminan juntas. La cámara se aleja y se ve el reino entero.
            Paso = "paseo";
            pose.GiroCabeza = 0f;
            pose.Poner(PoseReencuentro.Postura.Normal);
            yield return Esperar(1.2f);
            musica.Ir(MusicaReencuentro.Fase.Creditos);
            Vector3 rumbo = (norte + Vector3.right * 0.25f).normalized;
            float paseo = 24f;
            Vector3 inicio = prota.transform.position;
            Vector3 camIni = punto - rumbo * 5f + Vector3.up * 2.2f;
            for (float t = 0f; t < paseo; t += Time.deltaTime)
            {
                float k = t / paseo;
                Vector3 p = inicio + rumbo * 1.15f * t;
                p.y = MundoReino.Suelo(p.x, p.z).y;
                prota.transform.SetPositionAndRotation(p, Quaternion.Slerp(prota.transform.rotation, Quaternion.LookRotation(rumbo), Time.deltaTime * 3f));
                prota.VelocidadGuiada(rumbo * 1.15f);
                Vector3 lado = p + Quaternion.LookRotation(rumbo) * new Vector3(1.2f, 0f, 0.2f + 0.3f * Mathf.Sin(t * 0.7f));
                perrita.IrA(MundoReino.Suelo(lado.x, lado.z), 1.4f);
                perrita.ColaGuion = 0.9f;
                // De detrás de ellas a una vista alta que abarca el prado, el jardín y el santuario al amanecer.
                float g = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k * 1.15f));
                Vector3 cam = Vector3.Lerp(camIni, punto + new Vector3(-70f, 95f, -150f), g);
                Vector3 mira = Vector3.Lerp(p + Vector3.up * 1f, punto + norte * 260f + Vector3.up * 20f, g);
                Camara(cam, mira, Mathf.Lerp(44f, 56f, g));
                if (t > paseo - 7f && Paso == "paseo") { Paso = "nombre"; StartCoroutine(NombreEnElReencuentro.NombreFinal(transform)); }
                yield return null;
            }
            prota.VelocidadGuiada(Vector3.zero);
            perrita.Detener();

            // 10. Créditos sobre el reino.
            Paso = "creditos";
            yield return Creditos();
            Paso = "fin";
            musica.Ir(MusicaReencuentro.Fase.Fin);
            Estado.Activar(ContenidoReino.Final);
            Sesion.Encuadre.Soltar();
            Sesion.Encuadre.Campo(50f);
            prota.Guiar(false);
            siguiendo = true;
            Sesion.Hud.Habilitar(true);
            Sesion.TerminarCinematica();
            enCurso = false;
            Sesion.RecordarObjetivo();
        }

        IEnumerator Creditos()
        {
            RectTransform lienzo = UiKit.Canvas(transform, "Creditos_Reino", 44);
            var velo = UiKit.FullScreen(lienzo, "Velo", new Color(1f, 0.95f, 0.86f, 0f));
            Image velImg = velo.GetComponent<Image>();
            var grupo = lienzo.gameObject.AddComponent<CanvasGroup>();
            grupo.blocksRaycasts = false;
            var texto = UiKit.Label(lienzo, "Texto", TextoCreditos(), 34, new Color(0.36f, 0.26f, 0.14f), TextAnchor.UpperCenter,
                new Vector2(0.5f, 0f), new Vector2(0f, -900f), new Vector2(1200f, 1800f));
            texto.font = EstiloHuellas.Texto;
            texto.lineSpacing = 1.25f;
            RectTransform rt = texto.rectTransform;
            // Un velo cálido sube sobre el paisaje; el texto sube despacio.
            float dura = 34f;
            for (float t = 0f; t < dura; t += Time.unscaledDeltaTime)
            {
                float k = t / dura;
                velImg.color = new Color(1f, 0.95f, 0.86f, Mathf.Lerp(0f, 0.72f, Mathf.Clamp01(t / 4f)) * Mathf.Clamp01((dura - t) / 4f + 0.25f));
                rt.anchoredPosition = new Vector2(0f, Mathf.Lerp(-900f, 2000f, k));
                grupo.alpha = Mathf.Clamp01((dura - t) / 3f);
                yield return null;
            }
            Destroy(lienzo.gameObject);
        }

        static string TextoCreditos()
        {
            var propio = Resources.Load<TextAsset>("Huellas/Creditos");
            if (propio != null) return propio.text;
            return "HUELLAS DE LUZ\n\n\nUna historia sobre el vínculo,\nel duelo y la esperanza.\n\n\n\n" +
                   "Tipografía\nCormorant Garamond\n© 2015 The Cormorant Project Authors\nSIL Open Font License 1.1\n\n\n\n" +
                   "Gracias por jugar.";
        }
    }
}
