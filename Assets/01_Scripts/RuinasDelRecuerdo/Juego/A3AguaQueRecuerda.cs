using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using C = HuellasDeLuz.Ruinas.ContenidoRuinas;

namespace HuellasDeLuz.Ruinas
{
    /// <summary>
    /// A3 · El agua que recuerda (Acueducto de los Ecos y Jardines Petrificados, Nerea). Documento maestro §08:
    /// el agua nace en el manantial (gota) y debe llegar al jardín (hoja) pasando por dos depósitos (cuenco A y cuenco B).
    ///  · Dos tramos rotos del canal (A3_CANAL_01/02) se recuerdan desde sus estelas de la gota. Los ecos de canal no tienen
    ///    temporizador mientras dura la prueba de flujo (no son plataformas: nadie camina por ellos).
    ///  · Tres desviadores (A3_D1..D3) con dos posiciones: norte (cuenco, cuenco, hoja: la buena) o este (desagüe).
    ///  · Recorrido correcto: manantial → canal 1 → D1 → depósito A → canal 2 → D2 → depósito B → D3 → canal 3 → jardín.
    ///  · El agua se calcula a partir del estado (canales recordados, desviadores y niveles), tramo a tramo, cada fotograma.
    ///    Una salida equivocada se ve: el agua cae al valle por el desagüe, o se derrama por el tramo roto. Girar el
    ///    desviador lo corrige al momento; nunca hay que reiniciar el acertijo.
    ///  · A3_FUENTE confirma cuando los dos depósitos están llenos y el agua llega al jardín: los canales quedan en piedra,
    ///    el jardín florece, se abre el interior del Archivo (A3_PUERTA_ARCHIVO) y el atajo a la Plaza (A3_ATAJO + puerta).
    /// Guardado: ruinas.a3.nerea, .pista, .canal1_visto, .canal2_visto, .deposito_a, .deposito_b, .completado y los valores
    /// ruinas.a3.d1..d3 (posición de cada desviador). Los ecos de los canales nunca se guardan.
    /// </summary>
    public class A3AguaQueRecuerda : AcertijoRuinas
    {
        static readonly int Llenado = Shader.PropertyToID("_Llenado");
        static readonly int Espectral = Shader.PropertyToID("_Espectral");
        static readonly string[] Ordinal = { "primer", "segundo", "tercer" };
        static readonly string[] Meta = { "el primer cuenco", "el segundo cuenco", "la hoja del jardín" };

        /// <summary>Un trozo de agua de la escena con su relleno (_Llenado 0..1 a lo largo).</summary>
        public sealed class Agua
        {
            public string Id;
            public GameObject Objeto;
            public Renderer[] Renderers;
            public Func<bool> Alimentada;
            public float Nivel, Segundos = 1.4f, Espectral;
            public bool Llena => Nivel >= 0.999f;
            public bool Corre => Nivel > 0.02f;
        }

        public sealed class Deposito
        {
            public string Id;
            public Transform Raiz, AguaNivel, Vacio, Lleno;
            public float Nivel;
            public Func<bool> Alimentado;
            public bool LLeno => Nivel >= 0.999f;
        }

        public sealed class Desviador
        {
            public int Numero;
            public Transform Raiz, Corona;
            public Quaternion Base;
            public AccionRuinas Accion;
            public float Mostrado;
        }

        public readonly EcoDelPasado[] Canales = new EcoDelPasado[2];
        public readonly AnclaEco[] Anclas = new AnclaEco[2];
        public readonly Desviador[] Desviadores = new Desviador[3];
        public readonly Dictionary<string, Agua> Aguas = new Dictionary<string, Agua>();
        public Deposito DepositoA { get; private set; }
        public Deposito DepositoB { get; private set; }
        public AccionRuinas Fuente { get; private set; }
        public EcoDelPasado Atajo { get; private set; }
        public PuertaRuinas PuertaArchivo { get; private set; }
        public PuertaRuinas PuertaAtajo { get; private set; }
        public int Intentos { get; private set; }

        Transform nerea, camFuente, camJardin, camFlujo, surtidor, jardinSeco, jardinVivo, arbolFlor;
        readonly List<Agua> orden = new List<Agua>();
        MaterialPropertyBlock bloque;
        readonly Dictionary<string, bool> avisado = new Dictionary<string, bool>();
        /// <summary>Gotas de luz sobre los tramos: qué está unido y qué no, visto desde la pasarela.</summary>
        public CorrienteVisible Corriente { get; private set; }
        /// <summary>Uniones ya mostradas con su plano (no se guardan: al cargar se dan por vistas las que ya están hechas).</summary>
        readonly HashSet<string> uniones = new HashSet<string>();
        bool unionesIniciadas, mostrandoUnion;
        public int UnionesMostradas { get; private set; }

