using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SpecialtiesRush.EditorTools
{
    /// <summary>Guarda capturas PNG de la escena de prueba (vista del jugador y vista aérea) en /Captures.</summary>
    public static class SceneCapture
    {
        [MenuItem("Specialties Rush/Capturar escena")]
        public static void Capture()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Campamento_S1.unity");
            Directory.CreateDirectory("Captures");

            var main = Camera.main;
            Shot(main, "Captures/vista_jugador.png");

            var go = new GameObject("TempOverview");
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(main);
            cam.farClipPlane = 400f;
            // Vista parecida al boceto: desde delante-izquierda y en alto, mirando a la meseta.
            Vector3 eye = new(-35f, 55f, -115f), target = new(0f, 12f, 8f);
            go.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            Shot(cam, "Captures/vista_aerea.png");
            eye = new Vector3(-25f, 22f, -60f);
            target = new Vector3(-26f, 6f, -36f);
            go.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            Shot(cam, "Captures/vista_cascada.png");
            eye = new Vector3(-2f, 16f, -14f);
            target = new Vector3(14f, 18f, 36f);
            go.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
            Shot(cam, "Captures/vista_escalera.png");
            Object.DestroyImmediate(go);
            Debug.Log("[SpecialtiesRush] Capturas guardadas en /Captures");
        }

        static void Shot(Camera cam, string path)
        {
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }
    }
}
