using System;
using System.Collections.Generic;
using UnityEngine;

#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#else
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
#endif

namespace RATIX
{
    /// <summary>Usuario autenticado (nombre, correo e id de Neon Auth).</summary>
    [Serializable]
    public class AuthUser
    {
        public string id;
        public string name;
        public string email;
    }

    /// <summary>Resultado de una operación de cuentas.</summary>
    public sealed class AuthResult
    {
        public bool Ok;
        public AuthUser User;
        public bool HasPassword;
        public bool HasGoogle;
        public string ErrorCode;
        public string ErrorMessage;
        public int Status;

        public static AuthResult Success(AuthUser user, bool hasPassword, bool hasGoogle)
        {
            return new AuthResult
            {
                Ok = true,
                User = user,
                HasPassword = hasPassword,
                HasGoogle = hasGoogle
            };
        }

        public static AuthResult Failure(string code, string message, int status)
        {
            return new AuthResult
            {
                Ok = false,
                ErrorCode = code ?? string.Empty,
                ErrorMessage = message ?? string.Empty,
                Status = status
            };
        }
    }

    /// <summary>
    /// Cuentas de RATIX sobre Neon Auth (Managed Better Auth).
    ///
    /// En WebGL las peticiones las hace el puente JavaScript
    /// (Assets/Plugins/WebGL/RATIXAuth.jslib) contra el servicio Neon Auth con
    /// cookies de sesión; las respuestas vuelven por SendMessage a
    /// <see cref="OnJsAuthResult"/>. En el Editor se usa un cliente HTTP con
    /// CookieContainer para poder probar el flujo de correo/contraseña en Play Mode.
    ///
    /// No se guarda ninguna contraseña en el cliente ni en PlayerPrefs.
    /// </summary>
    public class AuthService : MonoBehaviour
    {
        public static AuthService Instance { get; private set; }

        public AuthUser CurrentUser { get; private set; }
        public bool IsGuest { get; private set; }
        public bool IsSignedIn => !IsGuest && CurrentUser != null;
        public bool HasPassword { get; private set; }
        public bool HasGoogle { get; private set; }

        /// <summary>Se dispara cuando cambia el usuario, la sesión o las cuentas vinculadas.</summary>
        public event Action StateChanged;

        [Serializable]
        private class AuthUserDto
        {
            public string id;
            public string name;
            public string email;
        }

        [Serializable]
        private class AuthAccountDto
        {
            public string providerId;
        }

        [Serializable]
        private class AuthErrorDto
        {
            public string code;
            public string message;
            public int status;
        }

        [Serializable]
        private class AuthDataDto
        {
            public AuthUserDto user;
            public AuthAccountDto[] accounts;
        }

        [Serializable]
        private class AuthMessageDto
        {
            public string id;
            public bool ok;
            public string kind;
            public AuthDataDto data;
            public AuthErrorDto error;
        }

        [Serializable]
        private class RegisterPayload
        {
            public string name;
            public string email;
            public string password;
        }

        [Serializable]
        private class LoginPayload
        {
            public string email;
            public string password;
        }

        [Serializable]
        private class AuthConfigDto
        {
            public string baseUrl;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern void RATIXAuth_Request(string requestId, string kind, string payload);
#else
        [Serializable]
        private class SessionResponseDto
        {
            public AuthUserDto user;
        }

        [Serializable]
        private class AuthResponseDto
        {
            public string token;
            public AuthUserDto user;
        }

        [Serializable]
        private class AccountsWrapperDto
        {
            public AuthAccountDto[] items;
        }

        private sealed class RawResponse
        {
            public bool ok;
            public int status;
            public string text;
            public string transportError;
        }

        private HttpClient _http;
        private string _baseUrl;
#endif

        private readonly Dictionary<string, Action<AuthResult>> _pending = new Dictionary<string, Action<AuthResult>>();
        private int _requestCounter;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;

#if !(UNITY_WEBGL && !UNITY_EDITOR)
            InitEditorHttp();
#endif
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            _pending.Clear();
#if !(UNITY_WEBGL && !UNITY_EDITOR)
            if (_http != null)
            {
                _http.Dispose();
                _http = null;
            }
#endif
        }

        // ------------------------------------------------------------------
        // API pública
        // ------------------------------------------------------------------

        public void RestoreSession(Action<AuthResult> onDone)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            SendToJs("restore", "{}", onDone);
#else
            RunEditor(EditorRestore, onDone);
#endif
        }