        public override string Id => "A3";
        public override string Bandera => C.A3;

        /// <summary>0 = norte (hacia su cuenco u hoja, la buena), 1 = este (desagüe).</summary>
        public int Posicion(int n) => Completado ? 0 : Estado.Valor(C.Desviador(n), 1);
        public bool HaciaMeta(int n) => Posicion(n) == 0;
        public bool AguaEnJardin => Aguas["A3_AGUA_Jardin"].Llena;
        public bool Listo => DepositoA.LLeno && DepositoB.LLeno && AguaEnJardin;

        // ---------------------------------------------------------------- preparación

        public override void Preparar()
        {
            bloque = new MaterialPropertyBlock();
            Transform z = Sesion.Zona("Z04_Acueducto"), j = Sesion.Zona("Z07_Jardines");
            nerea = Buscar(z, "Personajes/Nerea");
            Personaje(nerea, "Nerea", Lineas, () =>
            {
                Estado.Activar(C.A3Nerea, C.PuntoSeguro("CP_Z04_Llegada"));
                Estado.Activar(C.A3Pista);
            });

            for (int k = 0; k < 2; k++)
            {
                string id = $"A3_CANAL_0{k + 1}";
                Canales[k] = EcoDelPasado.Crear(transform, id, $"El {Ordinal[k]} canal", z, Sesion.Protagonista);
                Anclas[k] = AnclaEco.Instalar(Buscar(z, $"Anclas/{id}_ANCLA"), Canales[k], $"Recordar el {Ordinal[k]} canal");
                // Prueba de flujo: el recuerdo del canal se mantiene mientras haga falta (documento §08).
                Anclas[k].SinLimite = true;
                Anclas[k].Bloqueo = () => Estado.Tiene(C.A3Nerea) ? null :
                    "La estela de la gota está húmeda bajo tu mano. Quizá quien cuidaba este canal pueda decirte qué recuerda.";
                int kk = k;
                Anclas[k].Activada += a => AlRecordarCanal(kk);
            }

            Transform interactivos = Buscar(z, "Interactivos");
            for (int n = 1; n <= 3; n++)
            {
                Transform d = Buscar(interactivos, "A3_D" + n);
                var dv = new Desviador { Numero = n, Raiz = d, Corona = d.Find("Corona") };
                // La escena trae la corona girada 90° (desagüe). Su base es la orientación norte.
                dv.Base = dv.Corona.localRotation * Quaternion.Euler(0f, -90f, 0f);
                dv.Mostrado = Posicion(n);
                dv.Accion = d.gameObject.AddComponent<AccionRuinas>();
                dv.Accion.PuntoInteraccion = d.Find("PuntoInteraccion");
                // La pila queda bajo la pasarela, tras el pretil: la vista se comprueba contra su atril de lectura
                // (A3_Dn_Atril, en el pretil este, a la altura de la pasarela), que es lo que la protagonista tiene delante.
                var mira = new GameObject("Mira_Atril").transform;
                mira.SetParent(d, false);
                mira.position = new Vector3(108.25f, dv.Accion.PuntoInteraccion.position.y, d.position.z);
                dv.Accion.Objeto = mira;
                dv.Accion.Radio = 2.2f;
                int nn = n;
                dv.Accion.Texto = () => $"Girar el {Ordinal[nn - 1]} desviador  ·  ahora hacia {(HaciaMeta(nn) ? Meta[nn - 1] : "el desagüe")}";
                dv.Accion.Condicion = s => !Completado;
                dv.Accion.Accion = s => Girar(nn);
                Desviadores[n - 1] = dv;
            }

            DepositoA = NuevoDeposito(interactivos, "A3_DEPOSITO_A");
            DepositoB = NuevoDeposito(interactivos, "A3_DEPOSITO_B");

            Transform aguaZ = Buscar(interactivos, "Agua"), aguaJ = Buscar(j, "Interactivos/Agua");
            EcoDelPasado c1 = Canales[0], c2 = Canales[1];
            // Orden del recorrido: cada tramo se alimenta del anterior (las condiciones leen el nivel ya calculado).
            Nuevo(aguaZ, "A3_AGUA_Manantial", () => true);
            Nuevo(aguaZ, "A3_AGUA_C1a", () => Lleno("A3_AGUA_Manantial"));
            Nuevo(aguaZ, "A3_AGUA_Cascada_C1Roto", () => Lleno("A3_AGUA_C1a") && !c1.Solido, 1f);
            Nuevo(aguaZ, "A3_AGUA_C1b", () => Lleno("A3_AGUA_C1a") && c1.Solido);
            Nuevo(aguaZ, "A3_AGUA_C1c", () => Lleno("A3_AGUA_C1b"));
            Nuevo(aguaZ, "A3_AGUA_D1", () => Lleno("A3_AGUA_C1c"), 0.8f);
            Nuevo(aguaZ, "A3_AGUA_D1_Norte", () => Lleno("A3_AGUA_D1") && HaciaMeta(1), 1f);
            Nuevo(aguaZ, "A3_AGUA_D1_Desague", () => Lleno("A3_AGUA_D1") && !HaciaMeta(1), 1f);
            DepositoA.Alimentado = () => Lleno("A3_AGUA_D1_Norte");
            Nuevo(aguaZ, "A3_AGUA_C2a", () => DepositoA.LLeno);
            Nuevo(aguaZ, "A3_AGUA_Cascada_C2Roto", () => Lleno("A3_AGUA_C2a") && !c2.Solido, 1f);
            Nuevo(aguaZ, "A3_AGUA_C2b", () => Lleno("A3_AGUA_C2a") && c2.Solido);
            Nuevo(aguaZ, "A3_AGUA_C2c", () => Lleno("A3_AGUA_C2b"));
            Nuevo(aguaZ, "A3_AGUA_D2", () => Lleno("A3_AGUA_C2c"), 0.8f);
            Nuevo(aguaZ, "A3_AGUA_D2_Norte", () => Lleno("A3_AGUA_D2") && HaciaMeta(2), 1f);
            Nuevo(aguaZ, "A3_AGUA_D2_Desague", () => Lleno("A3_AGUA_D2") && !HaciaMeta(2), 1f);
            DepositoB.Alimentado = () => Lleno("A3_AGUA_D2_Norte");
            // El depósito B desagua por su boca norte directamente en la pila de D3.
            Nuevo(aguaZ, "A3_AGUA_D3", () => DepositoB.LLeno, 0.8f);
            Nuevo(aguaZ, "A3_AGUA_D3_Norte", () => Lleno("A3_AGUA_D3") && HaciaMeta(3), 1f);
            Nuevo(aguaZ, "A3_AGUA_D3_Desague", () => Lleno("A3_AGUA_D3") && !HaciaMeta(3), 1f);
            Nuevo(aguaZ, "A3_AGUA_C3", () => Lleno("A3_AGUA_D3_Norte"), 4f);
            Nuevo(aguaJ, "A3_AGUA_Jardin", () => Lleno("A3_AGUA_C3"), 2f);
            PrepararCorriente(z.root);

            Transform fuente = Buscar(j, "Interactivos/A3_FUENTE");
            surtidor = fuente.Find("Surtidor");
            camFuente = fuente.Find("Camara");
            Fuente = fuente.gameObject.AddComponent<AccionRuinas>();
            Fuente.PuntoInteraccion = fuente.Find("PuntoInteraccion");
            // El punto de interacción está fuera de la balaustrada del estanque (COL_Z07_TerrazaT1, a 0,8 m y 1,45 m de alto):
            // la vista se comprueba contra la propia balaustrada, justo detrás de la cual empieza la fuente.
            var miraFuente = new GameObject("Mira_Balaustrada").transform;
            miraFuente.SetParent(fuente, false);
            miraFuente.position = Vector3.MoveTowards(Fuente.PuntoInteraccion.position, new Vector3(fuente.position.x, Fuente.PuntoInteraccion.position.y, fuente.position.z), 1.1f);
            Fuente.Objeto = miraFuente;
            Fuente.Radio = 2.4f;
            Fuente.Texto = () => "Poner las manos en la fuente de la hoja";
            Fuente.Condicion = s => !Completado;
            Fuente.Accion = s => Comprobar();

            camJardin = Buscar(j, "Camaras/A3_CAM_Jardin");
            camFlujo = Buscar(z, "Camaras/A3_CAM_Flujo");
            jardinSeco = Buscar(j, "Presente/JardinSeco/Z07_JardinSeco");
            jardinVivo = Buscar(j, "Restaurado/JardinRestaurado/Z07_JardinVivo");
            arbolFlor = Buscar(j, "Restaurado/JardinRestaurado/Z07_ArbolAntiguo_Flor");
            Atajo = EcoDelPasado.Crear(transform, "A3_ATAJO", "La escalera del atajo", j, Sesion.Protagonista);
            PuertaArchivo = PuertaRuinas.Crear(transform, Buscar(Sesion.Zona("Z06_Archivo"), "Interactivos"), "A3_PUERTA_ARCHIVO");
            PuertaAtajo = PuertaRuinas.Crear(transform, Buscar(Sesion.Zona("Z05_Plaza"), "Interactivos"), "A3_PUERTA_ATAJO");
        }

