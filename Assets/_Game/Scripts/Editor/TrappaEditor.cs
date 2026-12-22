using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Gclone.EditorTools
{
    /// <summary>
    /// Lägger till en knapp "Bygg om trappan" under komponenten Trappa i Inspector.
    /// </summary>
    [CustomEditor(typeof(Gclone.Trappa))]
    public class TrappaEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector(); // de vanliga fälten (Height, Length, Curve ...)

            // Visa hur höga stegen blir, och varna om nextboten inte kommer upp
            var trappa = (Gclone.Trappa)target;
            EditorGUILayout.LabelField("Varje steg blir", trappa.StepHeight.ToString("0.00") + " m högt");
            if (trappa.StepHeight > 0.75f)
                EditorGUILayout.HelpBox("Stegen är högre än 0.75 m. Nextboten kommer inte upp! " +
                                        "Öka Steps till minst " + Mathf.CeilToInt(trappa.height / 0.75f) + ".", MessageType.Warning);

            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(EditorApplication.isPlaying))
            {
                if (GUILayout.Button("Bygg om trappan", GUILayout.Height(32)))
                {
                    foreach (var t in targets)
                    {
                        var stairs = (Gclone.Trappa)t;
                        stairs.Build();
                        EditorSceneManager.MarkSceneDirty(stairs.gameObject.scene);
                    }
                }
            }
            if (EditorApplication.isPlaying)
                EditorGUILayout.HelpBox("Stoppa Play för att bygga om trappan.", MessageType.Info);
        }
    }
}
