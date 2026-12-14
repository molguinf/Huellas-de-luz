using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.Reino
{
    /// <summary>
    /// A0 · Las Luces del Camino. Tres luces celestiales apagadas en soportes, en tres balcones del Gran Puente. Al
    /// encender cada una (E), se encienden las farolas de su tramo, aparecen estrellas flotantes y el puente se templa
    /// un poco más (AtmosferaReino.calidezPuente). Con las tres, el velo del portal del final se disuelve y se abre el
    /// paso a Las Praderas Eternas. Sin orden, sin combinaciones, sin fallos.
    /// Objetos: Z1_Puente/Acertijos/A0_LuzN, A0_FarolasN, A0_EstrellasN y A0_Portal (ver ReinoAcertijos).
    /// </summary>
    public class A0LucesDelCamino : AcertijoReino
    {
        class Luz
        {
            public Transform raiz, orbe;
            public List<Material> orbeMat, halo, farolas;
            public Light luz;
            public Light[] lucesFarolas;
            public GameObject estrellas, halosFarolas;
        }

        readonly Luz[] luces = new Luz[3];
        readonly Transform[] camLuz = new Transform[3];
        Transform portal, camPortal;
        List<Material> velo, arcoPortal;
        Collider bloqueo;
        Light luzPortal;
        bool abriendo;

        public override string Id => "A0";
        public override string Bandera => ContenidoReino.A0;
        public int Encendidas { get { int n = 0; for (int i = 1; i <= 3; i++) if (Estado.Tiene(ContenidoReino.A0Luz(i))) n++; return n; } }
        public bool PortalAbierto => bloqueo != null && !bloqueo.enabled;
        public bool Abriendo => abriendo;

        public override void Preparar()
        {
            Transform z1 = Sesion.Zona("Z1_Puente");
            Transform acertijos = Buscar(z1, "Acertijos");
            Transform camaras = Buscar(z1, "Camaras");
            for (int i = 0; i < 3; i++)
            {
                int n = i + 1;
                var l = new Luz { raiz = Buscar(acertijos, "A0_Luz" + n) };
                l.orbe = l.raiz.Find("Orbe");
                l.orbeMat = Propios(l.orbe, "_Encendido");
                l.halo = Propios(l.raiz.Find("Halo"), "_Encendido");
                Transform lt = l.raiz.Find("Luz");
                l.luz = lt != null ? lt.GetComponent<Light>() : null;
                Transform farolas = Buscar(acertijos, "A0_Farolas" + n);
                l.farolas = Propios(farolas, "_Encendido");
                l.lucesFarolas = farolas.GetComponentsInChildren<Light>(true);
                Transform hf = farolas.Find("Halos");
                l.halosFarolas = hf != null ? hf.gameObject : null;
                Transform est = acertijos.Find("A0_Estrellas" + n);
                l.estrellas = est != null ? est.gameObject : null;
                luces[i] = l;
                camLuz[i] = camaras.Find("A0_CAM_Luz" + n);

                var accion = l.raiz.gameObject.AddComponent<AccionReino>();
                accion.PuntoInteraccion = l.raiz.Find("PuntoInteraccion");
                accion.Objeto = l.orbe;
                accion.Radio = 2.8f;
                accion.Texto = () => "Encender la luz";
                accion.Condicion = s => !Estado.Tiene(ContenidoReino.A0Luz(n)) && !s.EnCinematica;
                accion.Accion = s => StartCoroutine(Encender(n));
                Apagada(l);
            }

            portal = Buscar(acertijos, "A0_Portal");
            velo = Propios(portal.Find("Velo"), "_Presencia");
            arcoPortal = Propios(portal.Find("Runas"), "_Encendido");
            Transform blq = portal.Find("Bloqueo");
            bloqueo = blq != null ? blq.GetComponent<Collider>() : null;
            Transform lp = portal.Find("Luz");
            luzPortal = lp != null ? lp.GetComponent<Light>() : null;
            camPortal = camaras.Find("A0_CAM_Portal");
            Fijar(velo, "_Presencia", 1f);
            Fijar(arcoPortal, "_Encendido", 0f);
            Encender(luzPortal, 0f);

            var tocar = portal.gameObject.AddComponent<AccionReino>();
            tocar.PuntoInteraccion = portal.Find("PuntoInteraccion");
            tocar.Objeto = portal.Find("Velo");
            tocar.Radio = 3.4f;
            tocar.Texto = () => "Tocar el velo de luz";
            tocar.Condicion = s => !Completado && !abriendo;
            tocar.Accion = s => s.Hud.Avisar(Encendidas == 0
                ? "El velo está tibio, pero no cede. Las tres luces del puente siguen apagadas."
                : $"El velo se aclara un poco. Faltan {3 - Encendidas} luces del puente.");
        }

        void Apagada(Luz l)
        {
            Fijar(l.orbeMat, "_Encendido", 0f);
            Fijar(l.halo, "_Encendido", 0.35f);
            Fijar(l.farolas, "_Encendido", 0f);
            Encender(l.luz, 0.25f);
            foreach (Light f in l.lucesFarolas) Encender(f, 0f);
            if (l.halosFarolas != null) l.halosFarolas.SetActive(false);
            if (l.estrellas != null) l.estrellas.SetActive(false);
        }

        void Encendida(Luz l)
        {
            Fijar(l.orbeMat, "_Encendido", 1f);
            Fijar(l.halo, "_Encendido", 1f);
            Fijar(l.farolas, "_Encendido", 1f);
            Encender(l.luz, 2.2f);
            foreach (Light f in l.lucesFarolas) Encender(f, 1.6f);
            if (l.halosFarolas != null) l.halosFarolas.SetActive(true);
            if (l.estrellas != null) l.estrellas.SetActive(true);
        }

        void Calidez(float k)
        {
            if (Sesion.Atmosfera != null) Sesion.Atmosfera.calidezPuente = k;
        }

        public override void AplicarEstadoGuardado()
        {
            for (int i = 0; i < 3; i++)
                if (Estado.Tiene(ContenidoReino.A0Luz(i + 1))) Encendida(luces[i]);
            Calidez(Encendidas / 3f);
            if (Completado) PortalAbiertoFinal();
        }

        void PortalAbiertoFinal()
        {
            Fijar(velo, "_Presencia", 0f);
            Fijar(arcoPortal, "_Encendido", 1f);
            Encender(luzPortal, 2.5f);
            if (bloqueo != null) bloqueo.enabled = false;
            Transform v = portal.Find("Velo");
            if (v != null) v.gameObject.SetActive(false);
        }

        IEnumerator Encender(int n)
        {
            Luz l = luces[n - 1];
            Sesion.EmpezarCinematica();
            Encuadrar(camLuz[n - 1]);
            SonidosReino.Tocar("brote");
            float calor0 = Encendidas / 3f;
            yield return Animar(1.6f, k =>
            {
                Fijar(l.orbeMat, "_Encendido", k);
                Fijar(l.halo, "_Encendido", Mathf.Lerp(0.35f, 1f, k));
                Encender(l.luz, Mathf.Lerp(0.25f, 2.2f, k));
                if (l.orbe != null) l.orbe.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(k * Mathf.PI));
            });
            if (l.estrellas != null) l.estrellas.SetActive(true);
            SonidosReino.Tocar("crecer", 0.7f);
            // Las farolas del tramo se encienden una tras otra (el material es compartido por tramo: sube su intensidad).
            if (l.halosFarolas != null) l.halosFarolas.SetActive(true);
            yield return Animar(2.2f, k =>
            {
                Fijar(l.farolas, "_Encendido", k);
                foreach (Light f in l.lucesFarolas) Encender(f, 1.6f * k);
                Calidez(Mathf.Lerp(calor0, calor0 + 1f / 3f, k));
            });
            Estado.Activar(ContenidoReino.A0Luz(n));
            yield return Esperar(0.6f);
            Sesion.Encuadre.Soltar();
            if (Encendidas == 3) yield return AbrirPortal();
            else Sesion.Hud.Avisar(Encendidas == 1 ? "Las farolas de este tramo se han encendido." : "Ya solo queda una luz por encender.");
            Sesion.TerminarCinematica();
        }

        IEnumerator AbrirPortal()
        {
            abriendo = true;
            yield return Esperar(0.4f);
            Encuadrar(camPortal);
            SonidosReino.Tocar("despertar");
            yield return Esperar(0.8f);
            yield return Animar(3.2f, k =>
            {
                Fijar(velo, "_Presencia", 1f - k);
                Fijar(arcoPortal, "_Encendido", k);
                Encender(luzPortal, 2.5f * k);
            });
            PortalAbiertoFinal();
            Estado.Activar(ContenidoReino.A0);
            yield return Esperar(1.2f);
            Sesion.Encuadre.Soltar();
            abriendo = false;
            Sesion.Hud.Avisar("El portal se ha abierto. Al otro lado esperan Las Praderas Eternas.");
        }

        public override string Objetivo()
        {
            if (Completado) return "Cruza el portal hacia Las Praderas Eternas.";
            int n = Encendidas;
            return n == 0 ? "Recorre el Gran Puente y enciende las luces dormidas de sus balcones (0/3)."
                : $"Enciende las luces dormidas de los balcones del puente ({n}/3).";
        }

        public override Vector3? Destino()
        {
            if (Completado) return MundoReino.Suelo(MundoReino.Portal.x, MundoReino.Portal.y + 8f);
            Vector3 pos = Pos;
            Vector3? mejor = null;
            float d = float.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                if (Estado.Tiene(ContenidoReino.A0Luz(i + 1))) continue;
                Vector3 p = luces[i].raiz.Find("PuntoInteraccion") is Transform t ? t.position : luces[i].raiz.position;
                float e = DistanciaPlana(p, pos);
                if (e < d) { d = e; mejor = p; }
            }
            return mejor;
        }

        public override string[] Pistas() => new[]
        {
            "Las luces están en los balcones que sobresalen a los lados del puente.",
            "Acércate a cada soporte y pulsa E para encender su luz. El orden no importa.",
        };
    }
}
