using UnityEngine;
using UnityEngine.UI;

namespace AdressablesTestTask
{
    public class GameHudView : MonoBehaviour
    {
        private const string STATUS_LOADING = "Loading image...";
        private const string STATUS_READY = "Tap the object!";
        private const string STATUS_ERROR = "Missed! Try again.";
        private const string STATUS_STARTUP_FAILED = "Startup failed.";

        [SerializeField] private Text _statusText;
        [SerializeField] private Text _scoreText;

        public void ShowLoading()
        {
            SetStatus(STATUS_LOADING);
        }

        public void ShowReady()
        {
            SetStatus(STATUS_READY);
        }

        public void ShowError()
        {
            SetStatus(STATUS_ERROR);
        }

        public void ShowStartupFailed()
        {
            SetStatus(STATUS_STARTUP_FAILED);
        }

        public void SetScore(int score)
        {
            if (_scoreText != null)
            {
                _scoreText.text = $"Score: {score}";
            }
        }

        private void SetStatus(string status)
        {
            if (_statusText != null)
            {
                _statusText.text = status;
            }
        }
    }
}
