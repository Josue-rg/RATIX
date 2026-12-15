// Página de retorno del OAuth de Neon Auth (Google).
// Se abre como popup desde Unity, comprueba la sesión y avisa a la ventana
// principal con postMessage. El modo ("login" o "link") lo define cada HTML.
(function () {
  "use strict";

  var mode = window.RATIX_AUTH_MODE || "login";
  var messageEl = document.getElementById("ratix-auth-message");
  var config = window.RATIX_AUTH_CONFIG || {};
  var baseUrl = String(config.baseUrl || "").replace(/\/+$/, "");

  function show(text) {
    if (messageEl) messageEl.textContent = text;
  }

  function notify(ok, error, detail) {
    try {
      if (window.opener && !window.opener.closed) {
        window.opener.postMessage(
          {
            type: "ratix-auth:oauth-complete",
            mode: mode,
            ok: ok,
            error: error || "",
            message: detail || ""
          },
          window.location.origin
        );
      }
    } catch (e) {
      // Sin opener: se queda el mensaje visible.
    }
  }

  async function run() {
    var params = new URLSearchParams(window.location.search || "");
    var hash = new URLSearchParams(String(window.location.hash || "").replace(/^#/, ""));
    var error = params.get("error") || hash.get("error");
    var errorDescription = params.get("error_description") || hash.get("error_description") || "";

    if (error) {
      notify(false, error, errorDescription);
      show("No se pudo completar la operación con Google. Puedes cerrar esta ventana y volver a intentarlo.");
      return;
    }

    if (!baseUrl) {
      notify(false, "missing_config", "Falta RATIX_AUTH_CONFIG.baseUrl");
      show("La autenticación no está configurada.");
      return;
    }

    try {
      var response = await fetch(baseUrl + "/get-session", {
        method: "GET",
        credentials: "include",
        headers: { Accept: "application/json" }
      });
      var data = null;
      if (response.ok) {
        data = await response.json();
      }
      if (data && data.user) {
        notify(true);
        show("Listo. Volviendo a RATIX…");
        setTimeout(function () {
          try {
            window.close();
          } catch (e) {}
        }, 350);
      } else {
        notify(false, "session_not_found", "");
        show("No se pudo recuperar la sesión. Cierra esta ventana y vuelve a intentarlo.");
      }
    } catch (e) {
      notify(false, "network_error", String((e && e.message) || e));
      show("Error de conexión. Cierra esta ventana y vuelve a intentarlo.");
    }
  }

  run();
})();
