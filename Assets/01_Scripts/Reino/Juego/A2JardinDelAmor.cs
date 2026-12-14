using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.Reino
{
    /// <summary>
    /// A2 · El Jardín del Amor. En la isla del Jardín del Recuerdo, un árbol monumental rodeado de tres flores antiguas
    /// cerradas; el jardín está apagado (sin color). Cada flor se despierta con E y abre sus pétalos; las venas del árbol
    /// se encienden un tercio cada vez. Con las tres: el árbol se ilumina, el jardín recupera sus colores desde el árbol
    /// hacia fuera (frente de vida de AtmosferaReino), el viento mueve las hojas, caen pétalos de luz, la luz se vuelve
    /// cálida y dorada, y el arco de glicinas del norte se abre hacia el Prado del Reencuentro. Sin fallos ni orden.
    /// Objetos: Z4_Jardin/Acertijos/A2_FlorN, A2_Arbol, A2_Arco.
    /// </summary>
    public class A2JardinDelAmor : AcertijoReino
    {
        public const float RadioDespierto = 260f;

        class Flor
        {
            public Transform raiz, capullo, petalos;
            public List<Material> brillo, crecer, halo;
            public Light luz;
        }

        readonly Flor[] flores = new Flor[3];
        readonly Transform[] camFlor = new Transform[3];
        Transform arbol, arco, camArbol, camArco, cortina;
        List<Material> venas, floracion, rayos, glicinas, haloArbol;
        Light[] lucesArbol;
        GameObject petalos;
        Collider bloqueo;
        Light luzArco;
        Vector3 escalaCortina = Vector3.one;
        bool despertando;

        public override string Id => "A2";
        public override string Bandera => ContenidoReino.A2;
        public int Despiertas { get { int n = 0; for (int i = 1; i <= 3; i++) if (Estado.Tiene(ContenidoReino.A2Flor(i))) n++; return n; } }
        public bool Despertando => despertando;
        public bool ArcoAbierto => bloqueo != null && !bloqueo.enabled;

        public override void Preparar()
        {
            Transform z4 = Sesion.Zona("Z4_Jardin");
            Transform acertijos = Buscar(z4, "Acertijos");
            Transform camaras = Buscar(z4, "Camaras");
            for (int i = 0; i < 3; i++)
            {
                int n = i + 1;
                var f = new Flor { raiz = Buscar(acertijos, "A2_Flor" + n) };
                f.capullo = f.raiz.Find("Capullo");
                f.petalos = f.raiz.Find("Petalos");
                f.brillo = Propios(f.capullo, "_Encendido");
                f.crecer = Propios(f.petalos, "_Crecimiento");
                f.halo = Propios(f.raiz.Find("Halo"), "_Encendido");
                Transform lt = f.raiz.Find("Luz");
                f.luz = lt != null ? lt.GetComponent<Light>() : null;
                flores[i] = f;
                camFlor[i] = camaras.Find("A2_CAM_Flor" + n);
                var accion = f.raiz.gameObject.AddComponent<AccionReino>();
                accion.PuntoInteraccion = f.raiz.Find("PuntoInteraccion");
                accion.Objeto = f.capullo;
                accion.Radio = 2.6f;
                accion.Texto = () => "Despertar la flor antigua";
                accion.Condicion = s => !Estado.Tiene(ContenidoReino.A2Flor(n)) && !s.EnCinematica && !despertando;
                accion.Accion = s => StartCoroutine(Despertar(n));
                Cerrada(f);
            }

            arbol = Buscar(acertijos, "A2_Arbol");
            venas = Propios(arbol.Find("Tronco"), "_Encendido");
            floracion = Propios(arbol.Find("Floracion"), "_Crecimiento");
            rayos = Propios(arbol.Find("Rayos"), "_Presencia");
            haloArbol = Propios(arbol.Find("Halos"), "_Encendido");
            Transform lucesT = arbol.Find("Luces");
            lucesArbol = lucesT != null ? lucesT.GetComponentsInChildren<Light>(true) : new Light[0];
            Transform pt = arbol.Find("Petalos");
            petalos = pt != null ? pt.gameObject : null;
            camArbol = camaras.Find("A2_CAM_Arbol");

            arco = Buscar(acertijos, "A2_Arco");
            cortina = arco.Find("Cortina");
            if (cortina != null) escalaCortina = cortina.localScale;
            glicinas = Propios(arco.Find("Glicinas"), "_Crecimiento");
            Transform blq = arco.Find("Bloqueo");
            bloqueo = blq != null ? blq.GetComponent<Collider>() : null;
            Transform la = arco.Find("Luz");
            luzArco = la != null ? la.GetComponent<Light>() : null;
            camArco = camaras.Find("A2_CAM_Arco");

            var tocar = arco.gameObject.AddComponent<AccionReino>();
            tocar.PuntoInteraccion = arco.Find("PuntoInteraccion");
            tocar.Objeto = cortina;
            tocar.Radio = 3.2f;
            tocar.Texto = () => "Apartar las ramas";
            tocar.Condicion = s => !Completado && !despertando;
            tocar.Accion = s => s.Hud.Avisar("Las ramas del arco están dormidas y cerradas. Alrededor del árbol esperan tres flores antiguas.");
            Dormido();
        }

        void Cerrada(Flor f)
        {
            Fijar(f.brillo, "_Encendido", 0.15f);
            Fijar(f.crecer, "_Crecimiento", 0f);
            Fijar(f.halo, "_Encendido", 0.4f);
            Encender(f.luz, 0.3f);
            FijarEscala(f.capullo, 1f);
            if (f.petalos != null) f.petalos.gameObject.SetActive(false);
        }

        void Abierta(Flor f, float k)
        {
            Fijar(f.brillo, "_Encendido", Mathf.Lerp(0.15f, 1f, k));
            Fijar(f.crecer, "_Crecimiento", k);
            Fijar(f.halo, "_Encendido", Mathf.Lerp(0.4f, 1f, k));
            Encender(f.luz, Mathf.Lerp(0.3f, 1.8f, k));
            if (f.petalos != null) f.petalos.gameObject.SetActive(k > 0.001f);
            FijarEscala(f.capullo, Mathf.Lerp(1f, 0.25f, k));
        }

        void Dormido()
        {
            Fijar(venas, "_Encendido", 0f);
            Fijar(floracion, "_Crecimiento", 0f);
            Fijar(rayos, "_Presencia", 0f);
            Fijar(haloArbol, "_Encendido", 0f);
            foreach (Light l in lucesArbol) Encender(l, 0f);
            if (petalos != null) petalos.SetActive(false);
            Fijar(glicinas, "_Crecimiento", 0f);
            if (bloqueo != null) bloqueo.enabled = true;
            Encender(luzArco, 0f);
            Atmosfera(-20f, 0f);
        }

        void Atmosfera(float radio, float despierto)
        {
            AtmosferaReino a = Sesion.Atmosfera;
            if (a == null) return;
            a.radioVida = radio;
            a.jardinDespierto = despierto;
            a.brilloFlores = despierto * 0.9f;
            a.fuerzaViento = Mathf.Lerp(0.45f, 1.15f, despierto);
        }

        void ArcoAbiertoFinal()
        {
            if (cortina != null) cortina.gameObject.SetActive(false);
            Fijar(glicinas, "_Crecimiento", 1f);
            if (bloqueo != null) bloqueo.enabled = false;
            Encender(luzArco, 2f);
        }

        void Vivo()
        {
            Fijar(venas, "_Encendido", 1f);
            Fijar(floracion, "_Crecimiento", 1f);
            Fijar(rayos, "_Presencia", 1f);
            Fijar(haloArbol, "_Encendido", 1f);
            foreach (Light l in lucesArbol) Encender(l, 2.2f);
            if (petalos != null) petalos.SetActive(true);
            Atmosfera(RadioDespierto, 1f);
            ArcoAbiertoFinal();
        }

        public override void AplicarEstadoGuardado()
        {
            for (int i = 0; i < 3; i++)
                if (Estado.Tiene(ContenidoReino.A2Flor(i + 1))) Abierta(flores[i], 1f);
            if (Completado) { Vivo(); return; }
            Fijar(venas, "_Encendido", Despiertas / 3f * 0.45f);
        }

        IEnumerator Despertar(int n)
        {
            Flor f = flores[n - 1];
            despertando = true;
            Sesion.EmpezarCinematica();
            Encuadrar(camFlor[n - 1]);
            SonidosReino.Tocar("semilla");
            float venas0 = Despiertas / 3f * 0.45f;
            yield return Animar(2.6f, k =>
            {
                Abierta(f, k);
                Fijar(venas, "_Encendido", Mathf.Lerp(venas0, venas0 + 0.15f, k));
            });
            Estado.Activar(ContenidoReino.A2Flor(n));
            yield return Esperar(0.6f);
            Sesion.Encuadre.Soltar();
            if (Despiertas == 3) yield return DespertarJardin();
            else Sesion.Hud.Avisar(Despiertas == 1 ? "La flor se abre y una vena de luz sube por el tronco." : "Queda una flor antigua dormida.");
            despertando = false;
            Sesion.TerminarCinematica();
        }

        IEnumerator DespertarJardin()
        {
            yield return Esperar(0.5f);
            Encuadrar(camArbol);
            SonidosReino.Tocar("despertar");
            // 1. El árbol se ilumina por dentro.
            yield return Animar(3.2f, k =>
            {
                Fijar(venas, "_Encendido", Mathf.Lerp(0.45f, 1f, k));
                Fijar(haloArbol, "_Encendido", k);
                foreach (Light l in lucesArbol) Encender(l, 2.2f * k);
                Atmosfera(Mathf.Lerp(-20f, 30f, k), k * 0.3f);
            });
            // 2. La copa florece, el color vuelve desde el árbol hacia fuera, sopla el viento y caen pétalos.
            SonidosReino.Tocar("crecer");
            if (petalos != null) petalos.SetActive(true);
            yield return Animar(6f, k =>
            {
                Fijar(floracion, "_Crecimiento", k);
                Fijar(rayos, "_Presencia", k);
                Atmosfera(Mathf.Lerp(30f, 140f, k), Mathf.Lerp(0.3f, 0.9f, k));
            });
            // 3. El arco de glicinas se abre hacia el prado.
            Encuadrar(camArco);
            yield return Animar(3.5f, k =>
            {
                Atmosfera(Mathf.Lerp(140f, RadioDespierto, k), Mathf.Lerp(0.9f, 1f, k));
                Fijar(glicinas, "_Crecimiento", k);
                Encender(luzArco, 2f * k);
                if (cortina != null) cortina.localScale = new Vector3(escalaCortina.x * Mathf.Lerp(1f, 0.05f, k), escalaCortina.y * Mathf.Lerp(1f, 0.6f, k), escalaCortina.z);
            });
            Estado.Activar(ContenidoReino.A2);
            Vivo();
            yield return Esperar(1.2f);
            Sesion.Encuadre.Soltar();
            Sesion.Hud.Avisar("El jardín ha recuperado sus colores. El arco del norte se ha abierto.");
        }

        public override string Objetivo()
        {
            if (Completado) return "Cruza el arco de glicinas hacia el Prado del Reencuentro.";
            return $"Despierta las tres flores antiguas que rodean el árbol ({Despiertas}/3).";
        }

        public override Vector3? Destino()
        {
            if (Completado) return MundoReino.Suelo(0f, MundoReino.ArcoGlicinas.y + 14f);
            Vector3 pos = Pos;
            Vector3? mejor = null;
            float d = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                if (Estado.Tiene(ContenidoReino.A2Flor(i + 1))) continue;
                Transform pi = flores[i].raiz.Find("PuntoInteraccion");
                Vector3 p = pi != null ? pi.position : flores[i].raiz.position;
                float e = DistanciaPlana(p, pos);
                if (e < d) { d = e; mejor = p; }
            }
            return mejor;
        }

        public override string[] Pistas() => new[]
        {
            "Las tres flores antiguas están alrededor del árbol: al oeste, al este y al norte del anillo.",
            "Acércate a cada capullo y pulsa E. El orden no importa.",
        };
    }
}
