using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Gclone
{
    /// <summary>
    /// Omstartsknapp: tryck X på vänster kontroll (eller R på tangentbordet)
    /// för att starta om banan från början, utan att gå till datorn.
    ///
    /// Den här komponenten lägger till sig själv automatiskt när spelet startar,
    /// så den behöver inte finnas i någon bana.
    /// </summary>
    public class RestartButton : MonoBehaviour
    {
        InputAction restart;

        // Körs automatiskt en gång när spelet startar (Play)
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var go = new GameObject("Omstartsknapp");
            DontDestroyOnLoad(go); // finns kvar när banan laddas om
            go.AddComponent<RestartButton>();
        }

        void OnEnable()
        {
            restart = new InputAction("Starta om", InputActionType.Button);
            restart.AddBinding("<XRController>{LeftHand}/primaryButton"); // X-knappen
            restart.AddBinding("<Keyboard>/r");
            restart.performed += OnRestart;
            restart.Enable();
        }

        void OnDisable()
        {
            restart.performed -= OnRestart;
            restart.Dispose();
        }

        void OnRestart(InputAction.CallbackContext context)
        {
            Scene current = SceneManager.GetActiveScene();
            Debug.Log($"[gclone] Startar om {current.name}");
            SceneManager.LoadScene(current.buildIndex);
        }
    }
}
