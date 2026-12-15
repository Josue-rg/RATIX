# Cuentas (Neon Auth)

Sistema de cuentas de RATIX: registro e inicio de sesión con **correo y contraseña**,
inicio con **Google** y opción **Vincular cuenta** en los Ajustes del lobby para
que una misma cuenta pueda entrar por ambas vías.

## Arquitectura

```
RATIX WebGL (navegador)
   │  fetch con cookies de sesión (credentials: include)
   ▼
Neon Auth · Managed Better Auth
   │  https://ep-tiny-sunset-…neonauth.c-11.us-east-1.aws.neon.tech/neondb/auth
   ▼
Postgres (Neon) · esquema neon_auth
```

- **No hay backend propio**: el WebGL habla directo con el servicio **Neon Auth**
  del branch `production` (proyecto `RATIX`, `holy-dawn-01062272`).
- La contraseña de Postgres **no** está en el cliente ni en el repositorio
  (vive solo en `.env.local`, ignorado por git).
- Archivos de configuración pública (URL del Auth, sin secretos):
  - `Assets/WebGLTemplates/RATIX/TemplateData/ratix-auth-config.js` (WebGL)
  - `Assets/RATIX/Resources/Auth/neon-auth.json` (respaldo para Play Mode en el Editor)
- Lo que se guarda en la base de datos es solo lo necesario para autenticar:
  - `neon_auth.user`: `id`, `name` (nombre), `email`, fechas y estado de la cuenta.
    No se usa imagen ni datos extra.
  - `neon_auth.account`: la cuenta `credential` (contraseña **hasheada** por Neon
    Auth) y/o la cuenta `google` cuando se vincula.
  - `neon_auth.session`, `neon_auth.verification`, `neon_auth.jwks`: sesiones y
    claves del servicio (las gestiona Neon Auth).
- `neon.ts` declara solo `auth: true`; el proyecto Neon aporta Postgres.

## Flujos

| Acción | Qué ocurre |
|---|---|
| **Crear cuenta** | Botón `CREATE ACCOUNT` del login → campos Nombre, Correo, Contraseña (mín. 8) → `POST /sign-up/email` → sesión iniciada y entrada al lobby. |
| **Iniciar sesión** | Correo + contraseña → `POST /sign-in/email`. |
| **Continuar con Google** | `POST /sign-in/social` → popup de Google → callback en `TemplateData/auth-callback.html` → `GET /get-session` → entrada al lobby. |
| **Vincular cuenta** | Ajustes del lobby ▸ sección `ACCOUNT` ▸ `LINK ACCOUNT` → `POST /link-social` (requiere sesión) → popup de Google → la cuenta de Google queda asociada al usuario actual → se puede entrar con correo/contraseña o con Google. |
| **Restaurar sesión** | Al abrir el login se llama a `GET /get-session`; si la cookie sigue activa, entra directo al lobby. |
| **Invitado** | `PLAY AS GUEST` entra sin cuenta (solo local). En Ajustes la sección de cuenta aparece deshabilitada con el aviso correspondiente. |
| **Cerrar sesión** | `AuthService.SignOut()` → `POST /sign-out` (método disponible; no hay botón en la UI todavía). |

Todos los endpoints son los de Neon Auth (Managed Better Auth) y se probaron
contra el branch real; los errores se traducen con claves de localización
(`login.error_*`, `settings.account.*` en `en.json` y `es.json`).

## Archivos

| Archivo | Función |
|---|---|
| `Assets/Plugins/WebGL/RATIXAuth.jslib` | Puente JS de WebGL: fetch a Neon Auth con cookies, popup de Google, `postMessage` con la ventana principal y `SendMessage` de vuelta a Unity. |
| `Assets/RATIX/Scripts/Auth/AuthService.cs` | Estado de la cuenta (`CurrentUser`, `IsGuest`, `HasPassword`, `HasGoogle`), métodos `RestoreSession/Register/Login/LoginWithGoogle/LinkGoogle/SignOut/ContinueAsGuest` y cliente HTTP para Play Mode en el Editor. |
| `Assets/RATIX/Scripts/LoginScreen.cs` | Pantalla de acceso: modos iniciar sesión / crear cuenta, validaciones, Google, invitado y restauración de sesión. |
| `Assets/RATIX/Scripts/Auth/SettingsAccountSection.cs` | Sección `ACCOUNT` del modal de Ajustes: usuario, estado de Google, botón `LINK ACCOUNT` y mensajes. |
| `Assets/RATIX/Editor/RATIXAccountUI.cs` | Menú `RATIX ▸ UI ▸ Preparar cuentas (Lobby)`: crea `AuthService`, añade el campo Nombre al login y la sección de cuenta al `SettingsModal` real (`LobbyCanvas/SettingsModal`). Clona estilos existentes. |
| `Assets/WebGLTemplates/RATIX/TemplateData/auth-callback*.html` + `auth-callback.js` | Página de retorno del popup de Google (modo login y modo link). |
| `neon.ts`, `package.json`, `tsconfig.json`, `scripts/verify-auth.ts` | Configuración de Neon y verificación end-to-end. |

