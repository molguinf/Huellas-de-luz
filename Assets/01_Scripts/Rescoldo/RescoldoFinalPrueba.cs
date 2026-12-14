#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace HuellasDeLuz.Rescoldo
{
    public sealed class RescoldoFinalPrueba : MonoBehaviour
    {
        const string Registro = "Docs/Revisiones/Rescoldo/A4_A6_prueba.txt";
        RescoldoSesion sesion;
        bool fallo;
        static bool Activa => Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-final-test") >= 0;
        static bool Recorrer => Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-final-recorrido") >= 0;
        static bool Escalada => Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-final-escalada") >= 0;
        static bool Testigos => Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-testigos") >= 0;
        static bool Presentacion => Array.IndexOf(Environment.GetCommandLineArgs(), "-rescoldo-presentacion") >= 0;
        static string Informe => Testigos ? "Docs/Revisiones/Rescoldo/Canal_Testigos_prueba.txt" :
            Escalada ? "Docs/Revisiones/Rescoldo/A6_escalada.txt" :
            Recorrer ? "Docs/Revisiones/Rescoldo/A4_A6_recorrido.txt" : Registro;

        public static void Abrir()
        {
            if (!Activa) throw new InvalidOperationException("La prueba requiere el guardado aislado.");
            foreach (string sufijo in new[] { "", ".bak", ".tmp" })
            {
                string p = Path.Combine(Application.persistentDataPath,"rescoldo_final_autotest.json"+sufijo);
                if (File.Exists(p)) File.Delete(p);
            }
            EditorSceneManager.OpenScene("Assets/00_Scenes/Mundo2_Rescoldo.unity");
            EditorApplication.delayCall += () => EditorApplication.isPlaying = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Lanzar()
        {
            if (!Activa) return;
            LlegadaRescoldo.Saltar = !Presentacion;
            Application.runInBackground = true;
            var raiz = new GameObject("Prueba del cierre");
            DontDestroyOnLoad(raiz);
            raiz.AddComponent<RescoldoFinalPrueba>();
        }

        void Verificar(bool ok, string texto)
        {
            fallo |= !ok;
            string resultado = (ok ? "OK " : "FALLO ") + texto;
            Debug.Log("FINAL_RESCOLDO " + resultado);
            File.AppendAllText(Informe, resultado + Environment.NewLine);
        }

        IEnumerator Start()
        {
            File.WriteAllText(Informe, "");
            float fin = Time.realtimeSinceStartup+45;
            float alturaCamara = 0f;
            bool capturaPresentacion = false;
            while (Time.realtimeSinceStartup < fin && (sesion == null || !sesion.Lista))
            {
                sesion = FindAnyObjectByType<RescoldoSesion>();
                if (Camera.main != null) alturaCamara = Mathf.Max(alturaCamara, Camera.main.transform.position.y);
                if (Presentacion && !capturaPresentacion && alturaCamara > 165f && sesion != null)
                {
                    capturaPresentacion = true;
                    yield return RescoldoA1Prueba.Captura(sesion.Hud, "Docs/Revisiones/Rescoldo/Presentacion_caldera.jpg");
                }
                yield return null;
            }
            Verificar(sesion != null && sesion.Lista && sesion.Paso != null,"Arranca la escena con el tramo final");
            if (Presentacion)
                Verificar(alturaCamara > 140f && sesion != null && sesion.Lista,
                    "La cámara inicial recorre la caldera desde el aire y devuelve el control");
            if (!fallo) yield return Ejecutar();
            EditorApplication.Exit(fallo ? 4 : 0);
        }

        IEnumerator Ejecutar()
        {
            // Preparación y posicionamiento directo de una prueba aislada.
            var estado = sesion.Progreso;
            estado.Activar(ContenidoRescoldo.PieCeldas);
            estado.Activar(ContenidoRescoldo.A1);
            estado.Activar(PasoRescoldo.A2);
            estado.Activar(PasoRescoldo.A3);
            if (Testigos)
            {
                var fuelles = FindAnyObjectByType<FuellesA3>();
                yield return Situar(fuelles.Salida);
                Accion("Bajar por el tobogán");
                yield return new WaitForSeconds(1.6f);
                var postura = sesion.Protagonista.GetComponent<HuellasDeLuz.Bahia.PosturaDeDescenso>();
                var camara = GameObject.Find("CM Descenso de ceniza")?.GetComponent<Unity.Cinemachine.CinemachineCamera>();
                Verificar(sesion.Protagonista.Guiada && postura != null && postura.Peso > .85f && camara != null && camara.Priority.Value == 65,
                    "Se mezcla la postura de deslizamiento con la cámara del descenso");
                if (fallo) yield break;
                yield return new WaitForSeconds(3f);
                yield return RescoldoA1Prueba.Captura(sesion.Hud, "Docs/Revisiones/Rescoldo/Canal_en_descenso.jpg");
                yield return Esperar(() => !sesion.Protagonista.Guiada, 22f);
                yield return new WaitForSeconds(.35f);
                Verificar(estado.Tiene(PasoRescoldo.Pie) && !sesion.EnCinematica && sesion.Protagonista.IsGrounded &&
                    GameObject.Find("Canal de los Fuelles") == null, "Desembarca con control y deja libre el rellano");
                if (fallo) yield break;
                Vector3 centroFoto = sesion.Paso.PuntoPie + new Vector3(-5.5f, 1f, -2f);
                Vector3 posicion = centroFoto + new Vector3(9f, 3.8f, -5f);
                camara.transform.SetPositionAndRotation(posicion, Quaternion.LookRotation(centroFoto-posicion));
                camara.Priority = 65;
                yield return new WaitForSeconds(1.2f);
                yield return RescoldoA1Prueba.Captura(sesion.Hud, "Docs/Revisiones/Rescoldo/Testigos_rellano.jpg");
                Vector3 puente = new Vector3(-221f, 73f, 2f);
                posicion = puente + new Vector3(20f, 15f, 32f);
                camara.transform.SetPositionAndRotation(posicion, Quaternion.LookRotation(puente-posicion));
                yield return new WaitForSeconds(.35f);
                yield return RescoldoA1Prueba.Captura(sesion.Hud, "Docs/Revisiones/Rescoldo/Puente_piedra.jpg");
                camara.Priority = -25;
            }
            else estado.Activar(PasoRescoldo.Pie);
            if (Escalada)
            {
                estado.Activar(FinalRescoldo.A4);
                estado.Activar("rescoldo.a5.columna_uno");
                estado.Activar("rescoldo.a5.columna_dos");
                var vado = FinalRescoldoMapa.Vado;
                yield return Situar(vado[vado.Length-1].centro - Vector3.right*3.65f);
                yield return TerminarEscala();
                yield break;
            }
            var pie = sesion.Paso.PuntoPie;
            var centro = pie + new Vector3(-5.5f,.20f,-2f);
            for (int i=0;i<3;i++)
            {
                yield return Situar(centro + new Vector3(-3,0,(i-1)*2.5f));
                Accion("Escuchar a"); Dialogo();
                if (fallo) yield break;
                if (i==0)
                {
                    yield return Situar(centro + new Vector3(.75f,0,2.5f));
                    Accion("Marca hacia"); Dialogo();
                    Verificar(estado.Valor("rescoldo.a4.marcas")==0,"La marca errónea deja corregir la brasa");
                }
                yield return Situar(centro + new Vector3(.75f,0,(i-1)*2.5f));
                Accion("Marca hacia");
                Verificar((estado.Valor("rescoldo.a4.marcas") & (1<<i))!=0,"Se confirma la marca "+(i+1));
                if (fallo) yield break;
            }
            yield return Esperar(() => sesion.Hud.DialogoAbierto, 8f);
            Dialogo();
            Verificar(estado.Tiene(FinalRescoldo.A4),"A4 enciende la Fragua");
            if (fallo) yield break;
            var corriente = FindAnyObjectByType<FinalRescoldo>().EntradaCorriente;
            if (Testigos)
            {
                yield return Caminar(corriente,.45f);
                Verificar(sesion.Protagonista.IsGrounded, "Se llega a pie al círculo de la corriente desde los testigos");
                yield return RescoldoA1Prueba.Captura(sesion.Hud, "Docs/Revisiones/Rescoldo/Entrada_corriente.jpg");
            }
            else yield return Situar(corriente);
            Accion("Subir al Vado");
            yield return Esperar(() => !sesion.Protagonista.Guiada && sesion.Protagonista.transform.position.y>129f,24f);
            Verificar(estado.Estado.puntoSeguro=="rescoldo.cp.vado_inicio","La corriente llega al checkpoint del Vado");
            if (fallo || Testigos) yield break;
            var datos = FinalRescoldoMapa.Vado;
            for(int i=1;i<datos.Length;i++)
            {
                if(!datos[i].tramo.StartsWith("Columna",StringComparison.Ordinal))
                {
                    if (Recorrer) yield return Saltar(i-1,i);
                    if (fallo) yield break;
                    continue;
                }
                Vector3 dir=Vector3.ProjectOnPlane(datos[i].centro-datos[i-1].centro,Vector3.up).normalized;
                Vector3 acceso = datos[i-1].centro + dir * (datos[i-1].radio - 1f);
                if (Recorrer) yield return Caminar(acceso,.35f); else yield return Situar(acceso);
                Accion("Entrar en la columna");
                int ix=i+1;
                yield return Esperar(() => !sesion.Protagonista.Guiada && Mathf.Abs(sesion.Protagonista.transform.position.y-datos[ix].centro.y)<.5f,10f);
                Verificar(Mathf.Abs(sesion.Protagonista.transform.position.y-datos[ix].centro.y)<.5f,"Llega a la isla de "+datos[i].tramo);
                if(fallo) yield break;
                i++;
            }
            yield return TerminarEscala();
        }

        IEnumerator TerminarEscala()
        {
            var estado = sesion.Progreso;
            bool caminar = Recorrer || Escalada;
            if (caminar)
            {
                yield return Caminar(RescoldoMapa.Rellano_Frente,.35f);
                yield return Caminar(RescoldoMapa.Rellano,.7f);
            }
            else yield return Situar(RescoldoMapa.Rellano+Vector3.up*.21f);
            if (fallo) yield break;
            yield return Esperar(() => sesion.Hud.DialogoAbierto,6f);
            Dialogo();
            Verificar(estado.Tiene(FinalRescoldo.A5) && estado.Tiene("rescoldo.a6.forja"),"A5 habilita la Gran Escala");
            if(fallo) yield break;
            if (caminar)
                foreach (var punto in FinalRescoldoMapa.Escala)
                {
                    yield return Caminar(punto,.58f);
                    if (fallo) yield break;
                }
            if (caminar)
                Verificar(sesion.Protagonista.transform.position.y > 317f,"Subida física hasta el último descanso");
            if (caminar)
            {
                var descanso = FinalRescoldoMapa.Escala[FinalRescoldoMapa.Escala.Length-1];
                Vector3 dir = Vector3.ProjectOnPlane(FinalRescoldoMapa.Borde-descanso,Vector3.up).normalized;
                yield return Caminar(descanso+dir*2.7f,.32f);
                yield return Esperar(() => Mathf.Abs(sesion.Protagonista.transform.position.y-FinalRescoldoMapa.Repisa.y)<.65f,4f);
                Verificar(Mathf.Abs(sesion.Protagonista.transform.position.y-FinalRescoldoMapa.Repisa.y)<.65f,"El hueco deja caer a la repisa sin reiniciar");
                yield return Caminar(FindAnyObjectByType<FinalRescoldo>().Yunque,.32f);
            }
            else yield return Situar(FindAnyObjectByType<FinalRescoldo>().Yunque);
            if (fallo) yield break;
            Accion("Forjar la correa"); Dialogo();
            Verificar(estado.Tiene(FinalRescoldo.A6),"El yunque convierte la correa en el tramo final");
            if(fallo) yield break;
            Vector3 puerta=RescoldoMapa.Puerta_Alba + Vector3.up*.43f;
            if (caminar)
            {
                yield return Caminar(FinalRescoldoMapa.Borde - Vector3.right,.35f);
                Verificar(sesion.Protagonista.transform.position.y > 319.6f,"El tramo forjado se sube desde la repisa");
                yield return Caminar(puerta+new Vector3(2.15f,0,-2f),.39f);
            }
            else yield return Situar(puerta+new Vector3(2.15f,0,-2f));
            if (fallo) yield break;
            Accion("Hablar con el Guardián"); Dialogo();
            if (caminar) yield return Caminar(puerta+Vector3.forward*1.35f,.42f);
            else yield return Situar(puerta+Vector3.forward*1.35f);
            string ruta = estado.Ruta;
            Accion("Cruzar la Puerta");
            yield return Esperar(() => SceneManager.GetActiveScene().name == FinalRescoldo.SiguienteEscena, 25f);
            Verificar(SceneManager.GetActiveScene().name == FinalRescoldo.SiguienteEscena, "La Puerta del Alba carga Las Ruinas del Recuerdo");
            EstadoRescoldo guardado = File.Exists(ruta) ? JsonUtility.FromJson<EstadoRescoldo>(File.ReadAllText(ruta)) : null;
            Verificar(guardado != null && guardado.banderas.Contains(FinalRescoldo.A4) && guardado.banderas.Contains(FinalRescoldo.A5)
                && guardado.banderas.Contains(FinalRescoldo.A6) && guardado.banderas.Contains(FinalRescoldo.Alba),
                "La resolución y el cierre quedan guardados antes de cargar el Mundo 3");
        }

        IEnumerator Saltar(int origen,int destino)
        {
            var jugador = sesion.Protagonista;
            var a = FinalRescoldoMapa.Vado[origen];
            var b = FinalRescoldoMapa.Vado[destino];
            Vector3 dir = Vector3.ProjectOnPlane(b.centro - a.centro,Vector3.up).normalized;
            yield return Caminar(a.centro,.37f);
            if (fallo) yield break;
            jugador.AutomationActive = true;
            jugador.AutomationSprint = true;
            jugador.AutomationMove = new Vector2(dir.x, dir.z);
            float limite = Time.time + 2.5f;
            while (Vector3.Dot(jugador.transform.position-a.centro,dir) < a.radio-.38f && Time.time < limite)
                yield return null;
            bool apoyo = jugador.IsGrounded;
            jugador.AutomationJump();
            yield return null;
            yield return null;
            float cerca = Vector3.Dot(b.centro-a.centro,dir) - b.radio + .76f;
            limite = Time.time + 1.35f;
            while (Time.time < limite && Vector3.Dot(jugador.transform.position-a.centro,dir) < cerca)
                yield return null;
            jugador.AutomationMove = Vector2.zero;
            jugador.AutomationSprint = false;
            yield return new WaitForSeconds(.25f);
            Vector3 delta = jugador.transform.position - b.centro;
            Verificar(apoyo && jugador.IsGrounded && new Vector2(delta.x,delta.z).magnitude < b.radio &&
                Mathf.Abs(delta.y)<.68f,$"Salto físico {origen} → {destino} · posición {jugador.transform.position}");
        }

        IEnumerator Caminar(Vector3 destino,float margen)
        {
            if (fallo) yield break;
            var jugador = sesion.Protagonista;
            jugador.AutomationActive = true;
            float fin = Time.time+8f;
            float d = float.PositiveInfinity;
            while (Time.time < fin && d > margen)
            {
                if (sesion.Hud.DialogoAbierto) Dialogo();
                Vector3 rumbo = destino-jugador.transform.position;
                rumbo.y=0;
                d=rumbo.magnitude;
                jugador.AutomationMove=new Vector2(rumbo.x,rumbo.z).normalized * Mathf.Clamp(d, .22f, 1f);
                yield return null;
            }
            jugador.AutomationMove = Vector2.zero;
            if (d>margen)
            {
                Vector3 origen = jugador.transform.position;
                Vector3 rumbo = Vector3.ProjectOnPlane(destino-origen,Vector3.up).normalized;
                foreach (var golpe in Physics.CapsuleCastAll(origen+Vector3.up*.39f,origen+Vector3.up*1.45f,
                    .32f,rumbo,1.4f,~0,QueryTriggerInteraction.Ignore))
                    Debug.Log($"FINAL_RESCOLDO obstáculo {golpe.collider.name}, distancia {golpe.distance:F2}, normal {golpe.normal}");
                Verificar(false,$"No se alcanza {destino} a pie desde {origen}");
            }
        }

        IEnumerator Situar(Vector3 p)
        {
            sesion.Protagonista.Teleport(p+Vector3.up*.10f,Quaternion.identity);
            yield return new WaitForSeconds(.35f);
        }

        IEnumerator Esperar(Func<bool> condicion,float segundos)
        {
            float fin=Time.time+segundos;
            while(!condicion() && Time.time<fin) yield return null;
        }

        void Accion(string prefijo)
        {
            var actual=sesion.BuscarInteraccion();
            if(actual!=null && actual.Indicacion.StartsWith(prefijo,StringComparison.Ordinal)) actual.Interactuar(sesion);
            else Verificar(false,prefijo+" · "+(actual==null ? "sin interacción" : actual.Indicacion));
        }

        void Dialogo()
        {
            for(int i=0;i<25 && sesion.Hud.DialogoAbierto;i++) sesion.Hud.AvanzarDialogo();
        }
    }
}
#endif
