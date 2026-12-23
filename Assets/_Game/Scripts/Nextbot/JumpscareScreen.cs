using UnityEngine;

namespace Gclone
{
    /// <summary>
    /// En bild som täcker hela synfältet. Sitter precis framför kameran.
    /// Skapas automatiskt första gången den behövs (se NextbotBody.ShowJumpscare).
    /// </summary>
    public class JumpscareScreen : MonoBehaviour
    {
        /// <summary>Skapa skärmen framför kameran. Ingen bild = ett enkelt läskigt pixelansikte.</summary>
        public static JumpscareScreen Create(Transform camera, Texture image)
        {
            var root = new GameObject("Jumpscare");
            root.transform.SetParent(camera, false);
            // En halv meter framför ögonen (som YOU WIN), så att båda ögonen ser bilden likadant
            root.transform.localPosition = new Vector3(0f, 0f, 0.5f);

            // "Gclone/Overlay" ritar ovanpå allt, även väggar som är närmare än 0.5 m.
            // Bakgrunden ritas först (4002), bilden sedan (4003). Högre än ögonblixten (4000-4001),
            // så att jumpscaren hamnar överst om båda syns samtidigt.
            var overlay = Shader.Find("Gclone/Overlay");
            if (overlay == null) overlay = Shader.Find("Unlit/Texture");

            // Bak: svart platta, mycket större än synfältet, så att banan inte syns runt kanterna
            var background = CreateQuad("Bakgrund", root.transform, 4f, 0f);
            background.material = new Material(overlay) { color = Color.black, renderQueue = 4002 };

            // Fram: bilden, lagom stor för att hela bilden ska synas.
            // Synfältet är ungefär 1.2 m brett på 0.5 m avstånd, så 1 m får plats.
            var picture = CreateQuad("Bild", root.transform, 1f, -0.001f);
            picture.material = new Material(overlay)
            {
                mainTexture = image != null ? image : MakeScaryFace(),
                renderQueue = 4003,
            };

            var screen = root.AddComponent<JumpscareScreen>();
            root.SetActive(false);
            return screen;
        }

        static MeshRenderer CreateQuad(string name, Transform parent, float size, float z)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = new Vector3(0f, 0f, z);
            quad.transform.localScale = new Vector3(size, size, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return renderer;
        }

        public void Show() => gameObject.SetActive(true);
        public void Hide() => gameObject.SetActive(false);

        // Ritar ett 32×32-pixelansikte. Byt ut mot en riktig bild genom att dra in en bild
        // i fältet "Jumpscare Image" på Nextbot Body.
        static Texture2D MakeScaryFace()
        {
            const int size = 32;
            var tex = new Texture2D(size, size) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var red = new Color(0.45f, 0f, 0f);
            var black = Color.black;
            var white = new Color(0.95f, 0.95f, 0.85f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    Color c = red;

                    // Ögon: vita cirklar med små svarta pupiller
                    if (Circle(x, y, 10, 21, 5) || Circle(x, y, 22, 21, 5)) c = white;
                    if (Circle(x, y, 10, 20, 1.5f) || Circle(x, y, 22, 20, 1.5f)) c = black;

                    // Mun: svart med vassa vita tänder uppifrån och nerifrån
                    if (x >= 6 && x <= 25 && y >= 5 && y <= 12)
                    {
                        c = black;
                        int toothX = (x - 6) % 4;
                        int toothHeight = toothX < 2 ? toothX + 1 : 4 - toothX;
                        if (y > 12 - toothHeight || y < 5 + toothHeight) c = white;
                    }

                    tex.SetPixel(x, y, c);
                }
            }

            tex.Apply();
            return tex;
        }

        static bool Circle(int x, int y, float cx, float cy, float r)
        {
            float dx = x - cx, dy = y - cy;
            return dx * dx + dy * dy <= r * r;
        }
    }
}