## Neon (CLI y pruebas)

```bash
npm install
npm run build       # tsc --noEmit (neon.ts + scripts)
npm run test:auth   # prueba real contra Neon Auth y Postgres; crea y borra un usuario temporal
npm run deploy      # neon deploy: aplica neon.ts y sincroniza variables
```

`scripts/verify-auth.ts` comprueba 15 cosas: sesión vacía, registro, cookie,
restauración de sesión, JWT verificado contra `NEON_AUTH_JWKS_URL`, cuentas
vinculadas, contraseña incorrecta, correo duplicado, login, URL de
`/link-social`, URL de `/sign-in/social`, fila en `neon_auth.user`, contraseña
hasheada en `neon_auth.account`, y cierre de sesión. Al terminar elimina el
usuario de prueba con `neon neon-auth user delete`.

Dominios confiables de Neon Auth: `https://josue-rg.github.io` (GitHub Pages).
Los puertos `localhost` están preaprobados para desarrollo.

## Google OAuth

- En desarrollo se usa el proveedor **Google con claves compartidas de Neon**
  (`shared`), que ya viene activo. Sirve para probar; la pantalla de Google
  muestra la marca de Neon y **no debe usarse en producción** según Neon.
- Para producción, crear un cliente OAuth propio en Google Cloud Console
  (tipo *Web application*), registrar el redirect URI que indique Neon y
  actualizar el proveedor:

  ```bash
  neon neon-auth oauth-provider update --provider-id google \
    --oauth-client-id <CLIENT_ID> --oauth-client-secret <CLIENT_SECRET>
  ```

  (El CLI/consola de Neon muestra la URL exacta de callback del branch.)
- El flujo de Google usa una ventana popup y una petición `fetch` con cookies
  desde el origen de la app hacia el dominio de Neon Auth. Requiere que el
  navegador permita cookies de terceros para ese dominio (Chrome/Edge por
  defecto; navegadores con bloqueo estricto pueden rechazarlo y mostrar el
  error correspondiente).
- En el Editor (Play Mode) solo funcionan correo/contraseña; Google y
  vincular responden con el aviso de que está disponible en WebGL.

## Verificación realizada

- `npm run build`: OK (`tsc --noEmit`).
- `npm run test:auth`: **15/15** comprobaciones contra Neon Auth y Postgres reales
  (usuario temporal eliminado al terminar).
- **Play Mode (Editor):** registro, login, error de contraseña, restauración de
  sesión, invitado y cambio de idioma a español.
- **WebGL** (build servido en local y probado con Chromium): creación de cuenta
  desde la UI (`POST /sign-up/email` 200), sección `ACCOUNT` en Ajustes con el
  usuario creado, `LINK ACCOUNT` abre el popup de Google (`POST /link-social`
  200) y `CONTINUE WITH GOOGLE` abre la autorización (`POST /sign-in/social`
  200).
- **Páginas de callback** (`auth-callback.html` / `auth-callback-link.html`):
  mensajes de error y de sesión ausente verificados con `postMessage`.
- **Puente JS** (`RATIXAuth.jslib`): 12/12 en una simulación con `fetch` real y
  popup simulado.
- **Pendiente de prueba manual:** completar el consentimiento de Google con una
  cuenta real (el entorno automatizado no tiene cuenta de Google). Con las
  claves compartidas de desarrollo, la pantalla de Google muestra la marca de
  Neon.

## Sugerencias (no implementadas)

- Botón **Cerrar sesión** en Ajustes y **Desvincular Google**
  (`/unlink-account`).
- Verificación de correo y **recuperar contraseña** (Neon Auth lo soporta;
  requiere configurar SMTP propio para producción).
- Cambio de nombre/contraseña desde el perfil.
- Límite de intentos / protección ante fuerza bruta en el login.
- Cuenta invitado persistente (hoy es solo local y no se puede vincular).
- Reemplazar las claves compartidas de Google por credenciales propias antes
  de abrir el juego al público.
