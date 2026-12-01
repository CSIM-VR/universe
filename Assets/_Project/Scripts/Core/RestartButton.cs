using UnityEngine;
using UnityEngine.SceneManagement;

namespace Stardust
{
    // hold MENU / Backspace to restart
    public class RestartButton : MonoBehaviour
    {
        public float holdTime = 2f;

        float _held;
        bool _fired;
        static bool _created;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (_created) return;
            _created = true;
            var go = new GameObject("[RestartButton]");
            DontDestroyOnLoad(go);
            go.AddComponent<RestartButton>();
            SceneManager.sceneLoaded += (_, mode) => { if (mode == LoadSceneMode.Single) AddRuntimeHelpers(); };
        }

        static void AddRuntimeHelpers()
        {
            ControllerAnchorFallback.AddToScene();
            RoleEcho.AddToScene();
            Critters.AddToIslands();
            GlowDeer.AddToScene();
            FragmentKeeper.AddToScene();
        }

        void Update()
        {
            bool held = XRHandInput.MenuHeld() || DesktopKey();
            if (!held) { _held = 0f; _fired = false; return; }
            if (_fired) return;
            if (_held == 0f) XRHandInput.Haptic(Hand.Left, 0.25f, 0.08f);
            _held += Time.unscaledDeltaTime;
            if (_held < holdTime) return;
            _fired = true;
            XRHandInput.Haptic(Hand.Left, 0.8f, 0.25f);
            Debug.Log("[Restart] Menu button held - restarting from step 1");
            var scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(scene.buildIndex);
#endif
        }

        static bool DesktopKey()
        {
            if (!XRHandInput.SimulationActive) return false;
            var kb = UnityEngine.InputSystem.Keyboard.current;
            return kb != null && kb.backspaceKey.isPressed;
        }
    }
}
