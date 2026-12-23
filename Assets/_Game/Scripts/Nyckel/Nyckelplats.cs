using UnityEngine;

namespace Gclone
{
    /// <summary>
    /// Ett ställe där nyckeln kan dyka upp. Lägg ut flera i banan,
    /// så väljer nyckeln en av dem på måfå varje gång banan startar.
    /// Syns som en gul kula i Scene-vyn (men inte i spelet).
    /// </summary>
    public class Nyckelplats : MonoBehaviour
    {
        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.1f);
            Gizmos.DrawSphere(transform.position, 0.15f);
            Gizmos.DrawWireSphere(transform.position, 0.4f);
        }
    }
}
