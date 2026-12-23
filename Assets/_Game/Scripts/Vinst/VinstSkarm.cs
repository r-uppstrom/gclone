using System.Collections.Generic;
using UnityEngine;

namespace Gclone
{
    /// <summary>
    /// "YOU WIN!" framför kameran, skrivet med pixelbokstäver (som en gammal robotskärm).
    /// Bokstäverna ritas i koden, så att texten syns i båda ögonen i VR.
    /// </summary>
    public static class VinstSkarm
    {
        public static void Show()
        {
            var camera = GorillaLocomotion.Player.Instance.headCollider.transform;
            var root = new GameObject("Vinstskärm").transform;
            root.SetParent(camera, false);
            root.localPosition = new Vector3(0f, 0f, 0.5f);

            Quad(root, "Bakgrund", new Vector3(0f, 0f, 0.002f), new Vector2(0.62f, 0.26f),
                new Material(Shader.Find("Unlit/Color")) { color = new Color(0.02f, 0.02f, 0.04f) });
            TextQuad(root, "YOU WIN!", new Color(1f, 0.85f, 0.2f), new Vector3(0f, 0.035f, 0f), 0.52f);
            TextQuad(root, "X = IGEN", new Color(0.8f, 0.8f, 0.8f), new Vector3(0f, -0.075f, 0f), 0.2f);
        }

        static void TextQuad(Transform parent, string text, Color color, Vector3 position, float width)
        {
            var texture = MakeTextTexture(text, color);
            var material = new Material(Shader.Find("Unlit/Transparent")) { mainTexture = texture };
            float height = width * texture.height / texture.width;
            Quad(parent, text, position, new Vector2(width, height), material);
        }

        static void Quad(Transform parent, string name, Vector3 position, Vector2 size, Material material)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(quad.GetComponent<Collider>());
            quad.name = name;
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = position;
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            quad.GetComponent<Renderer>().material = material;
        }

        // Varje bokstav är 5 × 7 pixlar. 1 = pixel tänd.
        static readonly Dictionary<char, string[]> Font = new Dictionary<char, string[]>
        {
            ['Y'] = new[] { "10001", "10001", "01010", "00100", "00100", "00100", "00100" },
            ['O'] = new[] { "01110", "10001", "10001", "10001", "10001", "10001", "01110" },
            ['U'] = new[] { "10001", "10001", "10001", "10001", "10001", "10001", "01110" },
            ['W'] = new[] { "10001", "10001", "10001", "10101", "10101", "10101", "01010" },
            ['I'] = new[] { "11111", "00100", "00100", "00100", "00100", "00100", "11111" },
            ['N'] = new[] { "10001", "11001", "10101", "10011", "10001", "10001", "10001" },
            ['!'] = new[] { "00100", "00100", "00100", "00100", "00100", "00000", "00100" },
            ['X'] = new[] { "10001", "10001", "01010", "00100", "01010", "10001", "10001" },
            ['='] = new[] { "00000", "00000", "11111", "00000", "11111", "00000", "00000" },
            ['G'] = new[] { "01110", "10001", "10000", "10111", "10001", "10001", "01111" },
            ['E'] = new[] { "11111", "10000", "10000", "11110", "10000", "10000", "11111" },
        };

        static Texture2D MakeTextTexture(string text, Color color)
        {
            int width = text.Length * 6 + 1, height = 9;
            var texture = new Texture2D(width, height) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var clear = new Color(0f, 0f, 0f, 0f);
            for (int x = 0; x < width; x++)
                for (int y = 0; y < height; y++)
                    texture.SetPixel(x, y, clear);

            for (int i = 0; i < text.Length; i++)
            {
                if (!Font.TryGetValue(text[i], out var rows)) continue; // mellanslag och okända tecken blir tomma
                for (int row = 0; row < 7; row++)
                    for (int col = 0; col < 5; col++)
                        if (rows[row][col] == '1')
                            texture.SetPixel(1 + i * 6 + col, height - 2 - row, color);
            }

            texture.Apply();
            return texture;
        }
    }
}
