using UnityEngine;

namespace Gclone
{
    /// <summary>
    /// Vänder en bild så att den alltid tittar rakt på spelarens huvud, uppifrån, nerifrån och från sidan.
    /// Används för nextbotens öga.
    /// </summary>
    public class TittaPaSpelaren : MonoBehaviour
    {
        void LateUpdate()
        {
            var player = GorillaLocomotion.Player.Instance;
            if (player == null) return;

            // En Quad syns framifrån när dess blå pil (framåt) pekar BORT från den som tittar
            Vector3 away = transform.position - player.headCollider.transform.position;
            if (away.sqrMagnitude > 0.0001f)
                transform.rotation = Quaternion.LookRotation(away);
        }
    }
}
