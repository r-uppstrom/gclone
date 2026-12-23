using UnityEngine;
using UnityEngine.InputSystem;

namespace Gclone
{
    /// <summary>
    /// Nyckeln. Den dyker upp på en slumpad Nyckelplats när banan startar.
    /// Greppa den med grip-knappen (på sidan av kontrollen) när handen är nära.
    /// Släpper man knappen ramlar nyckeln ner, och dör man hamnar den där man dog.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Nyckel : MonoBehaviour
    {
        /// <summary>Nyckeln i banan (det finns bara en).</summary>
        public static Nyckel Instance { get; private set; }

        /// <summary>Bär spelaren nyckeln just nu?</summary>
        public static bool PlayerHasKey => Instance != null && Instance.holdingHand != null;

        [Tooltip("Hur nära handen måste vara nyckeln för att kunna greppa den, i meter.")]
        public float grabDistance = 0.3f;

        [Tooltip("Hur snabbt nyckeln snurrar när den ligger och väntar på sin plats.")]
        public float spinSpeed = 90f;

        Rigidbody body;
        Collider[] colliders;
        InputAction leftGrip, rightGrip;
        Transform leftHand, rightHand;
        Transform holdingHand;
        bool waitingAtSpot;  // svävar och snurrar på sin startplats
        bool insertedInLock; // sitter i vinstdörrens lås
        Vector3 lastHandPosition, handVelocity;

        void Awake()
        {
            Instance = this;
            body = GetComponent<Rigidbody>();
            colliders = GetComponentsInChildren<Collider>();
        }

        void OnEnable()
        {
            leftGrip = new InputAction("Greppa vänster", InputActionType.Button, "<XRController>{LeftHand}/gripPressed");
            rightGrip = new InputAction("Greppa höger", InputActionType.Button, "<XRController>{RightHand}/gripPressed");
            leftGrip.Enable();
            rightGrip.Enable();
        }

        void OnDisable()
        {
            leftGrip.Dispose();
            rightGrip.Dispose();
        }

        void Start()
        {
            var player = GorillaLocomotion.Player.Instance;
            leftHand = player.leftHandFollower;
            rightHand = player.rightHandFollower;
            MoveToRandomSpot();
        }

        /// <summary>Flytta nyckeln till en slumpad Nyckelplats.</summary>
        public void MoveToRandomSpot()
        {
            var spots = FindObjectsOfType<Nyckelplats>();
            if (spots.Length == 0)
            {
                Debug.LogWarning("[gclone] Det finns inga Nyckelplatser i banan. Nyckeln stannar där den är.");
                return;
            }

            var spot = spots[Random.Range(0, spots.Length)];
            transform.SetParent(null);
            transform.position = spot.transform.position;
            waitingAtSpot = true;
            SetPhysics(false);
        }

        void Update()
        {
            if (insertedInLock) return; // sitter i låset, dörren sköter resten

            if (holdingHand == null)
            {
                // Försöker någon hand greppa nyckeln?
                if (leftGrip.WasPressedThisFrame() && IsClose(leftHand)) Grab(leftHand);
                else if (rightGrip.WasPressedThisFrame() && IsClose(rightHand)) Grab(rightHand);

                if (waitingAtSpot) transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);

                // Ramlade den ut ur banan? Då börjar den om på en nyckelplats.
                if (transform.position.y < -20f) MoveToRandomSpot();
            }
            else
            {
                // Mät handens fart, så att man kan kasta nyckeln
                Vector3 position = holdingHand.position;
                handVelocity = (position - lastHandPosition) / Mathf.Max(Time.deltaTime, 0.0001f);
                lastHandPosition = position;

                var grip = holdingHand == leftHand ? leftGrip : rightGrip;
                if (grip.WasReleasedThisFrame()) Drop(handVelocity);
            }
        }

        bool IsClose(Transform hand) => hand != null && Vector3.Distance(hand.position, transform.position) < grabDistance;

        void Grab(Transform hand)
        {
            holdingHand = hand;
            waitingAtSpot = false;
            lastHandPosition = hand.position;
            handVelocity = Vector3.zero;
            SetPhysics(false);
            transform.SetParent(hand, true);  // nyckeln följer med handen
            transform.localPosition = Vector3.zero;
        }

        /// <summary>Släpp nyckeln. Den ramlar ner (eller flyger iväg om man kastar).</summary>
        public void Drop(Vector3 velocity)
        {
            if (holdingHand == null) return;
            holdingHand = null;
            transform.SetParent(null, true);
            SetPhysics(true);
            body.velocity = velocity;
        }

        /// <summary>Sätt in nyckeln i ett lås. Sedan går den inte att ta loss igen.</summary>
        public void InsertInto(Transform keyhole)
        {
            holdingHand = null;
            insertedInLock = true;
            SetPhysics(false);
            transform.SetParent(keyhole, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity; // skaftet pekar in i låset
        }

        /// <summary>Anropas när spelaren blir fångad: nyckeln ramlar ner där spelaren var.</summary>
        public static void DropBecausePlayerDied()
        {
            if (Instance != null) Instance.Drop(Vector3.zero);
        }

        // Fysik på = nyckeln ramlar och studsar. Fysik av = den svävar eller sitter i handen.
        void SetPhysics(bool on)
        {
            body.isKinematic = !on;
            // Interpolate (mjuk rörelse) bara när den faller. Annars bestämmer Rigidbodyn var nyckeln
            // är och den följer inte med handen.
            body.interpolation = on ? RigidbodyInterpolation.Interpolate : RigidbodyInterpolation.None;
            foreach (var c in colliders) c.enabled = on;
        }
    }
}
