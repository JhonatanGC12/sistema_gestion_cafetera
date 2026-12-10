# Protección de ramas y enlace Jira ↔ GitHub (SDGCC-66 y SDGCC-67)

Esto se configura **en la interfaz de GitHub** (no es código). Lo hace quien administra el repositorio
(`JhonatanGC12`). Guardar capturas de pantalla como evidencia para la rúbrica.

## 1. Proteger `develop` y `main` (SDGCC-66)

`Settings → Branches → Add branch ruleset` (o *Add classic branch protection rule*), una para `develop` y otra para `main`:

| Opción | Valor |
|---|---|
| Require a pull request before merging | ✅ activado |
| Required approvals | 1 (el revisor debe ser de otro rol) |
| Dismiss stale approvals when new commits are pushed | ✅ |
| Require status checks to pass before merging | ✅ → agregar **`Compilar y probar`** |
| Require branches to be up to date before merging | ✅ |
| Block force pushes / Restrict deletions | ✅ |
| Do not allow bypassing the above settings | ✅ (incluye a administradores) |

> El check **`Compilar y probar`** solo aparece en la lista después de que el workflow `CI` haya corrido
> al menos una vez (haz un push o abre un PR primero).

`main` solo recibe fusiones desde `develop` (flujo `main ← develop ← feature/SDGCC-NN`).

**Rama por defecto:** en `Settings → General → Default branch` dejar `develop` para que los PR se abran contra
`develop` y no contra `main` por error.

## 2. Plantilla de PR (SDGCC-67)

`.github/pull_request_template.md` ya está en el repositorio: GitHub la carga sola en cada PR nuevo.

## 3. Enlace Jira ↔ GitHub (SDGCC-67)

1. En Jira: `Apps → Explore more apps → GitHub for Jira` → instalar y conectar la organización/cuenta de GitHub.
2. Autorizar el repositorio `sistema_gestion_cafetera`.
3. Convención para que Jira enlace solo: la **clave** `SDGCC-NN` debe aparecer en el nombre de la rama,
   en cada mensaje de commit y en el título del PR. Ejemplo:
   - rama: `feature/SDGCC-88-notificaciones-despachar`
   - commit: `feat(SDGCC-88): registrar INotificacionService en Program.cs`
   - PR: `SDGCC-88 Notificaciones: servicio y POST /despachar`
4. Verificar: abrir la subtarea en Jira → panel **Desarrollo** muestra la rama, los commits y el PR.

## 4. Comprobación (SDGCC-69, Calidad)

Ver `docs/PUERTA_DE_CALIDAD.md`.
