import { defineConfig } from "@neon/config/v1";

// RATIX — backend de cuentas.
// Neon Auth (Managed Better Auth) guarda usuarios, cuentas y sesiones en el
// esquema `neon_auth` de la base de datos del branch. No hay más servicios
// declarados porque la app (WebGL) habla directo con el Auth service.
export default defineConfig({
  auth: true,

  branch: (branch) => {
    if (branch.isDefault) {
      // Default branch: no overrides, uses project defaults
      return {};
    }
    if (!branch.exists) {
      // New non-default branches: auto-expire
      // Run `neon checkout <name>` to create a new branch with these settings
      return { ttl: "7d" };
    }
    // Existing branch: no changes
    return {};
  },
});
