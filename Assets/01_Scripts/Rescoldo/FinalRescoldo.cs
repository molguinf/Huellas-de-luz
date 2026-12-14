using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HuellasDeLuz.Rescoldo
{
    [DefaultExecutionOrder(-40)]
    public sealed class FinalRescoldo : MonoBehaviour
    {
        public const string A4 = "rescoldo.a4.completado", A5 = "rescoldo.a5.completado",
            A6 = "rescoldo.a6.completado", Alba = "rescoldo.final.alba";
        const string Brasas = "rescoldo.a4.brasas", Marcas = "rescoldo.a4.marcas";
        public const string SiguienteEscena = "Mundo3_RuinasDelRecuerdo";

        const string Forja = "rescoldo.a6.forja", GuardianFinal = "rescoldo.final.guardian";
        const string ColumnaUno = "rescoldo.a5.columna_uno", ColumnaDos = "rescoldo.a5.columna_dos";
        const string Chimenea = "rescoldo.extra.chimenea";
        internal static readonly string[] TitulosRegistro = { "El peso de un peldaño", "El martillo de Bastián",
            "Lo que devuelve el vidrio", "El turno de los Fuelles", "La marca del farol", "El escalón de Lía" };
        internal static readonly string[] HojasRegistro = {
            "No subimos por la misma razón. Aun así, el escalón que deja una persona sirve a la siguiente.",
            "El hierro es lo que queda de la cadena cuando alguien decide dejar de llevarla.",
            "La brasa enciende la piedra negra. Se puede mirar un recuerdo desde más de un sitio.",
            "Esperad a que respire la caldera antes de levantar la palanca. Nadie mueve ese aire a la fuerza.",
            "El primer yunque lleva la marca de un farol. Quien lo usó dejó encendida una luz para los demás.",
            "El escalón cedió bajo el peso. El nombre de quien cayó queda escrito aquí, junto al de quienes la vieron."
        };
        static string IdRegistro(int i) => "rescoldo.registro.hoja_" + (i + 1);
        const string CpArranque = "rescoldo.cp.vado_inicio", CpIsla = "rescoldo.cp.vado_isla",
            CpAlta = "rescoldo.cp.vado_alta", CpRellano = "rescoldo.cp.rellano",
            CpEscala = "rescoldo.cp.escala_media", CpHueco = "rescoldo.cp.descanso_alba",
            CpRepisa = "rescoldo.cp.yunque", CpAlba = "rescoldo.cp.puerta_alba";
        static readonly string[] Testigos = { "Bastián", "Damián", "Lía" };
        static readonly string[] Lugares = { "la Fragua", "la Cornisa", "el escalón roto" };

        PasoRescoldo paso;
        ProgresoRescoldo Estado => paso.Estado;
        RescoldoSesion Sesion => paso.Sesion;
        public bool Activo => paso != null && Estado.Tiene(PasoRescoldo.Pie);
        bool Encendida => Estado.Tiene(A4);
        Vector3 Pie => paso.PuntoPie;
        internal Vector3 EntradaCorriente => paso.Desembarco;
        Vector3 Jugadora => Sesion.Protagonista.transform.position;
        Vector3 InicioVado => FinalRescoldoMapa.Vado[0].centro;
        internal Vector3 Yunque
        {
            get
            {
                var puntos = FinalRescoldoMapa.Escala;
                Vector3 dir = Vector3.ProjectOnPlane(FinalRescoldoMapa.Borde - puntos[puntos.Length-1], Vector3.up).normalized;
                return FinalRescoldoMapa.Repisa - dir*6.15f + Vector3.Cross(Vector3.up,dir)*.77f;
            }
        }
        Vector3 Puerta => RescoldoMapa.Puerta_Alba + Vector3.up * .32f;
        readonly Vector3[] personajes = new Vector3[3], marcas = new Vector3[3];
        readonly Renderer[] soporte = new Renderer[3];
        readonly GameObject[] brasasColocadas = new GameObject[3];
        Material materialMarca;
        readonly Transform[] piedras = new Transform[FinalRescoldoMapa.Vado.Length];
        readonly List<Mesh> apoyos = new List<Mesh>();
        readonly Transform[] chispas = new Transform[19], procesion = new Transform[4];
        readonly Transform[] chispasEntrada = new Transform[16];
        Vector3[] caminoEscala;
        GameObject tribunal, corrientePie, vado, escala, tramoForjado, luzFragua, flores, muestra, escalonDeLuz, chimenea;
        GameObject rellanoTestigos;
        Transform hojaIzquierda, hojaDerecha;
        GameObject senalCorrea, guiaAlba;
        MeshCollider colisionEscalaOriginal;
        AudioSource fuente;
        AudioClip metal, viento;
        int brasaElegida = -1, pasoVado, etapaPista = -1, pista;
        bool ocupado, cedioLuz;
        float luz, apertura, llegadaProcesion;
        AtmosferaRescoldo atmosfera;
        CenizaQueCae ceniza;

        public void Conectar(PasoRescoldo enlace)
        {
            paso = enlace;
            fuente = gameObject.AddComponent<AudioSource>();
            fuente.playOnAwake = false;
            metal = paso.Tono("Yunque de El Rescoldo", 174.61f, 2.8f, .21f);
            viento = paso.Tono("Corriente de la Fragua", 57f, 4.5f, .78f);
            atmosfera = FindAnyObjectByType<AtmosferaRescoldo>();
            ceniza = FindAnyObjectByType<CenizaQueCae>();
            CrearPie();
            CrearVado();
            CrearEscala();
            CrearTransformacion();
            CrearRegistro();
            apertura = Estado.Tiene(A6) ? 1f : 0f;
            llegadaProcesion = Encendida ? 1f : 0f;
            Estado.Cambio += Cambio;
            Estado.Restaurado += Restaurar;
            Restaurar();
        }

        static Vector3 IslaCorriente => RescoldoMapa.CP_Vado_Isla;
        static Vector3 MiradorChimenea => RescoldoMapa.Chimenea_Boca + new Vector3(6f,.65f,-1.35f);

        void CrearRegistro()
        {
            chimenea = Grupo("Mirador de la boca de la chimenea");
            Vector3 boca = MiradorChimenea;
            paso.Plataforma(chimenea.transform,"Orilla de la boca",boca,new Vector2(7,6));
            paso.Pieza(chimenea.transform,"Yunque viejo · marca del farol", boca + new Vector3(1.12f,.43f,.9f),
                new Vector3(.99f,.76f,.51f),paso.Hierro);
            paso.Pieza(chimenea.transform,"Marca del farol", boca + new Vector3(1.12f,.85f,.9f),
                new Vector3(.12f,.06f,.16f),paso.Brasa);
            paso.Accion(vado.transform, IslaCorriente - Vector3.right*3.45f, () => "Seguir la corriente a la boca de la chimenea",
                () => paso.ViajeFinal(new[] { new Vector3(75,188,135),new Vector3(21,215,56),boca },18f,
                    () => Estado.Activar(Chimenea)));
            paso.Accion(chimenea.transform,boca - Vector3.right*1.8f, () => "Volver a la Isla de la Corriente",
                () => paso.ViajeFinal(new[] { new Vector3(21,215,56),new Vector3(75,188,135),IslaCorriente },18f,null));

            Vector3[] puestos = {
                RescoldoMapa.Celdas_Pie + new Vector3(-4.5f,74.05f,16.5f), new Vector3(5f,90.26f,-5.1f),
                PasoRescoldo.Entrada + new Vector3(1.55f,0,4.1f), PasoRescoldo.Taller + new Vector3(6.5f,0,7.2f),
                boca + new Vector3(1.4f,0,1.5f), Pie + new Vector3(1.9f,.05f,-2.2f)
            };
            Color cuero = new Color(.28f,.17f,.104f);
            Material tapa = paso.MaterialNuevo("Cuero del Registro",cuero,.15f);
            Material papel = paso.MaterialNuevo("Papel de la Fragua",new Color(.76f,.59f,.37f),.11f);
            var registro = Grupo("Hojas del Registro");
            for (int i=0;i<puestos.Length;i++)
            {
                int hoja=i;
                Vector3 p=puestos[i];
                var padre=i==4 ? chimenea.transform : registro.transform;
                paso.Pieza(padre,"Soporte del Registro",p+Vector3.up*.32f,new Vector3(.43f,.64f,.39f),paso.Piedra);
                var hojaVisual = paso.Pieza(padre,"Hoja del Registro",p+Vector3.up*.69f,new Vector3(.32f,.045f,.24f),papel);
                paso.Pieza(padre,"Cubierta del Registro",p+Vector3.up*.652f,new Vector3(.35f,.065f,.28f),tapa);
                hojaVisual.rotation=Quaternion.Euler(7f,17f,0f);
                paso.Accion(padre,p,() => "Leer hoja del Registro",() => Sesion.Hud.AbrirDialogo("Registro de la Fragua",
                    new[] { TitulosRegistro[hoja], HojasRegistro[hoja] }, () => Estado.Activar(IdRegistro(hoja))), () =>
                    Estado.Tiene(ContenidoRescoldo.A1) && (hoja < 3 || hoja == 3 && Estado.Tiene(PasoRescoldo.A2) || hoja == 4 && Encendida || hoja == 5 && Activo));
            }
        }

        void OnDestroy()
        {
            foreach (var malla in apoyos) Destroy(malla);
            if (paso == null || Estado == null) return;
            Estado.Cambio -= Cambio;
            Estado.Restaurado -= Restaurar;
        }

        GameObject Grupo(string nombre)
        {
            var g = new GameObject(nombre);
            g.transform.SetParent(transform, false);
            return g;
        }

        void CrearPie()
        {
            tribunal = Grupo("A4 - La noche de la caída");
            rellanoTestigos = Grupo("Rellano de los testigos");
            Vector3 centro = Pie + new Vector3(-5.5f, .20f, -2f);
            var losa = paso.MaterialNuevo("Losa gris de los testigos", new Color(.39f,.34f,.37f), .14f);
            var borde = paso.MaterialNuevo("Borde envejecido de los testigos", new Color(.49f,.42f,.42f), .16f);
            materialMarca = borde;
            paso.Pieza(rellanoTestigos.transform, "Base del rellano", centro - Vector3.up*.56f, new Vector3(12f,.90f,11f), paso.Piedra, true);
            for (int x = -3; x <= 3; x++)
                for (int z = -3; z <= 3; z++)
                    paso.Pieza(rellanoTestigos.transform, "Losa del rellano", centro + new Vector3(1.68f*x,-.048f,1.54f*z),
                        new Vector3(1.67f,.096f,1.53f), (x+z)%4 == 0 ? borde : losa);
            var piso = paso.Pieza(rellanoTestigos.transform, "Apoyo de las losas", centro - Vector3.up*.037f,
                new Vector3(12f,.073f,11f), paso.Piedra, true);
            piso.GetComponent<Renderer>().enabled = false;
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Vector3 p = centro + new Vector3(4.75f,0,lado*3.55f);
                paso.Pieza(rellanoTestigos.transform, "Pilar bajo del rellano", p + Vector3.up*.28f, new Vector3(.52f,.56f,.51f), borde);
                paso.Pieza(rellanoTestigos.transform, "Farol al pie de la Escala", p + Vector3.up*.64f, new Vector3(.18f,.25f,.18f), paso.Brasa,
                    false, PrimitiveType.Sphere);
            }
            paso.Accion(tribunal.transform, centro + new Vector3(4.45f,0,0), () => "Examinar el rellano",
                () => Sesion.Hud.AbrirDialogo("La noche de la caída", new[] {
                    "Lía cayó de la Gran Escala. Bastián y Damián la vieron desde lugares distintos; Lía recuerda el escalón.",
                    "Escucha a un testigo para tomar su brasa. Después deposítala en la marca del lugar desde donde vivió la caída.",
                    "Las tres brasas juntas mostrarán lo que pasó." }, null), () => !ocupado && !Encendida);
            personajes[0] = centro + new Vector3(-3.35f,0,-2.5f);
            personajes[1] = centro + new Vector3(-3.35f,0,0);
            personajes[2] = centro + new Vector3(-3.35f,0,2.5f);
            Color[] mantos = { new Color(.32f,.23f,.17f), new Color(.24f,.18f,.12f), new Color(.23f,.13f,.26f) };
            for (int i = 0; i < Testigos.Length; i++)
            {
                int testigo = i;
                var figura = paso.Figura(tribunal.transform, Testigos[i] + " · testimonio", personajes[i], mantos[i], false);
                figura.rotation = Quaternion.Euler(0, 90, 0);
                VestirTestigo(figura, i, mantos[i]);
                paso.Accion(tribunal.transform, personajes[i] + Vector3.right * .36f,
                    () => TieneBrasa(testigo) ? "Elegir brasa de " + Testigos[testigo] : "Escuchar a " + Testigos[testigo],
                    () => Testimonio(testigo), () => !Encendida && !ocupado);
                marcas[i] = centro + new Vector3(.75f,0,(i-1)*2.5f);
                paso.Pieza(tribunal.transform, "Pedestal de piedra", marcas[i] + Vector3.up*.31f,
                    new Vector3(.68f,.62f,.68f), losa, false, PrimitiveType.Cylinder);
                soporte[i] = paso.Pieza(tribunal.transform, "Marca hacia " + Lugares[i], marcas[i] + Vector3.up * .66f,
                    new Vector3(.82f,.10f,.82f), borde, false, PrimitiveType.Cylinder).GetComponent<Renderer>();
                Vector3 hito = i == 0 ? RescoldoMapa.Fragua : i == 1 ? RescoldoMapa.Fuelles : RescoldoMapa.Escalon_Roto;
                Vector3 dir = Vector3.ProjectOnPlane(hito - marcas[i], Vector3.up).normalized;
                Vector3 frente = marcas[i] + Vector3.up*.72f;
                Vector3 extremo = frente + dir * .36f;
                Vector3 lateral = Vector3.Cross(Vector3.up, dir)*.13f;
                paso.Linea(tribunal.transform, frente - dir*.26f, extremo, paso.Hierro, .055f);
                paso.Linea(tribunal.transform, extremo, extremo - dir*.16f + lateral, paso.Hierro, .042f);
                paso.Linea(tribunal.transform, extremo, extremo - dir*.16f - lateral, paso.Hierro, .042f);
                brasasColocadas[i] = paso.Pieza(tribunal.transform, "Brasa de " + Testigos[i], frente + Vector3.up*.15f,
                    new Vector3(.21f,.25f,.21f), paso.Brasa, false, PrimitiveType.Sphere).gameObject;
                paso.Accion(tribunal.transform, marcas[i], () => "Marca hacia " + Lugares[testigo],
                    () => Colocar(testigo), () => !Encendida && !ocupado && !Colocada(testigo));
            }

            muestra = Grupo("Proyección de la caída");
            var miniEscala = paso.Pieza(muestra.transform, "Escalón antiguo", centro + new Vector3(-.8f,3.1f,4f),
                new Vector3(3.4f,.16f,.44f), paso.Brasa);
            miniEscala.rotation = Quaternion.Euler(0,0,16f);
            muestra.SetActive(false);

            corrientePie = Grupo("Ascenso desde el Pie");
            paso.Pieza(corrientePie.transform, "Anillo de la corriente", EntradaCorriente + Vector3.up*.067f,
                new Vector3(3.25f,.055f,3.25f), borde, false, PrimitiveType.Cylinder);
            for (int i = 0; i < chispasEntrada.Length; i++)
                chispasEntrada[i] = paso.Pieza(corrientePie.transform, "Brasa alzada", EntradaCorriente,
                    new Vector3(.09f,.30f,.09f), paso.Brasa, false, PrimitiveType.Sphere);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Vector3 pieFarol = EntradaCorriente + new Vector3(lado*1.42f, 0, lado*.89f);
                paso.Pieza(corrientePie.transform, "Mojón de la corriente", pieFarol + Vector3.up*.46f,
                    new Vector3(.37f,.92f,.37f), losa);
                paso.Pieza(corrientePie.transform, "Farol de la corriente", pieFarol + Vector3.up*1.03f,
                    new Vector3(.26f,.29f,.26f), paso.Brasa, false, PrimitiveType.Sphere);
            }
            var remolino = new GameObject("Corriente ascendente");
            remolino.transform.SetParent(corrientePie.transform, false);
            remolino.transform.SetPositionAndRotation(EntradaCorriente + Vector3.up*.14f, Quaternion.Euler(-90f,0,0));
            var aire = remolino.AddComponent<ParticleSystem>();
            aire.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = aire.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f,1.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2.9f,5.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(.045f,.15f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f,.63f,.34f,.72f), new Color(1f,.89f,.69f,.87f));
            var forma = aire.shape;
            forma.shapeType = ParticleSystemShapeType.Cone;
            forma.angle = 8f;
            forma.radius = 1.08f;
            var emision = aire.emission;
            emision.rateOverTime = 72f;
            aire.GetComponent<ParticleSystemRenderer>().sharedMaterial = paso.MaterialParticulas("Brasa de la corriente");
            aire.Play();
            for (int i = 1; i <= 7; i++)
            {
                Vector3 huella = Vector3.Lerp(Pie, EntradaCorriente, i / 8f);
                if (!SendaRescoldo.Suelo(huella, Sesion.Protagonista.transform, out Vector3 apoyo)) continue;
                paso.Pieza(corrientePie.transform, "Brasa hacia la corriente", apoyo + Vector3.up*.08f,
                    new Vector3(.13f,.12f,.13f), paso.Brasa, false, PrimitiveType.Sphere);
            }
            paso.Accion(corrientePie.transform, EntradaCorriente, () => "Subir al Vado por la corriente", Ascender);
        }

        void VestirTestigo(Transform figura, int testigo, Color tela)
        {
            var manto = new ModeloAmparo.Malla();
            manto.Revolucion(Vector3.zero, Quaternion.identity, new[] {
                new Vector2(.29f,.95f), new Vector2(.326f,1.11f), new Vector2(.267f,1.25f), new Vector2(.14f,1.38f)
            }, tela * 1.45f, 17, ovalZ: .69f, abertura: .38f,
                ondula: (i, a) => 1f + .07f * Mathf.Cos(a * 5f));
            manto.Elipsoide(new Vector3(0,1.56f,-.038f), new Vector3(.151f,.173f,.112f), tela*.76f, 15);
            manto.Elipsoide(new Vector3(.09f,1.24f,.192f), new Vector3(.031f,.035f,.019f),
                ModeloAmparo.Ojos, 9, 5, .27f);
            var vestuario = new GameObject("Chal y broche").transform;
            vestuario.SetParent(figura, false);
            paso.MallaAlma(vestuario, manto);
            Vector3 p = figura.TransformPoint(new Vector3(-.24f,.78f,.115f));
            if (testigo == 0)
            {
                paso.Linea(figura,p,p - Vector3.up*.36f,paso.Hierro,.056f);
                paso.Pieza(figura,"Martillo de Bastián",p - Vector3.up*.34f,new Vector3(.18f,.13f,.115f),paso.Hierro);
            }
            else if (testigo == 1)
            {
                paso.Linea(figura,p,p - Vector3.up*.19f,paso.Hierro,.045f);
                paso.Pieza(figura,"Farol de Damián",p - Vector3.up*.20f,new Vector3(.11f,.16f,.11f),paso.Brasa,false,PrimitiveType.Sphere);
            }
            else
            {
                paso.Pieza(figura,"Broche de Lía", figura.TransformPoint(new Vector3(0,1.14f,.21f)),
                    new Vector3(.07f,.11f,.08f),paso.Brasa,false,PrimitiveType.Sphere);
            }
        }

        bool TieneBrasa(int i) => (Estado.Valor(Brasas) & (1 << i)) != 0;
        bool Colocada(int i) => (Estado.Valor(Marcas) & (1 << i)) != 0;

        void Testimonio(int i)
        {
            if (i == 2 && Estado.Tiene(ExtrasRescoldo.Flor) && !Estado.Tiene(ExtrasRescoldo.FlorEntregada))
            {
                ExtrasRescoldo.EntregarFlor(paso);
                return;
            }
            if (Colocada(i)) { Sesion.Hud.Avisar("Su brasa ya está en su marca."); return; }
            void Elegir()
            {
                brasaElegida = i;
                Estado.PonerValor(Brasas, Estado.Valor(Brasas) | (1 << i));
                Sesion.Hud.Avisar("Brasa de " + Testigos[i] + " · busca la marca desde donde miraba.");
                Sesion.RecordarObjetivo();
            }
            string[] lineas = i == 0 ? new[] { "Yo lo vi desde la Fragua, con el martillo en la mano.", "El escalón era mío. Pensé que había cedido el hierro." } :
                i == 1 ? new[] { "Yo estaba en la Cornisa del Viento cuando vi a Lía caer. Le grité desde el borde y creí que mi grito había provocado la caída." } :
                new[] { "Yo era la que subía. Estaba sobre el escalón que ahora está roto. Recuerdo la cadena en mi mano y que no podía soltarla." };
            Sesion.Hud.AbrirDialogo(Testigos[i], lineas, Elegir);
        }

        void Colocar(int i)
        {
            if (brasaElegida < 0) { Sesion.Hud.Avisar("Habla con un testigo para recoger su brasa."); return; }
            if (brasaElegida != i)
            {
                fuente.PlayOneShot(viento, .31f);
                StartCoroutine(EcoErrado());
                Sesion.Hud.Avisar($"Esa es la marca de {Lugares[i]}. Aún tienes la brasa de {Testigos[brasaElegida]}.", true);
                return;
            }
            brasaElegida = -1;
            int total = Estado.Valor(Marcas) | (1 << i);
            Sesion.Hud.LimpiarError();
            Estado.PonerValor(Marcas, total);
            fuente.PlayOneShot(metal, .34f);
            Sesion.Hud.Avisar("El recuerdo encaja con su marca.");
            if (total == 7) RecrearCaida();
        }

        IEnumerator EcoErrado()
        {
            muestra.SetActive(true);
            yield return new WaitForSeconds(1.15f);
            if (!ocupado) muestra.SetActive(false);
        }

        void RecrearCaida()
        {
            if (!ocupado) StartCoroutine(MostrarCaida());
        }

        IEnumerator MostrarCaida()
        {
            ocupado = true;
            muestra.SetActive(true);
            Vector3 inicio = Pie + new Vector3(-8.8f, 2.3f, 2.05f);
            var lia = paso.Figura(muestra.transform, "Eco de Lía", inicio, new Color(.57f,.43f,.29f), false);
            lia.localScale = Vector3.one * .64f;
            var cadena = paso.Pieza(lia, "Peso de la cadena", inicio + new Vector3(.28f,.48f,0), new Vector3(.14f,.65f,.14f), paso.Hierro);
            Vector3 alto = inicio + new Vector3(2.6f,.85f,0);
            fuente.PlayOneShot(metal,.38f);
            for (float t = 0; t < 2.2f; t += Time.deltaTime)
            {
                lia.position = Vector3.Lerp(inicio, alto, t / 2.2f);
                yield return null;
            }
            cadena.localRotation = Quaternion.Euler(6,0,29);
            fuente.PlayOneShot(viento,.55f);
            for (float t = 0; t < .68f; t += Time.deltaTime)
            {
                lia.position = alto + Vector3.down * (5.4f * t * t);
                yield return null;
            }
            Destroy(lia.gameObject);
            muestra.SetActive(false);
            while (Sesion.Hud.Modal) yield return null;
            Sesion.Hud.AbrirDialogo("Bastián", new[] {
                "No fue el hierro. Ni tu grito. Ni tú.",
                "La escalera no sostiene lo que no se suelta. Nunca lo ha hecho.",
                "Ya vuelve el aire. Voy a encender la Fragua." }, () =>
                {
                    Estado.Activar(A4);
                    Sesion.Hud.Avisar("La Fragua está encendida. La corriente nace en el círculo junto al desembarco.");
                    StartCoroutine(MostrarEntradaCorriente());
                    ocupado = false;
                    fuente.PlayOneShot(metal,.8f);
                });
        }

        IEnumerator MostrarEntradaCorriente()
        {
            var orbita = HuellasDeLuz.CameraSystem.OrbitCameraInput.Instancia;
            Vector3 avance = EntradaCorriente - Jugadora;
            if (orbita == null || avance.sqrMagnitude < 4f) yield break;
            orbita.Guiar(Mathf.Atan2(avance.x,avance.z)*Mathf.Rad2Deg, 12f, rapidez: 2.2f);
            yield return new WaitForSeconds(1.6f);
            orbita.Soltar();
        }

        void Ascender()
        {
            paso.ViajeFinal(new[] { EntradaCorriente + Vector3.up * 16f, Pie + new Vector3(-10,40,-30), new Vector3(110,105,170),
                new Vector3(70,128,110), InicioVado }, 18f, () => Estado.FijarPuntoSeguro(CpArranque));
            fuente.PlayOneShot(viento,.75f);
        }

        void CrearVado()
        {
            vado = Grupo("A5 - El Vado en la corriente");
            var datos = FinalRescoldoMapa.Vado;
            for (int i = 0; i < datos.Length; i++)
            {
                int indice = i;
                var d = datos[i];
                if (d.tramo.StartsWith("Columna", StringComparison.Ordinal))
                {
                    var siguiente = datos[i+1].centro;
                    var baseColumna = d.centro;
                    int origen = i - 1;
                    string flag = d.tramo == "Columna_1" ? ColumnaUno : ColumnaDos;
                    string cp = d.tramo == "Columna_1" ? CpIsla : CpAlta;
                    for (int a = 0; a < 14; a++)
                    {
                        float angulo = a * 2.39996f;
                        Vector3 p = Vector3.Lerp(baseColumna, new Vector3(baseColumna.x, siguiente.y, baseColumna.z), (a + 1f) / 15f) +
                            new Vector3(Mathf.Sin(angulo)*.64f,0,Mathf.Cos(angulo)*.64f);
                        paso.Pieza(vado.transform, "Chispa de la corriente", p, Vector3.one * .13f, paso.Brasa, false, PrimitiveType.Sphere);
                    }
                    Vector3 lado = Vector3.ProjectOnPlane(d.centro - datos[origen].centro, Vector3.up).normalized;
                    Vector3 borde = datos[origen].centro + lado * (datos[origen].radio - .45f);
                    paso.Accion(vado.transform, borde, () => "Entrar en la columna de aire", () =>
                    {
                        paso.ViajeFinal(new[] { baseColumna, new Vector3(baseColumna.x,siguiente.y,baseColumna.z), siguiente },
                            10f, () =>
                            {
                                Estado.Activar(flag, cp);
                                Estado.FijarPuntoSeguro(cp);
                                pasoVado = indice + 1;
                            });
                        fuente.PlayOneShot(viento,.7f);
                    });
                    continue;
                }
                piedras[i] = new GameObject("Pómez · " + d.tramo).transform;
                piedras[i].SetParent(vado.transform, false);
                piedras[i].position = d.centro;
                var roca = paso.Pieza(piedras[i], "Piedra de pómez", d.centro - Vector3.up*.42f,
                    new Vector3(2*d.radio,.42f,2*d.radio), paso.Piedra, false, PrimitiveType.Cylinder);
                roca.gameObject.AddComponent<MeshCollider>().sharedMesh = roca.GetComponent<MeshFilter>().sharedMesh;
                for (int j = 0; j < 3; j++)
                {
                    float a = (i*.76f + j * 2.1f);
                    Vector3 q = d.centro + new Vector3(Mathf.Sin(a)*d.radio*.76f,.045f,Mathf.Cos(a)*d.radio*.76f);
                    paso.Pieza(piedras[i], "Brasa de borde", q, new Vector3(.06f,.11f,.06f), paso.Brasa, false, PrimitiveType.Sphere);
                }
                if (d.tramo == "Arranque") paso.Checkpoint(CpArranque,d.centro,Vector3.forward);
                if (d.tramo == "Isla_Corriente") paso.Checkpoint(CpIsla,d.centro,Vector3.forward);
                if (d.tramo == "Isla_Alta") paso.Checkpoint(CpAlta,d.centro,Vector3.forward);
            }
            Vector3 ultimo = datos[datos.Length-1].centro;
            Vector3 fin = RescoldoMapa.Rellano_Frente;
            Vector3 dir = Vector3.ProjectOnPlane(fin - ultimo, Vector3.up).normalized;
            Vector3 aPel = ultimo - dir * 2.63f;
            Vector3 corona = Vector3.Lerp(ultimo,fin,.29f);
            corona.y = fin.y + .26f;
            Peldaños(vado.transform, aPel, corona, 10, 4.1f, paso.Piedra, false);
            Vector3 empalme = fin + Vector3.up*.26f;
            Vector3 centro = RescoldoMapa.Rellano + Vector3.up*.8f;
            ApoyoContinuo(vado.transform,new[] {aPel,corona,empalme,centro},4.1f);
            paso.Camino("Enlace sobre el frente del Rellano",new[] { corona, empalme, centro },false, pretiles: false)
                .transform.SetParent(vado.transform,true);
            paso.Plataforma(vado.transform, "Rellano de la Gran Escala", centro - Vector3.up*.63f, new Vector2(17,13));
            paso.Checkpoint(CpRellano,centro,Vector3.forward);
        }

        void CrearEscala()
        {
            // La malla de arte agrupa todos los peldaños en un solo collider.
            // El apoyo continuo asume su colisión para que los cantos no frenen la subida.
            foreach (var collider in FindObjectsByType<MeshCollider>(FindObjectsInactive.Include))
                if (collider.name == "Escala_Piedra_Solido") colisionEscalaOriginal = collider;
            escala = Grupo("A6 - La Gran Escala");
            caminoEscala = FinalRescoldoMapa.Escala;
            Vector3 origenEscala = RescoldoMapa.Rellano + Vector3.up*.8f;
            paso.Camino("Enlace del Rellano", new[] { origenEscala, caminoEscala[0] },false, pretiles: false)
                .transform.SetParent(escala.transform, true);
            paso.Camino("Apoyo de la Gran Escala", caminoEscala, false, primerPretil: 4).transform.SetParent(escala.transform, true);
            EnmarcarArranque(origenEscala);
            var sueloEscala = new Vector3[caminoEscala.Length+1];
            sueloEscala[0]=origenEscala;
            Array.Copy(caminoEscala,0,sueloEscala,1,caminoEscala.Length);
            ApoyoContinuo(escala.transform,sueloEscala,5.2f);
            Vector3 descanso = caminoEscala[caminoEscala.Length - 1];
            Vector3 borde = FinalRescoldoMapa.Borde;
            Vector3 dir = Vector3.ProjectOnPlane(borde - descanso, Vector3.up).normalized;
            Vector3 mitad = FinalRescoldoMapa.Repisa;
            var repisa = paso.Pieza(escala.transform, "Repisa del yunque", mitad - Vector3.up * .22f,
                new Vector3(5.9f,.44f,15.2f), paso.Piedra,true);
            repisa.rotation = Quaternion.LookRotation(dir);
            Vector3 lado = Vector3.Cross(Vector3.up, dir);
            for (int signo = -1; signo <= 1; signo += 2)
                paso.Linea(escala.transform, mitad + lado*(signo*2.84f) - dir*7.45f + Vector3.up*.51f,
                    mitad + lado*(signo*2.84f) + dir*7.45f + Vector3.up*.51f, paso.Hierro,.22f,true);
            paso.Pieza(escala.transform, "Yunque del Guardián", Yunque + Vector3.up*.42f,
                new Vector3(.82f,.81f,.48f), paso.Hierro);
            senalCorrea = new GameObject("Correa de la protagonista y luz del yunque");
            senalCorrea.transform.SetParent(escala.transform, false);
            Vector3 correa = Yunque + Vector3.up * .86f;
            var cuero = paso.MaterialNuevo("Cuero cobrizo de la correa", new Color(.40f,.22f,.13f),.25f);
            for (int i = 0; i < 12; i++)
            {
                Vector3 PuntoCorrea(float angulo) => correa + lado * (Mathf.Cos(angulo) * .32f) + dir * (Mathf.Sin(angulo) * .18f);
                paso.Linea(senalCorrea.transform, PuntoCorrea(i * Mathf.PI / 6f), PuntoCorrea((i + 1) * Mathf.PI / 6f), cuero, .062f);
            }
            paso.Pieza(senalCorrea.transform, "Hebilla de la correa", correa + lado * .31f,
                new Vector3(.12f, .08f, .12f), paso.Brasa);
            Farol(senalCorrea.transform, Yunque + lado * .70f, 1.50f, 13f, 3.3f);
            Vector3 pies = Yunque - dir * .8f;
            for (int i = 0; i < 5; i++)
                paso.Pieza(senalCorrea.transform, "Incrustación hacia el yunque", pies - dir * (i * .47f) + Vector3.up * .035f,
                    new Vector3(.16f,.045f,.26f), paso.Brasa).rotation = Quaternion.LookRotation(dir);
            paso.Accion(escala.transform, Yunque - Vector3.right*.42f, () => "Forjar la correa", ForjarCorrea,
                () => !Estado.Tiene(A6) && !ocupado);
            escalonDeLuz = paso.Pieza(escala.transform, "Escalón de luz que cede", descanso + dir*1.65f - Vector3.up*.16f,
                new Vector3(4.7f,.16f,1.2f), paso.Brasa).gameObject;
            escalonDeLuz.transform.rotation = Quaternion.LookRotation(dir);
            escalonDeLuz.SetActive(false);
            tramoForjado = Grupo("Tramo de la correa");
            tramoForjado.transform.SetParent(escala.transform, false);
            Peldaños(tramoForjado.transform, mitad - dir * 5.65f, borde, 26, 4.85f, paso.Hierro);
            foreach (Vector2 marca in new[] { new Vector2(0,-.04f), new Vector2(-.20f,.23f),
                new Vector2(0,.31f), new Vector2(.20f,.23f) })
            {
                Vector3 huella = borde - dir * .16f + Vector3.up * .02f + lado * marca.x + dir * (marca.y * .32f);
                paso.Pieza(tramoForjado.transform, "Constelación de la huella", huella,
                    new Vector3(.074f,.018f,.067f), paso.Brasa, false, PrimitiveType.Sphere);
            }
            // La cara este empieza justo al acabar la rampa de la correa, nunca encima de su pendiente.
            Vector3 centroBorde = new Vector3(Puerta.x - 2f, borde.y, Puerta.z);
            const float anchoBorde = 12.12f;
            paso.Pieza(escala.transform, "El Borde", centroBorde - Vector3.up * .45f,
                new Vector3(anchoBorde, .9f, 12f), paso.Piedra, false);
            // La superficie superior recibe la rampa sin una cara vertical que corte la subida.
            Vector3 radioBorde = Vector3.right * (anchoBorde * .5f);
            ApoyoContinuo(escala.transform, new[] { centroBorde + radioBorde, centroBorde - radioBorde }, 12f);
            CrearAcabadoAlba(borde);
            hojaIzquierda = paso.Pieza(escala.transform, "Puerta del Alba · hoja izquierda", Puerta + new Vector3(-.62f,1.42f,0),
                new Vector3(1.24f,2.84f,.23f), paso.Hierro,true);
            hojaDerecha = paso.Pieza(escala.transform, "Puerta del Alba · hoja derecha", Puerta + new Vector3(.62f,1.42f,0),
                new Vector3(1.24f,2.84f,.23f), paso.Hierro,true);
            paso.Figura(escala.transform, "Guardián del Alba", Puerta + new Vector3(2.2f,.13f,-2.1f), new Color(.16f,.22f,.28f), true);
            paso.Pieza(escala.transform, "Farol del Guardián", Puerta + new Vector3(2.2f,1.76f,-2.1f), Vector3.one*.31f, paso.Brasa);
            paso.Accion(escala.transform, Puerta + new Vector3(2.15f,.1f,-2f), () => "Hablar con el Guardián",
                HablarGuardian, () => Estado.Tiene(A6) && !Estado.Tiene(GuardianFinal));
            paso.Accion(escala.transform, Puerta + Vector3.forward*1.35f, () => Estado.Tiene(Alba) ? "Mirar más allá del Alba" : "Cruzar la Puerta del Alba",
                Cruzar, () => Estado.Tiene(GuardianFinal));
            paso.Checkpoint(CpEscala, CercanoPorAltura(247f), Vector3.forward);
            paso.Checkpoint(CpHueco,descanso - dir * 2f,dir);
            paso.Checkpoint(CpRepisa,Yunque - dir*.26f - lado*.27f,dir);
            paso.Checkpoint(CpAlba,Puerta + new Vector3(0,.13f,-2),Vector3.forward);
        }

        void EnmarcarArranque(Vector3 origen)
        {
            Vector3 tangente = Vector3.ProjectOnPlane(caminoEscala[1] - origen, Vector3.up).normalized;
            Vector3 costado = Vector3.Cross(Vector3.up, tangente);
            foreach (int lado in new[] { -1, 1 })
            {
                Farol(escala.transform, Vector3.Lerp(origen,caminoEscala[0],.28f) + costado*(3.37f*lado), 1.8f, 12f, 3f);
                for (int i = 1; i <= 3; i++)
                {
                    Vector3 nodo = caminoEscala[i];
                    Vector3 rumbo = caminoEscala[i + 1] - caminoEscala[i - 1];
                    Vector3 exterior = Vector3.Cross(Vector3.up, rumbo).normalized;
                    Farol(escala.transform, nodo + exterior*(2.62f*lado), .72f, 5.8f, 1.55f);
                }
            }
        }

        void Farol(Transform padre, Vector3 centro, float altura, float radio, float intensidad)
        {
            paso.Pieza(padre, "Fuste del farol", centro + Vector3.up*(altura*.43f),
                new Vector3(.27f, altura*.86f,.27f), paso.Piedra);
            var brasa = paso.Pieza(padre, "Cristal de brasa", centro + Vector3.up * altura,
                Vector3.one * .28f, paso.Brasa, false, PrimitiveType.Sphere);
            Light luzLocal = brasa.gameObject.AddComponent<Light>();
            luzLocal.color = new Color(1f,.72f,.46f);
            luzLocal.intensity = intensidad;
            luzLocal.range = radio;
        }

        void CrearAcabadoAlba(Vector3 borde)
        {
            var acabado = new GameObject("Umbral de piedra y bronce").transform;
            acabado.SetParent(escala.transform, false);
            var metalClaro = paso.MaterialNuevo("Bronce del Alba", new Color(.48f,.29f,.15f),.53f);
            guiaAlba = new GameObject("El Alba en la Puerta");
            guiaAlba.transform.SetParent(acabado, false);
            Vector3 eje = new Vector3(Puerta.x,borde.y,Puerta.z);
            for (int i = 0; i < 7; i++)
            {
                float z = -4.65f + i * 1.28f;
                paso.Pieza(acabado, "Losa de umbral", eje + new Vector3(0f,-.025f,z),
                    new Vector3(5.7f,.075f,1.22f), paso.Piedra);
                for (int signo = -1; signo <= 1; signo += 2)
                    paso.Pieza(guiaAlba.transform, "Incrustación hacia las Ruinas", eje + new Vector3(signo * 1.48f,.024f,z),
                        new Vector3(.07f,.025f,.70f), paso.Brasa);
            }
            for (int signo = -1; signo <= 1; signo += 2)
            {
                Farol(acabado, eje + new Vector3(signo * 3.68f,0,-2.1f), 2.30f, 15f, 3.2f);
                Farol(acabado, eje + new Vector3(signo * 3.82f,0,2.9f), 1.30f, 12f, 2.2f);
            }
            // Dos aros abiertos de bronce enmarcan la luz sin invadir la abertura.
            for (int i = 0; i < 24; i++)
            {
                Vector3 Arco(int k) => eje + new Vector3(4.53f * Mathf.Cos(k*Mathf.PI/24f),
                    2.4f + 4.7f * Mathf.Sin(k*Mathf.PI/24f),1.98f);
                paso.Linea(acabado, Arco(i), Arco(i+1), metalClaro, .12f);
                if (i % 3 == 0)
                    paso.Pieza(guiaAlba.transform, "Luz en el arco", Arco(i) + Vector3.back*.10f,
                        Vector3.one * .19f, paso.Brasa, false, PrimitiveType.Sphere);
            }
        }

        static Vector3 CercanoPorAltura(float altura)
        {
            foreach (var p in FinalRescoldoMapa.Escala) if (p.y >= altura) return p;
            return FinalRescoldoMapa.Escala[0];
        }

        void ApoyoContinuo(Transform padre,Vector3[] eje,float ancho)
        {
            var vertices=new Vector3[eje.Length*2];
            var tri=new int[(eje.Length-1)*6];
            for(int i=0;i<eje.Length;i++)
            {
                Vector3 rumbo=eje[Mathf.Min(i+1,eje.Length-1)]-eje[Mathf.Max(i-1,0)];
                Vector3 lateral=Vector3.Cross(Vector3.up,rumbo).normalized*ancho*.5f;
                vertices[2*i]=eje[i]-lateral;
                vertices[2*i+1]=eje[i]+lateral;
                if(i==eje.Length-1) continue;
                int t=i*6, v=i*2;
                tri[t]=v; tri[t+1]=v+2; tri[t+2]=v+1;
                tri[t+3]=v+1; tri[t+4]=v+2; tri[t+5]=v+3;
            }
            var mesh=new Mesh { name="Superficie continua de paso",vertices=vertices,triangles=tri };
            mesh.RecalculateBounds();
            apoyos.Add(mesh);
            var go=new GameObject(mesh.name);
            go.transform.SetParent(padre,false);
            go.AddComponent<MeshCollider>().sharedMesh=mesh;
        }

        void Peldaños(Transform padre, Vector3 a, Vector3 b, int n, float ancho, Material material, bool apoyoContinuo = true)
        {
            if(apoyoContinuo) ApoyoContinuo(padre,new[] {a,b},ancho);
            for (int i = 0; i < n; i++)
            {
                Vector3 x = Vector3.Lerp(a,b,i/(float)n), y = Vector3.Lerp(a,b,(i+1f)/n);
                Vector3 plano = Vector3.ProjectOnPlane(y-x,Vector3.up);
                Vector3 p = (x+y)*.5f;
                p.y -= .16f;
                paso.Pieza(padre, "Peldaño", p, new Vector3(ancho,.32f,plano.magnitude+.035f), material)
                    .rotation = Quaternion.LookRotation(plano);
            }
        }

        void CrearTransformacion()
        {
            luzFragua = Grupo("La Fragua vuelve a arder");
            Vector3 baseFuego = RescoldoMapa.Chimenea_Boca;
            for (int i = 0; i < chispas.Length; i++)
            {
                float a = i * 2.39996f;
                var p = baseFuego + new Vector3(Mathf.Sin(a)*(1.9f+i*.12f),i*3.6f,Mathf.Cos(a)*(1.9f+i*.12f));
                chispas[i] = paso.Pieza(luzFragua.transform, "Rescoldo de la chimenea", p, Vector3.one * (.28f+(i%4)*.13f),
                    paso.Brasa,false,PrimitiveType.Sphere);
            }
            for (int i = 0; i < procesion.Length; i++)
            {
                procesion[i] = paso.Figura(luzFragua.transform,"Los Sentados ante la Fragua",
                    RescoldoMapa.Fragua + new Vector3(-29f+i*2.3f,.17f,13f+i*1.1f),
                    new Color(.25f+i*.021f,.18f,.15f),false);
                procesion[i].rotation = Quaternion.Euler(0,115f,0);
            }
            flores = Grupo("Flores del Alba");
            for (int i = 0; i < 13; i++)
            {
                float d = 29f+i*4.3f;
                Vector3 p = SendaRescoldo.PuntoApoyado(d,Sesion.Protagonista.transform,(i%2==0 ? 1f : -1f)*3.05f);
                for (int j = 0; j < 4; j++)
                {
                    float a = j * Mathf.PI*.5f;
                    paso.Pieza(flores.transform, "Pétalo de brasa", p + new Vector3(Mathf.Cos(a)*.11f,.23f,Mathf.Sin(a)*.11f),
                        new Vector3(.105f,.065f,.105f),paso.Brasa,false,PrimitiveType.Sphere);
                }
            }
        }

        void Cambio(string id) => Restaurar();
        void Restaurar()
        {
            if (Activo)
            {
                var lia = GameObject.Find("Lía, alma humana");
                if (lia != null) lia.SetActive(false);
                var damian = GameObject.Find("Damián");
                if (damian != null) damian.SetActive(false);
            }
            tribunal.SetActive(Activo && !Encendida);
            rellanoTestigos.SetActive(Activo);
            for (int i = 0; i < brasasColocadas.Length; i++)
            {
                bool colocada = Colocada(i);
                brasasColocadas[i].SetActive(colocada);
                soporte[i].sharedMaterial = colocada ? paso.Hierro : materialMarca;
            }
            corrientePie.SetActive(Activo && Encendida);
            luzFragua.SetActive(Activo && Encendida);
            vado.SetActive(Activo && Encendida);
            chimenea.SetActive(Activo && Encendida);
            bool escalaAbierta = Activo && Estado.Tiene(Forja);
            escala.SetActive(escalaAbierta);
            if (colisionEscalaOriginal != null) colisionEscalaOriginal.enabled = !escalaAbierta;
            tramoForjado.SetActive(Estado.Tiene(A6));
            senalCorrea.SetActive(!Estado.Tiene(A6));
            guiaAlba.SetActive(Estado.Tiene(GuardianFinal));
            flores.SetActive(Estado.Tiene(A6));
            if (hojaIzquierda != null)
            {
                hojaIzquierda.GetComponent<Collider>().enabled = !Estado.Tiene(A6);
                hojaDerecha.GetComponent<Collider>().enabled = !Estado.Tiene(A6);
            }
            if (ceniza != null) ceniza.Invertir(Activo && Encendida);
        }

        void Update()
        {
            if (paso == null || !Sesion.Lista || !Activo) return;
            if (atmosfera != null)
            {
                luz = Mathf.MoveTowards(luz, Encendida ? 1f : 0f, Time.deltaTime * .33f);
                atmosfera.Fragua(luz);
            }
            if (Encendida)
            {
                MoverPiedras();
                AnimarFragua();
                for (int i = 0; i < chispasEntrada.Length; i++)
                {
                    float altura = Mathf.Repeat(Time.time * .46f + i / (float)chispasEntrada.Length, 1f);
                    float vuelta = altura * 9f + i * 2.39996f;
                    float radio = Mathf.Lerp(1.12f,.53f,altura);
                    chispasEntrada[i].position = EntradaCorriente +
                        new Vector3(Mathf.Cos(vuelta)*radio,.30f+5.1f*altura,Mathf.Sin(vuelta)*radio);
                    chispasEntrada[i].localScale = new Vector3(.085f,.31f,.085f) * (.6f+.4f*Mathf.Sin(Mathf.PI*altura));
                }
            }
            if (Estado.Tiene(Forja))
            {
                apertura = Mathf.MoveTowards(apertura, Estado.Tiene(A6) ? 1f : 0f, Time.deltaTime*.72f);
                float recorrido = Mathf.SmoothStep(.62f, 2.92f, apertura);
                hojaIzquierda.position = Puerta + new Vector3(-recorrido,1.42f,0);
                hojaDerecha.position = Puerta + new Vector3(recorrido,1.42f,0);
            }
            if (Sesion.Hud.Modal || Sesion.Protagonista.Guiada || Sesion.EnCinematica) return;
            if (!Encendida && Estado.Valor(Marcas) == 7 && Cerca(Jugadora,Pie,13f)) RecrearCaida();
            if (Encendida && !Estado.Tiene(Forja) && Estado.Tiene(ColumnaDos) && Cerca(Jugadora,RescoldoMapa.Rellano,8f)
                && Sesion.Protagonista.IsGrounded && !ocupado) StartCoroutine(ForjarEscala());
            if (!Estado.Tiene(Forja)) return;
            Vector3 descanso = caminoEscala[caminoEscala.Length-1];
            if (!Estado.Tiene(A6) && !cedioLuz && Cerca(Jugadora, escalonDeLuz.transform.position, 1.4f))
                StartCoroutine(CederEscalon());
            if (!Sesion.Protagonista.IsGrounded) return;
            if (Cerca(Jugadora,CercanoPorAltura(247f),3.2f) && Estado.Estado.puntoSeguro == CpRellano)
                Estado.FijarPuntoSeguro(CpEscala);
            if (!Estado.Tiene(A6) && Cerca(Jugadora,descanso,3.6f) && Estado.Estado.puntoSeguro != CpRepisa)
                Estado.FijarPuntoSeguro(CpHueco);
            if (!Estado.Tiene(A6) && Cerca(Jugadora,FinalRescoldoMapa.Repisa,6.7f)
                && Mathf.Abs(Jugadora.y - FinalRescoldoMapa.Repisa.y) < .35f && Estado.Estado.puntoSeguro == CpHueco)
            {
                Estado.FijarPuntoSeguro(CpRepisa);
                Sesion.Hud.Avisar("El escalón cedió. El farol señala el yunque del Guardián.");
            }
        }

        void AnimarFragua()
        {
            Vector3 boca = RescoldoMapa.Chimenea_Boca;
            for(int i=0;i<chispas.Length;i++)
            {
                float t = Mathf.Repeat(Time.time*.087f + i/(float)chispas.Length,1f);
                float a = i*2.39996f+Time.time*.22f;
                float r = 1.5f+3.9f*t;
                chispas[i].position = boca+new Vector3(Mathf.Sin(a)*r, t*73f, Mathf.Cos(a)*r);
                chispas[i].localScale=Vector3.one*((.25f+i%4*.09f)*Mathf.Sin(t*Mathf.PI));
            }
            llegadaProcesion = Mathf.MoveTowards(llegadaProcesion,1f,Time.deltaTime*.053f);
            for(int i=0;i<procesion.Length;i++)
                procesion[i].position = RescoldoMapa.Fragua+new Vector3(-29f+i*2.3f+19f*llegadaProcesion,
                    .18f + (llegadaProcesion < 1f ? .018f*Mathf.Sin(Time.time*8+i) : 0f),13f+i*1.1f-6f*llegadaProcesion);
        }

        IEnumerator CederEscalon()
        {
            cedioLuz = true;
            escalonDeLuz.SetActive(true);
            fuente.PlayOneShot(viento,.48f);
            yield return new WaitForSeconds(.33f);
            escalonDeLuz.SetActive(false);
        }

        void MoverPiedras()
        {
            var puntos = FinalRescoldoMapa.Vado;
            for (int i = 0; i < puntos.Length; i++)
            {
                var d = puntos[i];
                if (piedras[i] == null) continue;
                Vector3 deltaP = Jugadora - piedras[i].position;
                bool encima = Mathf.Abs(deltaP.y) < .36f &&
                    new Vector2(deltaP.x,deltaP.z).sqrMagnitude <= d.radio * d.radio && Sesion.Protagonista.IsGrounded;
                if (encima) pasoVado = i;
                if (d.tramo != "2") continue;
                Vector3 anterior = piedras[i].position;
                piedras[i].position = d.centro + Vector3.up*(Mathf.Sin(Time.time*1.6f+i*Mathf.PI)*.4f);
                if (encima && !Sesion.Protagonista.Guiada)
                    Sesion.Protagonista.Empujar(piedras[i].position-anterior);
            }
        }

        IEnumerator ForjarEscala()
        {
            ocupado = true;
            Estado.Activar(A5,CpRellano);
            fuente.PlayOneShot(metal,.8f);
            yield return new WaitForSeconds(.8f);
            while (Sesion.Hud.Modal) yield return null;
            Sesion.Hud.AbrirDialogo("Bastián · desde la Fragua", new[] {
                "Ya han llegado las cadenas de Lía, Damián y Vera. Los Sentados también se levantan.",
                "Cada peso que se suelta deja un escalón para quien viene después." }, () =>
                {
                    Estado.Activar(Forja);
                    ocupado = false;
                    Sesion.Hud.Avisar("La Gran Escala ha vuelto. Queda un hueco bajo la Puerta.");
                });
        }

        void ForjarCorrea()
        {
            Sesion.Hud.AbrirDialogo(RescoldoHUD.Protagonista,
                new[] { "Puedo soltar la correa. Lo que nos une sigue conmigo." }, () =>
                {
                    Estado.Activar(A6,CpRepisa);
                    fuente.PlayOneShot(metal,.9f);
                    Sesion.Hud.Avisar("La correa se volvió camino. Sube hacia la Puerta del Alba.");
                });
        }

        void HablarGuardian()
        {
            Sesion.Hud.AbrirDialogo("Guardián", new[] {
                "Yo fui el primero que llegó a esta caldera con una cadena.",
                "Con la mía hice este farol. Alguien tenía que alumbrar a los que venían detrás.",
                "Sube. Lo que buscas sigue por encima de esta luz." }, () => Estado.Activar(GuardianFinal,CpAlba));
        }

        void Cruzar()
        {
            if (ocupado) return;
            if (!Application.CanStreamedLevelBeLoaded(SiguienteEscena))
            {
                Sesion.Hud.Avisar("No se pudo abrir Las Ruinas del Recuerdo.", true);
                return;
            }
            Estado.Activar(Alba, CpAlba);
            if (!Estado.Guardar()) return;
            StartCoroutine(CruzarAlba());
        }

        IEnumerator CruzarAlba()
        {
            ocupado = true;
            Sesion.EnCinematica = true;
            Sesion.AplicarBloqueos();
            fuente.PlayOneShot(viento, .34f);
            Sesion.Hud.OcultarObjetivo();
            // El paso común a todos los mundos: «Fin del mundo: El Rescoldo», la luz sube y empieza Las Ruinas del Recuerdo.
            HuellasDeLuz.Viaje.ViajeEntreMundos.Terminar(HuellasDeLuz.Viaje.Mundos.Rescoldo);
            yield break;
        }

        public string Objetivo()
        {
            if (Encendida && Cerca(Jugadora,MiradorChimenea,6f)) return "Lee la hoja junto al yunque y vuelve a la Isla de la Corriente.";
            if (Estado.Tiene(Alba)) return "El Rescoldo completado.";
            if (Estado.Tiene(GuardianFinal)) return "Cruza la Puerta del Alba.";
            if (Estado.Tiene(A6)) return "Sube por el tramo de la correa y habla con el Guardián.";
            if (Estado.Tiene(Forja)) return Estado.Estado.puntoSeguro == CpRepisa ?
                "Acércate al farol y usa E en la correa del yunque." : "Sube la Gran Escala hasta el hueco de la Puerta.";
            if (Estado.Tiene(A5)) return "Observa cómo se forjan los escalones.";
            if (Encendida) return Jugadora.y < 30f ? "Ve al círculo de brasas junto al desembarco y pulsa E para subir al Vado." :
                "Cruza el Vado entre las piedras y las columnas de aire.";
            int confirmadas = (Colocada(0) ? 1 : 0) + (Colocada(1) ? 1 : 0) + (Colocada(2) ? 1 : 0);
            return brasaElegida >= 0
                ? $"{confirmadas}/3 brasas · Llevas la de {Testigos[brasaElegida]}. Busca la marca del lugar que mencionó."
                : $"{confirmadas}/3 brasas · Escucha a un testigo y lleva su brasa a la marca de su recuerdo.";
        }

        public Vector3 Destino()
        {
            if (Encendida && Cerca(Jugadora,MiradorChimenea,6f))
                return Estado.Tiene(IdRegistro(4)) ? MiradorChimenea - Vector3.right*1.8f : MiradorChimenea+new Vector3(1.4f,0,1.5f);
            if (Estado.Tiene(GuardianFinal)) return Puerta+Vector3.forward*1.35f;
            if (Estado.Tiene(A6))
                return Jugadora.y < 319.8f ? FinalRescoldoMapa.Borde : Puerta+new Vector3(2.15f,0,-2);
            if (Estado.Tiene(Forja))
            {
                if (Estado.Estado.puntoSeguro == CpRepisa) return Yunque;
                int cercano = 0;
                for (int i = 1; i < caminoEscala.Length; i++)
                    if ((caminoEscala[i]-Jugadora).sqrMagnitude < (caminoEscala[cercano]-Jugadora).sqrMagnitude) cercano=i;
                return caminoEscala[Mathf.Min(cercano+2,caminoEscala.Length-1)];
            }
            if (Estado.Tiene(A5)) return RescoldoMapa.Rellano;
            if (Encendida)
            {
                if (Jugadora.y < 30f) return EntradaCorriente;
                var datos = FinalRescoldoMapa.Vado;
                return pasoVado == datos.Length-1 ? RescoldoMapa.Rellano :
                    datos[Mathf.Min(pasoVado+1,datos.Length-1)].centro;
            }
            if (brasaElegida >= 0)
            {
                // Q señala el conjunto de marcas. La deducción queda a cargo del jugador.
                return (marcas[0]+marcas[2])*.5f;
            }
            for (int i=0;i<3;i++) if (!TieneBrasa(i)) return personajes[i];
            for (int i=0;i<3;i++) if (!Colocada(i)) return personajes[i];
            return Pie;
        }

        public void Ayuda()
        {
            int etapa = Estado.Tiene(A6) ? 4 : Estado.Tiene(Forja) ? 3 : Encendida ? 2 : brasaElegida >= 0 ? 1 : 0;
            if (etapa != etapaPista) { etapaPista=etapa; pista=0; }
            string[][] textos = {
                new[] {"Bastián, Damián y Lía recuerdan la misma caída. Habla con uno para tomar su brasa.","Cada pedestal está identificado por un lugar. Une cada brasa con el lugar del relato."},
                new[] {"Acércate a los pedestales para leer sus nombres.","En su relato, " + (brasaElegida >= 0 ? Testigos[brasaElegida] + " menciona " + Lugares[brasaElegida] : "cada testigo menciona un lugar") + "."},
                new[] {"Las piedras pequeñas respiran. Espera a que la siguiente quede a tu altura.","Las chispas altas señalan las columnas de aire. Acércate al borde y pulsa E."},
                new[] {"La luz del yunque está bajo el hueco.","Baja a la repisa y pulsa E junto al yunque."},
                new[] {"La correa ya forma un tramo de escalones.","Busca al Guardián justo antes de la Puerta."}
            };
            Sesion.Hud.Avisar(textos[etapa][Mathf.Min(pista++,1)]);
        }

        public bool Permitido(Vector3 p)
        {
            if (!Activo) return false;
            if (Cerca(p,Pie,19f)) return true;
            if (!Encendida) return false;
            if (Cerca(p,MiradorChimenea,7f)) return true;
            if (Cerca(p,RescoldoMapa.Rellano,19f)) return true;
            foreach (var d in FinalRescoldoMapa.Vado)
                if (Cerca(p,d.centro,d.radio+4.8f)) return true;
            if (!Estado.Tiene(Forja)) return false;
            foreach (var d in caminoEscala) if (Cerca(p,d,6.3f)) return true;
            return Cerca(p,FinalRescoldoMapa.Repisa,9.5f) ||
                (Estado.Tiene(A6) && Cerca(p,Puerta,12f));
        }

        static bool Cerca(Vector3 a, Vector3 b, float radio) => (a-b).sqrMagnitude < radio*radio;
    }
}
