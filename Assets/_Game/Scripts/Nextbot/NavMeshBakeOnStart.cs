using Unity.AI.Navigation;
using UnityEngine;

namespace Gclone
{
    /// <summary>
    /// Bygger vägkartan (NavMesh) när banan startar, så att nextboten vet var den kan gå.
    /// Ligger på samma objekt som NavMeshSurface.
    /// </summary>
    [RequireComponent(typeof(NavMeshSurface))]
    public class NavMeshBakeOnStart : MonoBehaviour
    {
        void Awake()
        {
            GetComponent<NavMeshSurface>().BuildNavMesh();
        }
    }
}