        /// <summary>
        /// Las gotas de luz siguen el recorrido del agua tramo a tramo, cada uno desde donde acaba el anterior. Los tramos
        /// por donde el agua se pierde (desagües y canales rotos) laten en ámbar cuando corren.
        /// </summary>
        void PrepararCorriente(Transform escena)
        {
            Corriente = gameObject.AddComponent<CorrienteVisible>();
            if (!Corriente.Preparar(escena)) return;
            Vector3? Fila(string id, Vector3? desde, bool perdida = false) =>
                Aguas.TryGetValue(id, out Agua a) ? Corriente.Tramo(id, a.Objeto, desde, () => a.Nivel, perdida) : desde;
            Vector3? m = Fila("A3_AGUA_Manantial", null);
            Vector3? c1a = Fila("A3_AGUA_C1a", m);
            Fila("A3_AGUA_Cascada_C1Roto", c1a, true);
            Vector3? c1 = Fila("A3_AGUA_C1c", Fila("A3_AGUA_C1b", c1a));
            Vector3? d1 = Fila("A3_AGUA_D1", c1);
            Fila("A3_AGUA_D1_Desague", d1, true);
            Vector3? c2a = Fila("A3_AGUA_C2a", Fila("A3_AGUA_D1_Norte", d1));
            Fila("A3_AGUA_Cascada_C2Roto", c2a, true);
            Vector3? d2 = Fila("A3_AGUA_D2", Fila("A3_AGUA_C2c", Fila("A3_AGUA_C2b", c2a)));
            Fila("A3_AGUA_D2_Desague", d2, true);
            Vector3? d3 = Fila("A3_AGUA_D3", Fila("A3_AGUA_D2_Norte", d2));
            Fila("A3_AGUA_D3_Desague", d3, true);
            Fila("A3_AGUA_Jardin", Fila("A3_AGUA_C3", Fila("A3_AGUA_D3_Norte", d3)));
        }

