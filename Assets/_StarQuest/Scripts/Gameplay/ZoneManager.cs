using System;
using StarQuest.Audio;
using StarQuest.Core;
using UnityEngine;

namespace StarQuest.Gameplay
{
    /// <summary>
    /// Splits the single continuous level into its three themed regions by x position.
    /// When the player crosses into a new region it switches the music and raises an event
    /// (the UI shows the region name).
    /// </summary>
    public class ZoneManager : MonoBehaviour
    {
        [Serializable]
        public class ZoneInfo
        {
            public string id;
            [Tooltip("Localization key of the region name.")]
            public string nameKey;
            public float startX;
            public MusicId music;
        }

        [SerializeField] private Transform player;
        [SerializeField] private ZoneInfo[] zones = Array.Empty<ZoneInfo>();
        [SerializeField, Min(0f)] private float hysteresis = 1f;

        public int CurrentIndex { get; private set; } = -1;
        public ZoneInfo Current => CurrentIndex >= 0 && CurrentIndex < zones.Length ? zones[CurrentIndex] : null;
        public ZoneInfo[] Zones => zones;
        public bool MusicEnabled { get; set; } = true;

        public event Action<ZoneInfo> ZoneChanged;

        public int IndexAt(float x)
        {
            int index = 0;
            for (int i = 0; i < zones.Length; i++)
            {
                if (x >= zones[i].startX) index = i;
            }
            return index;
        }

        private void Update()
        {
            if (player == null || zones.Length == 0) return;
            float x = player.position.x;
            int index = IndexAt(x);
            if (index == CurrentIndex) return;

            // Hysteresis avoids flickering when standing exactly on a boundary.
            if (CurrentIndex >= 0)
            {
                float boundary = index > CurrentIndex ? zones[index].startX : zones[CurrentIndex].startX;
                if (Mathf.Abs(x - boundary) < hysteresis) return;
            }
            SetZone(index, CurrentIndex >= 0);
        }

        /// <summary>Sets the region immediately (level start / respawn).</summary>
        public void ForceRefresh(bool announce)
        {
            if (player == null || zones.Length == 0) return;
            SetZone(IndexAt(player.position.x), announce);
        }

        private void SetZone(int index, bool announce)
        {
            CurrentIndex = index;
            var zone = zones[index];
            if (MusicEnabled) GameServices.Audio?.PlayMusic(zone.music, 1.5f);
            if (announce) ZoneChanged?.Invoke(zone);
        }
    }
}
