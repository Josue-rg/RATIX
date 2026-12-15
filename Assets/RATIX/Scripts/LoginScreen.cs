using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RATIX
{
    /// <summary>
    /// Pantalla de acceso: iniciar sesión o crear cuenta con correo y contraseña,
    /// continuar con Google (WebGL) o entrar como invitado local.
    /// La sesión se guarda en Neon Auth (cookie del navegador) y se restaura al abrir.
    /// </summary>
    public class LoginScreen : MonoBehaviour
    {
        [SerializeField] private TMP_InputField nameInput;
        [SerializeField] private TMP_InputField userInput;
        [SerializeField] private TMP_InputField passwordInput;
        [SerializeField] private TMP_Text nameLabel;
        [SerializeField] private Button loginButton;
        [SerializeField] private Button registerButton;
        [SerializeField] private Button googleButton;
        [SerializeField] private Button guestButton;
        [SerializeField] private TMP_Text errorLabel;
        [SerializeField] private TextLocalizer subtitleLocalizer;
        [Tooltip("Posición en la vista al mostrarse (se edita estacionado).")]
        [SerializeField] private Vector2 homePosition = Vector2.zero;

        /// <summary>Se dispara con el nombre de usuario cuando el login es válido.</summary>
        public event Action<string> LoggedIn;

        private bool _wired;
        private bool _registerMode;
        private bool _busy;
        private int _version;

        private const float WindowWidth = 520f;
        private const float WindowHeight = 660f;

        // Layout en coordenadas locales del Window (ancla inferior izquierda).
        private static readonly Vector2 LoginEmailLabelPos = new Vector2(40f, 462f);
        private static readonly Vector2 LoginEmailInputPos = new Vector2(40f, 400f);
        private static readonly Vector2 LoginPassLabelPos = new Vector2(40f, 368f);
        private static readonly Vector2 LoginPasswordInputPos = new Vector2(40f, 306f);
        private static readonly Vector2 LoginErrorPos = new Vector2(40f, 272f);
        private static readonly Vector2 LoginButtonPos = new Vector2(40f, 200f);
        private static readonly Vector2 GoogleButtonPosLogin = new Vector2(40f, 136f);
        private static readonly Vector2 GuestButtonPos = new Vector2(40f, 84f);
        private static readonly Vector2 RegisterButtonPosLogin = new Vector2(270f, 84f);

        private static readonly Vector2 RegisterNameLabelPos = new Vector2(40f, 488f);
        private static readonly Vector2 RegisterNameInputPos = new Vector2(40f, 426f);
        private static readonly Vector2 RegisterEmailLabelPos = new Vector2(40f, 394f);
        private static readonly Vector2 RegisterEmailInputPos = new Vector2(40f, 332f);
        private static readonly Vector2 RegisterPassLabelPos = new Vector2(40f, 300f);
        private static readonly Vector2 RegisterPasswordInputPos = new Vector2(40f, 238f);
        private static readonly Vector2 RegisterErrorPos = new Vector2(40f, 204f);
        private static readonly Vector2 RegisterButtonSubmitPos = new Vector2(40f, 132f);
        private static readonly Vector2 GoogleButtonPosRegister = new Vector2(40f, 68f);
        private static readonly Vector2 RegisterBackButtonPos = new Vector2(40f, 16f);

        private void Awake()
        {
            Resolve();
            Wire();
        }

        private void Resolve()
        {
            if (userInput == null) userInput = FindInput("Window/UserInput");
            if (nameInput == null) nameInput = FindInput("Window/NameInput");
            if (passwordInput == null) passwordInput = FindInput("Window/PasswordInput");
            if (loginButton == null) loginButton = FindButton("Window/LoginButton");
            if (registerButton == null) registerButton = FindButton("Window/RegisterButton");
            if (googleButton == null) googleButton = FindButton("Window/GoogleButton");
            if (guestButton == null) guestButton = FindButton("Window/GuestButton");

            if (errorLabel == null)
            {
                var t = transform.Find("Window/Error");
                if (t != null) errorLabel = t.GetComponent<TMP_Text>();
            }

            if (nameLabel == null)
            {
                var t = transform.Find("Window/NameLabel");
                if (t != null) nameLabel = t.GetComponent<TMP_Text>();
            }

            if (subtitleLocalizer == null)
            {
                var t = transform.Find("Window/Subtitle");
                if (t != null) subtitleLocalizer = t.GetComponent<TextLocalizer>();
            }
        }

        private TMP_InputField FindInput(string path)
        {
            var t = transform.Find(path);
            return t != null ? t.GetComponent<TMP_InputField>() : null;
        }

        private Button FindButton(string path)
        {
            var t = transform.Find(path);
            return t != null ? t.GetComponent<Button>() : null;
        }

        private void Wire()
        {
            if (_wired) return;
            _wired = true;

            if (loginButton != null) loginButton.onClick.AddListener(Submit);
            if (registerButton != null) registerButton.onClick.AddListener(ToggleMode);
            if (googleButton != null) googleButton.onClick.AddListener(LoginWithGoogle);
            if (guestButton != null) guestButton.onClick.AddListener(PlayAsGuest);

            if (userInput != null) userInput.onSubmit.AddListener(_ => Submit());
            if (passwordInput != null) passwordInput.onSubmit.AddListener(_ => Submit());
            if (nameInput != null) nameInput.onSubmit.AddListener(_ => Submit());

            if (passwordInput != null)
            {
                passwordInput.contentType = TMP_InputField.ContentType.Password;
                passwordInput.characterLimit = 128;
            }
            if (userInput != null)
            {
                userInput.contentType = TMP_InputField.ContentType.EmailAddress;
                userInput.characterLimit = 254;
            }
            if (nameInput != null)
            {
                nameInput.contentType = TMP_InputField.ContentType.Standard;
                nameInput.characterLimit = 64;
            }
        }

        /// <summary>Muestra el login desde el principio y restaura la sesión si existe.</summary>
        public void Open()
        {
            Resolve();
            Wire();

            if (transform is RectTransform rt)
            {
                rt.anchoredPosition = homePosition;
                rt.SetAsLastSibling();
            }

            gameObject.SetActive(true);

            _registerMode = false;
            ApplyMode();
            if (passwordInput != null) passwordInput.text = string.Empty;
            if (nameInput != null) nameInput.text = string.Empty;
            SetError(string.Empty);
            SetBusy(false);

            var auth = AuthService.Instance;
            if (auth != null)
            {
                int version = ++_version;
                SetBusy(true);
                auth.RestoreSession(result =>
                {
                    if (version != _version || !gameObject.activeInHierarchy) return;
                    SetBusy(false);

                    if (result != null && result.Ok && result.User != null && !auth.IsGuest)
                    {
                        LoggedIn?.Invoke(DisplayName(result.User, "RATIX"));
                        Close();
                    }
                });
            }

            if (userInput != null) userInput.Select();
        }

        public void Close() => gameObject.SetActive(false);

        /// <summary>Botón principal: inicia sesión o crea la cuenta según el modo.</summary>
        public void Submit()
        {
            if (_busy) return;

            var auth = AuthService.Instance;
            if (auth == null)
            {
                SetError(L.Get("login.error_generic", "Something went wrong. Try again."));
                return;
            }

            if (_registerMode) SubmitRegister(auth);
            else SubmitLogin(auth);
        }

        private void SubmitLogin(AuthService auth)
        {
            string email = userInput != null ? userInput.text.Trim() : string.Empty;
            string password = passwordInput != null ? passwordInput.text : string.Empty;

            if (!IsValidEmail(email))
            {
                SetError(L.Get("login.error_email", "Enter a valid email."));
                if (userInput != null) userInput.Select();
                return;
            }

            if (string.IsNullOrEmpty(password))
            {
                SetError(L.Get("login.error_credentials", "Incorrect email or password."));
                if (passwordInput != null) passwordInput.Select();
                return;
            }

            int version = ++_version;
            SetBusy(true);
            SetError(string.Empty);

            auth.Login(email, password, result =>
            {
                if (version != _version || !gameObject.activeInHierarchy) return;
                SetBusy(false);

                if (result != null && result.Ok)
                {
                    LoggedIn?.Invoke(DisplayName(result.User, email));
                    Close();
                }
                else
                {
                    SetError(ErrorMessage(result));
                }
            });
        }

        private void SubmitRegister(AuthService auth)
        {
            string name = nameInput != null ? nameInput.text.Trim() : string.Empty;
            string email = userInput != null ? userInput.text.Trim() : string.Empty;
            string password = passwordInput != null ? passwordInput.text : string.Empty;

            if (string.IsNullOrEmpty(name))
            {
                SetError(L.Get("login.error_name", "Enter your name."));
                if (nameInput != null) nameInput.Select();
                return;
            }

            if (!IsValidEmail(email))
            {
                SetError(L.Get("login.error_email", "Enter a valid email."));
                if (userInput != null) userInput.Select();
                return;
            }

            if (password.Length < 8)
            {
                SetError(L.Get("login.error_password", "Password must be at least 8 characters."));
                if (passwordInput != null) passwordInput.Select();
                return;
            }

            int version = ++_version;
            SetBusy(true);
            SetError(string.Empty);

            auth.Register(name, email, password, result =>
            {
                if (version != _version || !gameObject.activeInHierarchy) return;
                SetBusy(false);

                if (result != null && result.Ok)
                {
                    LoggedIn?.Invoke(DisplayName(result.User, name));
                    Close();
                }
                else
                {
                    SetError(ErrorMessage(result));
                }
            });
        }

        public void LoginWithGoogle()
        {
            if (_busy) return;

            var auth = AuthService.Instance;
            if (auth == null)
            {
                SetError(L.Get("login.error_generic", "Something went wrong. Try again."));
                return;
            }

            int version = ++_version;
            SetBusy(true);
            SetError(string.Empty);

            auth.LoginWithGoogle(result =>
            {
                if (version != _version || !gameObject.activeInHierarchy) return;
                SetBusy(false);

                if (result != null && result.Ok)
                {
                    LoggedIn?.Invoke(DisplayName(result.User, "Google"));
                    Close();
                }
                else
                {
                    SetError(ErrorMessage(result));
                }
            });
        }

        public void PlayAsGuest()
        {
            if (_busy) return;

            _version++;
            if (AuthService.Instance != null) AuthService.Instance.ContinueAsGuest();

            Debug.Log("[RATIX] Login: invitado");
            LoggedIn?.Invoke("Guest");
            Close();
        }

        public void ToggleMode()
        {
            if (_busy) return;

            _registerMode = !_registerMode;
            ApplyMode();
            SetError(string.Empty);

            if (passwordInput != null) passwordInput.text = string.Empty;

            if (_registerMode)
            {
                if (nameInput != null) nameInput.Select();
            }
            else if (userInput != null)
            {
                userInput.Select();
            }
        }

        private void ApplyMode()
        {
            var window = transform.Find("Window") as RectTransform;
            if (window != null) window.sizeDelta = new Vector2(WindowWidth, WindowHeight);

            var nameLabelRect = transform.Find("Window/NameLabel") as RectTransform;
            var nameInputRect = nameInput != null ? nameInput.transform as RectTransform : null;
            if (nameLabelRect != null) nameLabelRect.gameObject.SetActive(_registerMode);
            if (nameInputRect != null) nameInputRect.gameObject.SetActive(_registerMode);
            if (nameLabelRect != null) nameLabelRect.anchoredPosition = RegisterNameLabelPos;
            if (nameInputRect != null) nameInputRect.anchoredPosition = RegisterNameInputPos;

            SetPos("Window/UserLabel", _registerMode ? RegisterEmailLabelPos : LoginEmailLabelPos);
            SetSize("Window/UserLabel", new Vector2(440f, 16f));
            SetPos("Window/UserInput", _registerMode ? RegisterEmailInputPos : LoginEmailInputPos);
            SetPos("Window/PassLabel", _registerMode ? RegisterPassLabelPos : LoginPassLabelPos);
            SetPos("Window/PasswordInput", _registerMode ? RegisterPasswordInputPos : LoginPasswordInputPos);
            SetPos("Window/Error", _registerMode ? RegisterErrorPos : LoginErrorPos);
            SetPos("Window/LoginButton", _registerMode ? RegisterButtonSubmitPos : LoginButtonPos);
            SetPos("Window/GoogleButton", _registerMode ? GoogleButtonPosRegister : GoogleButtonPosLogin);

            if (guestButton != null) guestButton.gameObject.SetActive(!_registerMode);
            if (guestButton != null) SetPos("Window/GuestButton", GuestButtonPos);

            var registerRect = registerButton != null ? registerButton.transform as RectTransform : null;
            if (registerRect != null)
            {
                registerRect.anchoredPosition = _registerMode ? RegisterBackButtonPos : RegisterButtonPosLogin;
                registerRect.sizeDelta = _registerMode ? new Vector2(440f, 40f) : new Vector2(210f, 40f);
            }

            SetLabelKey(subtitleLocalizer, _registerMode ? "loginscreen.mode.subtitle_register" : "loginscreen.window.subtitle",
                _registerMode ? "CREATE YOUR ACCOUNT" : "SIGN IN TO CONTINUE");
            SetButtonLabelKey(loginButton, _registerMode ? "loginscreen.window.loginbutton.create" : "loginscreen.window.loginbutton.label",
                _registerMode ? "CREATE ACCOUNT" : "LOG IN");
            SetButtonLabelKey(registerButton, _registerMode ? "loginscreen.window.registerbutton.back" : "loginscreen.window.registerbutton.label",
                _registerMode ? "BACK TO LOG IN" : "CREATE ACCOUNT");
        }

        private void SetPos(string path, Vector2 position)
        {
            var rect = transform.Find(path) as RectTransform;
            if (rect != null) rect.anchoredPosition = position;
        }

        private void SetSize(string path, Vector2 size)
        {
            var rect = transform.Find(path) as RectTransform;
            if (rect != null) rect.sizeDelta = size;
        }

        private static void SetLabelKey(TextLocalizer localizer, string key, string fallback)
        {
            if (localizer == null) return;
            localizer.SetKey(key);
            localizer.Apply();
        }

        private static void SetButtonLabelKey(Button button, string key, string fallback)
        {
            if (button == null) return;

            var label = button.transform.Find("Label");
            if (label == null) return;

            var localizer = label.GetComponent<TextLocalizer>();
            if (localizer != null)
            {
                localizer.SetKey(key);
                localizer.Apply();
            }
            else
            {
                var text = label.GetComponent<TMP_Text>();
                if (text != null) text.text = L.Get(key, fallback);
            }
        }

        private void SetBusy(bool busy)
        {
            _busy = busy;
            if (loginButton != null) loginButton.interactable = !busy;
            if (registerButton != null) registerButton.interactable = !busy;
            if (googleButton != null) googleButton.interactable = !busy;
            if (guestButton != null) guestButton.interactable = !busy;
        }

        private static string DisplayName(AuthUser user, string fallback)
        {
            if (user == null) return fallback;
            if (!string.IsNullOrEmpty(user.name)) return user.name;
            if (!string.IsNullOrEmpty(user.email)) return user.email;
            return fallback;
        }

        private static string ErrorMessage(AuthResult result)
        {
            string key = AuthService.LocalizedErrorKey(result);
            return L.Get(key, L.Get("login.error_generic", "Something went wrong. Try again."));
        }

        private static bool IsValidEmail(string email)
        {
            if (string.IsNullOrEmpty(email)) return false;
            int at = email.IndexOf('@');
            if (at <= 0 || at != email.LastIndexOf('@') || at == email.Length - 1) return false;
            int dot = email.IndexOf('.', at + 1);
            if (dot <= at + 1 || dot == email.Length - 1) return false;
            if (email.IndexOf(' ') >= 0) return false;
            return true;
        }

        private void SetError(string message)
        {
            if (errorLabel == null) return;
            errorLabel.text = message ?? string.Empty;
        }
    }
}
