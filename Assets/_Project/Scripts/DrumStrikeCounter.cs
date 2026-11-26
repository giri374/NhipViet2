using TMPro;
using UnityEngine;

public sealed class DrumStrikeCounter : MonoBehaviour
{
    [SerializeField] private DrumStrikeDetector detector;
    [SerializeField] private TMP_Text counterText;

    private int count;

    private void OnEnable()
    {
        count = 0;
        RefreshText();
        if (detector != null)
            detector.StrikeDetected += OnStrikeDetected;
    }

    private void OnDisable()
    {
        if (detector != null)
            detector.StrikeDetected -= OnStrikeDetected;
    }

    private void OnStrikeDetected(DrumStrikeDetector.Hand hand, long timestamp)
    {
        count++;
        RefreshText();
    }

    private void RefreshText()
    {
        if (counterText != null)
            counterText.text = $"Nhịp trống: {count}";
    }
}
