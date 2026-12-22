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
        [SerializeField] private TMP_Text tracking;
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
            fuelFill.fillAmount = fuel;
            fuelFill.color = Color.Lerp(new Color32(231, 118, 68, 255), new Color32(255, 214, 116, 255), fuel);
        }

        public void SetTracking(bool tracked)
        {
            tracking.text = tracked ? "Đã nhận diện tư thế" : "Đứng trước webcam, để thấy vai và hông";
        }

        public void ShowRun()
        {
            overlay.SetActive(false);
            pauseButton.interactable = true;
        }

        public void ShowOverlay(string title, string detail, string action)
        {
            overlayTitle.text = title;
            overlayDetail.text = detail;
            actionLabel.text = action;
            overlay.SetActive(true);
            pauseButton.interactable = false;
        }
    }
}
