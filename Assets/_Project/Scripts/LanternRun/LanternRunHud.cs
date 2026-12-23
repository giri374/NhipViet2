using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NhipViet.LanternRun
{
    [DisallowMultipleComponent]
    public sealed class LanternRunHud : MonoBehaviour
    {
        [UnityEngine.Serialization.FormerlySerializedAs("drumCount")]
        [SerializeField] private TMP_Text score;
        [SerializeField] private TMP_Text distance;
        [SerializeField] private TMP_Text steerSignalLabel;
        [SerializeField] private Image steerSignalDot;
        [SerializeField] private TMP_Text clapSignalLabel;
        [SerializeField] private Image clapSignalDot;
        [SerializeField] private Color activeSignalColor = new Color32(88, 155, 100, 255);
        [SerializeField] private Color inactiveSignalColor = new Color32(170, 79, 41, 255);
        [UnityEngine.Serialization.FormerlySerializedAs("chargeFill")]
        [SerializeField] private Image fuelFill;
        [SerializeField] private GameObject overlay;
        [SerializeField] private TMP_Text overlayTitle;
        [SerializeField] private TMP_Text overlayDetail;
        [SerializeField] private TMP_Text actionLabel;
        [SerializeField] private Button pauseButton;

        public void SetRun(int points, int meters, float fuel)
        {
            score.SetText("{0:0}", points);
            distance.SetText("{0:0} m", meters);
            fuelFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(fuel), 1f);
            fuelFill.enabled = fuel > 0f;
        }

        public void SetSignals(bool steerActive, bool clapActive)
        {
            steerSignalLabel.text = steerActive ? "ON" : "OFF";
            steerSignalDot.color = steerActive ? activeSignalColor : inactiveSignalColor;
            clapSignalLabel.text = clapActive ? "ON" : "OFF";
            clapSignalDot.color = clapActive ? activeSignalColor : inactiveSignalColor;
        }

        public void ShowRun()
        {
            SetOverlayVisible(false);
        }

        public void ShowIntro()
        {
            SetOverlayVisible(true);
        }

        public void ShowOverlay(string title, string detail, string action)
        {
            overlayTitle.text = title;
            overlayDetail.text = detail;
            actionLabel.text = action;
            SetOverlayVisible(true);
        }

        private void SetOverlayVisible(bool visible)
        {
            overlay.SetActive(visible);
            pauseButton.interactable = !visible;
        }
    }
}
