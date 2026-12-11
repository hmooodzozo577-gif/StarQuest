using System;
using UnityEngine;

namespace StarQuest.Gameplay
{
    /// <summary>
    /// Cross-fades the background sets of the three regions (meadows, caverns, gateway)
    /// as the camera travels, giving smooth visual transitions inside one continuous level.
    /// Later groups are drawn on top of earlier ones.
    /// </summary>
    public class BackgroundZoneBlender : MonoBehaviour
    {
        [Serializable]
        public class ZoneGroup
        {
            public string name;
            [Tooltip("Camera x where this group starts fading in.")]
            public float startX;
            public Transform root;
            [NonSerialized] public SpriteRenderer[] renderers;
            [NonSerialized] public float[] baseAlpha;
            [NonSerialized] public ParticleSystem[] particles;
        }

        [SerializeField] private Transform cameraTransform;
        [SerializeField] private ZoneGroup[] groups = Array.Empty<ZoneGroup>();
        [SerializeField, Min(0.1f)] private float blendWidth = 12f;

        private void Start()
        {
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
            foreach (var g in groups)
            {
                if (g.root == null) continue;
                g.renderers = g.root.GetComponentsInChildren<SpriteRenderer>(true);
                g.baseAlpha = new float[g.renderers.Length];
                for (int i = 0; i < g.renderers.Length; i++) g.baseAlpha[i] = g.renderers[i].color.a;
                g.particles = g.root.GetComponentsInChildren<ParticleSystem>(true);
            }
            Apply(true);
        }

        private void LateUpdate()
        {
            Apply(false);
        }

        /// <summary>Visibility weight (0..1) of group <paramref name="index"/> at camera x.</summary>
        public float Weight(int index, float x)
        {
            float enter = index == 0 ? 1f : Mathf.Clamp01((x - (groups[index].startX - blendWidth * 0.5f)) / blendWidth);
            float exit = 0f;
            if (index + 1 < groups.Length)
            {
                // Only fade out after the next group is fully visible on top.
                float nextFull = groups[index + 1].startX + blendWidth * 0.5f;
                exit = Mathf.Clamp01((x - nextFull) / 2f);
            }
            return enter * (1f - exit);
        }

        private void Apply(bool force)
        {
            if (cameraTransform == null) return;
            float x = cameraTransform.position.x;
            for (int gi = 0; gi < groups.Length; gi++)
            {
                var g = groups[gi];
                if (g.renderers == null) continue;
                float w = Weight(gi, x);
                bool visible = w > 0.001f;
                if (g.root.gameObject.activeSelf != visible) g.root.gameObject.SetActive(visible);
                if (!visible && !force) continue;
                for (int i = 0; i < g.renderers.Length; i++)
                {
                    var r = g.renderers[i];
                    var c = r.color;
                    c.a = g.baseAlpha[i] * w;
                    r.color = c;
                }
            }
        }
    }
}
