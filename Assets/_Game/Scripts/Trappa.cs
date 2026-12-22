using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Gclone
{
    /// <summary>
    /// Bygger en trappa av lådor längs en kurva.
    /// Trappan börjar där objektet står och går framåt (blå pilen i Scene-vyn).
    /// Ändra värdena och högerklicka sedan på komponentens rubrik → "Bygg om trappan".
    /// </summary>
    public class Trappa : MonoBehaviour
    {
        [Tooltip("Hur högt trappan går, i meter.")]
        public float height = 12.76f;

        [Tooltip("Hur långt framåt trappan går (blå pilen), i meter.")]
        public float length = 19.8f;

        [Tooltip("Hur mycket trappan svänger åt sidan, i meter. Plus = höger, minus = vänster.")]
        public float curve = 0f;

        [Tooltip("Hur mycket MITTEN av trappan buktar åt sidan, i meter. Plus = höger, minus = vänster. " +
                 "Med Curve 0 börjar och slutar trappan rakt ovanför varandra men buktar på vägen.")]
        public float bend = 0f;

        [Tooltip("Hur långt upp svängen tar slut. 1 = svänger hela vägen, 0.4 = svänger på första 40 %, sedan rakt.")]
        [Range(0.1f, 1f)]
        public float curveEnd = 1f;

        [Tooltip("Hur bred trappan är. Minst 1.2 annars kommer inte nextboten förbi.")]
        public float width = 3f;

        [Tooltip("Hur många steg trappan har. Färre steg = högre steg. " +
                 "Varje steg får vara högst 0.75 m, annars kommer inte nextboten upp.")]
        [Min(1)]
        public int steps = 43;

        /// <summary>Hur högt varje steg blir, i meter.</summary>
        public float StepHeight => height / Mathf.Max(1, steps);

        public Material material;

        // Kurvan (en "Bezierkurva"): börjar rakt fram och slutar rakt fram.
        // Curve flyttar slutet åt sidan, Bend får mitten att bukta ut.
        Vector3 Point(float t)
        {
            // Efter curveEnd går trappan rakt fram resten av vägen
            float curvedLength = length * curveEnd;
            if (t > curveEnd)
            {
                float straight = (t - curveEnd) / (1f - curveEnd);
                return new Vector3(curve, 0f, Mathf.Lerp(curvedLength, length, straight));
            }
            t /= curveEnd;

            float k = bend / 0.75f; // så att mitten hamnar exakt "bend" meter åt sidan
            Vector3 p0 = Vector3.zero;
            Vector3 p1 = new Vector3(k, 0f, curvedLength * 0.5f);
            Vector3 p2 = new Vector3(curve + k, 0f, curvedLength * 0.5f);
            Vector3 p3 = new Vector3(curve, 0f, curvedLength);
            float u = 1f - t;
            return u * u * u * p0 + 3f * u * u * t * p1 + 3f * u * t * t * p2 + t * t * t * p3;
        }

        [ContextMenu("Bygg om trappan")]
        public void Build()
        {
#if UNITY_EDITOR
            // Ta bort de gamla stegen
            for (int i = transform.childCount - 1; i >= 0; i--)
                Undo.DestroyObjectImmediate(transform.GetChild(i).gameObject);

            // Trappan måste ha skala 1 i världen, annars blir stegen sneda
            // (t.ex. om den ligger i ett förstorat objekt som Hus)
            Undo.RecordObject(transform, "Bygg trappa");
            Vector3 parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(1f / parentScale.x, 1f / parentScale.y, 1f / parentScale.z);

            // Mät hur lång kurvan är
            const int samples = 200;
            var points = new Vector3[samples + 1];
            var distance = new float[samples + 1];
            for (int i = 0; i <= samples; i++)
            {
                points[i] = Point(i / (float)samples);
                if (i > 0) distance[i] = distance[i - 1] + Vector3.Distance(points[i - 1], points[i]);
            }

            int count = Mathf.Max(1, steps);
            float rise = height / count;              // höjd per steg
            float tread = distance[samples] / count;  // djup per steg

            int k = 0;
            for (int i = 0; i < count; i++)
            {
                // Hitta var på kurvan steget ska stå
                float s = (i + 0.5f) * tread;
                while (k < samples - 1 && distance[k + 1] < s) k++;
                float f = Mathf.InverseLerp(distance[k], distance[k + 1], s);
                Vector3 pos = Vector3.Lerp(points[k], points[k + 1], f);
                Vector3 direction = points[k + 1] - points[k];
                float top = (i + 1) * rise;

                // Varje steg är en låda från golvet upp till stegets ovansida
                var step = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Undo.RegisterCreatedObjectUndo(step, "Bygg trappa");
                step.name = "Steg " + (i + 1);
                step.layer = gameObject.layer;
                step.transform.SetParent(transform, false);
                step.transform.localPosition = pos + Vector3.up * (top / 2f);
                step.transform.localRotation = Quaternion.LookRotation(direction);
                step.transform.localScale = new Vector3(width, top, tread * 1.6f); // lite överlapp så det inte blir glipor i svängen
                if (material != null) step.GetComponent<Renderer>().sharedMaterial = material;
            }
#endif
        }
    }
}
