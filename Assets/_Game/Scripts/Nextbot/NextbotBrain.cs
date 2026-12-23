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
        public float chaseSpeed = 5f;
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


        [Header("Just nu (bara för att titta på)")]
        public NextbotState state;

        NextbotBody body;
        Vector3 hideSpot;
        float chaseTimer;
        float scareTimer;
        float flashTimer;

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
    }
}
