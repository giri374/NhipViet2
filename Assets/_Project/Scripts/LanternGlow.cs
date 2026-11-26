using UnityEngine;

namespace NhipViet.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class LanternGlow : MonoBehaviour
    {
        private static readonly int BrightnessId = Shader.PropertyToID("_Brightness");

        [SerializeField, Min(0.01f)] private float fadeDuration = 2.5f;

        private MeshRenderer glowRenderer;
        private MaterialPropertyBlock properties;
        private float timeSinceRecharge;

        private void Awake()
        {
            glowRenderer = GetComponent<MeshRenderer>();
            properties = new MaterialPropertyBlock();
        }

        private void OnEnable() => Recharge();

        public void Recharge()
        {
            if (!isActiveAndEnabled)
                return;

            timeSinceRecharge = 0f;
            glowRenderer.enabled = true;
            SetBrightness(1f);
        }

        private void Update()
        {
            if (!glowRenderer.enabled)
                return;

            timeSinceRecharge += Time.deltaTime;
            float remaining = 1f - Mathf.Clamp01(timeSinceRecharge / fadeDuration);
            SetBrightness(remaining * remaining);
            if (remaining <= 0f)
                glowRenderer.enabled = false;
        }

        private void OnDisable()
        {
            if (glowRenderer != null)
                glowRenderer.enabled = false;
        }

        private void SetBrightness(float brightness)
        {
            properties.SetFloat(BrightnessId, brightness);
            glowRenderer.SetPropertyBlock(properties);
        }
    }
}
