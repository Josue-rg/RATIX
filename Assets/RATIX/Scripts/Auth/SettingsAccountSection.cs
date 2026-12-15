using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RATIX
{
    /// <summary>
    /// Sección CUENTA dentro del modal de Ajustes del lobby.
    /// Muestra el usuario actual y permite vincular la cuenta con Google
    /// (link-social de Neon Auth) para poder entrar con correo o con Google.
    /// </summary>
    public class SettingsAccountSection : MonoBehaviour
    {
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private TMP_Text statusLabel;
        [SerializeField] private TMP_Text messageLabel;
        [SerializeField] private Button linkButton;

        private AuthService _auth;
        private bool _wired;
        private bool _linking;
        private string _messageKey;

        private void Awake()
        {
            Resolve();
            Wire();
        }

        private void Start()
        {
            HookAuth();
            Refresh();
        }

        private void OnEnable()
        {
            Resolve();
            Wire();
            L.LanguageChanged += OnLanguageChanged;
            HookAuth();
            Refresh();
        }

        private void OnDisable()
        {
            L.LanguageChanged -= OnLanguageChanged;
            UnhookAuth();
        }

        private void OnDestroy()
        {
            L.LanguageChanged -= OnLanguageChanged;
            UnhookAuth();
        }

        private void Resolve()
        {
            if (nameLabel == null) nameLabel = FindText("Window/AccountName");
            if (statusLabel == null) statusLabel = FindText("Window/AccountStatus");
            if (messageLabel == null) messageLabel = FindText("Window/AccountMessage");
            if (linkButton == null)
            {
                var t = transform.Find("Window/AccountLinkButton");
                if (t != null) linkButton = t.GetComponent<Button>();
            }
        }

        private TMP_Text FindText(string path)
        {
            var t = transform.Find(path);
            return t != null ? t.GetComponent<TMP_Text>() : null;
        }

        private void Wire()
        {
            if (_wired) return;
            _wired = true;

            if (linkButton != null)
            {
                linkButton.onClick.RemoveListener(OnLinkClicked);
                linkButton.onClick.AddListener(OnLinkClicked);
            }
        }

        private void HookAuth()
        {
            var auth = AuthService.Instance != null ? AuthService.Instance : FindAnyObjectByType<AuthService>();
            if (auth == _auth) return;

            UnhookAuth();
            _auth = auth;
            if (_auth != null) _auth.StateChanged += Refresh;
        }

        private void UnhookAuth()
        {
            if (_auth == null) return;
            _auth.StateChanged -= Refresh;
            _auth = null;
        }

        private void OnLanguageChanged()
        {
            Refresh();
        }

        private void OnLinkClicked()
        {
            if (_linking) return;

            HookAuth();
            if (_auth == null || !_auth.IsSignedIn || _auth.HasGoogle)
            {
                Refresh();
                return;
            }

            _linking = true;
            _messageKey = "settings.account.linking";
            Refresh();

            _auth.LinkGoogle(result =>
            {
                _linking = false;
                _messageKey = result != null && result.Ok ? null : "settings.account.link_error";
                Refresh();
            });
        }

        private void Refresh()
        {
            if (_auth == null && AuthService.Instance != null) HookAuth();

            var auth = _auth != null ? _auth : AuthService.Instance;
            bool signedIn = auth != null && auth.IsSignedIn;
            bool guest = auth != null && auth.IsGuest;

            if (nameLabel != null)
            {
                if (signedIn)
                {
                    var user = auth.CurrentUser;
                    string name = user != null ? user.name : string.Empty;
                    string email = user != null ? user.email : string.Empty;
                    if (string.IsNullOrEmpty(name)) nameLabel.text = email;
                    else if (string.IsNullOrEmpty(email)) nameLabel.text = name;
                    else nameLabel.text = name + " · " + email;
                }
                else if (guest)
                {
                    nameLabel.text = L.Get("settings.account.guest", "Guest player");
                }
                else
                {
                    nameLabel.text = L.Get("settings.account.not_signed_in", "Not signed in");
                }
            }

            if (statusLabel != null)
            {
                if (signedIn)
                {
                    statusLabel.text = auth.HasGoogle
                        ? L.Get("settings.account.google_linked", "Google: linked")
                        : L.Get("settings.account.google_not_linked", "Google: not linked");
                }
                else if (guest)
                {
                    statusLabel.text = L.Get("settings.account.link_hint_guest", "Sign in with an email account to link Google.");
                }
                else
                {
                    statusLabel.text = string.Empty;
                }
            }

            if (linkButton != null)
            {
                linkButton.interactable = signedIn && auth != null && !auth.HasGoogle && !_linking;
            }

            if (messageLabel != null)
            {
                messageLabel.text = string.IsNullOrEmpty(_messageKey) ? string.Empty : L.Get(_messageKey, string.Empty);
            }
        }
    }
}
