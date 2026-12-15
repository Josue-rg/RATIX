using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RATIX.EditorTools
{
    /// <summary>
    /// Prepara la escena Lobby para las cuentas:
    /// - Login: añade el campo Nombre (solo en modo Crear cuenta) y ajusta el layout.
    /// - Ajustes: añade la sección CUENTA con el botón VINCULAR CUENTA (Google).
    /// - Crea el objeto AuthService (puente con Neon Auth).
    ///
    /// Clona los elementos existentes para conservar tipografías, sprites y colores.
    /// Menú: RATIX ▸ UI ▸ Preparar cuentas (Lobby).
    /// </summary>
    public static class RATIXAccountUI
    {
        private const string ScenePath = "Assets/RATIX/Scenes/Lobby.unity";
        private const string NeonAuthResource = "Assets/RATIX/Resources/Auth/neon-auth.json";

        [MenuItem("RATIX/UI/Preparar cuentas (Lobby)", false, 45)]
        public static void Setup()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                Debug.LogWarning("[RATIX] Abre primero " + ScenePath);
                return;
            }

            EnsureAuthService();
            SetupLogin();
            RevertParkedSettingsClone();
            SetupSettingsAccount();
            EnsureAuthResource();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[RATIX] UI de cuentas lista en el Lobby (login con registro/Google y vincular cuenta en Ajustes).");
        }

        // ------------------------------------------------------------------
        // AuthService
        // ------------------------------------------------------------------

        private static void EnsureAuthService()
        {
            var existing = GameObject.Find("AuthService");
            if (existing == null) existing = new GameObject("AuthService");
            if (existing.GetComponent<AuthService>() == null) existing.AddComponent<AuthService>();
        }

        private static void EnsureAuthResource()
        {
            if (AssetDatabase.LoadAssetAtPath<TextAsset>(NeonAuthResource) != null) return;
            Debug.LogWarning("[RATIX] Falta " + NeonAuthResource + " (config pública de Neon Auth).");
        }

        // ------------------------------------------------------------------
        // Login
        // ------------------------------------------------------------------

        private static void SetupLogin()
        {
            var root = GameObject.Find("LoginScreen");
            if (root == null) { Debug.LogError("[RATIX] No encuentro LoginScreen."); return; }

            var window = root.transform.Find("Window") as RectTransform;
            if (window == null) { Debug.LogError("[RATIX] LoginScreen/Window no existe."); return; }

            // Ventana más alta para el campo Nombre en modo registro.
            window.sizeDelta = new Vector2(520f, 660f);

            var nameLabel = CloneChild(window, "UserLabel", "NameLabel");
            var nameInput = CloneChild(window, "UserInput", "NameInput");

            if (nameLabel != null)
            {
                nameLabel.GetComponent<TMP_Text>().text = "NAME";
                SetLocalizer(nameLabel, "loginscreen.window.namelabel");
                SetRect(nameLabel.GetComponent<RectTransform>(), new Vector2(40f, 488f), new Vector2(440f, 16f));
            }

            if (nameInput != null)
            {
                var input = nameInput.GetComponent<TMP_InputField>();
                ClearPersistent(input.onSubmit);
                ClearPersistent(input.onValueChanged);
                ClearPersistent(input.onEndEdit);
                ClearPersistent(input.onSelect);
                ClearPersistent(input.onDeselect);
                input.contentType = TMP_InputField.ContentType.Standard;
                input.lineType = TMP_InputField.LineType.SingleLine;
                input.characterLimit = 64;

                var placeholder = nameInput.transform.Find("Text Area/Placeholder");
                if (placeholder != null)
                {
                    var label = placeholder.GetComponent<TMP_Text>();
                    if (label != null) label.text = "Enter your name";
                    SetLocalizer(placeholder.gameObject, "loginscreen.window.nameinput.placeholder");
                }

                var textChild = nameInput.transform.Find("Text Area/Text");
                if (textChild != null)
                {
                    var text = textChild.GetComponent<TMP_Text>();
                    if (text != null) text.text = "\u200B";
                }

                SetRect(nameInput.GetComponent<RectTransform>(), new Vector2(40f, 426f), new Vector2(440f, 52f));
            }

            var emailInput = window.Find("UserInput")?.GetComponent<TMP_InputField>();
            if (emailInput != null)
            {
                emailInput.characterLimit = 254;
                emailInput.contentType = TMP_InputField.ContentType.EmailAddress;
            }

            var passwordField = window.Find("PasswordInput")?.GetComponent<TMP_InputField>();
            if (passwordField != null) passwordField.characterLimit = 128;

            // Textos de correo (los valores reales viven en en.json/es.json).
            var emailLabel = window.Find("UserLabel");
            if (emailLabel != null)
            {
                emailLabel.GetComponent<TMP_Text>().text = "EMAIL";
                SetLocalizer(emailLabel.gameObject, "loginscreen.window.userlabel");
            }

            var emailPlaceholder = window.Find("UserInput/Text Area/Placeholder");
            if (emailPlaceholder != null)
            {
                emailPlaceholder.GetComponent<TMP_Text>().text = "Enter your email";
                SetLocalizer(emailPlaceholder.gameObject, "loginscreen.window.userinput.text.area.placeholder");
            }

            // Preview en modo login (el runtime recoloca según el modo).
            SetRect(window, "Title", new Vector2(40f, 570f), new Vector2(440f, 56f));
            SetRect(window, "Subtitle", new Vector2(40f, 534f), new Vector2(440f, 20f));
            SetRect(window, "UserLabel", new Vector2(40f, 462f), new Vector2(440f, 16f));
            SetRect(window, "UserInput", new Vector2(40f, 400f), new Vector2(440f, 52f));
            SetRect(window, "PassLabel", new Vector2(40f, 368f), new Vector2(440f, 16f));
            SetRect(window, "PasswordInput", new Vector2(40f, 306f), new Vector2(440f, 52f));
            SetRect(window, "Error", new Vector2(40f, 272f), new Vector2(440f, 20f));
            SetRect(window, "LoginButton", new Vector2(40f, 200f), new Vector2(440f, 56f));
            SetRect(window, "GoogleButton", new Vector2(40f, 136f), new Vector2(440f, 48f));
            SetRect(window, "GuestButton", new Vector2(40f, 84f), new Vector2(210f, 40f));
            SetRect(window, "RegisterButton", new Vector2(270f, 84f), new Vector2(210f, 40f));

            if (nameLabel != null) nameLabel.SetActive(false);
            if (nameInput != null) nameInput.SetActive(false);

            WireLoginScreen(root, window);
        }

        private static void WireLoginScreen(GameObject root, RectTransform window)
        {
            var login = root.GetComponent<LoginScreen>();
            if (login == null) return;

            var so = new SerializedObject(login);
            SetRef(so, "nameInput", window.Find("NameInput")?.GetComponent<TMP_InputField>());
            SetRef(so, "userInput", window.Find("UserInput")?.GetComponent<TMP_InputField>());
            SetRef(so, "passwordInput", window.Find("PasswordInput")?.GetComponent<TMP_InputField>());
            SetRef(so, "nameLabel", window.Find("NameLabel")?.GetComponent<TMP_Text>());
            SetRef(so, "loginButton", window.Find("LoginButton")?.GetComponent<Button>());
            SetRef(so, "registerButton", window.Find("RegisterButton")?.GetComponent<Button>());
            SetRef(so, "googleButton", window.Find("GoogleButton")?.GetComponent<Button>());
            SetRef(so, "guestButton", window.Find("GuestButton")?.GetComponent<Button>());
            SetRef(so, "errorLabel", window.Find("Error")?.GetComponent<TMP_Text>());
            SetRef(so, "subtitleLocalizer", window.Find("Subtitle")?.GetComponent<TextLocalizer>());
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------
        // Ajustes: sección CUENTA (LobbyCanvas/SettingsModal, el que abre el lobby)
        // ------------------------------------------------------------------

        /// <summary>Deshace los cambios de una versión anterior aplicados por error a la copia estacionada.</summary>
        private static void RevertParkedSettingsClone()
        {
            var parked = GameObject.Find("LobbyCanvas")?.transform.Find("Content/WarehouseModelPanel/SettingsModal");
            if (parked == null) return;

            var window = parked.Find("Window") as RectTransform;
            if (window == null) return;

            var section = parked.GetComponent<SettingsAccountSection>();
            if (section != null) Object.DestroyImmediate(section);

            foreach (var name in new[] { "AccountHeader", "AccountName", "AccountStatus", "AccountMessage", "AccountLinkButton" })
            {
                var child = window.Find(name);
                if (child != null) Object.DestroyImmediate(child.gameObject);
            }

            if (window.sizeDelta.y > 500f)
            {
                foreach (Transform child in window)
                {
                    var rt = child as RectTransform;
                    if (rt != null) rt.anchoredPosition -= new Vector2(0f, 130f);
                }
                window.sizeDelta = new Vector2(640f, 480f);
            }

            SetRect(window, "ResetButton", new Vector2(324f, 40f), new Vector2(140f, 44f));
            SetRect(window, "ApplyButton", new Vector2(476f, 40f), new Vector2(140f, 44f));
        }

        private static void SetupSettingsAccount()
        {
            var canvas = GameObject.Find("LobbyCanvas");
            var root = canvas != null ? canvas.transform.Find("SettingsModal")?.gameObject : null;
            if (root == null) root = GameObject.Find("SettingsModal");
            if (root == null) { Debug.LogError("[RATIX] No encuentro SettingsModal."); return; }

            var window = root.transform.Find("Window") as RectTransform;
            if (window == null) { Debug.LogError("[RATIX] SettingsModal/Window no existe."); return; }

            // Crece hacia abajo: primera vez desplaza el contenido existente 140 px.
            const float delta = 140f;
            if (window.sizeDelta.y < 700f)
            {
                foreach (Transform child in window)
                {
                    var rt = child as RectTransform;
                    if (rt != null) rt.anchoredPosition += new Vector2(0f, delta);
                }
                window.sizeDelta = new Vector2(780f, 760f);
            }

            SetRect(window, "ResetButton", new Vector2(214f, 24f), new Vector2(150f, 52f));
            SetRect(window, "ApplyButton", new Vector2(400f, 24f), new Vector2(180f, 52f));

            var header = CloneChild(window, "AudioHeader", "AccountHeader");
            if (header != null)
            {
                var label = header.GetComponent<TMP_Text>();
                if (label != null) label.text = "ACCOUNT";
                SetLocalizer(header, "settings.account.header");
                SetRect(header.GetComponent<RectTransform>(), new Vector2(24f, 240f), new Vector2(300f, 18f));
            }

            var nameText = CloneChild(window, "MasterLabel", "AccountName");
            if (nameText != null)
            {
                RemoveLocalizer(nameText);
                var label = nameText.GetComponent<TMP_Text>();
                if (label != null) label.text = "Not signed in";
                SetRect(nameText.GetComponent<RectTransform>(), new Vector2(24f, 204f), new Vector2(480f, 22f));
            }

            var statusText = CloneChild(window, "MasterLabel", "AccountStatus");
            if (statusText != null)
            {
                RemoveLocalizer(statusText);
                var label = statusText.GetComponent<TMP_Text>();
                if (label != null) label.text = "Google: not linked";
                SetRect(statusText.GetComponent<RectTransform>(), new Vector2(24f, 178f), new Vector2(480f, 18f));
            }

            var messageText = CloneChild(window, "MasterLabel", "AccountMessage");
            if (messageText != null)
            {
                RemoveLocalizer(messageText);
                var label = messageText.GetComponent<TMP_Text>();
                if (label != null) label.text = string.Empty;
                SetRect(messageText.GetComponent<RectTransform>(), new Vector2(24f, 152f), new Vector2(480f, 18f));
            }

            var linkButton = CloneChild(window, "ApplyButton", "AccountLinkButton");
            if (linkButton != null)
            {
                var button = linkButton.GetComponent<Button>();
                if (button != null) ClearPersistent(button.onClick);

                var labelTransform = linkButton.transform.Find("Label");
                if (labelTransform != null)
                {
                    var label = labelTransform.GetComponent<TMP_Text>();
                    if (label != null) label.text = "LINK ACCOUNT";
                    SetLocalizer(labelTransform.gameObject, "settings.account.link_button");
                }

                SetRect(linkButton.GetComponent<RectTransform>(), new Vector2(524f, 184f), new Vector2(232f, 44f));
            }

            var section = root.GetComponent<SettingsAccountSection>();
            if (section == null) section = root.AddComponent<SettingsAccountSection>();

            var so = new SerializedObject(section);
            SetRef(so, "nameLabel", nameText != null ? nameText.GetComponent<TMP_Text>() : null);
            SetRef(so, "statusLabel", statusText != null ? statusText.GetComponent<TMP_Text>() : null);
            SetRef(so, "messageLabel", messageText != null ? messageText.GetComponent<TMP_Text>() : null);
            SetRef(so, "linkButton", linkButton != null ? linkButton.GetComponent<Button>() : null);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private static GameObject CloneChild(Transform parent, string sourceName, string newName)
        {
            var existing = parent.Find(newName);
            if (existing != null) return existing.gameObject;

            var source = parent.Find(sourceName);
            if (source == null)
            {
                Debug.LogError("[RATIX] No encuentro " + sourceName + " dentro de " + parent.name);
                return null;
            }

            var clone = Object.Instantiate(source.gameObject, parent, false);
            clone.name = newName;
            clone.SetActive(true);
            clone.transform.SetAsLastSibling();
            return clone;
        }

        private static void SetRect(Transform parent, string childName, Vector2 position, Vector2 size)
        {
            var rect = parent.Find(childName) as RectTransform;
            if (rect == null) return;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void SetRect(RectTransform rect, Vector2 position, Vector2 size)
        {
            if (rect == null) return;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void SetLocalizer(GameObject target, string key)
        {
            var localizer = target.GetComponent<TextLocalizer>();
            if (localizer == null) localizer = target.AddComponent<TextLocalizer>();
            localizer.SetKey(key);
            EditorUtility.SetDirty(localizer);
        }

        private static void RemoveLocalizer(GameObject target)
        {
            var localizer = target.GetComponent<TextLocalizer>();
            if (localizer != null) Object.DestroyImmediate(localizer);
        }

        private static void ClearPersistent(UnityEventBase unityEvent)
        {
            if (unityEvent == null) return;
            for (int i = unityEvent.GetPersistentEventCount() - 1; i >= 0; i--)
                UnityEventTools.RemovePersistentListener(unityEvent, i);
        }

        private static void SetRef(SerializedObject so, string propertyName, Object value)
        {
            var property = so.FindProperty(propertyName);
            if (property == null)
            {
                Debug.LogWarning("[RATIX] Propiedad no encontrada: " + propertyName);
                return;
            }
            property.objectReferenceValue = value;
        }
    }
}
