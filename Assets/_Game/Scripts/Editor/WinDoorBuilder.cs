using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Gclone.EditorTools
{
    /// <summary>
    /// gclone → Lägg till vinstdörr: en låst dörr i östra väggen i rummet till höger om stora salen,
    /// med lås, gångjärn och en vinstzon utanför. Allt går att ångra med Ctrl+Z.
    /// </summary>
    public static class WinDoorBuilder
    {
        const string ContainerName = "Vinstdörr";

        // Mätt från huset (23 dec): östra väggen i "Rum till höger (med dörren)" är x 44.7–45.1, z 59–73.
        const float WallX0 = 44.7f, WallX1 = 45.1f;
        const float DoorZ0 = 64.75f, DoorZ1 = 67.25f, DoorH = 3.55f; // 2.5 × 3.55 m, som hans dörrar
        const float LockHeight = 0.6f; // lågt, eftersom roboten är liten

        [MenuItem("gclone/Lägg till vinstdörr", true)]
        static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("gclone/Lägg till vinstdörr")]
        public static void Build()
        {
            var house = SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(g => g.name == "Hus");
            if (house == null)
            {
                EditorUtility.DisplayDialog("gclone", "Hittar inget objekt som heter \"Hus\". Öppna banan HemsoktHus.", "OK");
                return;
            }
            if (house.transform.Find(ContainerName) != null)
            {
                EditorUtility.DisplayDialog("gclone", "Vinstdörren finns redan.", "OK");
                return;
            }
            var wall = house.GetComponentsInChildren<MeshRenderer>()
                .Where(r => r.GetComponent<BoxCollider>() != null && r.bounds.Contains(new Vector3(44.9f, 2f, 66f)))
                .OrderBy(r => r.bounds.size.x * r.bounds.size.y * r.bounds.size.z)
                .FirstOrDefault();
            if (wall == null)
            {
                EditorUtility.DisplayDialog("gclone", "Hittar inte östra väggen i rummet till höger. Har den flyttats? Fråga Claude.", "OK");
                return;
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Lägg till vinstdörr");

            var wood = TestLevelBuilder.GetMaterial("Mörkt trä", new Color(0.22f, 0.14f, 0.09f));
            var gold = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Materials/Guld.mat")
                       ?? TestLevelBuilder.GetMaterial("Guld", new Color(1f, 0.78f, 0.2f));

            // Behållare med skala 1 i världen (Hus är förstorat), annars blir dörren sned när den svänger
            var root = new GameObject(ContainerName);
            Undo.RegisterCreatedObjectUndo(root, "Lägg till vinstdörr");
            root.layer = ProjectSetup.GroundLayer;
            root.transform.SetParent(house.transform, false);
            var s = house.transform.lossyScale;
            root.transform.localScale = new Vector3(1f / s.x, 1f / s.y, 1f / s.z);
            root.transform.position = Vector3.zero;
            root.transform.rotation = Quaternion.identity;

            // 1. Byt väggen mot bitar med ett dörrhål
            var b = wall.bounds;
            var wallMat = wall.sharedMaterial;
            var wallGroup = Child(root.transform, "Vägg med dörrhål");
            Box(wallGroup, "Vägg", new Vector3(b.min.x, b.min.y, b.min.z), new Vector3(b.max.x, b.max.y, DoorZ0), wallMat);
            Box(wallGroup, "Vägg", new Vector3(b.min.x, b.min.y, DoorZ1), new Vector3(b.max.x, b.max.y, b.max.z), wallMat);
            Box(wallGroup, "Överstycke", new Vector3(b.min.x, DoorH, DoorZ0), new Vector3(b.max.x, b.max.y, DoorZ1), wallMat);
            Undo.DestroyObjectImmediate(wall.gameObject);

            // 2. Gångjärnet sitter i södra kanten. Allt som ska svänga med ligger under det.
            float midX = (WallX0 + WallX1) / 2f;
            var hinge = Child(root.transform, "Gångjärn");
            hinge.position = new Vector3(midX, 0f, DoorZ0 + 0.05f);

            Box(hinge, "Dörrblad", new Vector3(midX - 0.075f, 0.02f, DoorZ0 + 0.05f), new Vector3(midX + 0.075f, DoorH - 0.05f, DoorZ1 - 0.05f), wood);

            // Låset på insidan (rummets sida = väster), nära dörrens fria kant
            float lockZ = DoorZ1 - 0.35f;
            float faceX = midX - 0.075f; // dörrbladets insida
            Box(hinge, "Lås", new Vector3(faceX - 0.05f, LockHeight - 0.12f, lockZ - 0.07f), new Vector3(faceX, LockHeight + 0.12f, lockZ + 0.07f), gold);
            Box(hinge, "Handtag", new Vector3(faceX - 0.12f, LockHeight + 0.2f, lockZ - 0.02f), new Vector3(faceX - 0.04f, LockHeight + 0.24f, lockZ + 0.12f), gold);

            var keyhole = Child(hinge, "Nyckelhål");
            keyhole.position = new Vector3(faceX - 0.06f, LockHeight, lockZ);
            keyhole.rotation = Quaternion.LookRotation(Vector3.right); // nyckeln pekar in i dörren

            // 3. Dörrens hjärna
            var door = root.AddComponent<Gclone.Vinstdorr>();
            door.hinge = hinge;
            door.keyhole = keyhole;

            // 4. Vinstzonen: en osynlig trigger-låda utanför dörren
            var zone = new GameObject("Vinstzon");
            Undo.RegisterCreatedObjectUndo(zone, "Lägg till vinstdörr");
            zone.layer = 0; // Default: inte klätterbar och inte med i vägkartan
            zone.transform.SetParent(root.transform, false);
            zone.transform.localPosition = new Vector3(WallX1 + 1.8f, DoorH / 2f, (DoorZ0 + DoorZ1) / 2f);
            var trigger = zone.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(2f, DoorH, 3f);
            zone.AddComponent<Gclone.Vinstzon>();

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(house.scene);
            Selection.activeGameObject = root;
            Debug.Log("[gclone] Vinstdörren är tillagd. Tryck Ctrl+S.");
        }

        static Transform Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(go, "Lägg till vinstdörr");
            go.layer = ProjectSetup.GroundLayer;
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        // Låda som täcker min–max i världen
        static void Box(Transform parent, string name, Vector3 min, Vector3 max, Material mat)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Undo.RegisterCreatedObjectUndo(box, "Lägg till vinstdörr");
            box.name = name;
            box.layer = ProjectSetup.GroundLayer;
            box.transform.SetParent(parent, true);
            box.transform.position = (min + max) / 2f;
            box.transform.localScale = max - min; // föräldrarna har skala 1 i världen
            box.GetComponent<Renderer>().sharedMaterial = mat;
        }
    }
}
