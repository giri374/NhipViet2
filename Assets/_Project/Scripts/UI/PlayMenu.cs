using UnityEngine;
using UnityEngine.SceneManagement;

namespace NhipViet.UI
{
    public sealed class PlayMenu : MonoBehaviour
    {
        [SerializeField] private GameObject levelSelectionPopup;
        [SerializeField] private CameraCheckPopup cameraCheckPopup;

        private string selectedScene;

        public void ShowLevels()
        {
            selectedScene = null;
            cameraCheckPopup.gameObject.SetActive(false);
            levelSelectionPopup.SetActive(true);
        }

        public void CloseLevels()
        {
            levelSelectionPopup.SetActive(false);
        }

        public void SelectLevel(string scenePath)
        {
            if (!levelSelectionPopup.activeInHierarchy)
                return;

            selectedScene = scenePath;
            levelSelectionPopup.SetActive(false);
            cameraCheckPopup.gameObject.SetActive(true);
        }

        public void ContinueToLevel()
        {
            if (string.IsNullOrEmpty(selectedScene) || !cameraCheckPopup.isActiveAndEnabled)
                return;

            if (!Application.CanStreamedLevelBeLoaded(selectedScene))
            {
                cameraCheckPopup.ShowSceneUnavailable();
                Debug.LogError($"Scene is missing from the build scene list: {selectedScene}", this);
                return;
            }

            string scenePath = selectedScene;
            selectedScene = null;
            cameraCheckPopup.gameObject.SetActive(false);
            SceneManager.LoadSceneAsync(scenePath);
        }
    }
}
