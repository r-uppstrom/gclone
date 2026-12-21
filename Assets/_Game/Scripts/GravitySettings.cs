using UnityEngine;

namespace Gclone
{
    /// <summary>
    /// Bestämmer hur stark gravitationen är i banan.
    /// Lägg ett objekt med den här komponenten i varje bana. Då kan olika banor
    /// ha olika gravitation (t.ex. en månbana).
    /// Värdet kan ändras medan spelet körs, så märks det direkt.
    /// </summary>
    public class GravitySettings : MonoBehaviour
    {
        public const float EarthGravity = 9.81f;

        [Tooltip("Hur hårt man dras nedåt. Jorden = 9.81, Månen = 1.6. Lägre värde = högre och längre hopp.")]
        [Range(0.5f, 20f)]
        public float gravity = 6f;

        void Awake() => Apply();

        void OnValidate()
        {
            if (Application.isPlaying) Apply();
        }

        void OnDestroy()
        {
            // Lämna inte kvar konstig gravitation när banan byts
            Physics.gravity = Vector3.down * EarthGravity;
        }

        void Apply() => Physics.gravity = Vector3.down * gravity;
    }
}