        // ---------------------------------------------------------------- uniones: la cámara muestra el agua que pasa

        /// <summary>Cada vez que el agua cruza por primera vez una unión nueva, un plano breve la acompaña.</summary>
        void Uniones()
        {
            var estado = new (string clave, bool hecha, string[] tramos, float segundos, bool final)[]
            {
                ("canal1", Lleno("A3_AGUA_C1b"), new[] { "A3_AGUA_C1a", "A3_AGUA_C1b", "A3_AGUA_C1c" }, 4.2f, false),
                ("depositoA", DepositoA.LLeno, new[] { "A3_AGUA_D1", "A3_AGUA_D1_Norte" }, 3.4f, false),
                ("canal2", Lleno("A3_AGUA_C2b"), new[] { "A3_AGUA_C2a", "A3_AGUA_C2b", "A3_AGUA_C2c" }, 4.2f, false),
                ("jardin", AguaEnJardin, new[] { "A3_AGUA_D3_Norte", "A3_AGUA_C3", "A3_AGUA_Jardin" }, 6.5f, true),
            };
            if (!unionesIniciadas)
            {
                // Al cargar una partida, lo que ya estaba unido no se vuelve a mostrar.
                unionesIniciadas = true;
                foreach (var e in estado) if (e.hecha) uniones.Add(e.clave);
                return;
            }
            if (mostrandoUnion || Sesion.EnCinematica || Sesion.Hud.Modal) return;
            foreach (var e in estado)
                if (e.hecha && !uniones.Contains(e.clave))
                {
                    uniones.Add(e.clave);
                    StartCoroutine(MostrarUnion(e.tramos, e.segundos, e.final));
                    return;
                }
        }

