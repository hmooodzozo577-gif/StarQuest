using UnityEngine;

namespace StarQuest.Gameplay
{
    /// <summary>Constant rotation (portal vortex, spike balls, glows).</summary>
    public class Spinner : MonoBehaviour
    {
        [SerializeField] private float degreesPerSecond = 90f;
        [SerializeField] private bool useUnscaledTime;

        private void Update()
        {
            float dt = useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;
            transform.Rotate(0f, 0f, degreesPerSecond * dt, Space.Self);
        }
    }
}