        public void Register(string name, string email, string password, Action<AuthResult> onDone)
        {
            var payload = new RegisterPayload { name = name, email = email, password = password };
#if UNITY_WEBGL && !UNITY_EDITOR
            SendToJs("register", JsonUtility.ToJson(payload), onDone);
#else
            RunEditor(() => EditorRegister(payload), onDone);
#endif
        }

        public void Login(string email, string password, Action<AuthResult> onDone)
        {
            var payload = new LoginPayload { email = email, password = password };
#if UNITY_WEBGL && !UNITY_EDITOR
            SendToJs("login", JsonUtility.ToJson(payload), onDone);
#else
            RunEditor(() => EditorLogin(payload), onDone);
#endif
        }

        public void LoginWithGoogle(Action<AuthResult> onDone)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            SendToJs("googleLogin", "{}", onDone);
#else
            RunEditor(EditorGoogleUnsupported, onDone);
#endif
        }

        public void LinkGoogle(Action<AuthResult> onDone)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            SendToJs("linkGoogle", "{}", onDone);
#else
            RunEditor(EditorGoogleUnsupported, onDone);
#endif
        }

        public void SignOut(Action<AuthResult> onDone = null)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            SendToJs("logout", "{}", result =>
            {
                CurrentUser = null;
                IsGuest = false;
                HasPassword = false;
                HasGoogle = false;
                StateChanged?.Invoke();
                onDone?.Invoke(result);
            });
#else
            RunEditor(EditorSignOut, result =>
            {
                if (result.Ok)
                {
                    CurrentUser = null;
                    IsGuest = false;
                    HasPassword = false;
                    HasGoogle = false;
                    StateChanged?.Invoke();
                }
                onDone?.Invoke(result);
            });
#endif
        }

        /// <summary>Entra al lobby como invitado local (sin cuenta en Neon).</summary>
        public void ContinueAsGuest()
        {
            CurrentUser = null;
            IsGuest = true;
            HasPassword = false;
            HasGoogle = false;
            StateChanged?.Invoke();
        }

        /// <summary>Traduce el código de error de Neon Auth a una clave de localización.</summary>
        public static string LocalizedErrorKey(AuthResult result)
        {
            string code = result != null && result.ErrorCode != null ? result.ErrorCode : string.Empty;

            if (code == "network_error") return "login.error_network";
            if (code.StartsWith("USER_ALREADY_EXISTS") || code == "EMAIL_ALREADY_EXISTS") return "login.error_exists";
            if (code == "INVALID_EMAIL_OR_PASSWORD" || code == "INVALID_PASSWORD" || code == "USER_NOT_FOUND" || code == "invalid_credentials")
                return "login.error_credentials";
            if (code == "PASSWORD_TOO_SHORT" || code == "PASSWORD_TOO_LONG") return "login.error_password";
            if (code == "INVALID_EMAIL" || code == "VALIDATION_ERROR") return "login.error_email";
            if (code == "google_requires_webgl") return "login.error_google_editor";
            if (code == "account_not_linked" || code == "ACCOUNT_NOT_LINKED" || code == "unable_to_link_account" || code == "account_already_linked_to_different_user")
                return "login.error_account_not_linked";
            if (code == "popup_closed" || code == "popup_blocked" || code == "popup_timeout" || code == "google_error"
                || code == "session_not_found" || code == "google_failed" || code == "access_denied" || code == "cancelled")
                return "login.error_google";
            return "login.error_generic";
        }

        // ------------------------------------------------------------------
        // WebGL (puente JS)
        // ------------------------------------------------------------------