        IEnumerator MostrarUnion(string[] ids, float segundos, bool final)
        {
            if (Corriente == null || !Corriente.Lista) yield break;
            List<Vector3> ruta = Corriente.Recorrido(1.0f, ids);
            if (ruta.Count == 0) yield break;
            mostrandoUnion = true;
            UnionesMostradas++;
            Sesion.EmpezarCinematica();
            Sesion.Hud.SetIndicacion(null);
            // La cámara va del lado de la protagonista (la pasarela), mirando el agua por encima del pretil.
            Vector3 medio = Vector3.zero;
            foreach (Vector3 p in ruta) medio += p;
            medio /= ruta.Count;
            Vector3 eje = ruta[ruta.Count - 1] - ruta[0];
            eje.y = 0f;
            Vector3 lado = eje.sqrMagnitude > 0.01f ? Vector3.Cross(Vector3.up, eje).normalized : Vector3.right;
            Vector3 aElla = Pos - medio;
            if (Vector3.Dot(lado, aElla) < 0f) lado = -lado;
            Sesion.Encuadre.Seguir(ruta, segundos, final ? 9f : 7f, lado, final ? 5f : 3.6f);
            SonidosRuinas.Tocar("agua", 0.7f);
            SonidosRuinas.Tocar("union", 0.9f);
            if (final) SonidosRuinas.Tocar("campana", 0.45f);
            yield return new WaitForSeconds(segundos + 0.6f);
            Sesion.Encuadre.Soltar();
            Sesion.TerminarCinematica();
            mostrandoUnion = false;
        }

        Deposito NuevoDeposito(Transform interactivos, string id)
        {
            Transform r = Buscar(interactivos, id);
            var d = new Deposito { Id = id, Raiz = r, AguaNivel = r.Find("Agua"), Vacio = r.Find("Nivel_Vacio"), Lleno = r.Find("Nivel_Lleno") };
            if (d.AguaNivel == null || d.Vacio == null || d.Lleno == null) Debug.LogError("Ruinas A3: al depósito " + id + " le faltan Agua/Nivel_Vacio/Nivel_Lleno.");
            return d;
        }

        void Nuevo(Transform grupo, string id, Func<bool> alimentada, float segundos = 1.4f)
        {
            Transform t = Buscar(grupo, id);
            if (t == null) return;
            var a = new Agua { Id = id, Objeto = t.gameObject, Renderers = t.GetComponentsInChildren<Renderer>(true), Alimentada = alimentada, Segundos = segundos };
            a.Nivel = t.gameObject.activeSelf ? 1f : 0f;
            Aguas[id] = a;
            orden.Add(a);
        }

        bool Lleno(string id) => Aguas.TryGetValue(id, out Agua a) && a.Llena;

        public override void AplicarEstadoGuardado()
        {
            if (Completado)
            {
                foreach (EcoDelPasado c in Canales) c.Restaurar(true);
                Atajo.Restaurar(true);
                PuertaArchivo?.Abrir(true);
                PuertaAtajo?.Abrir(true);
                Florecer();
            }
            foreach (Desviador d in Desviadores) { d.Mostrado = Posicion(d.Numero); PonerCorona(d, d.Mostrado); }
            // El agua vuelve tal como corresponde al estado, sin animación: se simula hasta estabilizarse.
            for (int i = 0; i < 60; i++) Simular(1f);
        }

        // ---------------------------------------------------------------- interacción

        void AlRecordarCanal(int k)
        {
            string bandera = k == 0 ? C.A3Canal1 : C.A3Canal2;
            Estado.Activar(bandera);
            // El plano llega cuando el agua pasa de verdad por el canal recordado (Uniones), no antes.
            Sesion.Hud.Avisar(k == 0
                ? "El canal recuerda su forma y el agua del manantial pasa por encima. Mientras dure la prueba, el recuerdo no se apaga."
                : "El segundo canal vuelve a unir las dos orillas del arco. El agua que salga del primer cuenco ya tiene por dónde seguir.");
        }

        IEnumerator Encuadre(Transform cam, float segundos)
        {
            if (cam == null) yield break;
            yield return Sesion.Encuadrar(cam.position, cam.rotation, segundos);
        }

        public void Girar(int n)
        {
            if (Completado) return;
            int nueva = Posicion(n) == 0 ? 1 : 0;
            Estado.PonerValor(C.Desviador(n), nueva);
            avisado.Remove("desague" + n);
            SonidosRuinas.Tocar("tic", 0.9f);
            SonidosRuinas.Tocar("eco", 0.25f);
        }

        void Comprobar()
        {
            if (Completado) return;
            Intentos++;
            if (Listo) { StartCoroutine(Completar()); return; }
            SonidosRuinas.Tocar("revision", 0.8f);
            string motivo =
                !DepositoA.LLeno ? "El primer cuenco del acueducto todavía no se ha llenado." :
                !DepositoB.LLeno ? "El primer cuenco está lleno, pero el segundo no." :
                "Los dos cuencos están llenos, pero el agua no baja hasta el jardín.";
            Sesion.Hud.Avisar("La fuente sigue seca. " + motivo);
        }

