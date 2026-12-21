using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace Gclone
{
    /// <summary>
    /// Ser till att headsetet mäter höjd från golvet, så att huvudet hamnar i rätt höjd i spelet.
    /// Försöker varje frame tills XR har startat.
    /// </summary>
    public class TrackingOriginFloor : MonoBehaviour
    {
        static readonly List<XRInputSubsystem> Subsystems = new List<XRInputSubsystem>();
        bool done;

        void Update()
        {
            if (done) return;

            SubsystemManager.GetSubsystems(Subsystems);
            foreach (var subsystem in Subsystems)
            {
                if (subsystem.running && subsystem.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor))
                {
                    done = true;
                    Debug.Log("[gclone] Tracking från golvet aktiverad.");
                }
            }
        }
    }
}
