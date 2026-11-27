using UnityEngine;

public sealed class DrumStrikeVfx : MonoBehaviour
{
    [SerializeField] private DrumStrikeDetector detector;
    [SerializeField] private ParticleSystem[] layers = System.Array.Empty<ParticleSystem>();

    private void OnEnable()
    {
        if (detector != null)
            detector.StrikeDetected += OnStrike;
    }

    private void OnDisable()
    {
        if (detector != null)
            detector.StrikeDetected -= OnStrike;
    }

    private void OnStrike(DrumStrikeDetector.Hand hand, long timestamp)
    {
        foreach (ParticleSystem layer in layers)
        {
            if (layer == null)
                continue;

            layer.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            layer.Play(false);
        }
    }
}

