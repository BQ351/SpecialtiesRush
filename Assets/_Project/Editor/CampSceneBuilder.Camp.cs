using System.Collections.Generic;
using SpecialtiesRush.Camp;
using SpecialtiesRush.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace SpecialtiesRush.EditorTools
{
    /// <summary>
    /// Ciclo del campamento (3 días, 5 min por día): carpas frente a la fogata, libro de guardia para reportarse,
    /// luces de noche, reloj (CampClock) e iluminación día/noche.
    /// </summary>
    public static partial class CampSceneBuilder
    {
        const string ClockName = "Reloj del campamento";

        static void AttachCamp()
        {
            if (GameObject.Find(ClockName) != null) { Debug.Log("[SpecialtiesRush] El ciclo del campamento ya está en la escena."); return; }
            var player = Object.FindAnyObjectByType<PlayerController>();
            var fire = GameObject.Find("Fogata central");
            var firePos = fire != null ? fire.transform.position : GroundAt(1f, -1f);
            var camp = new GameObject("Carpas y fogata").transform;
            Undo.RegisterCreatedObjectUndo(camp.gameObject, "Ciclo del campamento");

            // --- Carpas en arco frente a la fogata (delante-izquierda de la plaza), con la entrada hacia el fuego. ---
            var tentModels = new[] { Load(Pandazole + "Tent_01.prefab"), Load(Pandazole + "Tent_02.prefab") };
            Transform spawn = null;
            float[] angles = { 200f, 217f, 234f, 251f };
            for (int i = 0; i < angles.Length; i++)
            {
                float a = angles[i] * Mathf.Deg2Rad;
                var at = GroundAt(Mathf.Cos(a) * 16f, Mathf.Sin(a) * 16f);
                var toFire = firePos - at; toFire.y = 0f; toFire.Normalize();
                float yaw = Mathf.Atan2(toFire.x, toFire.z) * Mathf.Rad2Deg; // la entrada (+z del modelo) mira a la fogata
                var model = tentModels[i % 2];
                GameObject tent;
                if (model != null) tent = Model(model, camp, at, yaw, Col.Mesh, fitHeight: 2f);
                else tent = Prim(PrimitiveType.Cube, "Carpa", camp, at + Vector3.up, new Vector3(2.6f, 2f, 3f), "Bandera", new Color(0.3f, 0.5f, 0.35f));
                bool mine = i == 1;
                tent.name = mine ? "Tu carpa" : $"Carpa {i + 1}";

                if (mine)
                {
                    // Punto donde despiertas cada mañana: en la entrada, mirando a la fogata.
                    var s = new GameObject("Despertar (tu carpa)").transform;
                    s.SetParent(camp);
                    s.position = at + toFire * 2.4f + Vector3.up * 0.1f;
                    s.rotation = Quaternion.LookRotation(toFire);
                    spawn = s;
                    // Banderín para reconocerla.
                    var flagPos = at + Quaternion.Euler(0f, 90f, 0f) * toFire * 1.9f;
                    Prim(PrimitiveType.Cylinder, "Mástil del banderín", camp, flagPos + Vector3.up * 0.9f, new Vector3(0.06f, 0.9f, 0.06f), "Madera", new Color(0.55f, 0.38f, 0.24f), keepCollider: false);
                    Prim(PrimitiveType.Cube, "Banderín", camp, flagPos + new Vector3(0f, 1.6f, 0f) + Quaternion.Euler(0f, 90f, 0f) * toFire * 0.25f, new Vector3(0.02f, 0.3f, 0.5f), "BanderinCarpa", new Color(1f, 0.75f, 0.2f), keepCollider: false)
                        .transform.rotation = Quaternion.LookRotation(toFire);
                }
                Reserve(at, 2.5f);
            }

            // --- Libro de guardia (atril con un libro abierto) junto a la fogata, del lado de las carpas. ---
            var toTents = (GroundAt(-10f, -10f) - firePos); toTents.y = 0f; toTents.Normalize();
            var standAt = GroundAt(firePos.x + toTents.x * 2.6f, firePos.z + toTents.z * 2.6f);
            var standModel = Load(Woods + "Models/Props/Exterior/Stand_01.fbx");
            GameObject stand = standModel != null
                ? Model(standModel, camp, standAt, Mathf.Atan2(-toTents.x, -toTents.z) * Mathf.Rad2Deg, Col.Box, fitHeight: 1f)
                : Prim(PrimitiveType.Cube, "Atril", camp, standAt + Vector3.up * 0.5f, new Vector3(0.6f, 1f, 0.5f), "Madera", new Color(0.55f, 0.38f, 0.24f));
            stand.name = "Libro de guardia";
            var book = Load(Woods + "Models/Props/Interior/BookOpen_01_a.fbx");
            if (book != null)
            {
                var top = Bounds(stand).max.y;
                Model(book, stand.transform, new Vector3(standAt.x, top, standAt.z), stand.transform.eulerAngles.y, Col.None, scale: 1.2f);
            }
            stand.AddComponent<CampfireReport>();

            // --- Luces que se encienden de noche: la fogata y un farol junto a las carpas. ---
            var nightLights = new List<Light>();
            var fireLight = new GameObject("Luz de la fogata").AddComponent<Light>();
            fireLight.transform.SetParent(camp);
            fireLight.transform.position = firePos + Vector3.up * 1.2f;
            fireLight.type = LightType.Point;
            fireLight.color = new Color(1f, 0.62f, 0.3f);
            fireLight.range = 16f;
            fireLight.intensity = 4f;
            nightLights.Add(fireLight);

            var postModel = Load(Woods + "Models/Props/Exterior/LightPost_01.fbx");
            var postAt = GroundAt(Mathf.Cos(225f * Mathf.Deg2Rad) * 11f, Mathf.Sin(225f * Mathf.Deg2Rad) * 11f);
            if (postModel != null)
            {
                var post = Model(postModel, camp, postAt, 45f, Col.Box, fitHeight: 2.6f);
                post.name = "Farol de las carpas";
                var lamp = new GameObject("Luz del farol").AddComponent<Light>();
                lamp.transform.SetParent(post.transform);
                lamp.transform.position = Bounds(post).max - new Vector3(Bounds(post).size.x * 0.5f, 0.3f, Bounds(post).size.z * 0.5f);
                lamp.type = LightType.Point;
                lamp.color = new Color(1f, 0.8f, 0.5f);
                lamp.range = 10f;
                lamp.intensity = 2.5f;
                nightLights.Add(lamp);
            }

            // --- Reloj e iluminación. ---
            var clockGo = new GameObject(ClockName);
            Undo.RegisterCreatedObjectUndo(clockGo, "Reloj del campamento");
            clockGo.AddComponent<CampClock>().Configure(spawn, player);
            var lighting = clockGo.AddComponent<DayNightLighting>();
            var so = new SerializedObject(lighting);
            so.FindProperty("sun").objectReferenceValue = RenderSettings.sun != null ? RenderSettings.sun : Object.FindAnyObjectByType<Light>();
            var arr = so.FindProperty("nightLights");
            arr.arraySize = nightLights.Count;
            for (int i = 0; i < nightLights.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = nightLights[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            // El día 1 también empieza en tu carpa (y es el punto de reaparición si te caes).
            if (player != null && spawn != null)
            {
                Undo.RecordObject(player.transform, "Jugador en su carpa");
                player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            }
            Debug.Log("[SpecialtiesRush] Ciclo del campamento añadido: 4 carpas, libro de guardia, luces de noche y reloj.");
        }

        static Vector3 GroundAt(float x, float z)
        {
            var p = new Vector3(x, 0f, z);
            foreach (var hit in Physics.RaycastAll(new Vector3(x, 200f, z), Vector3.down, 400f))
                if (hit.collider.name.StartsWith("Terreno") && hit.point.y > p.y) p.y = hit.point.y;
            return p;
        }

        [MenuItem("Specialties Rush/Añadir ciclo de campamento a la escena abierta")]
        public static void AddCampToOpenScene()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[SpecialtiesRush] Sal de Play primero."); return; }
            rng = new System.Random(9);
            Physics.SyncTransforms();
            AttachCamp();
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }
    }
}
