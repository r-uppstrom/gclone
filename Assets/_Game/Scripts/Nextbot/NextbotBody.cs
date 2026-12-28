using UnityEngine;
using UnityEngine.AI;

namespace Gclone
{
    /// <summary>
    /// KROPPEN – verktygen som hjärnan (NextbotBrain) använder.
    /// Den här filen bestämmer INTE vad nextboten ska göra, bara HUR den gör saker:
    /// gå någonstans, se spelaren, hitta gömställen och vända sig mot spelaren.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [DefaultExecutionOrder(-50)] // Kroppen startar FÖRE hjärnan, så att verktygen är redo när hjärnan börjar
    public class NextbotBody : MonoBehaviour
    {
        [Header("Syn")]
        [Tooltip("Hur långt nextboten kan se, i meter.")]
        public float sightDistance = 15f;

        [Tooltip("Höjden nextboten tittar från.")]
        public float eyeHeight = 1f;

        [Tooltip("Vilka lager som räknas som väggar (skymmer sikten).")]
        public LayerMask wallLayers;

        [Header("Gömställen")]
        [Tooltip("Hur långt bort nextboten letar efter gömställen.")]
        public float hideSearchRadius = 25f;

        [Tooltip("Gömstället måste vara minst så här långt från spelaren.")]
        public float minHideDistanceFromPlayer = 8f;

        [Header("Utseende")]
        [Tooltip("Bilden/plattan som byter färg.")]
        public Renderer look;

        [Header("Fångad")]
        [Tooltip("Bilden som visas vid jumpscare. Tom = ett enkelt pixelansikte.")]
        public Texture jumpscareImage;

        [Header("Ljud")]
        [Tooltip("Ljudet som spelas när nextboten jagar dig (dra in en ljudfil hit).")]
        public AudioClip chaseSound;

        [Tooltip("Hur högt jaktljudet är (0 = tyst, 1 = fullt).")]
        [Range(0f, 1f)] public float chaseVolume = 1f;

        [Tooltip("Hur långt bort man hör jaktljudet, i meter.")]
        public float chaseSoundDistance = 40f;

        [Tooltip("Hur många sekunder jaktljudet tar på sig att tona bort.")]
        public float chaseFadeTime = 1f;

        [Header("Ögonblixt")]
        [Tooltip("Bilden som blixtrar framför synen. Tom = samma bild som nextbotens öga.")]
        public Texture eyeFlashImage;

        [Tooltip("Ljudet som spelas vid blixten. Tomt = ett brus som görs med kod.")]
        public AudioClip eyeFlashSound;

        [Tooltip("Hur länge blixten syns, i sekunder.")]
        public float eyeFlashTime = 0.5f;

        [Tooltip("Hur högt bruset är (0 = tyst, 1 = fullt).")]
        [Range(0f, 1f)] public float eyeFlashVolume = 1f;

        [Header("Hjärtslag")]
        [Tooltip("Hjärtslaget som spelas när nextboten stirrar på dig (dra in en ljudfil hit).")]
        public AudioClip heartbeatSound;

        [Tooltip("Hur högt hjärtslaget är (0 = tyst, 1 = fullt).")]
        [Range(0f, 1f)] public float heartbeatVolume = 0.6f;

        NavMeshAgent agent;
        Transform player;
        JumpscareScreen jumpscare;
        OgonBlixt eyeFlash;
        Vector3 spawnPosition;
        Vector3 lastTarget = Vector3.positiveInfinity;
        NavMeshPath reachPath;
        AudioSource chaseAudio;
        bool chaseSoundOn;
        AudioSource heartbeatAudio;

        // ------------------------------------------------------------
        // Verktyg för hjärnan
        // ------------------------------------------------------------

        /// <summary>Var spelaren är just nu.</summary>
        public Vector3 PlayerPosition => player.position;

        /// <summary>Hur långt det är till spelaren, i meter.</summary>
        public float DistanceToPlayer => Vector3.Distance(Eye, player.position);

