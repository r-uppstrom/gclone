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
            root.transform.localPosition = new Vector3(0f, 0f, 0.08f); // 8 cm framför ögonen

            // Bak: svart platta, större än synfältet, så att banan inte syns runt kanterna
            var background = CreateQuad("Bakgrund", root.transform, 0.6f, 0f);
            background.material = new Material(Shader.Find("Unlit/Color")) { color = Color.black };

            // Fram: bilden, lagom stor för att hela bilden ska synas.
            // Synfältet är ungefär 0.23 m brett på 8 cm avstånd, så 0.2 får plats.
            var picture = CreateQuad("Bild", root.transform, 0.2f, -0.001f);
            picture.material = new Material(Shader.Find("Unlit/Texture"))
            {
                mainTexture = image != null ? image : MakeScaryFace(),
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
