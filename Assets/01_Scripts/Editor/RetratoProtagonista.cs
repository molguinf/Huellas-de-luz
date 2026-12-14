using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Rendering;

namespace HuellasDeLuz.EditorTools
{
    /// <summary>
    /// Retrato de frente de la protagonista (prefab definitivo) en pose de reposo, con luz de estudio suave, sobre una escena
    /// temporal que no se guarda. Cuerpo entero y rostro, en Docs/Revisiones/Personaje/.
    /// Menú «Huellas de Luz/Retrato de la protagonista» o, con el editor cerrado:
    ///   Unity.exe -batchmode -projectPath . -executeMethod HuellasDeLuz.EditorTools.RetratoProtagonista.Tomar -quit
    /// </summary>
    public static class RetratoProtagonista
    {
        const string Carpeta = "Docs/Revisiones/Personaje";

        [MenuItem("Huellas de Luz/Retrato de la protagonista")]
        public static void Tomar()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PersonajeSetup.PrefabPath);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (MonoBehaviour m in go.GetComponentsInChildren<MonoBehaviour>()) m.enabled = false;
            Posar(go);

            // Altura real del cuerpo (para encuadrar sin adivinar).
            Bounds b = new Bounds(go.transform.position + Vector3.up, Vector3.zero);
            bool primero = true;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                if (primero) { b = r.bounds; primero = false; } else b.Encapsulate(r.bounds);
            }
            Animator anim = go.GetComponentInChildren<Animator>();
            Transform cabeza = anim != null && anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
            Vector3 rostro = cabeza != null ? cabeza.position + Vector3.up * 0.06f : new Vector3(0f, b.max.y - 0.14f, 0f);
            Debug.Log($"RETRATO cuerpo {b.center} {b.size} · rostro {rostro} · adelante {go.transform.forward}");

            // Luz de estudio: principal cálida desde delante-izquierda, relleno frío suave y contraluz para el contorno.
            Luz("Principal", new Vector3(28f, 152f, 0f), new Color(1f, 0.95f, 0.88f), 1.25f, true);
            Luz("Relleno", new Vector3(12f, 215f, 0f), new Color(0.82f, 0.88f, 1f), 0.55f, false);
            Luz("Contraluz", new Vector3(20f, 0f, 0f), new Color(0.95f, 0.9f, 1f), 0.9f, false);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.64f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.5f, 0.55f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.28f, 0.3f);
            RenderSettings.fog = false;

            var cam = new GameObject("Camara_Retrato").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.83f, 0.84f, 0.88f);
            cam.nearClipPlane = 0.05f;
            cam.allowMSAA = true;

            Directory.CreateDirectory(Carpeta);
            Vector3 frente = go.transform.forward;
            // Cuerpo entero: teleobjetivo suave para no deformar.
            cam.fieldOfView = 18f;
            float alto = b.size.y * 1.12f;
            float dist = alto * 0.5f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            Vector3 centro = new Vector3(b.center.x, b.center.y, b.center.z);
            cam.transform.position = centro + frente * dist;
            cam.transform.LookAt(centro);
            Foto(cam, 1600, 2000, "retrato_frente_cuerpo.png");

            // Rostro y hombros.
            cam.fieldOfView = 14f;
            Vector3 mira = rostro + Vector3.up * 0.04f;
            cam.transform.position = mira + frente * 3.3f;
            cam.transform.LookAt(mira);
            Foto(cam, 1600, 1600, "retrato_frente_rostro.png");
            Debug.Log("RETRATO listo en " + Path.GetFullPath(Carpeta));
        }

        /// <summary>Primer fotograma del clip Idle sobre el Avatar (en modo edición, sin Play).</summary>
        static void Posar(GameObject go)
        {
            Animator an = go.GetComponentInChildren<Animator>();
            if (an == null) return;
            AnimationClip idle = null;
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(PersonajeSetup.ModeloPath))
                if (o is AnimationClip c && c.name == "Idle") idle = c;
            if (idle == null) { Debug.LogWarning("RETRATO: no se encontró el clip Idle; queda en pose de enlace."); return; }
            PlayableGraph g = PlayableGraph.Create("Retrato");
            var salida = AnimationPlayableOutput.Create(g, "Pose", an);
            var clip = AnimationClipPlayable.Create(g, idle);
            clip.SetApplyFootIK(true);
            clip.SetTime(idle.length * 0.25f);
            salida.SetSourcePlayable(clip);
            g.Evaluate(0f);
            g.Destroy();
        }

        static void Luz(string nombre, Vector3 euler, Color color, float intensidad, bool sombras)
        {
            var l = new GameObject(nombre).AddComponent<Light>();
            l.type = LightType.Directional;
            l.transform.rotation = Quaternion.Euler(euler);
            l.color = color;
            l.intensity = intensidad;
            l.shadows = sombras ? LightShadows.Soft : LightShadows.None;
        }

        static void Foto(Camera cam, int w, int h, string archivo)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            cam.targetTexture = rt;
            cam.aspect = (float)w / h;
            cam.Render();
            RenderTexture previa = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = previa;
            cam.targetTexture = null;
            File.WriteAllBytes(Path.Combine(Carpeta, archivo), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }
    }
}