        /// <summary>Gå mot en plats med en viss fart (meter per sekund).</summary>
        public void GoTo(Vector3 target, float speed)
        {
            agent.speed = speed;

            // Räkna bara ut en ny väg om målet har flyttat sig en bit. Hjärnan anropar GoTo
            // varje frame, och i ett stort hus hinner vägen inte räknas klart på en frame.
            // Börjar vi om varje gång blir den aldrig klar och nextboten fastnar.
            bool targetMoved = (target - lastTarget).sqrMagnitude > 0.3f * 0.3f;
            bool noPath = !agent.hasPath && !agent.pathPending;
            if (targetMoved || noPath)
            {
                agent.SetDestination(target);
                lastTarget = target;
            }
        }

        /// <summary>Flytta nextboten direkt till en plats, utan att gå dit.</summary>
        public void TeleportTo(Vector3 position)
        {
            // Warp flyttar agenten på vägkartan (NavMesh). Ändrar man bara
            // transform.position tror agenten att den fortfarande står kvar.
            agent.Warp(position);

            // Glöm den gamla vägen, så att nästa GoTo räknar ut en ny väg härifrån
            agent.ResetPath();
            lastTarget = Vector3.positiveInfinity;
        }

        /// <summary>Stå still.</summary>
        public void Stop()
        {
            agent.ResetPath();
        }

        /// <summary>Är nextboten framme där den skulle gå?</summary>
        public bool HasArrived()
        {
            if (agent.pathPending) return false;

            // Finns det ingen väg alls dit räknas det som framme, annars väntar den för evigt
            if (agent.pathStatus == NavMeshPathStatus.PathInvalid) return true;

            return agent.remainingDistance <= agent.stoppingDistance + 0.2f;
        }

        /// <summary>Kan nextboten se spelaren? (Tillräckligt nära och ingen vägg emellan.)</summary>
        public bool CanSeePlayer()
        {
            if (DistanceToPlayer > sightDistance) return false;
            return !Physics.Linecast(Eye, player.position, wallLayers);
        }

        /// <summary>Hitta en plats som spelaren inte kan se.</summary>
        public Vector3 FindHiddenSpot()
        {
            Vector3 best = transform.position;
            float bestDistance = 0f;

            for (int i = 0; i < 40; i++)
            {
                Vector3 random = transform.position + Random.insideUnitSphere * hideSearchRadius;
                if (!NavMesh.SamplePosition(random, out NavMeshHit hit, 2f, NavMesh.AllAreas)) continue;

                Vector3 spot = hit.position;

                // Hoppa över ställen nextboten inte kan gå till (t.ex. ett rum utan dörr)
                if (!agent.CalculatePath(spot, reachPath) || reachPath.status != NavMeshPathStatus.PathComplete) continue;

                float distance = Vector3.Distance(spot, player.position);
                bool hidden = Physics.Linecast(player.position, spot + Vector3.up * eyeHeight, wallLayers);

                if (hidden && distance >= minHideDistanceFromPlayer) return spot;

                // Hittar vi inget perfekt ställe tar vi det som ligger längst bort
                if (distance > bestDistance)
                {
                    best = spot;
                    bestDistance = distance;
                }
            }

            return best;
        }

        /// <summary>Visa jumpscare-bilden över hela synfältet.</summary>
        public void ShowJumpscare()
        {
            if (jumpscare == null) jumpscare = JumpscareScreen.Create(player, jumpscareImage);
            jumpscare.Show();
        }

        /// <summary>Ta bort jumpscare-bilden.</summary>
        public void HideJumpscare()
        {
            if (jumpscare != null) jumpscare.Hide();
        }

        /// <summary>Flytta spelaren tillbaka till där hen startade banan.</summary>
        public void RespawnPlayer()
        {
            Nyckel.DropBecausePlayerDied(); // nyckeln ramlar ner där spelaren dog
            GorillaLocomotion.Player.Instance.TeleportTo(spawnPosition);
        }

        /// <summary>Bär spelaren nyckeln just nu? (true/false)</summary>
        public bool PlayerHasKey => Nyckel.PlayerHasKey;

