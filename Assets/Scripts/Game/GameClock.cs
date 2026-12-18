using UnityEngine;

namespace Simulation.Map
{
    /// <summary>Drives the hour-by-hour world clock from real time and feeds the season to the shaders.</summary>
    public sealed class GameClock : MonoBehaviour
    {
        public static GameClock Instance { get; private set; }
        public WorldClock Clock { get; private set; }

        /// <summary>Start of history: Year 1 BE, first day of spring (Month 4, day 1), 06:00.</summary>
        public long StartHour = (31 + 28 + 31) * 24 + 6;

        void Awake()
        {
            Instance = this;
            Clock = new WorldClock(StartHour);
            Clock.SetSpeed(0);
        }

        void Update()
        {
            if (!MapHUD.Typing)
            {
                if (Input.GetKeyDown(KeyCode.Space)) Clock.TogglePause();
                for (int s = 1; s <= 5; s++)
                    if (Input.GetKeyDown(KeyCode.Alpha0 + s) || Input.GetKeyDown(KeyCode.Keypad0 + s)) Clock.SetSpeed(s);
            }
            Clock.Advance(Time.unscaledDeltaTime);
            Shader.SetGlobalFloat("_DayOfYear", Clock.DayOfYearSmooth);
        }
    }
}
