using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Gclone.EditorTools
{
    /// <summary>
    /// gclone → Gör nextboten till rökmonster: byter den röda plattan mot ett moln av svart rök
    /// (ett partikelsystem) med hans öga i mitten. Gäller alla nextbotar i banan som är öppen.
    /// </summary>
    public static class SmokeMonsterBuilder
    {
        const string EyeImagePath = "Assets/_Game/bilder/oga.png";
        const string SmokeImagePath = "Assets/_Game/bilder/rok.png";
        const string MaterialFolder = "Assets/_Game/Materials";

        [MenuItem("gclone/Gör nextboten till rökmonster", true)]
        static bool CanBuild() => !EditorApplication.isPlayingOrWillChangePlaymode;

        [MenuItem("gclone/Gör nextboten till rökmonster")]
        public static void Build()
        {
            var bots = Object.FindObjectsOfType<Gclone.NextbotBody>();
            if (bots.Length == 0)
            {
                EditorUtility.DisplayDialog("gclone", "Hittar ingen nextbot i banan.", "OK");
                return;
            }

            var eyeMat = EyeMaterial();
            var smokeMat = SmokeMaterial();
            if (eyeMat == null) return;

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Rökmonster");

            foreach (var bot in bots)
            {
                // Ta bort den gamla röda plattan och ett eventuellt gammalt rökmonster
                foreach (var name in new[] { "Ansikte", "Öga", "Rök", "Kärnrök" })
                {
                    var old = bot.transform.Find(name);
                    if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
                }
                Undo.RecordObject(bot, "Rökmonster");
                bot.look = null; // ingen färgplatta längre (tillståndet syns under "Just nu" i Inspector)

                // Ögat: en bild som alltid tittar på spelaren
                var eye = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Undo.RegisterCreatedObjectUndo(eye, "Rökmonster");
                eye.name = "Öga";
                Object.DestroyImmediate(eye.GetComponent<Collider>());
                eye.transform.SetParent(bot.transform, false);
                eye.transform.localPosition = new Vector3(0f, 1.1f, 0f);
                eye.transform.localScale = new Vector3(0.9f, 0.9f * 332f / 512f, 1f);
                eye.GetComponent<Renderer>().sharedMaterial = eyeMat;
                eye.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                eye.AddComponent<Gclone.TittaPaSpelaren>();

                // Röken
                var smoke = new GameObject("Rök");
                Undo.RegisterCreatedObjectUndo(smoke, "Rökmonster");
                smoke.transform.SetParent(bot.transform, false);
                smoke.transform.localPosition = new Vector3(0f, 1.2f, 0f);
                SetupSmoke(smoke.AddComponent<ParticleSystem>(), smokeMat);

                // Kärnröken: ett litet moln som följer med ögat, så att det aldrig står ensamt
                // när den stora röken blir kvar bakom i full fart
                var core = new GameObject("Kärnrök");
                Undo.RegisterCreatedObjectUndo(core, "Rökmonster");
                core.transform.SetParent(bot.transform, false);
                core.transform.localPosition = eye.transform.localPosition;
                SetupCoreSmoke(core.AddComponent<ParticleSystem>(), smokeMat);

                EditorSceneManager.MarkSceneDirty(bot.gameObject.scene);
            }

            Undo.CollapseUndoOperations(undoGroup);
            Debug.Log($"[gclone] {bots.Length} nextbot(ar) är nu rökmonster. Tryck Ctrl+S.");
        }

        static void SetupSmoke(ParticleSystem ps, Material mat)
        {
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(2f, 3.5f);       // stora rökbollar = tjockt moln
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new Color(0.01f, 0.01f, 0.015f, 1f);
            main.gravityModifier = -0.02f;                          // röken stiger lite
            main.simulationSpace = ParticleSystemSimulationSpace.World; // röken blir kvar bakom som en svans
            main.maxParticles = 180;                                // lagom för en svag dator

            var emission = ps.emission;
            emission.rateOverTime = 60f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 1.1f;

            // Tonas in snabbt och ut långsamt
            var color = ps.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.3f));

            var rotation = ps.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);

            // Virvlar
            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.3f;
            noise.frequency = 0.5f;
            noise.quality = ParticleSystemNoiseQuality.Low;

            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // Samma rök som den stora, men liten, tät och "Local": partiklarna följer med nextboten
        // i stället för att bli kvar i världen.
        static void SetupCoreSmoke(ParticleSystem ps, Material mat)
        {
            SetupSmoke(ps, mat);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local; // följer med ögat
            main.startLifetime = new ParticleSystem.MinMaxCurve(1f, 1.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f, 0.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(1f, 1.6f);
            main.gravityModifier = 0f;
            main.maxParticles = 40;

            var emission = ps.emission;
            emission.rateOverTime = 30f;

            var shape = ps.shape;
            shape.radius = 0.45f;

            var noise = ps.noise;
            noise.strength = 0.15f;
        }

        static Material EyeMaterial()
        {
            var importer = AssetImporter.GetAtPath(EyeImagePath) as TextureImporter;
            if (importer == null)
            {
                EditorUtility.DisplayDialog("gclone", "Hittar inte ögonbilden " + EyeImagePath, "OK");
                return null;
            }
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();

            var mat = LoadOrCreate("Öga", "Unlit/Transparent");
            mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(EyeImagePath);
            mat.renderQueue = 3100; // ritas efter röken, så att ögat syns genom den
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static Material SmokeMaterial()
        {
            MakeSmokeTexture(); // görs om varje gång, så att ändringar i texturen syns

            var mat = LoadOrCreate("Rök", "Legacy Shaders/Particles/Alpha Blended");
            mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(SmokeImagePath);
            mat.SetColor("_TintColor", new Color(0.5f, 0.5f, 0.5f, 0.5f)); // 0.5 = ingen ändring i den här shadern
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // En mjuk, lite fläckig rökboll (vit, färgen kommer från partiklarna)
        static void MakeSmokeTexture()
        {
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float noise = Mathf.PerlinNoise(x * 0.12f, y * 0.12f) * 0.5f + 0.5f;
                    float a = Mathf.Clamp01(1f - d) * noise;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a * 1.6f))); // tätare mitt = tjockare rök
                }
            File.WriteAllBytes(SmokeImagePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(SmokeImagePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(SmokeImagePath);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        static Material LoadOrCreate(string name, string shader)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(mat, path);
            }
            else mat.shader = Shader.Find(shader);
            return mat;
        }
    }
}
