using Baghchal.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Baghchal.Unity
{
    /// <summary>
    /// Shows a result panel when the game ends, and offers a restart. The
    /// player is the goats, so a tiger win is a defeat and a goat win is a
    /// victory. Reads GameResult from the engine rather than tracking the
    /// outcome itself.
    /// </summary>
    public sealed class GameOverScreen : MonoBehaviour
    {
        [SerializeField] private GameController _game;
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _headline;
        [SerializeField] private TMP_Text _detail;
        [SerializeField] private XRSimpleInteractable _restartButton;

        [Header("Colours")]
        [SerializeField] private Renderer _panelBackground;
        [SerializeField] private Color _winColor = new(0.09f, 0.42f, 0.24f);
        [SerializeField] private Color _loseColor = new(0.48f, 0.11f, 0.11f);

        private void Awake()
        {
            if (_panel != null) _panel.SetActive(false);
        }

        private void OnEnable()
        {
            if (_game != null) _game.GameEnded += OnGameEnded;
            if (_restartButton != null) _restartButton.selectEntered.AddListener(OnRestartPressed);
        }

        private void OnDisable()
        {
            if (_game != null) _game.GameEnded -= OnGameEnded;
            if (_restartButton != null) _restartButton.selectEntered.RemoveListener(OnRestartPressed);
        }

        private void OnGameEnded(GameResult result)
        {
            bool playerWon = result == GameResult.GoatWin;

            if (_headline != null)
                _headline.text = playerWon ? "YOU WIN" : "YOU LOSE";

            if (_detail != null)
            {
                _detail.text = playerWon
                    ? "All four tigers are trapped."
                    : $"The tigers captured {_game.State.GoatsCaptured} goats.";
            }

            if (_panelBackground != null)
                _panelBackground.material.color = playerWon ? _winColor : _loseColor;

            if (_panel != null) _panel.SetActive(true);
        }

        private void OnRestartPressed(SelectEnterEventArgs args) => Restart();

        /// <summary>Reloads the scene for a clean new game.</summary>
        public void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
