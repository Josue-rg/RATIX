/**
 * Verificación end-to-end de las cuentas de RATIX contra Neon Auth.
 *
 * Uso: npm run test:auth
 * Lee NEON_AUTH_BASE_URL, NEON_AUTH_JWKS_URL y DATABASE_URL_UNPOOLED de .env.local.
 * Crea un usuario temporal, prueba todo el flujo y lo borra al terminar.
 */
import { execSync } from "node:child_process";
import { createRemoteJWKSet, jwtVerify } from "jose";
import { Pool } from "pg";

process.loadEnvFile(".env.local");

const baseUrl = requireEnv("NEON_AUTH_BASE_URL");
const jwksUrl = requireEnv("NEON_AUTH_JWKS_URL");
const databaseUrl = process.env.DATABASE_URL_UNPOOLED ?? requireEnv("DATABASE_URL");

const PROD_ORIGIN = "https://josue-rg.github.io";
const LOCAL_ORIGIN = "http://localhost:8000";
const CALLBACK_URL = `${PROD_ORIGIN}/RATIX/TemplateData/auth-callback.html`;
const SESSION_COOKIE = "__Secure-neon-auth.session_token";

const stamp = Date.now();
const email = `ratix.e2e.${stamp}@example.com`;
const password = "RatixTest!2026";
const name = "RATIX E2E";

let passed = 0;
let failed = 0;
let userId = "";

type Json = Record<string, unknown> | unknown[] | null;

interface CallResult {
  status: number;
  json: Json;
  cookie: string;
  raw: string;
}

interface CallOptions {
  body?: Record<string, unknown>;
  cookie?: string;
  origin?: string;
}

function requireEnv(key: string): string {
  const value = process.env[key];
  if (!value) throw new Error(`Falta ${key} en .env.local`);
  return value;
}

function check(label: string, condition: boolean, detail = ""): void {
  if (condition) {
    passed++;
    console.log(`[PASS] ${label}${detail ? " — " + detail : ""}`);
  } else {
    failed++;
    console.log(`[FAIL] ${label}${detail ? " — " + detail : ""}`);
  }
}

function readCookie(response: Response): string {
  const headers = response.headers as Headers & { getSetCookie?: () => string[] };
  const cookies = headers.getSetCookie ? headers.getSetCookie() : [response.headers.get("set-cookie") ?? ""];
  for (const raw of cookies) {
    const pair = raw.split(";")[0]?.trim() ?? "";
    if (pair.startsWith(SESSION_COOKIE + "=")) return pair;
  }
  return "";
}

async function call(method: string, path: string, options: CallOptions = {}): Promise<CallResult> {
  const headers: Record<string, string> = {
    Origin: options.origin ?? PROD_ORIGIN,
    "Content-Type": "application/json",
  };
  if (options.cookie) headers.Cookie = options.cookie;

  const response = await fetch(baseUrl + path, {
    method,
    headers,
    body: options.body ? JSON.stringify(options.body) : undefined,
  });

  const raw = await response.text();
  let json: Json = null;
  try {
    json = raw ? (JSON.parse(raw) as Json) : null;
  } catch {
    json = null;
  }
  return { status: response.status, json, cookie: readCookie(response), raw };
}

function asObject(value: unknown): Record<string, unknown> {
  return value && typeof value === "object" && !Array.isArray(value) ? (value as Record<string, unknown>) : {};
}

