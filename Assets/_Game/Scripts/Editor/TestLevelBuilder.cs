using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Gclone.EditorTools
{
    /// <summary>
    /// Bygger spelar-prefaben (med GorillaLocomotion) och en enkel testbana.
    /// Meny: gclone → Bygg spelare och testbana
    /// OBS: skriver över Spelare.prefab och TestBana.unity om de redan finns.
    /// </summary>
    public static class TestLevelBuilder
    {
        internal const string PrefabPath = "Assets/_Game/Prefabs/Spelare.prefab";
        const string ScenePath = "Assets/_Game/Scenes/TestBana.unity";
        const string MaterialFolder = "Assets/_Game/Materials";

        // Menyn är grå medan spelet körs (Play), eftersom scener inte kan byggas då
        [MenuItem("gclone/Bygg spelare och testbana", true)]
        static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("gclone/Bygg spelare och testbana")]
        public static void Run()
        {
            var playerPrefab = BuildPlayerPrefab();
            BuildScene(playerPrefab);
            Debug.Log("[gclone] Spelare och testbana byggda.");
        }

        // ---------------- Spelaren ----------------

        static GameObject BuildPlayerPrefab()
        {
            int playerLayer = ProjectSetup.PlayerLayer;

            var root = new GameObject("Spelare");
            root.layer = playerLayer;
            var body = root.AddComponent<Rigidbody>();
            body.mass = 1f;
            body.useGravity = true;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            root.AddComponent<Gclone.TrackingOriginFloor>();

            // Allt som följer headsetets tracking ligger under TurnParent
            var turnParent = Child("TurnParent", root.transform, playerLayer);

            // Huvud / kamera
            var head = Child("Huvud (kamera)", turnParent, playerLayer);
            head.gameObject.tag = "MainCamera";
            var cam = head.gameObject.AddComponent<Camera>();
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 500f;
            head.gameObject.AddComponent<AudioListener>();
            AddTrackedPoseDriver(head.gameObject, "<XRHMD>/centerEyePosition", "<XRHMD>/centerEyeRotation");
            var headCollider = head.gameObject.AddComponent<SphereCollider>();
            headCollider.radius = 0.15f;

            // Kropp: liten kapsel under huvudet (som i originalets exempel-rig).
            // Spelaren sjunker tills kapseln når marken, så huvudet hamnar lågt
            // och händerna når golvet naturligt.
            var bodyTf = Child("Kropp", head, playerLayer);
            bodyTf.localPosition = new Vector3(0f, -0.24f, -0.06f);
            var bodyCollider = bodyTf.gameObject.AddComponent<CapsuleCollider>();
            bodyCollider.radius = 0.15f;
            bodyCollider.height = 0.5f;

            // Kontrollerna (riktig handposition)
            var leftController = Child("VänsterKontroller", turnParent, playerLayer);
            AddTrackedPoseDriver(leftController.gameObject, "<XRController>{LeftHand}/devicePosition", "<XRController>{LeftHand}/deviceRotation");
            var rightController = Child("HögerKontroller", turnParent, playerLayer);
            AddTrackedPoseDriver(rightController.gameObject, "<XRController>{RightHand}/devicePosition", "<XRController>{RightHand}/deviceRotation");

            // Händerna man ser (stannar vid väggar och golv i stället för att gå igenom)
            var handMat = GetMaterial("Hand", new Color(0.95f, 0.75f, 0.55f));
            var leftFollower = HandVisual("VänsterHand", root.transform, handMat, playerLayer);
            var rightFollower = HandVisual("HögerHand", root.transform, handMat, playerLayer);

            // GorillaLocomotion – samma värden som originalets exempel-rig, finjustera i Inspector
            var player = root.AddComponent<GorillaLocomotion.Player>();
            player.headCollider = headCollider;
            player.bodyCollider = bodyCollider;
            player.leftHandTransform = leftController;
            player.rightHandTransform = rightController;
            player.leftHandFollower = leftFollower;
            player.rightHandFollower = rightFollower;
            player.leftHandOffset = Vector3.zero;
            player.rightHandOffset = Vector3.zero;
            player.velocityHistorySize = 8;
            player.maxArmLength = 1.5f;
            player.unStickDistance = 1f;
            player.velocityLimit = 0.4f;
            player.maxJumpSpeed = 6.5f;
            player.jumpMultiplier = 1.1f;
            player.minimumRaycastDistance = 0.05f;
            player.defaultSlideFactor = 0.03f;
            player.defaultPrecision = 0.995f;
            player.locomotionEnabledLayers = 1 << ProjectSetup.GroundLayer;

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        static Transform Child(string name, Transform parent, int layer)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        static Transform HandVisual(string name, Transform parent, Material mat, int layer)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.layer = layer;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localScale = Vector3.one * 0.1f; // samma storlek som minimumRaycastDistance * 2
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go.transform;
        }

        static void AddTrackedPoseDriver(GameObject go, string positionBinding, string rotationBinding)
        {
            var tpd = go.AddComponent<TrackedPoseDriver>();
            tpd.trackingType = TrackedPoseDriver.TrackingType.RotationAndPosition;
            tpd.updateType = TrackedPoseDriver.UpdateType.UpdateAndBeforeRender;
            tpd.ignoreTrackingState = true;
            tpd.positionInput = new InputActionProperty(new InputAction("Position", InputActionType.Value, positionBinding, expectedControlType: "Vector3"));
            tpd.rotationInput = new InputActionProperty(new InputAction("Rotation", InputActionType.Value, rotationBinding, expectedControlType: "Quaternion"));
        }

        // ---------------- Banan ----------------

        static void BuildScene(GameObject playerPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Ljus och himmel
            var sun = new GameObject("Sol");
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.65f, 0.78f, 0.95f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.6f, 0.55f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.28f, 0.25f);

            // Spelinställningar för banan (gravitation m.m.)
            var settings = new GameObject("Spelinställningar");
            settings.AddComponent<Gclone.GravitySettings>().gravity = 6f;

            var grass = GetMaterial("Gräs", new Color(0.35f, 0.65f, 0.3f));
            var wood = GetMaterial("Trä", new Color(0.55f, 0.38f, 0.22f));
            var stone = GetMaterial("Sten", new Color(0.6f, 0.6f, 0.62f));
            var leaves = GetMaterial("Löv", new Color(0.2f, 0.5f, 0.25f));
            var ice = GetMaterial("Is", new Color(0.7f, 0.9f, 1f));

            var level = new GameObject("Bana").transform;

            // Mark och ytterväggar
            Block("Mark", level, new Vector3(0, -0.5f, 0), new Vector3(40, 1, 40), grass);
            Block("Vägg N", level, new Vector3(0, 2, 20), new Vector3(40, 5, 1), stone);
            Block("Vägg S", level, new Vector3(0, 2, -20), new Vector3(40, 5, 1), stone);
            Block("Vägg Ö", level, new Vector3(20, 2, 0), new Vector3(1, 5, 40), stone);
            Block("Vägg V", level, new Vector3(-20, 2, 0), new Vector3(1, 5, 40), stone);

            // Trappa av lådor
            for (int i = 0; i < 5; i++)
                Block($"Låda {i + 1}", level, new Vector3(4 + i * 1.5f, 0.25f + i * 0.4f, 4), new Vector3(1.5f, 0.5f + i * 0.8f, 1.5f), wood);

            // Ramp
            var ramp = Block("Ramp", level, new Vector3(-6, 1, 5), new Vector3(3, 0.3f, 8), wood);
            ramp.rotation = Quaternion.Euler(-15f, 0, 0);

            // Träd att klättra i (stam + plattformar)
            Block("Trädstam", level, new Vector3(0, 3, 10), new Vector3(1.2f, 6, 1.2f), wood);
            Block("Plattform låg", level, new Vector3(2, 2.5f, 10), new Vector3(2.5f, 0.3f, 2.5f), leaves);
            Block("Plattform mitt", level, new Vector3(-2, 4.5f, 10), new Vector3(2.5f, 0.3f, 2.5f), leaves);
            Block("Trädkrona", level, new Vector3(0, 6.5f, 10), new Vector3(5, 1, 5), leaves);

            // Pelare att hoppa mellan
            for (int i = 0; i < 4; i++)
                Block($"Pelare {i + 1}", level, new Vector3(-10 + i * 2.5f, 0.5f + i * 0.5f, -6), new Vector3(1, 1 + i, 1), stone);

            // Is – händerna greppar inte och kroppen glider (Surface + friktionsfritt fysikmaterial)
            var icePhysics = GetIcePhysicMaterial();
            var icePlate = Block("Isplatta", level, new Vector3(10, 0.05f, -10), new Vector3(10, 0.1f, 10), ice);
            MakeIce(icePlate, icePhysics);
            // Rutschkana: börjar uppe på en trälåda (z ≈ 3) och slutar på isplattan (z ≈ -5)
            var iceSlide = Block("Isrutschkana", level, new Vector3(14, 1.4f, -1.5f), new Vector3(3, 0.2f, 7), ice);
            iceSlide.rotation = Quaternion.Euler(-22f, 0, 0);
            MakeIce(iceSlide, icePhysics);
            Block("Rutschkana topp", level, new Vector3(14, 1.25f, 3), new Vector3(3, 2.5f, 2.5f), wood);

            // Väggar som nextboten kan gömma sig bakom
            Block("Gömvägg 1", level, new Vector3(-12, 1.5f, 10), new Vector3(1, 3, 6), stone);
            Block("Gömvägg 2", level, new Vector3(-14, 1.5f, -12), new Vector3(6, 3, 1), stone);
            Block("Gömvägg 3", level, new Vector3(6, 1.5f, 13), new Vector3(6, 3, 1), stone);
            Block("Gömvägg 4", level, new Vector3(-3, 1.5f, -14), new Vector3(1, 3, 6), stone);
            Block("Gömvägg 5", level, new Vector3(3, 1.5f, -4), new Vector3(4, 3, 1), stone);

            // Vägkarta (NavMesh) för nextboten – byggs när banan startar
            var surface = level.gameObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.layerMask = 1 << ProjectSetup.GroundLayer;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            level.gameObject.AddComponent<Gclone.NavMeshBakeOnStart>();

            // Nextboten
            BuildNextbot(new Vector3(-15, 0, 15));

            // Spelaren
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.position = new Vector3(0, 0.1f, 0);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        internal static GameObject BuildNextbot(Vector3 position)
        {
            var bot = new GameObject("Nextbot");
            bot.transform.position = position;

            var agent = bot.AddComponent<NavMeshAgent>();
            agent.radius = 0.5f;
            agent.height = 2f;
            agent.acceleration = 30f;
            agent.angularSpeed = 720f;
            agent.stoppingDistance = 0.3f;
            agent.enabled = false; // slås på i NextbotBody.Start, efter att vägkartan byggts

            // Platta som "ansikte" tills den får en riktig bild
            var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
            face.name = "Ansikte";
            Object.DestroyImmediate(face.GetComponent<Collider>());
            face.transform.SetParent(bot.transform, false);
            face.transform.localPosition = new Vector3(0, 1f, 0);
            face.transform.localRotation = Quaternion.Euler(0, 180f, 0); // framsidan mot spelaren
            face.transform.localScale = new Vector3(1.6f, 1.6f, 1f);
            var faceRenderer = face.GetComponent<MeshRenderer>();
            faceRenderer.sharedMaterial = GetUnlitMaterial("Nextbot", Color.red);
            faceRenderer.shadowCastingMode = ShadowCastingMode.Off;

            var body = bot.AddComponent<Gclone.NextbotBody>();
            body.wallLayers = 1 << ProjectSetup.GroundLayer;
            body.look = faceRenderer;
            bot.AddComponent<Gclone.NextbotBrain>();
            return bot;
        }

        static Material GetUnlitMaterial(string name, Color color)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Unlit/Color"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = color;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        internal static Transform Block(string name, Transform parent, Vector3 position, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.layer = ProjectSetup.GroundLayer;
            go.isStatic = true;
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        static void MakeIce(Transform block, PhysicMaterial physics)
        {
            block.gameObject.AddComponent<GorillaLocomotion.Surface>().slipPercentage = 0.9f;
            block.GetComponent<Collider>().sharedMaterial = physics;
        }

        static PhysicMaterial GetIcePhysicMaterial()
        {
            string path = $"{MaterialFolder}/Is.physicMaterial";
            var mat = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(path);
            if (mat == null)
            {
                mat = new PhysicMaterial("Is");
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.staticFriction = 0f;
            mat.dynamicFriction = 0f;
            mat.frictionCombine = PhysicMaterialCombine.Minimum;
            mat.bounciness = 0f;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        internal static Material GetMaterial(string name, Color color)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = color;
            mat.SetFloat("_Glossiness", 0.1f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }
    }
}
