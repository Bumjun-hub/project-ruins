using ProjectRuins.Core;
using ProjectRuins.Simulation;
using UnityEngine;

namespace ProjectRuins.Environment
{
    /// <summary>Diagnostic geometry only. Each column measures an equal part of the time range.</summary>
    public sealed class TimelineProbe : MonoBehaviour
    {
        [SerializeField] private SimulationDriver driver;
        [SerializeField] private Transform cursor;
        [SerializeField] private Transform[] columns;

        public const float StartX = -5f;
        public const float EndX = 5f;
        public const float BaseHeight = 0.55f;
        public const float Rise = 2.1f;

        private void OnEnable()
        {
            if (!driver || !cursor || columns == null || columns.Length == 0 ||
                System.Array.Exists(columns, column => !column))
            {
                Debug.LogError("Time Lab needs a driver, a cursor and all columns assigned.", this);
                enabled = false;
                return;
            }

            driver.Clock.TimeChanged += DisplayYear;
            DisplayYear(driver.Clock.Year);
        }

        private void OnDisable()
        {
            if (driver)
                driver.Clock.TimeChanged -= DisplayYear;
        }

        private void DisplayYear(double year)
        {
            float fraction = (float)(year / SimulationClock.MaxYear);
            Vector3 position = cursor.localPosition;
            position.x = Mathf.Lerp(StartX, EndX, fraction);
            cursor.localPosition = position;

            for (int i = 0; i < columns.Length; i++)
            {
                float progress = Mathf.Clamp01(fraction * columns.Length - i);
                Vector3 scale = columns[i].localScale;
                scale.y = BaseHeight + Rise * progress;
                columns[i].localScale = scale;
                position = columns[i].localPosition;
                position.y = scale.y * 0.5f;
                columns[i].localPosition = position;
            }
        }
    }
}
