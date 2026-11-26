using System.Collections;
using UnityEngine;

namespace NhipViet.UI
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UnityEngine.UI.Text))]
    public sealed class ClapStatusMessage : MonoBehaviour
    {
        private const float DetectedDuration = 1f;

        [SerializeField] private ClapGestureDetector detector;

        private UnityEngine.UI.Text message;
        private Coroutine resetStatus;
        private int clapCount;

        private void OnEnable()
        {
            message = GetComponent<UnityEngine.UI.Text>();
            ShowWaitingStatus();
            if (detector != null)
                detector.Clapped += OnClapped;
        }

        private void OnDisable()
        {
            if (detector != null)
                detector.Clapped -= OnClapped;

            StopStatusReset();
            if (message != null)
                ShowWaitingStatus();
        }

        private void OnClapped()
        {
            clapCount++;
            message.text = $"Đã nhận diện vỗ tay · {clapCount} lần";
            StopStatusReset();
            resetStatus = StartCoroutine(WaitToResetStatus());
        }

        private IEnumerator WaitToResetStatus()
        {
            yield return new WaitForSecondsRealtime(DetectedDuration);
            resetStatus = null;
            ShowWaitingStatus();
        }

        private void StopStatusReset()
        {
            if (resetStatus == null)
                return;

            StopCoroutine(resetStatus);
            resetStatus = null;
        }

        private void ShowWaitingStatus()
        {
            message.text = $"Vỗ tay để thắp đèn · {clapCount} lần";
        }
    }
}
