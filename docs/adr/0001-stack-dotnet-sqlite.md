# 0001 · Backend en C#/.NET con SQLite y Entity Framework Core

**Estado:** Aceptada

## Contexto
El proyecto exige una API REST que registre cultivos, calcule un calendario y envíe avisos. El equipo cursa Ingeniería de Sistemas y el documento de stack del 26 de octubre de 2026 fijó la tecnología antes del Sprint 1. La aplicación es un piloto con pocos usuarios y debe poder correrse en el computador de cualquier integrante.

## Decisión
ASP.NET Core Web API sobre .NET 10 (versión del SDK fijada en `global.json`), SQLite como base de datos y Entity Framework Core con migraciones. Pruebas con xUnit dentro del mismo proyecto.

## Consecuencias
- Nada que instalar aparte del SDK: la base es un archivo (`sistema_cafetero.db`, ignorado por Git) que cada quien crea desde las migraciones.
- El CI usa exactamente la versión del SDK del equipo.
- SQLite no atiende bien muchos usuarios simultáneos: para producción habría que cambiar de motor. EF Core hace ese cambio acotado a `Infrastructure`.
