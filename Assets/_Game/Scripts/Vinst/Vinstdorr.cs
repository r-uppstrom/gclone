using UnityEngine;

namespace Gclone
{
    /// <summary>
    /// Vinstdörren. Rör låset med nyckeln, så sätts nyckeln in, vrids om och dörren svänger upp.
    /// Dörren är en tillståndsmaskin, precis som nextboten: Låst → Vrider → Öppnas → Öppen.
    /// </summary>
    public class Vinstdorr : MonoBehaviour
    {
        enum DoorState { Last, Vrider, Oppnas, Oppen }

        [Tooltip("Gångjärnet. Dörren snurrar runt det här objektet.")]
        public Transform hinge;

        [Tooltip("Nyckelhålet. Hit sätts nyckeln in.")]
        public Transform keyhole;

        [Tooltip("Hur nära låset nyckeln måste vara, i meter.")]
        public float touchDistance = 0.3f;

        [Tooltip("Hur länge nyckeln vrids om, i sekunder.")]
        public float turnTime = 2f;

        [Tooltip("Hur långt dörren svänger upp, i grader.")]
        public float openAngle = 100f;

        [Tooltip("Hur länge dörren tar på sig att svänga upp, i sekunder.")]
        public float openTime = 1.5f;

        [Header("Just nu (bara för att titta på)")]
        [SerializeField] DoorState state;

        float timer;
        Quaternion closedRotation;

        void Start()
        {
            closedRotation = hinge.localRotation;
        }

        void Update()
        {
            switch (state)
            {
                case DoorState.Last:
                    var key = Nyckel.Instance;
                    if (Nyckel.PlayerHasKey && Vector3.Distance(key.transform.position, keyhole.position) < touchDistance)
                    {
                        key.InsertInto(keyhole);
                        state = DoorState.Vrider;
                        timer = 0f;
                    }
                    break;

                case DoorState.Vrider:
                    timer += Time.deltaTime;
                    // Vrid nyckeln ett kvarts varv runt sitt skaft
                    Nyckel.Instance.transform.localRotation = Quaternion.Euler(0f, 0f, -90f * Mathf.Clamp01(timer / turnTime));
                    if (timer >= turnTime)
                    {
                        state = DoorState.Oppnas;
                        timer = 0f;
                    }
                    break;

                case DoorState.Oppnas:
                    timer += Time.deltaTime;
                    float t = Mathf.SmoothStep(0f, 1f, timer / openTime); // mjuk start och mjuk stopp
                    hinge.localRotation = closedRotation * Quaternion.Euler(0f, openAngle * t, 0f);
                    if (timer >= openTime) state = DoorState.Oppen;
                    break;
            }
        }
    }
}
