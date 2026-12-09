using System;
using System.Collections.Generic;
using UnityEngine;

namespace HuellasDeLuz.EditorTools.Ruinas
{
    public static partial class Mundo3
    {
        /// <summary>
        /// Terraza de la ciudad: suelo de losas a la altura y, muro de sillería de <paramref name="alturaMuro"/> m y
        /// debajo la roca que se abre hacia el mar de niebla. La colisión es la tapa (y los muros de 2 m bajo ella).
        /// </summary>
        public static void Terraza(Pieza p, IList<Vector2> poli, float y, int semilla, float alturaMuro = 12f, float fondo = -95f,
            float ensanche = 0.1f, float ruido = 3f, bool colision = true)
        {
            Kit.Plataforma(p, poli, y, y - alturaMuro, colision, Mat.Piedra);
            Kit.Mesa(p, poli, y - alturaMuro + 0.6f, fondo, ensanche, ruido, semilla, false, false, false);
        }

        /// <summary>Roca natural (sin losas) con hierba azul por encima: orillas, cabos y laderas.</summary>
        public static void Cabo(Pieza p, IList<Vector2> poli, float y, int semilla, float fondo = -95f, float ensanche = 0.14f, float ruido = 3.5f)
        {
            Kit.Mesa(p, poli, y, fondo, ensanche, ruido, semilla, false, true, true);
        }

        /// <summary>Habitante (alma humana) con su punto de diálogo y su cámara de conversación. Grupo Personajes; prefab.</summary>
        public static GameObject Habitante(Obra o, string id, Vector3 pos, Vector3 mira, Personajes.Figura f, Action<Malla, Marco, Personajes.Figura> acc, string nota)
        {
            Vector3 d = mira - pos;
            d.y = 0f;
            Quaternion giro = Quaternion.LookRotation(d);
            var p = new Pieza(id, pos, giro) { Estatico = false };
            Personajes.Construir(p, Mat.Alma, pos, d, f, acc);
            GameObject go = o.Cerrar(p, "Personajes", false);
            Vector3 frente = pos + d.normalized * 2.2f;
            var pd = new GameObject("PuntoDialogo").transform;
            pd.SetParent(go.transform, false);
            pd.position = frente;
            pd.rotation = Quaternion.LookRotation(-d);
            var cam = new GameObject("CamaraDialogo").transform;
            cam.SetParent(go.transform, false);
            Vector3 lado = Vector3.Cross(Vector3.up, d.normalized);
            cam.position = frente + d.normalized * 2.6f + lado * 1.6f + Vector3.up * 1.7f;
            cam.rotation = Quaternion.LookRotation((pos + frente) * 0.5f + Vector3.up * 1.4f - cam.position);
            Registrar(o, "Personaje", id, go.transform, nota);
            Registrar(o, "Punto de interacción", id + "/PuntoDialogo", pd, "Donde se coloca la protagonista para hablar.");
            Registrar(o, "Punto de cámara", id + "/CamaraDialogo", cam, "Plano de conversación (sin lógica).");
            Obra.HacerPrefab(go, CarpetaPrefabs + "/Personajes");
            return go;
        }

        public struct Recordado
        {
            public Vector3 Pos, Mira;
            public Pose Pose;
            public float Alto;
            public Action<Malla, Marco, Personajes.Figura> Acc;

            public Recordado(Vector3 pos, Vector3 mira, Pose pose, float alto = 1.7f, Action<Malla, Marco, Personajes.Figura> acc = null)
            {
                Pos = pos;
                Mira = mira;
                Pose = pose;
                Alto = alto;
                Acc = acc;
            }
        }

        /// <summary>
        /// Escena de recuerdo: personas recordadas en material espectral, cada una un objeto independiente, bajo un grupo
        /// inactivo en Recuerdos. Codex la reproduce (aparición, orden, diálogo). Incluye su punto de cámara.
        /// </summary>
        public static GameObject EscenaRecuerdo(Obra o, string id, IList<Recordado> figuras, Vector3 camara, Vector3 mira, string nota)
        {
            var raiz = new GameObject(id);
            raiz.transform.SetParent(o.Grupo("Recuerdos"), false);
            Vector3 centro = Vector3.zero;
            foreach (Recordado r in figuras)
                centro += r.Pos;
            centro /= Mathf.Max(figuras.Count, 1);
            raiz.transform.position = centro;
            int i = 0;
            foreach (Recordado r in figuras)
            {
                Vector3 d = r.Mira - r.Pos;
                d.y = 0;
                var p = new Pieza($"{id}_Persona{++i}", r.Pos, Quaternion.LookRotation(d.sqrMagnitude > 1e-4f ? d : Vector3.forward)) { Estatico = false, Sombras = false };
                Personajes.Construir(p, Mat.EcoFigura, r.Pos, d, Personajes.Recordado(r.Pose, r.Alto, id.GetHashCode() + i), r.Acc);
                GameObject go = o.Cerrar(p, "Recuerdos", false);
                go.transform.SetParent(raiz.transform, true);
            }
            var cam = new GameObject("Camara").transform;
            cam.SetParent(raiz.transform, false);
            cam.position = camara;
            cam.rotation = Quaternion.LookRotation(mira - camara);
            raiz.SetActive(false);
            Registrar(o, "Recuerdo narrativo", id, raiz.transform, nota + " (inactivo; personas independientes; no es superficie física)");
            return raiz;
        }

        /// <summary>Estatua conmemorativa: una figura de piedra lavanda sobre un plinto (lenguaje de la civilización perdida).</summary>
        public static void Estatua(Pieza p, Vector3 b, Vector3 mira, float alto, Pose pose, int semilla, bool rota = false)
        {
            p.Piedra.Col = Kit.PiedraAzul;
            p.Piedra.Caja(b + Vector3.up * 0.6f, new Vector3(1.6f, 1.2f, 1.6f));
            p.Piedra.Col = Kit.PiedraClara;
            p.Piedra.Caja(b + Vector3.up * 1.25f, new Vector3(1.8f, 0.1f, 1.8f));
            var f = Personajes.Recordado(pose, alto, semilla);
            f.Tela = Kit.PiedraLavanda;
            f.Manto = Kit.PiedraClara;
            f.Rostro = Kit.PiedraAzul;
            var tmp = new Pieza("tmp", b, 0f);
            Personajes.Construir(tmp, Mat.Liso, b + Vector3.up * 1.3f, mira, f);
            foreach (var kv in tmp.Mallas)
            {
                // La piedra no mira: sin ojos de luz en las estatuas.
                for (int i = 0; i < kv.Value.U1.Count; i++)
                {
                    Vector4 u = kv.Value.U1[i];
                    kv.Value.U1[i] = new Vector4(0f, 0f, 0f, u.w);
                }
                p.Liso.Anadir(kv.Value);
            }
            p.Colision.Caja(b + Vector3.up * (1.3f + alto * 0.5f) * 0.5f, new Vector3(1.6f, 1.3f + alto * 0.5f, 1.6f));
        }
    }
}
