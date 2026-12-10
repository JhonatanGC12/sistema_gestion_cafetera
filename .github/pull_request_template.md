## Subtarea de Jira
<!-- Enlace o clave. Ej.: SDGCC-88 -->
Jira: SDGCC-

## ¿Qué cambia y por qué?
<!-- 2-4 líneas. Qué se hizo y qué requisito (RF / RN / RNF / CA) cubre. -->

## Tipo de cambio
- [ ] Funcionalidad nueva
- [ ] Corrección de defecto
- [ ] Pruebas / CI / documentación

## Definition of Done
- [ ] Compila y **todas** las pruebas pasan en CI (check "Compilar y probar" en verde)
- [ ] Agregué o actualicé pruebas para este cambio
- [ ] Criterio de aceptación verificado por Calidad (QA): _nombre y fecha_
- [ ] Si cambié entidades/`AppDbContext`: incluí la migración (una sola por PR) y la probé con `dotnet ef database update`
- [ ] Sin secretos en el código (tokens de Meta, `.env`, `appsettings.Local.json`)
- [ ] La rama sigue el estándar `feature/SDGCC-NN-descripcion` y los commits `feat(SDGCC-NN): ...`

## Revisión
<!-- El revisor debe ser de OTRO rol (Backend ↔ Datos/Calidad ↔ Integración). -->
Revisor asignado:

## Cómo probarlo
<!-- Comandos o llamadas a la API (.http) para reproducir. -->