async function main(): Promise<void> {
  console.log(`Neon Auth: ${new URL(baseUrl).host}`);
  console.log(`Usuario de prueba: ${email}\n`);

  // 1. Sin cookie no hay sesión.
  const anonymous = await call("GET", "/get-session", { origin: LOCAL_ORIGIN });
  check("GET /get-session sin sesión devuelve null", anonymous.status === 200 && anonymous.json === null, `status ${anonymous.status}`);

  // 2. Registro con correo + contraseña (origen de producción, dominio confiable).
  const signup = await call("POST", "/sign-up/email", {
    origin: PROD_ORIGIN,
    body: { name, email, password },
  });
  const user = asObject(asObject(signup.json).user);
  userId = typeof user.id === "string" ? user.id : "";
  check("POST /sign-up/email crea la cuenta", signup.status === 200 && user.email === email && user.name === name, `status ${signup.status}, id ${userId || "?"}`);
  check("El registro devuelve cookie de sesión", signup.cookie.startsWith(SESSION_COOKIE + "="), signup.cookie ? "cookie presente" : "sin cookie");
  if (!signup.cookie || !userId) throw new Error("No se pudo continuar sin sesión/userId");

  // 3. La sesión se restaura con la cookie desde otro origen (localhost).
  const session = await call("GET", "/get-session", { origin: LOCAL_ORIGIN, cookie: signup.cookie });
  const sessionUser = asObject(asObject(session.json).user);
  check("GET /get-session restaura la sesión", session.status === 200 && sessionUser.id === userId, `status ${session.status}`);

  // 4. JWT + verificación contra el JWKS del branch.
  const token = await call("GET", "/token", { origin: LOCAL_ORIGIN, cookie: signup.cookie });
  const jwt = typeof asObject(token.json).token === "string" ? (asObject(token.json).token as string) : "";
  check("GET /token emite un JWT", token.status === 200 && jwt.split(".").length === 3, `status ${token.status}`);
  try {
    const jwks = createRemoteJWKSet(new URL(jwksUrl));
    const verified = await jwtVerify(jwt, jwks, { issuer: new URL(baseUrl).origin });
    check("El JWT verifica contra NEON_AUTH_JWKS_URL", verified.payload.sub === userId, `sub ${String(verified.payload.sub)}`);
  } catch (error) {
    check("El JWT verifica contra NEON_AUTH_JWKS_URL", false, String(error));
  }

  // 5. Cuentas vinculadas: solo credenciales (correo/contraseña) al inicio.
  const accounts = await call("GET", "/list-accounts", { origin: LOCAL_ORIGIN, cookie: signup.cookie });
  const accountList = Array.isArray(accounts.json) ? (accounts.json as Record<string, unknown>[]) : [];
  const providers = accountList.map((a) => String(a.providerId));
  check("GET /list-accounts muestra la cuenta de contraseña", accounts.status === 200 && providers.includes("credential"), providers.join(",") || "vacío");

  // 6. Contraseña incorrecta.
  const wrong = await call("POST", "/sign-in/email", { body: { email, password: "Incorrecta!999" } });
  check("Login con contraseña incorrecta falla", wrong.status === 401 && asObject(wrong.json).code === "INVALID_EMAIL_OR_PASSWORD", `status ${wrong.status}`);

  // 7. Correo duplicado.
  const duplicate = await call("POST", "/sign-up/email", { body: { name: "Otro", email, password } });
  check("Registro con correo duplicado falla", duplicate.status === 422 && asObject(duplicate.json).code === "USER_ALREADY_EXISTS_USE_ANOTHER_EMAIL", `status ${duplicate.status}`);

  // 8. Login correcto con correo + contraseña.
  const signin = await call("POST", "/sign-in/email", { body: { email, password } });
  const signinUser = asObject(asObject(signin.json).user);
  const signinCookie = signin.cookie || signup.cookie;
  check("POST /sign-in/email inicia sesión", signin.status === 200 && signinUser.id === userId, `status ${signin.status}`);

  // 9. Iniciar vinculación con Google (link-social) desde la sesión activa.
  const link = await call("POST", "/link-social", {
    origin: PROD_ORIGIN,
    cookie: signinCookie,
    body: { provider: "google", callbackURL: CALLBACK_URL, errorCallbackURL: CALLBACK_URL },
  });
  const linkUrl = asObject(link.json).url;
  let linkRedirect = "";
  try {
    linkRedirect = new URL(String(linkUrl)).searchParams.get("redirect_uri") ?? "";
  } catch {
    linkRedirect = "";
  }
  check(
    "POST /link-social devuelve la URL de Google",
    link.status === 200 && typeof linkUrl === "string" && String(linkUrl).startsWith("https://accounts.google.com/") && linkRedirect.includes("/callback/google"),
    `status ${link.status}, redirect_uri ${linkRedirect || "?"}`,
  );

  // 10. Iniciar sesión con Google (sign-in/social) sin sesión.
  const social = await call("POST", "/sign-in/social", {
    origin: PROD_ORIGIN,
    body: { provider: "google", callbackURL: CALLBACK_URL, errorCallbackURL: CALLBACK_URL },
  });
  const socialUrl = asObject(social.json).url;
  check(
    "POST /sign-in/social devuelve la URL de autorización",
    social.status === 200 && typeof socialUrl === "string" && String(socialUrl).startsWith("https://"),
    `status ${social.status}`,
  );

  // 11. Persistencia real en Postgres (tablas de neon_auth).
  const pool = new Pool({ connectionString: databaseUrl, max: 1 });
  try {
    const userRow = await pool.query<{ id: string; name: string; email: string }>(
      'SELECT id, name, email FROM neon_auth."user" WHERE id = $1',
      [userId],
    );
    const accountRow = await pool.query<{ provider_id: string; password: string | null }>(
      'SELECT "providerId" AS provider_id, password FROM neon_auth.account WHERE "userId" = $1',
      [userId],
    );
    const row = userRow.rows[0];
    const credential = accountRow.rows.find((r) => r.provider_id === "credential");
    check(
      "Usuario guardado en neon_auth.user (Postgres)",
      !!row && row.email === email && row.name === name,
      row ? `id ${row.id}` : "no encontrado",
    );
    check(
      "Contraseña guardada con hash en neon_auth.account",
      !!credential?.password && credential.password !== password,
      credential?.password ? `${credential.password.slice(0, 7)}… (${credential.password.length} chars)` : "sin cuenta credential",
    );
  } finally {
    await pool.end();
  }

  // 12. Cerrar sesión.
  const signout = await call("POST", "/sign-out", { origin: PROD_ORIGIN, cookie: signinCookie, body: {} });
  const after = await call("GET", "/get-session", { origin: LOCAL_ORIGIN, cookie: signinCookie });
  check("POST /sign-out cierra la sesión", signout.status === 200 && after.json === null, `signout ${signout.status}, sesión ${after.json === null ? "null" : "activa"}`);
}

async function cleanup(): Promise<void> {
  if (!userId) return;
  try {
    execSync(`neon neon-auth user delete ${userId}`, { shell: process.platform === "win32" ? "cmd.exe" : "/bin/sh", stdio: "pipe" });
    console.log(`\nUsuario de prueba eliminado: ${userId}`);
  } catch (error) {
    console.warn(`\nNo se pudo eliminar el usuario de prueba ${userId}: ${String(error)}`);
  }
}

main()
  .catch((error) => {
    failed++;
    console.error(`\n[FAIL] Excepción: ${String(error)}`);
  })
  .finally(async () => {
    await cleanup();
    console.log(`\nResultado: ${passed} OK, ${failed} fallos`);
    process.exit(failed > 0 ? 1 : 0);
  });


