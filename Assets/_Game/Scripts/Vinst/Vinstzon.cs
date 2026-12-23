using UnityEngine;

namespace Gclone
{
    /// <summary>
    /// En osynlig låda utanför vinstdörren. Går spelaren in i den har man vunnit.
    /// Lådans Box Collider är en "trigger": man går igenom den, men Unity säger till när någon gör det.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    public class Vinstzon : MonoBehaviour
    {
        bool won;

        void OnTriggerEnter(Collider other)
        {
            if (won) return;
            if (other.GetComponentInParent<GorillaLocomotion.Player>() == null) return; // bara spelaren kan vinna

            won = true;
            VinstSkarm.Show();

            // Nextboten slutar jaga när man har vunnit
            foreach (var brain in FindObjectsOfType<NextbotBrain>())
            {
                brain.enabled = false;
                brain.GetComponent<NextbotBody>().Stop();
                brain.GetComponent<NextbotBody>().StopChaseSound(); // tyst när man har vunnit
            }
        }
    }
}
