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
        public static OgonBlixt Create(Transform camera, Texture eyeImage, AudioClip sound)
        {
            var root = new GameObject("Ögonblixt");
            root.transform.SetParent(camera, false);
            // En halv meter framför ögonen, som YOU WIN. Mycket närmare än så ser vänster och
            // höger öga bilden från för olika vinklar, och då hamnar den olika i linserna.
            root.transform.localPosition = new Vector3(0f, 0f, 0.5f);

            // Shadern "Gclone/Overlay" ritar ovanpå allt, så att väggar närmare än 0.5 m inte syns igenom.
            // Den som ritas sist hamnar överst: bakgrunden först (4000), ögat sedan (4001).
            var overlay = Shader.Find("Gclone/Overlay");
            if (overlay == null) overlay = Shader.Find("Unlit/Transparent");

            // Svart platta, mycket större än synfältet
            var background = CreateQuad("Bakgrund", root.transform, new Vector2(4f, 4f), 0f);
            background.material = new Material(overlay) { color = Color.black, renderQueue = 4000 };

            // Ögat ovanpå, lagom stort för att fylla en stor del av synen
            float aspect = eyeImage != null ? (float)eyeImage.height / eyeImage.width : 1f;
            var eye = CreateQuad("Öga", root.transform, new Vector2(0.9f, 0.9f * aspect), -0.001f);
            eye.material = new Material(overlay) { mainTexture = eyeImage, renderQueue = 4001 };

            var flash = root.AddComponent<OgonBlixt>();

            // Ljudet: 2D (spatialBlend 0), så att det låter som om det är inne i huvudet
            flash.audioSource = root.AddComponent<AudioSource>();
            flash.audioSource.playOnAwake = false;
            flash.audioSource.spatialBlend = 0f;
            flash.audioSource.clip = sound != null ? sound : MakeNoise(); // eget ljud, annars brus från koden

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

        // Gör ett aggressivt jumpscare-ljud med kod. Tre delar blandas:
        //  1. Brus (slumpade tal) = "SSSCH", som en TV utan kanal
        //  2. Ett skrik: en sågtandston som börjar högt och dyker neråt, och darrar
        //  3. Ett djupt mullrande i botten
        // Sedan "överstyrs" allt (distorsion): ljudet förstärks så mycket att topparna klipps av,
        // vilket låter rått och trasigt, som en högtalare som går sönder.
        static AudioClip MakeNoise()
        {
            const int sampleRate = 44100;
            const float length = 0.7f;
            int count = (int)(sampleRate * length);
            var samples = new float[count];
            var random = new System.Random(1234);
            float screamPhase = 0f, rumblePhase = 0f, crackle = 1f;

            for (int i = 0; i < count; i++)
            {
                float time = (float)i / sampleRate;
                float t = (float)i / count; // 0 i början, 1 i slutet

                float noise = (float)(random.NextDouble() * 2.0 - 1.0);
                if (random.NextDouble() < 0.003) crackle = 0.5f + (float)random.NextDouble() * 1.5f;

                float pitch = Mathf.Lerp(1400f, 250f, t) * (1f + 0.08f * Mathf.Sin(time * 2f * Mathf.PI * 30f));
                screamPhase = (screamPhase + pitch / sampleRate) % 1f;
                float scream = screamPhase * 2f - 1f; // sågtand

                rumblePhase = (rumblePhase + 55f / sampleRate) % 1f;
                float rumble = Mathf.Sin(rumblePhase * 2f * Mathf.PI);

                float mix = noise * crackle * 0.8f + scream * 0.7f + rumble * 0.6f;
                float distorted = (float)System.Math.Tanh(mix * 4f); // överstyrning

                // Direkt fullt, ligger kvar, tonas bort sista biten
                float envelope = Mathf.Clamp01(t * 300f) * Mathf.Clamp01((1f - t) * 4f);
                samples[i] = distorted * envelope * 0.95f;
            }

            var clip = AudioClip.Create("Brus", count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
