using UnityEngine;

namespace StarQuest.Gameplay
{
    /// <summary>Spawns floating score popups when points are awarded.</summary>
    public class ScorePopupSpawner : MonoBehaviour
    {
        [SerializeField] private ScoreManager scoreManager;
        [Tooltip("Prefab with a ScorePopup component.")]
        [SerializeField] private GameObject popupPrefab;
        [SerializeField] private Color ordinaryColor = new Color(1f, 0.92f, 0.45f);
        [SerializeField] private Color bonusColor = new Color(1f, 0.62f, 0.15f);

        private void OnEnable()
        {
            if (scoreManager != null) scoreManager.PointsAwarded += Spawn;
        }

        private void OnDisable()
        {
            if (scoreManager != null) scoreManager.PointsAwarded -= Spawn;
        }

        private void Spawn(int points, Vector3 position)
        {
            if (popupPrefab == null) return;
            var go = Instantiate(popupPrefab, position + Vector3.up * 0.6f, Quaternion.identity);
            var popup = go.GetComponent<ScorePopup>();
            if (popup != null) popup.Setup(points, points > 1 ? bonusColor : ordinaryColor);
        }
    }
}
