using UnityEngine;

namespace Gclone
{
    /// <summary>
    /// Nextbotens tillstånd. Nextboten är alltid i exakt ett av dem.
    /// </summary>
    public enum NextbotState
    {
        GomDig,  // springer till ett ställe där spelaren inte ser den
        Stalk,   // smyger långsamt mot spelaren
        Chase,   // jagar spelaren snabbt
        Fangad,
        Stare,
    }

    /// <summary>
    /// HJÄRNAN – tillståndsmaskinen som bestämmer vad nextboten gör.
    /// Den här filen är din!
    ///
    /// Hjärnan använder verktyg från kroppen (body):
    ///   body.GoTo(plats, fart)    gå mot en plats
    ///   body.Stop()               stå still
    ///   body.HasArrived()         är den framme? (true/false)
    ///   body.CanSeePlayer()       ser den spelaren? (true/false)
    ///   body.PlayerPosition       var spelaren är
    ///   body.FindHiddenSpot()     hitta en plats spelaren inte ser
    ///   body.SetColor(färg)       byt färg, t.ex. Color.red
    ///   body.DistanceToPlayer     hur långt det är till spelaren, i meter
    ///   body.ShowJumpscare()      visa jumpscare-bilden
    ///   body.HideJumpscare()      ta bort jumpscare-bilden
    ///   body.RespawnPlayer()      flytta spelaren tillbaka till start
    ///   body.PlayerHasKey         bär spelaren nyckeln? (true/false)
    /// </summary>
    [RequireComponent(typeof(NextbotBody))]
    public class NextbotBrain : MonoBehaviour
    {
        [Header("Farter (meter per sekund)")]
        public float hideSpeed = 7f;
        public float stalkSpeed = 1.2f;
        public float chaseSpeed = 5.1f;
        public float catchDistance = 1.2f;

        [Header("Chase")]
        [Tooltip("Chansen att den jagar när den ser dig. 0.5 = 50 %.")]
        [Range(0f, 1f)]
        public float chaseChance = 0.5f;
        public float minChaseTime = 25f;
        public float maxChaseTime = 35f;
        public float keychaseChance = 0.7f;
        public float keyExtraChaseTime = 5f;
        public float minFlashTime = 7f;
        public float maxFlashTime = 10f;
        public float stareChanse = 0.4f;
        public float minDistance = 15f;
        public float minStareTime = 3f;
        public float maxStareTime = 5f;
        public float teleportChanse = 0.5f;
        public float chaseteleportChance = 0.3f;

        [Header("Just nu (bara för att titta på)")]
        public NextbotState state;

        NextbotBody body;
        Vector3 hideSpot;
        float chaseTimer;
        float scareTimer;
        float flashTimer;
        float stareTimer;

        void Start()
        {
            body = GetComponent<NextbotBody>();
            StartGomDig();
        }

        // Update körs varje frame (ungefär 72–90 gånger per sekund i VR).
        // Den kollar vilket tillstånd vi är i och kör rätt kod.
        void Update()
        {
            switch (state)
            {
                case NextbotState.GomDig:
                    UpdateGomDig();
                    break;
                case NextbotState.Stalk:
                    UpdateStalk();
                    break;
                case NextbotState.Chase:
                    UpdateChase();
                    break;
                case NextbotState.Fangad:
                    UpdateFangad();
                    break;
                case NextbotState.Stare:
                    UpdateStare();
                    break;
            }
        }

        // =====================================================================
        // GÖM DIG  (exempel – så här kan ett tillstånd se ut)
        // =====================================================================

        // Start...() körs EN gång, när vi byter till tillståndet
        void StartGomDig()
        {
            state = NextbotState.GomDig;
            hideSpot = body.FindHiddenSpot();
            body.SetColor(Color.blue);
            body.StopChaseSound();
        }

        // Update...() körs VARJE frame medan vi är i tillståndet
        void UpdateGomDig()
        {
            body.GoTo(hideSpot, hideSpeed);

            if (body.HasArrived())
            {
                if (Random.value <= teleportChanse && !body.CanSeePlayer())
                {
                    body.TeleportTo(body.FindHiddenSpot());
                }
                StartStalk();
            }
        }

        // =====================================================================
        // STALK  (din tur!)
        // =====================================================================

        void StartStalk()
        {
            state = NextbotState.Stalk;
            body.SetColor(Color.green);
        }
        void UpdateStalk()
        {
            body.GoTo(body.PlayerPosition, stalkSpeed);            
            if (body.CanSeePlayer()) 
            {
                if(body.DistanceToPlayer >= minDistance && Random.value < stareChanse)
                {
                    StartStare();
                }
                else
                {
                    RandomChaseOrGomma();
                }
            }
        }

        // =====================================================================
        // CHASE  (din tur!)
        // =====================================================================

        void StartChase()
        {
            state = NextbotState.Chase;
            body.SetColor(Color.red);
            body.PlayChaseSound();
            body.FlashEye();
            flashTimer = Random.Range(minFlashTime, maxFlashTime);
            
            if(body.PlayerHasKey)
            {
                chaseTimer = Random.Range(minChaseTime, maxChaseTime)+keyExtraChaseTime;
            }
            else
            {
                chaseTimer = Random.Range(minChaseTime, maxChaseTime);
            }
        }

        void UpdateChase()
        {
            body.GoTo(body.PlayerPosition, chaseSpeed);
            chaseTimer -= Time.deltaTime;
            flashTimer -= Time.deltaTime;
            if (chaseTimer <= 0)
            {
                StartGomDig();
            }
            if (body.DistanceToPlayer<=catchDistance)
            {
                StartFangad();
            }
            if(flashTimer<=0)
            {
                body.FlashEye();
                flashTimer = Random.Range(minFlashTime, maxFlashTime);
                if(Random.value<=chaseteleportChance && body.PlayerIsMoving && body.FindHiddenSpotAhead())
                {
                    body.TeleportTo(body.SpotAhead);
                }
            }
        }

        void StartFangad()
        {
            state = NextbotState.Fangad;
            body.Stop();
            scareTimer = 1;
            body.ShowJumpscare();
            body.StopChaseSound();
        }

        void UpdateFangad()
        {
            scareTimer -= Time.deltaTime;
            if (scareTimer <=0)
            {
                body.HideJumpscare();
                body.RespawnPlayer();
                StartGomDig();
            }

        }

        void RandomChaseOrGomma()
        {
            if (body.PlayerHasKey)
            {
                if (Random.value < keychaseChance)
                {
                    StartChase();

                }


                else
                    StartGomDig();
            }


            else
            {
                if (Random.value < chaseChance)
                {
                    StartChase();

                }


                else
                    StartGomDig();
            }
        }

        
        void StartStare()
        {
            state = NextbotState.Stare;
            body.Stop();
            stareTimer = Random.Range(minStareTime, maxStareTime);
            body.PlayHeartbeat();
        }

        void UpdateStare()
        {
            stareTimer -= Time.deltaTime;
            if (stareTimer <= 0 || body.DistanceToPlayer < minDistance)
            {
                RandomChaseOrGomma();
                body.StopHeartbeat();
            }
        }
    }
}
