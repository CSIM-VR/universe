using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;

namespace Stardust
{
    // flow: 0 Builder (bare islands) -> 1 Destroyer -> 2 Builder -> 3 Reveal
    public class GameFlowManager : MonoBehaviour
    {
        public const int RevealStep = 3;

        public PerspectiveSwitcher switcher;
        [FormerlySerializedAs("normalAsteroids")]
        public int asteroidsToOpen = 3;
        public int islandsToBuild = 3;

        [Header("Events per step")]
        public UnityEvent[] onStepStarted = new UnityEvent[RevealStep + 1];   // index = step number
        public UnityEvent onReveal;

        public int Step { get; private set; } = 1;
        public bool GoalDone { get; private set; }

        int _opened, _alive;

        public int AsteroidsOpened => _opened;
        public int IslandsAlive => _alive;
        public bool Revealed => Step >= RevealStep;

        void Start()
        {
            if (switcher && switcher.startRole == Role.Builder) { StartStep(0); GoalDone = true; }
            else StartStep(1);
        }

        public void RequestSwitch()
        {
            if (!GoalDone || Step >= 2) { Debug.Log($"[Flow] Switch refused: step {Step}, goal done = {GoalDone}"); return; }
            if (switcher == null || switcher.IsSwitching) { Debug.Log("[Flow] Switch refused: already switching"); return; }
            switcher.Switch();
            StartStep(Step + 1);
        }

        void StartStep(int step)
        {
            Step = step;
            GoalDone = false;
            if (onStepStarted != null && step < onStepStarted.Length) onStepStarted[step]?.Invoke();
            if (step == RevealStep)
            {
                if (switcher) switcher.ShowBothWorlds();
                onReveal?.Invoke();
            }
            Debug.Log($"[Flow] Step {step} started");
        }

        public void AsteroidOpened()
        {
            _opened++;
            if (Step == 1 && _opened >= asteroidsToOpen) GoalDone = true;
        }

        public void IslandLost() => _alive = Mathf.Max(0, _alive - 1);

        public void IslandAlive()
        {
            _alive++;
            if (Step == 2 && _alive >= islandsToBuild) { GoalDone = true; StartStep(RevealStep); }
        }
    }
}