        IEnumerator Completar()
        {
            Sesion.EmpezarCinematica();
            Sesion.Hud.SetIndicacion(null);
            Estado.Activar(C.A3, C.PuntoSeguro("CP_Z07_Fuente"));
            SonidosRuinas.Tocar("sello", 1f);
            // 1 · La fuente vuelve a manar (encuadrada entera, desde el lado de su punto de cámara).
            if (surtidor != null) surtidor.gameObject.SetActive(true);
            Transform fuente = surtidor != null ? surtidor.parent : null;
            if (fuente != null) Sesion.Encuadre.Enfocar(fuente, camFuente != null ? camFuente.position : Pos, 1.5f);
            else if (camFuente != null) Sesion.Encuadre.Mostrar(camFuente);
            SonidosRuinas.Tocar("agua", 0.8f);
            yield return new WaitForSeconds(2.2f);
            // 2 · El jardín florece alrededor del árbol antiguo.
            Florecer();
            SonidosRuinas.Tocar("campana", 0.6f);
            if (arbolFlor != null) Sesion.Encuadre.Enfocar(arbolFlor, camJardin != null ? camJardin.position : Pos, 1.25f);
            else if (camJardin != null) Sesion.Encuadre.Mostrar(camJardin);
            yield return new WaitForSeconds(3.0f);
            // 3 · Un pulso de oro recorre todo el acueducto, del manantial al jardín, y los canales quedan en piedra.
            foreach (EcoDelPasado c in Canales) c.Restaurar(false);
            if (Corriente != null && Corriente.Lista)
            {
                Corriente.PulsoDeOro(6f);
                List<Vector3> todo = Corriente.Recorrido(1.0f, "A3_AGUA_C1a", "A3_AGUA_C1b", "A3_AGUA_C1c", "A3_AGUA_D1_Norte",
                    "A3_AGUA_C2a", "A3_AGUA_C2b", "A3_AGUA_C2c", "A3_AGUA_D2_Norte", "A3_AGUA_D3_Norte", "A3_AGUA_C3");
                if (todo.Count > 1)
                {
                    Vector3 eje = todo[todo.Count - 1] - todo[0];
                    eje.y = 0f;
                    Sesion.Encuadre.Seguir(todo, 6f, 14f, Vector3.Cross(Vector3.up, eje).normalized * -1f, 8f);
                }
                else if (camFlujo != null) Sesion.Encuadre.Mostrar(camFlujo);
                SonidosRuinas.Tocar("union", 1f);
                yield return new WaitForSeconds(6.4f);
            }
            else
            {
                if (camFlujo != null) Sesion.Encuadre.Mostrar(camFlujo);
                yield return new WaitForSeconds(2.2f);
            }
            Atajo.Restaurar(true);
            PuertaArchivo?.Abrir(false);
            PuertaAtajo?.Abrir(false);
            Sesion.Encuadre.Soltar();
            Sesion.TerminarCinematica();
            Sesion.Hud.Avisar("El agua llega al jardín y la fuente vuelve a manar. Nerea: «Lo que se cuida sigue dando flor.» Se abren el interior del Archivo y el atajo a la Plaza.");
        }

        void Florecer()
        {
            if (surtidor != null) surtidor.gameObject.SetActive(true);
            if (jardinSeco != null) jardinSeco.gameObject.SetActive(false);
            Mostrar(jardinVivo);
            Mostrar(arbolFlor);
        }

        static void Mostrar(Transform t)
        {
            if (t == null) return;
            // El grupo Restaurado de la zona puede venir apagado: se encienden los padres hasta la zona.
            for (Transform p = t; p != null && p.name != "Ruinas_del_Recuerdo"; p = p.parent) p.gameObject.SetActive(true);
        }

        // ---------------------------------------------------------------- flujo

        void Simular(float dt)
        {
            foreach (Agua a in orden)
            {
                bool alimentada = a.Alimentada();
                float meta = alimentada ? 1f : 0f;
                // Se llena a su ritmo y se vacía algo más deprisa (el agua deja de llegar).
                a.Nivel = Mathf.MoveTowards(a.Nivel, meta, dt / (alimentada ? a.Segundos : a.Segundos * 0.6f));
            }
            foreach (Deposito d in new[] { DepositoA, DepositoB })
            {
                bool lleno = d.Alimentado != null && d.Alimentado();
                d.Nivel = Mathf.MoveTowards(d.Nivel, lleno ? 1f : 0f, dt / (lleno ? 5f : 7f));
            }
        }