        /// <summary>Blixtra nextbotens öga framför synen (eyeFlashTime sekunder) med ett brusljud.</summary>
        public void FlashEye()
        {
            if (eyeFlash == null) eyeFlash = OgonBlixt.Create(player, EyeFlashTexture(), eyeFlashSound);
            eyeFlash.Show(eyeFlashTime, eyeFlashVolume);
        }

        // Ingen bild vald? Då lånar vi bilden från ögat som sitter i röken.
        Texture EyeFlashTexture()
        {
            if (eyeFlashImage != null) return eyeFlashImage;
            var eye = transform.Find("Öga");
            if (eye != null && eye.TryGetComponent(out Renderer r)) return r.sharedMaterial.mainTexture;
            return null;
        }

        /// <summary>Starta jaktljudet (händer inget om det redan spelas).</summary>
        public void PlayChaseSound()
        {
            if (chaseSound == null) return;
            chaseSoundOn = true;
            chaseAudio.volume = chaseVolume;
            if (!chaseAudio.isPlaying)
            {
                chaseAudio.clip = chaseSound;
                chaseAudio.Play();
            }
        }

        /// <summary>Stoppa jaktljudet. Det tonas bort mjukt i stället för att klippas av.</summary>
        public void StopChaseSound()
        {
            chaseSoundOn = false;
        }

        /// <summary>Spela hjärtslaget. Det låter som att det kommer inifrån spelaren, inte från nextboten.</summary>
        public void PlayHeartbeat()
        {
            if (heartbeatSound == null) return;
            heartbeatAudio.volume = heartbeatVolume;
            if (!heartbeatAudio.isPlaying)
            {
                heartbeatAudio.clip = heartbeatSound;
                heartbeatAudio.Play();
            }
        }

        /// <summary>Stoppa hjärtslaget.</summary>
        public void StopHeartbeat()
        {
            heartbeatAudio.Stop();
        }

        /// <summary>Byt färg, så att man ser vilket tillstånd nextboten är i.</summary>
        public void SetColor(Color color)
        {
            if (look != null) look.material.color = color;
        }

        // ------------------------------------------------------------
        // Det som sköts automatiskt
        // ------------------------------------------------------------

        Vector3 Eye => transform.position + Vector3.up * eyeHeight;

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            agent.updateRotation = false; // vi vänder oss själva mot spelaren
            reachPath = new NavMeshPath();

            // Ljudkällan sitter i nextboten. spatialBlend = 1 betyder 3D-ljud:
            // man hör varifrån det kommer, och det blir starkare ju närmare den är.
            chaseAudio = gameObject.AddComponent<AudioSource>();
            chaseAudio.playOnAwake = false;
            chaseAudio.loop = true;
            chaseAudio.spatialBlend = 1f;
            chaseAudio.rolloffMode = AudioRolloffMode.Linear;
            chaseAudio.minDistance = 3f;
            chaseAudio.maxDistance = chaseSoundDistance;

            // Hjärtslaget är 2D-ljud (spatialBlend = 0): det låter lika högt var
            // nextboten än är, som om det kommer inifrån ditt eget huvud.
            heartbeatAudio = gameObject.AddComponent<AudioSource>();
            heartbeatAudio.playOnAwake = false;
            heartbeatAudio.loop = true;
            heartbeatAudio.spatialBlend = 0f;
        }

        void Start()
        {
            player = GorillaLocomotion.Player.Instance.headCollider.transform;
            spawnPosition = GorillaLocomotion.Player.Instance.transform.position;

            // Vägkartan (NavMesh) byggs när banan startar, så agenten slås på först nu
            agent.enabled = true;
            agent.Warp(transform.position);
        }

        void Update()
        {
            // Tona bort jaktljudet när det ska stoppas
            if (!chaseSoundOn && chaseAudio.isPlaying)
            {
                chaseAudio.volume -= chaseVolume / Mathf.Max(chaseFadeTime, 0.01f) * Time.deltaTime;
                if (chaseAudio.volume <= 0f) chaseAudio.Stop();
            }
        }

        void LateUpdate()
        {
            // Nextbots tittar alltid på spelaren
            Vector3 toPlayer = player.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(toPlayer);
        }
    }
}
