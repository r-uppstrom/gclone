using System.Linq;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Gclone.EditorTools
{
    /// <summary>
    /// Verktyg för det hemsökta huset.
    /// - gclone → Skapa hemsökt hus: ny bana med spelare, nextbot, ljus och vägkarta.
    ///   Skriver ALDRIG över en bana som redan finns.
    /// - gclone → Gör huset klätterbart: lägger allt under "Hus" på lagret Ground.
    /// </summary>
    public static class HouseLevelBuilder
    {
        const string ScenePath = "Assets/_Game/Scenes/HemsoktHus.unity";
        const string HouseRootName = "Hus";
        const string JumpscareImagePath = "Assets/_Game/bilder/IMG_0678.jpeg";

        [MenuItem("gclone/Skapa hemsökt hus", true)]
        static bool CanCreate() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("gclone/Skapa hemsökt hus")]
        public static void Create()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                EditorUtility.DisplayDialog("gclone",
                    "Banan HemsoktHus finns redan och skrivs inte över.\n\nÖppna den i Assets/_Game/Scenes.", "OK");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TestLevelBuilder.PrefabPath);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Månljus: svagt och blåaktigt. Mörkret justerar vi senare.
            var moon = new GameObject("Måne");
            var light = moon.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 0.35f;
            light.color = new Color(0.7f, 0.75f, 1f);
            light.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.Euler(40f, 30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.12f, 0.13f, 0.2f);
            RenderSettings.ambientEquatorColor = new Color(0.08f, 0.08f, 0.1f);
            RenderSettings.ambientGroundColor = new Color(0.04f, 0.04f, 0.05f);

            var settings = new GameObject("Spelinställningar");
            settings.AddComponent<Gclone.GravitySettings>().gravity = 6f;

            // Material att välja bland
            var grass = TestLevelBuilder.GetMaterial("Gräs", new Color(0.35f, 0.65f, 0.3f));
            TestLevelBuilder.GetMaterial("Trägolv", new Color(0.45f, 0.3f, 0.18f));
            var wallpaper = TestLevelBuilder.GetMaterial("Tapet", new Color(0.55f, 0.5f, 0.45f));
            TestLevelBuilder.GetMaterial("Mörkt trä", new Color(0.22f, 0.14f, 0.09f));

            // Huset: ALLT han bygger läggs under det här objektet
            var house = new GameObject(HouseRootName).transform;
            house.gameObject.layer = ProjectSetup.GroundLayer;
            TestLevelBuilder.Block("Mark", house, new Vector3(0, -0.5f, 0), new Vector3(50, 1, 50), grass);
            TestLevelBuilder.Block("Exempelvägg", house, new Vector3(0, 1.25f, 5), new Vector3(4, 2.5f, 0.2f), wallpaper);

            var surface = house.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.layerMask = 1 << ProjectSetup.GroundLayer;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            house.gameObject.AddComponent<Gclone.NavMeshBakeOnStart>();

            // Nextboten, med samma jumpscare-bild som i testbanan
            var bot = TestLevelBuilder.BuildNextbot(new Vector3(0, 0, 15));
            var image = AssetDatabase.LoadAssetAtPath<Texture>(JumpscareImagePath);
            if (image != null) bot.GetComponent<Gclone.NextbotBody>().jumpscareImage = image;

            // Spelaren startar utanför huset
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.position = new Vector3(0, 0.1f, -10);

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.All(s => s.path != ScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }

            Selection.activeGameObject = house.gameObject;
            Debug.Log("[gclone] Banan HemsoktHus är skapad. Bygg allt under objektet \"Hus\".");
        }

        [MenuItem("gclone/Gör huset klätterbart (lager Ground)", true)]
        static bool CanFixLayers() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("gclone/Gör huset klätterbart (lager Ground)")]
        public static void FixLayers()
        {
            var house = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == HouseRootName);
            if (house == null)
            {
                EditorUtility.DisplayDialog("gclone", "Hittar inget objekt som heter \"Hus\" i banan.", "OK");
                return;
            }

            int changed = 0, missingCollider = 0;
            foreach (var t in house.GetComponentsInChildren<Transform>(true))
            {
                if (t.gameObject.layer != ProjectSetup.GroundLayer)
                {
                    Undo.RecordObject(t.gameObject, "Sätt lager Ground");
                    t.gameObject.layer = ProjectSetup.GroundLayer;
                    changed++;
                }
                if (t.GetComponent<MeshRenderer>() != null && t.GetComponent<Collider>() == null) missingCollider++;
            }

            EditorSceneManager.MarkSceneDirty(house.scene);
            string message = $"Klart! {changed} objekt fick lagret Ground.";
            if (missingCollider > 0)
                message += $"\n\nOBS: {missingCollider} objekt syns men saknar Collider, så man går rakt igenom dem. " +
                           "Lägg till en Box Collider på dem (Add Component → Box Collider).";
            EditorUtility.DisplayDialog("gclone", message, "OK");
        }
    }
}
