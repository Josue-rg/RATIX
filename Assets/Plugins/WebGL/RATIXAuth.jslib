// RATIX — puente de autenticación entre Unity WebGL y Neon Auth.
// Las funciones se llaman desde C# (Assets/RATIX/Scripts/Auth/AuthService.cs) y
// responden con SendMessage("AuthService", "OnJsAuthResult", json).
mergeInto(LibraryManager.library, {
  RATIXAuth_Request: function (requestIdPtr, kindPtr, payloadPtr) {
    var requestId = UTF8ToString(requestIdPtr);
    var kind = UTF8ToString(kindPtr);
    var payloadText = UTF8ToString(payloadPtr);
    var payload = {};
    try {
      payload = payloadText ? JSON.parse(payloadText) : {};
    } catch (e) {
      payload = {};
    }

    // Se abre la ventana emergente de forma síncrona (gesto del usuario) antes
    // de cualquier await; luego se navega a la URL de Google.
    var popup = null;
    function openBlankPopup() {
      try {
        popup = window.open("about:blank", "ratix_oauth", "width=520,height=720,popup=yes");
      } catch (e) {
        popup = null;
      }
      if (popup) {
        try {
          popup.document.title = "RATIX";
          popup.document.body.style.cssText = "margin:0;background:#0b1220;color:#e6edf7;font:16px system-ui,sans-serif;display:flex;align-items:center;justify-content:center;height:100vh;";
          popup.document.body.textContent = "Conectando con Google…";
        } catch (e) {}
      }
      return popup;
    }

    if (kind === "googleLogin" || kind === "linkGoogle") {
      popup = openBlankPopup();
    }

    var cfg = window.RATIX_AUTH_CONFIG || {};
    function baseUrl() {
      var value = cfg.baseUrl || "";
      if (!value) {
        var err = new Error("Falta RATIX_AUTH_CONFIG.baseUrl");
        err.authCode = "missing_config";
        throw err;
      }
      return String(value).replace(/\/+$/, "");
    }
    function resolveUrl(path) {
      try {
        return new URL(path, window.location.href).href;
      } catch (e) {
        return path;
      }
    }
    function loginCallbackUrl() {
      return resolveUrl(cfg.callbackPath || "TemplateData/auth-callback.html");
    }
    function linkCallbackUrl() {
      return resolveUrl(cfg.callbackPathLink || "TemplateData/auth-callback-link.html");
    }
    function makeError(code, message, status) {
      return { code: code || "error", message: message || "", status: status || 0 };
    }
    function normalizeError(error) {
      if (error && error.authCode) {
        return makeError(error.authCode, error.message || "", error.statusCode || 320);
      }
      if (error && error.code) {
        return makeError(error.code, error.message || "", error.status || 0);
      }
      return makeError("unknown_error", String((error && error.message) || error || ""), 0);
    }

    async function api(method, path, body) {
      var options = { method: method, credentials: "include", headers: {} };
      if (body !== undefined) {
        options.headers["Content-Type"] = "application/json";
        options.body = JSON.stringify(body);
      }
      var response;
      try {
        response = await fetch(baseUrl() + path, options);
      } catch (e) {
        throw makeError("network_error", String((e && e.message) || e), 0);
      }
      var text = "";
      try {
        text = await response.text();
      } catch (e) {
        text = "";
      }
      var json = null;
      if (text) {
        try {
          json = JSON.parse(text);
        } catch (e) {
          json = null;
        }
      }
      if (!response.ok) {
        var data = json && typeof json === "object" ? json : {};
        throw makeError(data.code || "http_" + response.status, data.message || "HTTP " + response.status, response.status);
      }
      return json;
    }

    async function listAccounts() {
      try {
        var accounts = await api("GET", "/list-accounts");
        return Array.isArray(accounts) ? accounts : [];
      } catch (e) {
        return [];
      }
    }
    function sessionData(user, accounts) {
      return {
        user: user ? { id: user.id || "", name: user.name || "", email: user.email || "" } : null,
        accounts: (accounts || []).map(function (a) {
          return { providerId: a.providerId || a.provider_id || "" };
        }),
      };
    }
    async function getSession() {
      return await api("GET", "/get-session");
    }

    function waitForOAuthPopup(targetPopup, mode) {
      return new Promise(function (resolve, reject) {
        if (!targetPopup) {
          reject(makeError("popup_blocked", "Popup blocked", 0));
          return;
        }
        var settled = false;
        var pollId = 0;
        var timeoutId = 0;
        function cleanup() {
          settled = true;
          window.removeEventListener("message", onMessage);
          if (pollId) clearInterval(pollId);
          if (timeoutId) clearTimeout(timeoutId);
        }
        function finish(error) {
          if (settled) return;
          cleanup();
          if (error) reject(error);
          else resolve(true);
        }
        function onMessage(event) {
          if (event.origin !== window.location.origin) return;
          var data = event.data || {};
          if (data.type !== "ratix-auth:oauth-complete") return;
          if (data.mode && data.mode !== mode) return;
          if (data.ok) {
            try {
              targetPopup.close();
            } catch (e) {}
            finish(null);
          } else {
            finish(makeError(data.error || "google_error", data.message || "", 0));
          }
        }
        window.addEventListener("message", onMessage);
        pollId = setInterval(function () {
          try {
            if (targetPopup.closed) finish(makeError("popup_closed", "Popup closed", 0));
          } catch (e) {}
        }, 500);
        timeoutId = setTimeout(function () {
          try {
            targetPopup.close();
          } catch (e) {}
          finish(makeError("popup_timeout", "Popup timeout", 0));
        }, 180000);
      });
    }

    async function restore() {
      var session = await getSession();
      if (!session || !session.user) return null;
      var accounts = await listAccounts();
      return sessionData(session.user, accounts);
    }
    async function register(data) {
      var response = await api("POST", "/sign-up/email", {
        name: data.name || "",
        email: data.email || "",
        password: data.password || "",
      });
      if (!response || !response.user) throw makeError("signup_failed", "No user", 0);
      return sessionData(response.user, [{ providerId: "credential" }]);
    }
    async function login(data) {
      var response = await api("POST", "/sign-in/email", {
        email: data.email || "",
        password: data.password || "",
      });
      if (!response || !response.user) throw makeError("login_failed", "No user", 0);
      var accounts = await listAccounts();
      return sessionData(response.user, accounts);
    }
    async function googleLogin() {
      if (!popup) throw makeError("popup_blocked", "Popup blocked", 0);
      var callback = loginCallbackUrl();
      try {
        var response = await api("POST", "/sign-in/social", {
          provider: "google",
          callbackURL: callback,
          errorCallbackURL: callback,
        });
        if (!response || !response.url) throw makeError("google_error", "No auth URL", 0);
        if (popup.closed) throw makeError("popup_closed", "Popup closed", 0);
        popup.location.href = response.url;
        await waitForOAuthPopup(popup, "login");
        var session = await getSession();
        if (!session || !session.user) throw makeError("session_not_found", "No session", 0);
        var accounts = await listAccounts();
        return sessionData(session.user, accounts);
      } catch (e) {
        try {
          if (popup && !popup.closed) popup.close();
        } catch (closeError) {}
        throw e;
      }
    }
    async function linkGoogle() {
      if (!popup) throw makeError("popup_blocked", "Popup blocked", 0);
      var callback = linkCallbackUrl();
      try {
        var response = await api("POST", "/link-social", {
          provider: "google",
          callbackURL: callback,
          errorCallbackURL: callback,
        });
        if (!response || !response.url) throw makeError("google_error", "No auth URL", 0);
        if (popup.closed) throw makeError("popup_closed", "Popup closed", 0);
        popup.location.href = response.url;
        await waitForOAuthPopup(popup, "link");
        var session = await getSession();
        if (!session || !session.user) throw makeError("session_not_found", "No session", 0);
        var accounts = await listAccounts();
        return sessionData(session.user, accounts);
      } catch (e) {
        try {
          if (popup && !popup.closed) popup.close();
        } catch (closeError) {}
        throw e;
      }
    }
    async function logout() {
      await api("POST", "/sign-out", {});
      return {};
    }

    function send(message) {
      try {
        if (typeof SendMessage === "function") {
          SendMessage("AuthService", "OnJsAuthResult", JSON.stringify(message));
        }
      } catch (e) {
        console.error("[RATIX] No se pudo responder a Unity:", e);
      }
    }

    var task;
    if (kind === "restore") task = restore();
    else if (kind === "register") task = register(payload);
    else if (kind === "login") task = login(payload);
    else if (kind === "googleLogin") task = googleLogin();
    else if (kind === "linkGoogle") task = linkGoogle();
    else if (kind === "logout") task = logout();
    else {
      send({ id: requestId, ok: false, kind: kind, error: makeError("unknown_kind", kind, 0) });
      return;
    }

    Promise.resolve(task)
      .then(function (data) {
        send({ id: requestId, ok: true, kind: kind, data: data === undefined ? {} : data });
      })
      .catch(function (error) {
        send({ id: requestId, ok: false, kind: kind, error: normalizeError(error) });
      });
  },
});
