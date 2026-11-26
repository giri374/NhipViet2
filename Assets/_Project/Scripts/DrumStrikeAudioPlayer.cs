using UnityEngine;

public sealed class DrumStrikeAudioPlayer : MonoBehaviour
{
    [SerializeField] private DrumStrikeDetector detector;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip strikeClip;

    private void OnEnable()
    {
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
        if (audioSource != null && strikeClip != null)
            audioSource.PlayOneShot(strikeClip);
    }
}
