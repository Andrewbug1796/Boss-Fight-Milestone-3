using UnityEngine;

namespace AO.SunkenBell
{
    /// <summary>
    /// Recording / grading helper. Shows the Warden's current phase and state-machine state on screen,
    /// and optional shortcut keys: F1 = drop to phase 2, F2 = drop to phase 3, F3 = kill the boss.
    /// Debug keys are OFF by default so players in the boss rush can't skip the fight;
    /// tick "Enable Debug Keys" in the Inspector while testing.
    /// </summary>
    [RequireComponent(typeof(WardenBoss))]
    public class WardenDebugHUD : MonoBehaviour
    {
        public bool showStateLabel = true;
        [Tooltip("Testing only. Leave off for the final boss rush.")]
        public bool enableDebugKeys = false;

        WardenBoss boss;
        GUIStyle style;

        void Awake() => boss = GetComponent<WardenBoss>();

        void Update()
        {
            if (!enableDebugKeys || boss.Health.IsDead) return;
            if (Input.GetKeyDown(KeyCode.F1)) boss.Health.DebugDamageTo(boss.phase2At - 0.02f);
            if (Input.GetKeyDown(KeyCode.F2)) boss.Health.DebugDamageTo(boss.phase3At - 0.02f);
            if (Input.GetKeyDown(KeyCode.F3)) boss.Health.DebugDamageTo(0f);
        }

        void OnGUI()
        {
            if (!showStateLabel) return;
            if (style == null)
                style = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.LowerCenter };

            string text = $"Phase {boss.Phase + 1}: {boss.Settings.label}     State: {boss.StateName}";
            var rect = new Rect(0, Screen.height - 46, Screen.width, 30);

            var old = GUI.color;
            GUI.color = new Color(0, 0, 0, 0.8f);
            GUI.Label(new Rect(rect.x + 2, rect.y + 2, rect.width, rect.height), text, style);
            GUI.color = Color.white;
            GUI.Label(rect, text, style);
            GUI.color = old;
        }
    }
}