        void Pintar()
        {
            foreach (Agua a in orden)
            {
                bool visible = a.Nivel > 0.001f;
                if (a.Objeto.activeSelf != visible) a.Objeto.SetActive(visible);
                if (!visible) continue;
                // El agua que corre por un canal recordado brilla como el eco; sobre la piedra restaurada, agua viva.
                float espectral = a.Id == "A3_AGUA_C1b" ? (Canales[0].Estado == EcoDelPasado.Fase.Restaurado ? 0f : 0.6f)
                    : a.Id == "A3_AGUA_C2b" ? (Canales[1].Estado == EcoDelPasado.Fase.Restaurado ? 0f : 0.6f) : 0f;
                foreach (Renderer r in a.Renderers)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(bloque);
                    bloque.SetFloat(Llenado, a.Nivel);
                    bloque.SetFloat(Espectral, espectral);
                    r.SetPropertyBlock(bloque);
                }
            }
            foreach (Deposito d in new[] { DepositoA, DepositoB })
            {
                if (d.AguaNivel == null) continue;
                bool visible = d.Nivel > 0.01f;
                if (d.AguaNivel.gameObject.activeSelf != visible) d.AguaNivel.gameObject.SetActive(visible);
                d.AguaNivel.position = Vector3.Lerp(d.Vacio.position, d.Lleno.position, Mathf.SmoothStep(0f, 1f, d.Nivel));
            }
        }

        void PonerCorona(Desviador d, float posicion) => d.Corona.localRotation = d.Base * Quaternion.Euler(0f, 90f * posicion, 0f);

        void Update()
        {
            if (Sesion == null || !Sesion.Lista) return;
            Simular(Time.deltaTime);
            Pintar();
            foreach (Desviador d in Desviadores)
            {
                float meta = Posicion(d.Numero);
                if (Mathf.Abs(d.Mostrado - meta) > 0.001f) { d.Mostrado = Mathf.MoveTowards(d.Mostrado, meta, Time.deltaTime * 1.6f); PonerCorona(d, d.Mostrado); }
            }
            Uniones();
            if (Completado) return;
            if (DepositoA.LLeno) Estado.Activar(C.A3DepositoA);
            if (DepositoB.LLeno) Estado.Activar(C.A3DepositoB);
            Avisos();
        }

        /// <summary>Respuesta a lo que hace el agua, una vez por situación y solo con la protagonista en el acueducto.</summary>
        void Avisos()
        {
            if (!Estado.Tiene(C.A3Nerea) || Sesion.EnCinematica) return;
            Vector3 p = Pos;
            if (p.x < 70f || p.z < 150f || p.z > 410f) return;
            for (int n = 1; n <= 3; n++)
                if (Aguas[$"A3_AGUA_D{n}_Desague"].Llena) Una("desague" + n, $"El agua del {Ordinal[n - 1]} desviador se pierde por el desagüe y cae al valle.", true);
            if (Aguas["A3_AGUA_Cascada_C2Roto"].Llena) Una("roto2", "El primer cuenco ya está lleno, pero el agua se derrama por el segundo tramo roto del canal.", true);
            if (DepositoA.LLeno) Una("llenoA", "El primer cuenco está lleno. El agua sigue por la boca norte.", false);
            if (DepositoB.LLeno) Una("llenoB", "El segundo cuenco también está lleno.", false);
            if (AguaEnJardin) Una("jardin", "El agua baja hasta los Jardines Petrificados. Ahora, a la fuente de la hoja.", false);
        }

        void Una(string clave, string texto, bool error)
        {
            if (avisado.ContainsKey(clave)) return;
            avisado[clave] = true;
            if (error) SonidosRuinas.Tocar("revision", 0.6f);
            Sesion.Hud.Avisar(texto);
        }

        // ---------------------------------------------------------------- Nerea

        LineaRuinas[] Lineas()
        {
            const string N = "Nerea", T = HudRuinas.Protagonista;
            if (Completado) return new[]
            {
                new LineaRuinas(N, "¿Lo ves? El árbol ha vuelto a florecer. No es el jardín de entonces… pero sigue dando flor si alguien lo cuida."),
                new LineaRuinas(N, "Silas te espera en el Archivo. Desde el jardín, la escalera del atajo baja a la plaza."),
            };
            if (Estado.Tiene(C.A3Nerea)) return new[]
            {
                new LineaRuinas(N, "La gota, el cuenco, el otro cuenco y la hoja. Ese era su camino."),
                new LineaRuinas(N, "Si el agua se escapa al valle, gira el desviador. No se pierde nada: el manantial no se cansa."),
            };
            return new[]
            {
                new LineaRuinas(N, "¿Lo oyes? No… ya no se oye nada. Antes, aquí arriba, el agua cantaba día y noche."),
                new LineaRuinas(N, "Soy Nerea. Cuidaba este acueducto. Llevaba el agua del manantial hasta el jardín, allá abajo, donde florecía el árbol antiguo."),
                new LineaRuinas(T, "¿Y qué le pasó?"),
                new LineaRuinas(N, "La crecida rompió el canal en dos sitios. Desde entonces el agua se pierde en el valle, y el jardín se ha vuelto de piedra."),
                new LineaRuinas(N, "Mucha gente creía que el agua iba derecha al árbol. No. Primero llenaba un cuenco, luego el otro, y solo entonces bajaba al jardín."),
                new LineaRuinas(N, "Las estelas de la gota recuerdan los tramos rotos. Y los desviadores… cada salida lleva su marca. Mira bien adónde apunta cada una."),
            };
        }

