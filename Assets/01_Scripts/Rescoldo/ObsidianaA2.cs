using System;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HuellasDeLuz.Rescoldo
{
    public sealed class ObsidianaA2 : MonoBehaviour
    {
        internal const string VeraVista = "rescoldo.a2.vera";
        const string Limpieza = "rescoldo.a2.paneles", Miradas = "rescoldo.a2.miradas";
        static readonly Vector3 O = PasoRescoldo.Entrada;
        static readonly string[] Recuerdos = {
            "De niña te brillaban los ojos cuando venías a enseñarme una piedra nueva.",
            "Cuando enfermé, te sentabas conmigo y me dabas de beber. Yo veía cómo me cuidabas.",
            "La última noche te quedaste dormida a mi lado, con tu mano todavía sobre la mía."
        };
        readonly GameObject[,] tapas = new GameObject[3, 3];
        readonly Renderer[,] esquirlas = new Renderer[3, 3];
        readonly Vector3[,] paneles = new Vector3[3, 3];
        readonly Vector3[] sillas = new Vector3[3];
        readonly Renderer[] señalesSilla = new Renderer[3];
        PasoRescoldo paso;
        CinemachineCamera camara;
        Transform vera, padre, veraVelada, veraDescubierta;
        GameObject veta, jardin;
        Material vidrio, ceniza, reflejo;
        AudioSource audioLocal;
        AudioClip eco;
        int ayuda, estadoAyuda = -1, mirando = -1;
        bool rearmar;
        float giro, cabeceo, encuadre, proximaAyuda, avanceVeta;

        ProgresoRescoldo Estado => paso.Estado;
        RescoldoSesion Sesion => paso.Sesion;
        int Escena => Mathf.Clamp(Estado.Valor(Miradas), 0, 3);
        bool Resuelto => Estado.Tiene(PasoRescoldo.A2);
        bool Conocio => Estado.Tiene(VeraVista);
        static Vector3 P(float x, float z) => O + new Vector3(x, 0f, z);

        public void Conectar(PasoRescoldo enlace)
        {
            paso = enlace;
            vidrio = paso.MaterialNuevo("Obsidiana pulida", new Color(.085f, .07f, .12f), .86f);
            ceniza = paso.MaterialNuevo("Polvo de la cantera", new Color(.36f, .32f, .35f), .05f);
            reflejo = paso.MaterialNuevo("Esquirla encendida", new Color(.16f, .10f, .15f), .91f, new Color(.12f, .040f, .035f));
            paso.Plataforma(transform, "Terraza de observación", P(12f, 6f), new Vector2(28f, 24f));
            Vector3 v = P(3f, -2f);
            vera = new GameObject("Vera").transform;
            vera.SetParent(transform, false);
            vera.position = v;
            veraVelada = EsculpirAlma(vera, "Vera · con velo", false, true);
            veraDescubierta = EsculpirAlma(vera, "Vera · rostro descubierto", false, false);
            paso.Accion(transform, v + Vector3.left * .55f, () => "Hablar con Vera", Hablar);
            padre = EsculpirAlma(transform, "Recuerdo del padre de Vera", true, false);
            padre.rotation = Quaternion.LookRotation(Vector3.right);
            for (int i = 0; i < 3; i++) CrearMirada(i);
            camara = new GameObject("CM Mirada de Vera").AddComponent<CinemachineCamera>();
            camara.transform.SetParent(transform, false);
            camara.Priority = -25;
            audioLocal = gameObject.AddComponent<AudioSource>();
            eco = paso.Tono("Resonancia de vidrio", 392f, 1.2f, .03f);

            veta = new GameObject("Veta de brasas").gameObject;
            veta.transform.SetParent(transform);
            Vector3[] puente = RescoldoMapa.Puente_Veta;
            for (int i = puente.Length - 1; i > 0; i--)
                for (int j = 0; j < 20; j++)
                {
                    Vector3 a = Vector3.Lerp(puente[i], puente[i - 1], j / 20f) + Vector3.up * .13f;
                    Vector3 b = Vector3.Lerp(puente[i], puente[i - 1], (j + 1) / 20f) + Vector3.up * .13f;
                    paso.Linea(veta.transform, a, b, paso.Brasa, .15f);
                }
            // El jardín queda al final del sendero de esquirlas de la terraza.
            jardin = new GameObject("Jardín de Vidrio");
            jardin.transform.SetParent(transform);
            paso.Plataforma(jardin.transform, "Repisa de vidrio", P(18f, 20f) + Vector3.up * .07f, new Vector2(8f, 8f));
            for (int i = 0; i < 11; i++)
            {
                float a = i * 2.39996f;
                Vector3 p = P(18f + Mathf.Sin(a) * (2f + (i % 3) * .3f), 20f + Mathf.Cos(a) * 2.7f) + Vector3.up * .07f;
                var cristal = paso.Pieza(jardin.transform, "Vidrio negro", p + Vector3.up * .52f,
                    new Vector3(.23f,.91f + (i % 4) * .25f,.31f), i % 3 == 0 ? reflejo : vidrio);
                cristal.rotation = Quaternion.Euler(9f * Mathf.Sin(a), 22f * i, 15f * Mathf.Cos(a));
            }
            Vector3 ciro = P(20.5f, 20.3f) + Vector3.up*.07f;
            paso.Figura(jardin.transform,"Ciro",ciro,new Color(.17f,.26f,.29f),false);
            paso.Accion(jardin.transform,ciro+Vector3.left*.65f,() => "Hablar con Ciro",HablarCiro);
            paso.Accion(transform, P(21f, 13f), () => "Descender por el tobogán de la cantera",
                paso.BajarCantera, () => Resuelto && !Estado.Tiene(PasoRescoldo.A3));
            if (Resuelto) avanceVeta = veta.transform.childCount;
        }

        Transform EsculpirAlma(Transform raiz, string nombre, bool sentado, bool velo)
        {
            var figura = new GameObject(nombre).transform;
            figura.SetParent(raiz, false);
            var m = new ModeloAmparo.Malla();
            Color tela = sentado ? new Color(.24f, .34f, .42f) : new Color(.34f, .19f, .30f);
            Color forro = sentado ? new Color(.50f, .63f, .68f) : new Color(.56f, .39f, .45f);
            Color hilo = sentado ? new Color(.68f, .84f, .87f) : new Color(.76f, .60f, .54f);
            float altura = sentado ? 1.18f : 1.55f;
            float cadera = sentado ? .53f : .10f;
            float hombro = altura - .29f;
            m.Revolucion(Vector3.zero, Quaternion.identity, new[] {
                new Vector2(sentado ? .22f : .30f, cadera), new Vector2(.24f, altura - .59f),
                new Vector2(.20f, altura - .36f), new Vector2(.12f, altura - .18f)
            }, tela, 17, ovalZ: .65f, ondula: (i, a) => 1f + .09f * Mathf.Cos(a * 5f));
            m.Revolucion(Vector3.zero, Quaternion.identity, new[] {
                new Vector2(.24f, hombro - .14f), new Vector2(.247f, hombro - .11f),
                new Vector2(.21f, hombro - .025f), new Vector2(.105f, hombro + .11f)
            }, forro, 19, ovalZ: .7f, abertura: .25f);
            m.Elipsoide(new Vector3(0, altura, -.025f), new Vector3(.146f,.173f,.131f), tela * .66f, 16);
            m.Elipsoide(new Vector3(0, altura-.014f, .055f), new Vector3(.107f,.126f,.087f), ModeloAmparo.Rostro, 16);
            if (velo)
                m.Elipsoide(new Vector3(0, altura-.045f, .112f), new Vector3(.121f,.124f,.062f), forro, 16,
                    giro: Quaternion.Euler(0, 0, -16f));
            for (int lado = -1; lado <= 1; lado += 2)
            {
                var hombroLocal = new Vector3(lado * .19f, hombro, 0);
                var codo = new Vector3(lado * .24f, hombro - .22f, .075f);
                var mano = velo && lado < 0 ? new Vector3(-.085f, altura-.09f, .18f)
                    : new Vector3(lado * .14f, hombro - .36f, sentado ? .28f : .13f);
                m.Tubo(hombroLocal, codo, .080f, .057f, tela, 10);
                m.Tubo(codo, mano, .06f, .037f, tela, 10);
                m.Elipsoide(mano, new Vector3(.039f,.050f,.032f), forro, 10);
                if (!velo)
                    m.Elipsoide(new Vector3(lado*.039f, altura+.002f, .136f), new Vector3(.014f,.009f,.008f),
                        sentado ? hilo : ModeloAmparo.Ojos, 9, 5, .58f);
                if (sentado)
                {
                    var rodilla = new Vector3(lado * .113f, .46f, .35f);
                    m.Tubo(new Vector3(lado*.11f,.56f,.03f), rodilla, .102f, .082f, tela, 11);
                    m.Tubo(rodilla, new Vector3(lado*.113f,.105f,.38f), .077f,.053f,tela, 11);
                }
                m.Elipsoide(new Vector3(lado*.11f,.07f,sentado ? .42f : .075f), new Vector3(.067f,.072f,.117f), tela * .65f, 11);
            }
            m.Elipsoide(new Vector3(0,hombro-.09f,.17f), new Vector3(.034f,.038f,.014f), hilo, 10, 6, sentado ? .45f : .18f);
            paso.MallaAlma(figura, m);
            return figura;
        }

        void HablarCiro()
        {
            if (Estado.Tiene(ExtrasRescoldo.Flor))
            {
                Sesion.Hud.AbrirDialogo("Ciro",new[] { "Lía puede quedarse con la flor. El escalón ya hizo su trabajo." },null);
                return;
            }
            if (!Estado.Tiene(ExtrasRescoldo.Trozo))
            {
                Sesion.Hud.AbrirDialogo("Ciro",new[] { "La obsidiana recuerda la brasa que la calentó. Si encuentras un trozo del escalón de Lía, tráemelo." },null);
                return;
            }
            Sesion.Hud.AbrirDialogo("Ciro",new[] { "De esta piedra puedo hacer algo que Lía no tenga que cargar.",
                "Llévale la flor cuando la veas al Pie de la Escala." }, () => Estado.Activar(ExtrasRescoldo.Flor));
        }

        void CrearMirada(int escena)
        {
            sillas[escena] = P(4.5f, escena * 7f);
            Vector3 silla = sillas[escena];
            paso.Pieza(transform, "Asiento gastado", silla - Vector3.right * .85f + Vector3.up * .45f,
                new Vector3(.50f,.18f,.56f), paso.Piedra, true);
            paso.Pieza(transform, "Respaldo", silla - Vector3.right * 1.1f + Vector3.up * .67f,
                new Vector3(.14f,.68f,.56f), paso.Piedra, true);
            señalesSilla[escena] = paso.Pieza(transform, "Brasa del asiento", silla - Vector3.right * 1.04f + Vector3.up * 1.02f,
                Vector3.one * .12f, paso.Brasa, false, PrimitiveType.Sphere).GetComponent<Renderer>();

            for (int pieza = 0; pieza < 3; pieza++)
            {
                int indice = pieza;
                float distancia = 5.1f + pieza * 1.9f;
                float centro = (pieza - 1) * .76f;
                Vector3 p = silla + Vector3.right * distancia + Vector3.forward * centro * distancia / 6.3f;
                paneles[escena, pieza] = p - Vector3.right * .79f;
                float alto = 2.27f * distancia / 7f, ancho = .87f * distancia / 6.3f;
                Vector3 medio = p + Vector3.up * 1.5f;
                esquirlas[escena, pieza] = paso.Pieza(transform, "Esquirla de obsidiana", medio,
                    new Vector3(.19f, alto, ancho), vidrio).GetComponent<Renderer>();
                tapas[escena, pieza] = paso.Pieza(transform, "Costra de ceniza", medio - Vector3.right * .124f,
                    new Vector3(.09f, alto * 1.017f, ancho * 1.017f), ceniza).gameObject;
                var grabado = new GameObject("Grabado");
                grabado.transform.SetParent(esquirlas[escena, pieza].transform.parent, false);
                grabado.transform.position = medio;
                foreach (Vector2[] linea in Dibujo(escena))
                    for (int j = 1; j < linea.Length; j++)
                        Grabar(grabado.transform, silla, distancia - .112f, centro, linea[j-1], linea[j]);
                grabado.transform.SetParent(esquirlas[escena,pieza].transform, true);
                paso.Accion(transform, paneles[escena, pieza], () => "Apartar la ceniza de la esquirla",
                    () => Limpiar(escena, indice), () => Conocio && Escena == escena && !Limpio(escena, indice));
            }
        }

        void Grabar(Transform raiz, Vector3 silla, float distancia, float centro, Vector2 a, Vector2 b)
        {
            float minimo = centro - .405f, maximo = centro + .405f;
            float delta = b.x - a.x;
            if (Mathf.Abs(delta) < .0001f && (a.x < minimo || a.x > maximo)) return;
            float desde = 0f, hasta = 1f;
            if (Mathf.Abs(delta) >= .0001f)
            {
                float t0 = (minimo - a.x) / delta, t1 = (maximo - a.x) / delta;
                desde = Mathf.Max(0f, Mathf.Min(t0, t1));
                hasta = Mathf.Min(1f, Mathf.Max(t0, t1));
            }
            if (desde >= hasta) return;
            Vector3 Proyectar(Vector2 uv) => silla + Vector3.right * distancia + Vector3.up * (1.55f + uv.y * distancia / 6.3f)
                + Vector3.forward * (uv.x * distancia / 6.3f);
            paso.Linea(raiz, Proyectar(Vector2.Lerp(a, b, desde)), Proyectar(Vector2.Lerp(a, b, hasta)), paso.Brasa, .036f);
        }

        static IEnumerable<Vector2[]> Dibujo(int escena)
        {
            // Contornos trazados para el único punto de vista. Los fragmentos están a profundidades distintas.
            Vector2[] Trazo(params float[] coordenadas)
            {
                var p = new Vector2[coordenadas.Length / 2];
                for (int i = 0; i < p.Length; i++) p[i] = new Vector2(coordenadas[i * 2], coordenadas[i * 2 + 1]);
                return p;
            }
            if (escena == 0)
            {
                yield return Trazo(-.89f,-.51f, -.28f,-.51f, .23f,-.51f, .95f,-.51f);
                yield return Trazo(-.75f,-.50f,-.61f,-.34f,-.43f,-.50f,-.47f,-.22f,-.52f,-.10f,-.42f,.03f,
                    -.45f,.20f,-.59f,.28f,-.73f,.17f,-.74f,.02f,-.64f,-.07f,-.76f,-.23f,-.75f,-.50f);
                yield return Trazo(-.63f,-.14f,-.31f,-.20f,-.05f,-.02f,.24f,.36f,.67f,.56f,.96f,.30f,.60f,.04f,.24f,.36f);
                yield return Trazo(.60f,.04f,.81f,-.16f,1.04f,-.27f);
            }
            else if (escena == 1)
            {
                yield return Trazo(-1.05f,-.51f,-1.05f,-.03f,-.89f,.02f,-.86f,-.24f,.76f,-.24f,.92f,-.36f,.92f,-.52f);
                yield return Trazo(-.88f,-.15f,-.65f,.03f,-.44f,-.04f,-.32f,-.20f,.45f,-.20f);
                yield return Trazo(.78f,-.22f,.48f,.09f,.31f,.13f,.27f,.29f,.39f,.43f,.58f,.39f,.64f,.23f,.57f,.13f,
                    .70f,.02f,.93f,-.22f);
                yield return Trazo(.57f,.05f,.24f,-.02f,-.01f,.10f,-.19f,.10f,-.17f,-.08f,.08f,-.08f,.24f,-.02f);
            }
            else
            {
                yield return Trazo(-1.03f,-.55f,-1.03f,-.12f,-.84f,-.12f,-.84f,-.35f,.64f,-.35f,.64f,-.55f);
                yield return Trazo(-.85f,-.25f,-.67f,-.10f,-.47f,-.13f,-.35f,-.26f,.53f,-.27f);
                yield return Trazo(.37f,-.55f,.43f,-.36f,.30f,-.21f,.36f,-.10f,.54f,-.06f,.65f,-.16f,.64f,-.29f,.89f,-.36f,1f,-.55f,.37f,-.55f);
                yield return Trazo(-.08f,.17f,-.08f,.54f,.38f,.54f,.38f,.17f,-.08f,.17f,.14f,.17f,.14f,.54f);
            }
        }

        void Hablar()
        {
            if (Resuelto)
            {
                Sesion.Hud.AbrirDialogo("Vera", new[] { "Mira cómo vuelve a correr. Bastián podrá encender la Fragua cuando vuelva el aire." }, null);
            }
            else if (Escena == 3)
            {
                Sesion.Hud.AbrirConversacion(new[]
                {
                    new LineaRescoldo("Vera", "Pensé que él solo veía lo que me faltaba hacer. Desde su silla se acordaba de mí."),
                    new LineaRescoldo("Vera", "La veta está bajo la ceniza que tiré. La voy a sacar. Y toma mi cadena."),
                    new LineaRescoldo("Vera", "Vuelve por los puentes. Desde Las Celdas, la Cornisa del Viento te llevará a Damián.")
                }, () => { Estado.Activar(PasoRescoldo.A2); audioLocal.PlayOneShot(eco, .65f); });
            }
            else
            {
                Sesion.Hud.AbrirDialogo("Vera", Conocio
                    ? new[] { "La figura junto a la silla es el recuerdo de mi padre. Limpia las tres esquirlas y mira desde su sitio." }
                    : new[] { "Soy Vera. Desde que murió mi padre, me cubro la cara cuando paso por estos vidrios.", "Los tapé con ceniza. Cada silla guarda un recuerdo suyo. Limpia las tres esquirlas y mira desde donde él se sentaba." },
                    () => Estado.Activar(VeraVista));
            }
        }

        bool Limpio(int escena, int pieza) => (Estado.Valor(Limpieza) & (1 << (escena * 3 + pieza))) != 0;
        bool Completa(int escena) => Limpio(escena, 0) && Limpio(escena, 1) && Limpio(escena, 2);
        void Limpiar(int escena, int pieza)
        {
            Estado.PonerValor(Limpieza, Estado.Valor(Limpieza) | (1 << (escena * 3 + pieza)));
            audioLocal.PlayOneShot(eco, .35f);
        }

        public void Restaurar()
        {
            for (int i = 0; i < 3; i++)
            {
                for (int j = 0; j < 3; j++)
                    tapas[i,j].SetActive(!Resuelto && !Limpio(i,j));
            }
            padre.gameObject.SetActive(Conocio && Escena < 3);
            if (Conocio && Escena < 3) padre.position = sillas[Escena] - Vector3.right * .84f;
            veraVelada.gameObject.SetActive(!Resuelto);
            veraDescubierta.gameObject.SetActive(Resuelto);
            veta.SetActive(Resuelto);
            jardin.SetActive(Resuelto);
        }

        public Vector3 Destino()
        {
            if (!Conocio || Escena == 3) return vera.position - Vector3.right;
            for (int i = 0; i < 3; i++) if (!Limpio(Escena, i)) return paneles[Escena, i];
            return sillas[Escena];
        }

        public string Objetivo()
        {
            if (!Conocio) return "Busca a Vera en la terraza de la cantera.";
            if (Escena == 3) return "Vuelve con Vera y cuéntale lo que viste.";
            if (!Completa(Escena)) return $"Mirada {Escena + 1}/3 · Aparta la ceniza de las tres esquirlas [E].";
            return $"Mirada {Escena + 1}/3 · Acércate a la silla y reúne el dibujo con el ratón.";
        }

        public void Ayuda()
        {
            if (estadoAyuda != Escena) { estadoAyuda = Escena; ayuda = 0; }
            string[] pistas = { "Busca los bordes de vidrio bajo la ceniza.", "Las tres marcas son partes del mismo recuerdo. Se encuentran a distintas distancias.",
                "Desde la silla, gira la mirada hacia las tres esquirlas hasta que coincidan." };
            Sesion.Hud.Avisar(!Conocio ? "Vera está junto al comienzo de la terraza." : pistas[Mathf.Min(ayuda++, 2)]);
        }

        void Update()
        {
            if (paso == null || !Sesion.Lista) return;
            if (Resuelto)
            {
                avanceVeta = Mathf.MoveTowards(avanceVeta, veta.transform.childCount, Time.deltaTime * 19f);
                for (int i = 0; i < veta.transform.childCount; i++)
                    veta.transform.GetChild(i).gameObject.SetActive(i < avanceVeta);
            }
            Vector3 p = Sesion.Protagonista.transform.position;
            Vector3 aVera = p - vera.position;
            aVera.y = 0f;
            if (aVera.sqrMagnitude > .2f && aVera.sqrMagnitude < 70f)
                vera.rotation = Quaternion.RotateTowards(vera.rotation, Quaternion.LookRotation(aVera), Time.deltaTime * 42f);
            if (mirando >= 0) { GirarMirada(); return; }
            if (Escena == 3 || Sesion.Hud.Modal || Sesion.EnCinematica) return;
            float d = Vector3.Distance(p, sillas[Escena]);
            for (int i = 0; i < 3; i++)
            {
                señalesSilla[i].enabled = Conocio && i == Escena;
                for (int j = 0; j < 3; j++) esquirlas[i,j].sharedMaterial = i == Escena && d < 4f ? reflejo : vidrio;
            }
            if (d > 1.6f) rearmar = false;
            if (d <= 1.5f && !rearmar && Completa(Escena) && Sesion.Protagonista.IsGrounded) IniciarMirada();
            if (Conocio && d < 17f && Time.time > proximaAyuda)
            {
                if (proximaAyuda > 0f) Ayuda();
                proximaAyuda = Time.time + 45f;
            }
        }

        void IniciarMirada()
        {
            mirando = Escena;
            encuadre = Time.time;
            cabeceo = 0f;
            Vector3 dir = Camera.main != null ? Camera.main.transform.forward : Vector3.forward;
            giro = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            camara.transform.SetPositionAndRotation(sillas[mirando] + Vector3.up * 1.55f, Quaternion.Euler(0,giro,0));
            camara.Priority = 60;
            Sesion.EnCinematica = true;
            Sesion.AplicarBloqueos();
            Sesion.Hud.Avisar("Mueve el ratón para reunir el grabado · [Esc] Volver");
        }

        void GirarMirada()
        {
            var teclado = Keyboard.current;
            if (teclado != null && (teclado.escapeKey.wasPressedThisFrame || teclado.sKey.wasPressedThisFrame))
            { SalirMirada(); return; }
            Vector2 delta = Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
            giro += delta.x * .16f;
            cabeceo = Mathf.Clamp(cabeceo - delta.y * .16f, -55, 55);
            camara.transform.rotation = Quaternion.Euler(cabeceo, giro, 0);
            if (teclado != null && teclado.qKey.wasPressedThisFrame)
            {
                float angulo = Vector3.Angle(camara.transform.forward, Vector3.right);
                Sesion.Hud.Avisar(angulo < 25f ? "El medallón late con fuerza." : "Gira lentamente hacia los reflejos cálidos.");
                audioLocal.PlayOneShot(eco, angulo < 25f ? .6f : .19f);
            }
            if (Time.time < encuadre + 1f || Vector3.Angle(camara.transform.forward, Vector3.right) >= 12f) return;
            int numero = mirando + 1;
            SalirMirada();
            Estado.PonerValor(Miradas, numero);
            audioLocal.PlayOneShot(eco, .6f);
            Sesion.Hud.AbrirDialogo("Recuerdo · Padre de Vera", new[] { Recuerdos[numero - 1] }, null);
        }

        void SalirMirada()
        {
            mirando = -1;
            rearmar = true;
            camara.Priority = -25;
            Sesion.EnCinematica = false;
            Sesion.AplicarBloqueos();
        }
    }
}
