using UnityEngine;

namespace Gclone
{
    /// <summary>
    /// Ögonblixten: nextbotens öga på svart bakgrund täcker synen en kort stund, med ett brusljud.
    /// Skapas automatiskt första gången den behövs (se NextbotBody.FlashEye).
    /// </summary>
    public class OgonBlixt : MonoBehaviour
    {
        AudioSource audioSource;
        float timeLeft;

        /// <summary>Skapa blixten framför kameran.</summary>
        public static OgonBlixt Create(Transform camera, Texture eyeImage)
        {
            var root = new GameObject("Ögonblixt");
            root.transform.SetParent(camera, false);
            root.transform.localPosition = new Vector3(0f, 0f, 0.08f); // 8 cm framför ögonen

            // Svart platta, större än synfältet
            var background = CreateQuad("Bakgrund", root.transform, new Vector2(0.6f, 0.6f), 0f);
            background.material = new Material(Shader.Find("Unlit/Color")) { color = Color.black };

            // Ögat ovanpå. Unlit/Transparent så att det genomskinliga runt ögat blir svart bakgrund.
            float aspect = eyeImage != null ? (float)eyeImage.height / eyeImage.width : 1f;
            var eye = CreateQuad("Öga", root.transform, new Vector2(0.2f, 0.2f * aspect), -0.001f);
            eye.material = new Material(Shader.Find("Unlit/Transparent")) { mainTexture = eyeImage };

            var flash = root.AddComponent<OgonBlixt>();

            // Ljudet: 2D (spatialBlend 0), så att det låter som om det är inne i huvudet
            flash.audioSource = root.AddComponent<AudioSource>();
            flash.audioSource.playOnAwake = false;
            flash.audioSource.spatialBlend = 0f;
            flash.audioSource.clip = MakeNoise();

            flash.SetVisible(false);
            return flash;
        }

        /// <summary>Visa blixten i så här många sekunder och spela bruset.</summary>
        public void Show(float seconds, float volume)
        {
            timeLeft = seconds;
            SetVisible(true);
            audioSource.Stop();
            audioSource.PlayOneShot(audioSource.clip, volume);
        }

        void Update()
        {
            if (timeLeft <= 0f) return;
            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f) SetVisible(false);
        }

        // Vi gömmer bara bilderna, inte hela objektet, annars tystnar ljudet och Update slutar köras
        void SetVisible(bool visible)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
        }

        static MeshRenderer CreateQuad(string name, Transform parent, Vector2 size, float z)
        {
            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = name;
            Destroy(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = new Vector3(0f, 0f, z);
            quad.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return renderer;
        }

        // Gör ett brusljud med kod: slumpade tal blir "sssch", som en TV utan kanal.
        // Lite sprakande knaster och en snabb tystnad på slutet gör det läskigare.
        static AudioClip MakeNoise()
        {
            const int sampleRate = 44100;
            const float length = 0.6f;
            int count = (int)(sampleRate * length);
            var samples = new float[count];
            var random = new System.Random(1234);
            float crackle = 1f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float noise = (float)(random.NextDouble() * 2.0 - 1.0);

                // Knaster: ibland blir bruset plötsligt starkare eller svagare
                if (random.NextDouble() < 0.002) crackle = 0.4f + (float)random.NextDouble() * 1.2f;

                // Starkt direkt, tonas bort mot slutet
                float envelope = Mathf.Clamp01(t * 200f) * (1f - t * t);
                samples[i] = Mathf.Clamp(noise * crackle * envelope, -1f, 1f) * 0.8f;
            }

            var clip = AudioClip.Create("Brus", count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
