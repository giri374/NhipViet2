using UnityEngine;

namespace NhipViet.Gameplay
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FlappyLanternGame))]
    public sealed class ClapFlapInput : MonoBehaviour
    {
        [SerializeField] private ClapGestureDetector detector;
        [SerializeField] private LanternGlow lanternGlow;

        private FlappyLanternGame game;

        private void OnEnable()
        {
            game = GetComponent<FlappyLanternGame>();
            if (detector != null)
                detector.Clapped += OnClapped;
        }

        private void OnDisable()
        {
            if (detector != null)
                detector.Clapped -= OnClapped;
        }

        private void OnClapped()
        {
            if (lanternGlow != null)
                lanternGlow.Recharge();

            game.Flap();
        }
    }
}