#if UNITY_WEBGL && !UNITY_EDITOR
        private void SendToJs(string kind, string payloadJson, Action<AuthResult> onDone)
        {
            _requestCounter++;
            string id = _requestCounter.ToString();
            if (onDone != null) _pending[id] = onDone;

            try
            {
                RATIXAuth_Request(id, kind, payloadJson ?? "{}");
            }
            catch (Exception e)
            {
                _pending.Remove(id);
                onDone?.Invoke(AuthResult.Failure("js_error", e.Message, 0));
            }
        }

        /// <summary>Llamado por RATIXAuth.jslib mediante SendMessage.</summary>
        public void OnJsAuthResult(string json)
        {
            if (string.IsNullOrEmpty(json)) return;

            AuthMessageDto message;
            try
            {
                message = JsonUtility.FromJson<AuthMessageDto>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RATIX] Respuesta de auth inválida: " + e.Message);
                return;
            }

            if (message == null) return;

            string id = message.id ?? string.Empty;
            Action<AuthResult> callback = null;
            if (!string.IsNullOrEmpty(id))
            {
                _pending.TryGetValue(id, out callback);
                _pending.Remove(id);
            }

            AuthResult result;
            if (message.ok)
            {
                AuthUserDto userDto = message.data != null && HasUser(message.data.user) ? message.data.user : null;
                AuthAccountDto[] accounts = message.data != null ? message.data.accounts : null;

                switch (message.kind)
                {
                    case "restore":
                        if (userDto != null)
                        {
                            SetUser(userDto);
                            IsGuest = false;
                            ApplyAccounts(accounts);
                        }
                        else
                        {
                            ApplyAccounts(null);
                            if (!IsGuest) CurrentUser = null;
                        }
                        StateChanged?.Invoke();
                        result = AuthResult.Success(userDto != null ? CurrentUser : null, HasPassword, HasGoogle);
                        break;

                    case "register":
                    case "login":
                    case "googleLogin":
                        if (userDto != null)
                        {
                            SetUser(userDto);
                            IsGuest = false;
                            ApplyAccounts(accounts);
                            result = AuthResult.Success(CurrentUser, HasPassword, HasGoogle);
                        }
                        else
                        {
                            result = AuthResult.Failure("error", "No user data", 0);
                        }
                        StateChanged?.Invoke();
                        break;

                    case "linkGoogle":
                        ApplyAccounts(accounts);
                        StateChanged?.Invoke();
                        result = AuthResult.Success(CurrentUser, HasPassword, HasGoogle);
                        break;

                    default:
                        result = AuthResult.Success(CurrentUser, HasPassword, HasGoogle);
                        break;
                }
            }
            else
            {
                string errorCode = message.error != null && !string.IsNullOrEmpty(message.error.code)
                    ? message.error.code
                    : "error";
                result = AuthResult.Failure(
                    errorCode,
                    message.error != null ? message.error.message : string.Empty,
                    message.error != null ? message.error.status : 0);
            }

            callback?.Invoke(result);
        }