        // ---------------------------------------------------------------- objetivo, destino, pistas

        int Etapa()
        {
            if (!Estado.Tiene(C.A3Nerea)) return 0;
            if (!Canales[0].Solido) return 1;
            if (!DepositoA.LLeno) return 2;
            if (!Canales[1].Solido) return 3;
            if (!DepositoB.LLeno) return 4;
            if (!AguaEnJardin) return 5;
            return 6;
        }

        public override string ClaveAyuda => Id + ":" + Etapa();

        public override string Objetivo()
        {
            if (Completado) return "Entra en el Archivo de los Recuerdos: su puerta interior ya está abierta.";
            switch (Etapa())
            {
                case 0: return "Habla con Nerea, en el mirador del acueducto.";
                case 1: return "Recuerda el primer tramo roto del canal desde su estela de la gota.";
                case 2: return HaciaMeta(1) ? "El agua baja hacia el primer depósito. Espera a que se llene." : "El agua llega al primer desviador. Llévala hasta el primer depósito.";
                case 3: return "El agua se derrama por el segundo tramo roto. Recuérdalo desde su estela.";
                case 4: return HaciaMeta(2) ? "El segundo depósito se está llenando." : "Lleva el agua del primer cuenco hasta el segundo.";
                case 5: return HaciaMeta(3) ? "El agua baja hacia el jardín." : "Haz que el agua baje desde el segundo cuenco hasta el jardín.";
                default: return "Baja a los Jardines Petrificados y confirma en la fuente de la hoja.";
            }
        }

        public override Vector3? Destino()
        {
            if (Completado) return new Vector3(-110f, 65f, 446f);
            switch (Etapa())
            {
                case 0: return nerea.Find("PuntoDialogo").position;
                case 1: return Anclas[0].Punto;
                case 2: return Desviadores[0].Accion.Punto;
                case 3: return Anclas[1].Punto;
                case 4: return Desviadores[1].Accion.Punto;
                case 5: return Desviadores[2].Accion.Punto;
                default: return Fuente.Punto;
            }
        }

        public override string[] Pistas()
        {
            if (Completado) return new[]
            {
                "El interior del Archivo está al noroeste de la plaza. Desde el jardín, el atajo baja directamente a la plaza.",
            };
            switch (Etapa())
            {
                case 0: return new[]
                {
                    "Nerea espera en el mirador, nada más cruzar el viaducto desde la plaza.",
                    "[Q] deja una estela hasta Nerea.",
                };
                case 1: case 3: return new[]
                {
                    "El canal está roto en dos sitios. Cada rotura tiene una estela con el símbolo de la gota en el mirador oeste de la pasarela.",
                    "Despierta la estela del tramo roto: mientras dure la prueba, el recuerdo no se apagará.",
                    "[Q] te lleva a la estela que falta.",
                };
                case 2: case 4: case 5:
                    int n = Etapa() == 2 ? 1 : Etapa() == 4 ? 2 : 3;
                    return new[]
                    {
                        "Nerea dijo que el agua llenaba un cuenco, luego el otro, y solo entonces bajaba al jardín.",
                        "Cada desviador tiene dos salidas marcadas en su borde y en su atril. Una lleva una marca de cuenco (o de hoja); la otra, la del desagüe.",
                        $"Gira el {Ordinal[n - 1]} desviador con [E] hasta que su flecha apunte a {Meta[n - 1]}. Si el agua cae al valle, todavía apunta al desagüe.",
                    };
                default: return new[]
                {
                    "Los dos cuencos están llenos y el agua baja al jardín. La fuente de la hoja está al pie del árbol antiguo.",
                    "Sigue la pasarela hacia el norte: la rampa baja hasta la primera terraza de los Jardines.",
                    "[Q] te lleva a la fuente.",
                };
            }
        }
    }
}
