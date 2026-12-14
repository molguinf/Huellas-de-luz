using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.Reino
{
    /// <summary>
    /// A1 · El Puente de las Estrellas. Al norte del Valle de los Encuentros, un puente pequeño cruza el abismo hacia el
    /// Jardín del Recuerdo, pero le faltan las piedras del centro. En el valle brillan tres fragmentos de luz (templete,
    /// mirador del oeste y orilla oeste del río): la protagonista los recoge (la acompañan flotando a su alrededor) y los
    /// coloca en los tres soportes de la cabeza del puente, en cualquier orden. Con los tres, los fragmentos suben y se
    /// vuelven estrellas, el puente se rehace piedra a piedra, la cascada de la isla empieza a caer y el paso se abre.
    /// Objetos: Z3_Valle/Acertijos/A1_FragmentoN, A1_SoporteN, A1_Puente y Z3_Valle/Agua/A1_Cascada.
    /// </summary>
    public class A1PuenteDeLasEstrellas : AcertijoReino
    {
        class Fragmento
        {
            public Transform raiz, brillo, halo;
            public Light luz;
            public Vector3 posInicial;
        }

        class Soporte
        {
            public Transform raiz, estrella;
            public List<Material> cuenco;
            public Light luz;
        }

        readonly Fragmento[] fragmentos = new Fragmento[3];
        readonly Soporte[] soportes = new Soporte[3];
        readonly List<Transform> piezas = new List<Transform>();
        readonly List<Vector3> piezasPos = new List<Vector3>();
        readonly List<Quaternion> piezasRot = new List<Quaternion>();
        readonly List<Transform> llevados = new List<Transform>();
        readonly List<Collider> bloqueos = new List<Collider>();
        Transform puente, cascada, camPuente, camSoportes, camCascada, estrellasCielo;
        List<Material> runas, aguaCascada;
        GameObject brumaCascada;
        bool reconstruyendo, vistoEnCurso;
        Vector3 escalaMolde = Vector3.one;
        GameObject molde;

        public override string Id => "A1";
        public override string Bandera => ContenidoReino.A1;
        public int Recogidos { get { int n = 0; for (int i = 1; i <= 3; i++) if (Estado.Tiene(ContenidoReino.A1Fragmento(i))) n++; return n; } }
        public int Colocados { get { int n = 0; for (int i = 1; i <= 3; i++) if (Estado.Tiene(ContenidoReino.A1Soporte(i))) n++; return n; } }
        public int Llevando => Recogidos - Colocados;
        public bool Reconstruyendo => reconstruyendo;
        public bool PasoAbierto => bloqueos.Count > 0 && !bloqueos[0].enabled;

        public override void Preparar()
        {
            Transform z3 = Sesion.Zona("Z3_Valle");
            Transform acertijos = Buscar(z3, "Acertijos");
            Transform camaras = Buscar(z3, "Camaras");
            for (int i = 0; i < 3; i++)
            {
                int n = i + 1;
                var f = new Fragmento { raiz = Buscar(acertijos, "A1_Fragmento" + n) };
                f.brillo = f.raiz.Find("Fragmento");
                f.halo = f.raiz.Find("Halo");
                Transform lt = f.raiz.Find("Luz");
                f.luz = lt != null ? lt.GetComponent<Light>() : null;
                f.posInicial = f.brillo.position;
                if (i == 0) { molde = Instantiate(f.brillo.gameObject, transform); molde.name = "Molde_Fragmento"; molde.SetActive(false); escalaMolde = f.brillo.lossyScale; }
                fragmentos[i] = f;
                var recoger = f.raiz.gameObject.AddComponent<AccionReino>();
                recoger.PuntoInteraccion = f.raiz.Find("PuntoInteraccion");
                recoger.Objeto = f.brillo;
                recoger.Radio = 2.6f;
                recoger.Texto = () => "Recoger el fragmento de luz";
                recoger.Condicion = s => !Estado.Tiene(ContenidoReino.A1Fragmento(n)) && !s.EnCinematica;
                recoger.Accion = s => StartCoroutine(Recoger(n));

                var s0 = new Soporte { raiz = Buscar(acertijos, "A1_Soporte" + n) };
                s0.estrella = s0.raiz.Find("Estrella");
                s0.cuenco = Propios(s0.raiz.Find("Cuenco"), "_Encendido");
                Transform ls = s0.raiz.Find("Luz");
                s0.luz = ls != null ? ls.GetComponent<Light>() : null;
                soportes[i] = s0;
                var colocar = s0.raiz.gameObject.AddComponent<AccionReino>();
                colocar.PuntoInteraccion = s0.raiz.Find("PuntoInteraccion");
                colocar.Objeto = s0.raiz.Find("Cuenco");
                colocar.Radio = 2.4f;
                colocar.Texto = () => Llevando > 0 ? "Colocar un fragmento de luz" : "Mirar el soporte vacío";
                colocar.Condicion = s => !Estado.Tiene(ContenidoReino.A1Soporte(n)) && !s.EnCinematica && !reconstruyendo;
                colocar.Accion = s =>
                {
                    if (Llevando > 0) StartCoroutine(Colocar(n));
                    else s.Hud.Avisar(Recogidos == 0
                        ? "Un soporte vacío, con un hueco del tamaño de un fragmento de luz. En el valle brilla algo parecido."
                        : "Hace falta otro fragmento de luz. Todavía quedan en el valle.");
                };
            }

            puente = Buscar(acertijos, "A1_Puente");
            Transform grupo = puente.Find("Piezas");
            foreach (Transform p in grupo) { piezas.Add(p); piezasPos.Add(p.localPosition); piezasRot.Add(p.localRotation); }
            foreach (string b in new[] { "Bloqueo_Sur", "Bloqueo_Norte" })
            {
                Transform t = puente.Find(b);
                if (t != null && t.TryGetComponent(out Collider c)) bloqueos.Add(c);
            }
            runas = Propios(puente.Find("Runas"), "_Encendido");
            Transform est = acertijos.Find("A1_EstrellasCielo");
            estrellasCielo = est;
            cascada = Buscar(z3, "Agua/A1_Cascada");
            aguaCascada = Propios(cascada, "_Presencia");
            Transform bruma = z3.Find("Agua/A1_Bruma");
            brumaCascada = bruma != null ? bruma.gameObject : null;
            camPuente = camaras.Find("A1_CAM_Puente");
            camSoportes = camaras.Find("A1_CAM_Soportes");
            camCascada = camaras.Find("A1_CAM_Cascada");
            Roto();
        }

        void Roto()
        {
            foreach (Transform p in piezas) p.gameObject.SetActive(false);
            foreach (Collider c in bloqueos) c.enabled = true;
            Fijar(runas, "_Encendido", 0f);
            Fijar(aguaCascada, "_Presencia", 0f);
            if (cascada != null) cascada.gameObject.SetActive(false);
            if (brumaCascada != null) brumaCascada.SetActive(false);
            if (estrellasCielo != null) estrellasCielo.gameObject.SetActive(false);
            foreach (Soporte s in soportes) { Fijar(s.cuenco, "_Encendido", 0f); Encender(s.luz, 0f); if (s.estrella != null) s.estrella.gameObject.SetActive(false); }
        }

        void Entero()
        {
            for (int i = 0; i < piezas.Count; i++)
            {
                piezas[i].gameObject.SetActive(true);
                piezas[i].localPosition = piezasPos[i];
                piezas[i].localRotation = piezasRot[i];
            }
            foreach (Collider c in bloqueos) c.enabled = false;
            Fijar(runas, "_Encendido", 1f);
            if (cascada != null) cascada.gameObject.SetActive(true);
            Fijar(aguaCascada, "_Presencia", 1f);
            if (brumaCascada != null) brumaCascada.SetActive(true);
            if (estrellasCielo != null) estrellasCielo.gameObject.SetActive(true);
            foreach (Soporte s in soportes) { Fijar(s.cuenco, "_Encendido", 0.6f); Encender(s.luz, 0.8f); if (s.estrella != null) s.estrella.gameObject.SetActive(false); }
        }

        public override void AplicarEstadoGuardado()
        {
            for (int i = 0; i < 3; i++)
            {
                int n = i + 1;
                if (Estado.Tiene(ContenidoReino.A1Fragmento(n))) fragmentos[i].raiz.Find("Fragmento").gameObject.SetActive(false);
                if (Estado.Tiene(ContenidoReino.A1Fragmento(n)))
                {
                    if (fragmentos[i].halo != null) fragmentos[i].halo.gameObject.SetActive(false);
                    Encender(fragmentos[i].luz, 0f);
                }
                if (Estado.Tiene(ContenidoReino.A1Soporte(n)) && !Completado) SoporteLleno(soportes[i], 1f);
            }
            if (Completado) { Entero(); return; }
            // Los fragmentos recogidos y no colocados vuelven a acompañarla.
            for (int k = 0; k < Llevando; k++) llevados.Add(NuevoAcompanante());
        }

        void SoporteLleno(Soporte s, float k)
        {
            Fijar(s.cuenco, "_Encendido", k);
            Encender(s.luz, 1.8f * k);
            if (s.estrella != null) { s.estrella.gameObject.SetActive(k > 0.01f); s.estrella.localScale = Vector3.one * Mathf.Max(0.01f, k); }
        }

        // ---------------------------------------------------------------- llevar fragmentos

        Transform NuevoAcompanante()
        {
            // Una copia luminosa pequeña que orbita a la protagonista: el fragmento original queda en su pedestal apagado.
            GameObject go = Instantiate(molde);
            go.name = "Fragmento_Llevado";
            go.SetActive(true);
            go.transform.localScale = escalaMolde * 0.55f;
            foreach (Collider c in go.GetComponentsInChildren<Collider>()) Destroy(c);
            var l = new GameObject("Luz").AddComponent<Light>();
            l.transform.SetParent(go.transform, false);
            l.type = LightType.Point;
            l.range = 4f;
            l.intensity = 0.8f;
            l.color = new Color(1f, 0.88f, 0.7f);
            l.shadows = LightShadows.None;
            return go.transform;
        }

        void Update()
        {
            if (llevados.Count == 0 || Sesion == null || Sesion.Protagonista == null) return;
            Vector3 c = Sesion.Protagonista.transform.position + Vector3.up * 1.55f;
            for (int i = 0; i < llevados.Count; i++)
            {
                if (llevados[i] == null) continue;
                float a = Time.time * 1.4f + i * Mathf.PI * 2f / Mathf.Max(1, llevados.Count);
                Vector3 meta = c + new Vector3(Mathf.Cos(a) * 0.75f, 0.15f * Mathf.Sin(Time.time * 2.1f + i), Mathf.Sin(a) * 0.75f);
                llevados[i].position = Vector3.Lerp(llevados[i].position, meta, 1f - Mathf.Exp(-Time.deltaTime * 6f));
                llevados[i].Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
            }
        }

        void LateUpdate()
        {
            if (Sesion == null || !Sesion.Lista || Completado || Estado.Tiene(ContenidoReino.A1Visto) || vistoEnCurso) return;
            if (DistanciaPlana(Pos, MundoReino.Suelo(0f, 628f)) < 14f && !Sesion.EnCinematica) StartCoroutine(VerPuente());
        }

        IEnumerator VerPuente()
        {
            vistoEnCurso = true;
            Sesion.EmpezarCinematica();
            Encuadrar(camPuente);
            yield return Esperar(3.2f);
            Sesion.Encuadre.Soltar();
            Sesion.TerminarCinematica();
            Estado.Activar(ContenidoReino.A1Visto);
            vistoEnCurso = false;
        }

        IEnumerator Recoger(int n)
        {
            Fragmento f = fragmentos[n - 1];
            Sesion.EmpezarCinematica();
            SonidosReino.Tocar("semilla");
            Transform acompanante = NuevoAcompanante();
            acompanante.position = f.brillo.position;
            float luz0 = f.luz != null ? f.luz.intensity : 0f;
            Vector3 desde = f.brillo.position;
            Vector3 halo0 = f.halo != null ? f.halo.localScale : Vector3.one;
            yield return Animar(1.1f, k =>
            {
                Vector3 meta = Sesion.Protagonista.transform.position + Vector3.up * 1.6f;
                acompanante.position = Vector3.Lerp(desde, meta, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.2f;
                f.brillo.localScale = Vector3.one * Mathf.Max(0.01f, 1f - k);
                Encender(f.luz, luz0 * (1f - k));
                if (f.halo != null) f.halo.localScale = halo0 * Mathf.Max(0.01f, 1f - k);
            });
            f.brillo.gameObject.SetActive(false);
            if (f.halo != null) f.halo.gameObject.SetActive(false);
            llevados.Add(acompanante);
            Estado.Activar(ContenidoReino.A1Fragmento(n));
            Sesion.TerminarCinematica();
            int r = Recogidos;
            Sesion.Hud.Avisar(r < 3 ? $"Fragmento de luz recogido ({r}/3). Te acompaña flotando a tu lado."
                : "Tienes los tres fragmentos de luz. Llévalos a los soportes del puente del norte.");
        }

        IEnumerator Colocar(int n)
        {
            Soporte s = soportes[n - 1];
            Sesion.EmpezarCinematica();
            Transform lleva = llevados.Count > 0 ? llevados[llevados.Count - 1] : null;
            if (lleva != null) llevados.RemoveAt(llevados.Count - 1);
            Vector3 desde = lleva != null ? lleva.position : s.raiz.position + Vector3.up * 2f;
            Vector3 hasta = s.estrella != null ? s.estrella.position : s.raiz.position + Vector3.up * 1.3f;
            SonidosReino.Tocar("lirio");
            yield return Animar(0.9f, k =>
            {
                if (lleva != null) lleva.position = Vector3.Lerp(desde, hasta, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.6f;
            });
            if (lleva != null) Destroy(lleva.gameObject);
            yield return Animar(0.8f, k => SoporteLleno(s, k));
            Estado.Activar(ContenidoReino.A1Soporte(n));
            if (Colocados == 3) yield return Reconstruir();
            else Sesion.Hud.Avisar($"El soporte se enciende ({Colocados}/3).");
            Sesion.TerminarCinematica();
        }

        IEnumerator Reconstruir()
        {
            reconstruyendo = true;
            Encuadrar(camSoportes);
            yield return Esperar(0.8f);
            SonidosReino.Tocar("despertar");
            // Los tres fragmentos suben y se vuelven estrellas sobre el puente.
            var desde = new Vector3[3];
            for (int i = 0; i < 3; i++) desde[i] = soportes[i].estrella != null ? soportes[i].estrella.position : soportes[i].raiz.position;
            Vector3[] cielo = new Vector3[3];
            for (int i = 0; i < 3; i++) cielo[i] = new Vector3(-6f + 6f * i, MundoReino.CotaA1Sur + 14f + (i == 1 ? 3f : 0f), MundoReino.PuenteA1Z0 + 14f + 4f * i);
            yield return Animar(2.4f, k =>
            {
                for (int i = 0; i < 3; i++)
                {
                    Transform e = soportes[i].estrella;
                    if (e == null) continue;
                    e.position = Vector3.Lerp(desde[i], cielo[i], k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 2f;
                    e.localScale = Vector3.one * (1f + 0.6f * k);
                }
            });
            if (estrellasCielo != null) estrellasCielo.gameObject.SetActive(true);
            foreach (Soporte s in soportes) if (s.estrella != null) s.estrella.gameObject.SetActive(false);
            Encuadrar(camPuente);
            yield return Esperar(0.6f);
            // El puente se rehace piedra a piedra, de sur a norte: cada piedra sube del abismo y encaja.
            SonidosReino.Tocar("crecer");
            for (int i = 0; i < piezas.Count; i++)
            {
                StartCoroutine(Subir(piezas[i], piezasPos[i], piezasRot[i], i));
                yield return Esperar(0.16f);
            }
            yield return Esperar(1.4f);
            yield return Animar(1.2f, k => Fijar(runas, "_Encendido", k));
            foreach (Collider c in bloqueos) c.enabled = false;
            // Se activa la cascada de la isla.
            Encuadrar(camCascada);
            SonidosReino.Tocar("agua");
            if (cascada != null) cascada.gameObject.SetActive(true);
            if (brumaCascada != null) brumaCascada.SetActive(true);
            yield return Animar(2.6f, k => Fijar(aguaCascada, "_Presencia", k));
            Estado.Activar(ContenidoReino.A1);
            yield return Esperar(1.2f);
            Entero();
            Sesion.Encuadre.Soltar();
            reconstruyendo = false;
            Sesion.Hud.Avisar("El puente de las estrellas está entero. El Jardín del Recuerdo te espera al otro lado.");
        }

        IEnumerator Subir(Transform p, Vector3 pos, Quaternion rot, int i)
        {
            p.gameObject.SetActive(true);
            Vector3 abajo = pos + Vector3.down * (9f + 2f * (i % 3)) + Vector3.right * ((i % 2 == 0 ? 1f : -1f) * 1.5f);
            Quaternion giro = rot * Quaternion.Euler(25f * (i % 2 == 0 ? 1 : -1), 40f, 15f);
            Collider[] cols = p.GetComponentsInChildren<Collider>();
            foreach (Collider c in cols) c.enabled = false;
            yield return Animar(1.2f, k =>
            {
                p.localPosition = Vector3.Lerp(abajo, pos, k);
                p.localRotation = Quaternion.Slerp(giro, rot, k);
            });
            foreach (Collider c in cols) c.enabled = true;
        }

        public override string Objetivo()
        {
            if (Completado) return "Cruza el puente de las estrellas hacia el Jardín del Recuerdo.";
            int r = Recogidos, c = Colocados;
            if (!Estado.Tiene(ContenidoReino.A1Visto) && r == 0) return "Recorre el Valle de los Encuentros hasta el puente del norte.";
            if (r < 3) return $"Busca los fragmentos de luz del valle ({r}/3) y llévalos a los soportes del puente ({c}/3).";
            return $"Coloca los fragmentos de luz en los soportes del puente ({c}/3).";
        }

        public override Vector3? Destino()
        {
            if (Completado) return MundoReino.Suelo(0f, MundoReino.PuenteA1Z1 + 6f);
            if (!Estado.Tiene(ContenidoReino.A1Visto) && Recogidos == 0) return MundoReino.Suelo(0f, 628f);
            Vector3 pos = Pos;
            Vector3? frag = null;
            float d = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                if (Estado.Tiene(ContenidoReino.A1Fragmento(i + 1))) continue;
                Transform pi = fragmentos[i].raiz.Find("PuntoInteraccion");
                Vector3 p = pi != null ? pi.position : fragmentos[i].raiz.position;
                float e = DistanciaPlana(p, pos);
                if (e < d) { d = e; frag = p; }
            }
            Vector3? soporte = null;
            float ds = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                if (Estado.Tiene(ContenidoReino.A1Soporte(i + 1))) continue;
                Transform pi = soportes[i].raiz.Find("PuntoInteraccion");
                Vector3 p = pi != null ? pi.position : soportes[i].raiz.position;
                float e = DistanciaPlana(p, pos);
                if (e < ds) { ds = e; soporte = p; }
            }
            if (Llevando > 0 && (frag == null || ds < d)) return soporte;
            return frag ?? soporte;
        }

        public override string[] Pistas() => new[]
        {
            "Los fragmentos brillan en el templete blanco del este, en el mirador de la terraza del oeste y en la orilla oeste del río.",
            "Recoge un fragmento con E y llévalo a cualquiera de los tres soportes junto al puente del norte.",
        };
    }
}
