using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RATIX
{
    /// <summary>
    /// Menú de pausa de los mapas. Es una interfaz creada en la escena (Regla 5),
    /// no instanciada en runtime: este script solo la abre y la cierra.
    ///
    /// Árbol: <c>HUD/PauseMenu</c> (Canvas) → <c>Panel</c> →
    /// <c>Window/ResumeButton</c>, <c>Window/QualityRow/QualityChip</c>,
    /// <c>Window/ExitButton</c>.
    /// Con el menú abierto el jugador se desactiva, el tiempo se detiene y el
    /// cursor se libera. SALIR carga el lobby.
    /// </summary>
    public class MapPauseMenu : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] private GameObject panel;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private QualityChip qualityChip;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button exitButton;

        [Header("Escena")]
        [Tooltip("Escena a la que vuelve SALIR AL LOBBY.")]
        [SerializeField] private string lobbyScene = "Lobby";

        [Header("Entrada")]
        [SerializeField] private Key toggleKey = Key.Escape;

        [Tooltip("Pausa el audio del juego mientras el menú está abierto.")]
        [SerializeField] private bool pauseAudio = true;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            Resolve();
            Wire();
            if (panel != null) panel.SetActive(false);
            Time.timeScale = 1f;
        }

        private void Resolve()
        {
            if (panel == null)
            {
                var t = transform.Find("Panel");
                if (t != null) panel = t.gameObject;
            }

            if (player == null) player = Object.FindAnyObjectByType<FirstPersonController>(FindObjectsInactive.Include);
            if (qualityChip == null) qualityChip = GetComponentInChildren<QualityChip>(true);

            if (resumeButton == null)
            {
                var t = transform.Find("Panel/Window/ResumeButton");
                if (t != null) resumeButton = t.GetComponent<Button>();
            }

            if (exitButton == null)
            {
                var t = transform.Find("Panel/Window/ExitButton");
                if (t != null) exitButton = t.GetComponent<Button>();
            }
        }

        private void Wire()
        {
            if (resumeButton != null)
            {
                resumeButton.onClick.RemoveListener(Close);
                resumeButton.onClick.AddListener(Close);
            }

            if (exitButton != null)
            {
                exitButton.onClick.RemoveListener(ExitToLobby);
                exitButton.onClick.AddListener(ExitToLobby);
            }
        }

        private void Update()
        {
            if (Keyboard.current == null) return;

            if (Keyboard.current[toggleKey].wasPressedThisFrame)
            {
                if (IsOpen) Close();
                else Open();
            }
        }

        private void OnDisable()
        {
            if (IsOpen) Close();
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;

            if (panel != null) panel.SetActive(true);
            Time.timeScale = 0f;
            if (pauseAudio) AudioListener.pause = true;

            if (qualityChip != null) qualityChip.ResetPending();
            if (player != null) player.gameObject.SetActive(false);

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;

            if (panel != null) panel.SetActive(false);
            Time.timeScale = 1f;
            if (pauseAudio) AudioListener.pause = false;

            if (player != null)
            {
                player.gameObject.SetActive(true);
                player.SetCursorLocked(true);
            }
        }

        /// <summary>Vuelve al lobby. El tiempo se restaura antes de cargar.</summary>
        public void ExitToLobby()
        {
            IsOpen = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (string.IsNullOrEmpty(lobbyScene))
            {
                Debug.LogWarning("[RATIX] MapPauseMenu sin escena de lobby.");
                return;
            }

            SceneManager.LoadScene(lobbyScene);
        }
    }
}