#else
        // ------------------------------------------------------------------
        // Editor / Standalone (HttpClient + cookies para Play Mode)
        // ------------------------------------------------------------------

        private void InitEditorHttp()
        {
            var asset = Resources.Load<TextAsset>("Auth/neon-auth");
            if (asset == null)
            {
                _baseUrl = string.Empty;
                Debug.LogWarning("[RATIX] Falta Assets/RATIX/Resources/Auth/neon-auth.json");
                return;
            }

            var config = JsonUtility.FromJson<AuthConfigDto>(asset.text);
            _baseUrl = config != null && !string.IsNullOrEmpty(config.baseUrl) ? config.baseUrl.TrimEnd('/') : string.Empty;

            var handler = new HttpClientHandler
            {
                UseCookies = true,
                CookieContainer = new CookieContainer(),
                AllowAutoRedirect = true
            };

            _http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(20) };
        }

        private void RunEditor(Func<Task<AuthResult>> operation, Action<AuthResult> onDone)
        {
            RunEditorAsync(operation, onDone);
        }

        private async void RunEditorAsync(Func<Task<AuthResult>> operation, Action<AuthResult> onDone)
        {
            AuthResult result;
            try
            {
                result = await operation();
            }
            catch (Exception e)
            {
                result = AuthResult.Failure("error", e.Message, 0);
            }

            onDone?.Invoke(result);
        }

        private async Task<AuthResult> EditorRestore()
        {
            var raw = await EditorRequest("GET", "/get-session", null);
            if (!raw.ok) return ParseTransportError(raw);

            var session = ParseJson<SessionResponseDto>(raw.text);
            if (session == null || !HasUser(session.user))
            {
                ApplyAccounts(null);
                if (!IsGuest) CurrentUser = null;
                StateChanged?.Invoke();
                return AuthResult.Success(null, HasPassword, HasGoogle);
            }

            var accounts = await EditorAccounts();
            SetUser(session.user);
            IsGuest = false;
            ApplyAccounts(accounts);
            StateChanged?.Invoke();
            return AuthResult.Success(CurrentUser, HasPassword, HasGoogle);
        }

        private async Task<AuthResult> EditorRegister(RegisterPayload payload)
        {
            var raw = await EditorRequest("POST", "/sign-up/email", JsonUtility.ToJson(payload));
            if (!raw.ok) return ParseTransportError(raw);

            var response = ParseJson<AuthResponseDto>(raw.text);
            if (response == null || !HasUser(response.user)) return AuthResult.Failure("signup_failed", "No user data", 0);

            SetUser(response.user);
            IsGuest = false;
            ApplyAccounts(new[] { new AuthAccountDto { providerId = "credential" } });
            StateChanged?.Invoke();
            return AuthResult.Success(CurrentUser, HasPassword, HasGoogle);
        }

        private async Task<AuthResult> EditorLogin(LoginPayload payload)
        {
            var raw = await EditorRequest("POST", "/sign-in/email", JsonUtility.ToJson(payload));
            if (!raw.ok) return ParseTransportError(raw);

            var response = ParseJson<AuthResponseDto>(raw.text);
            if (response == null || !HasUser(response.user)) return AuthResult.Failure("login_failed", "No user data", 0);

            var accounts = await EditorAccounts();
            SetUser(response.user);
            IsGuest = false;
            ApplyAccounts(accounts);
            StateChanged?.Invoke();
            return AuthResult.Success(CurrentUser, HasPassword, HasGoogle);
        }

        private Task<AuthResult> EditorGoogleUnsupported()
        {
            return Task.FromResult(AuthResult.Failure(
                "google_requires_webgl",
                "Google OAuth runs in the WebGL build (browser popup).",
                0));
        }

        private async Task<AuthResult> EditorSignOut()
        {
            var raw = await EditorRequest("POST", "/sign-out", "{}");
            if (!raw.ok) return ParseTransportError(raw);
            return AuthResult.Success(null, false, false);
        }

        private async Task<AuthAccountDto[]> EditorAccounts()
        {
            var raw = await EditorRequest("GET", "/list-accounts", null);
            if (!raw.ok) return new AuthAccountDto[0];

            string text = (raw.text ?? string.Empty).Trim();
            if (!text.StartsWith("[")) return new AuthAccountDto[0];

            var wrapper = JsonUtility.FromJson<AccountsWrapperDto>("{\"items\":" + text + "}");
            return wrapper != null && wrapper.items != null ? wrapper.items : new AuthAccountDto[0];
        }

        private async Task<RawResponse> EditorRequest(string method, string path, string jsonBody)
        {
            if (_http == null || string.IsNullOrEmpty(_baseUrl))
            {
                return new RawResponse { ok = false, transportError = "missing_config", status = 0, text = string.Empty };
            }

            try
            {
                using (var request = new HttpRequestMessage(new HttpMethod(method), _baseUrl + path))
                {
                    // Neon Auth exige un Origin confiable; localhost está preaprobado para desarrollo.
                    request.Headers.TryAddWithoutValidation("Origin", "http://localhost:3000");
                    if (jsonBody != null)
                    {
                        request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
                    }

                    using (var response = await _http.SendAsync(request))
                    {
                        string text = await response.Content.ReadAsStringAsync();
                        return new RawResponse
                        {
                            ok = response.IsSuccessStatusCode,
                            status = (int)response.StatusCode,
                            text = text,
                            transportError = null
                        };
                    }
                }
            }
            catch (Exception)
            {
                return new RawResponse { ok = false, transportError = "network_error", status = 0, text = string.Empty };
            }
        }

        private static T ParseJson<T>(string text) where T : class
        {
            if (string.IsNullOrEmpty(text)) return null;
            string trimmed = text.Trim();
            if (trimmed == "null" || trimmed.Length == 0) return null;
            try
            {
                return JsonUtility.FromJson<T>(trimmed);
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static AuthResult ParseTransportError(RawResponse raw)
        {
            if (!string.IsNullOrEmpty(raw.transportError))
            {
                return AuthResult.Failure(raw.transportError, raw.transportError, 0);
            }

            string code = "http_" + raw.status;
            string message = string.Empty;
            var error = ParseJson<AuthErrorDto>(raw.text);
            if (error != null)
            {
                if (!string.IsNullOrEmpty(error.code)) code = error.code;
                message = error.message ?? string.Empty;
            }

            return AuthResult.Failure(code, message, raw.status);
        }
#endif

        private static bool HasUser(AuthUserDto dto)
        {
            return dto != null && (!string.IsNullOrEmpty(dto.id) || !string.IsNullOrEmpty(dto.email));
        }

        private void SetUser(AuthUserDto dto)
        {
            if (!HasUser(dto)) return;
            CurrentUser = new AuthUser
            {
                id = dto.id ?? string.Empty,
                name = dto.name ?? string.Empty,
                email = dto.email ?? string.Empty
            };
        }

        private void ApplyAccounts(AuthAccountDto[] accounts)
        {
            HasPassword = false;
            HasGoogle = false;
            if (accounts == null) return;

            for (int i = 0; i < accounts.Length; i++)
            {
                var account = accounts[i];
                if (account == null || string.IsNullOrEmpty(account.providerId)) continue;
                if (account.providerId == "credential") HasPassword = true;
                else if (account.providerId == "google") HasGoogle = true;
            }
        }
    }
}
