# Guía de Inicialización: Entorno y Base de Datos SQLite

Esta guía detalla los pasos que cada miembro del equipo debe seguir al clonar el repositorio u obtener la rama de desarrollo por primera vez, para garantizar que la base de datos local se genere correctamente y el proyecto quede 100% operativo.

## ¿Por qué debo hacer esto?
Por motivos de seguridad y buenas prácticas, el archivo físico de la base de datos (`sistema_cafetero.db`) está ignorado en Git (vía `.gitignore`). Cada desarrollador debe construir su propia instancia local de la base de datos a partir de las migraciones (código) compartidas en el repositorio.

---

## Paso a Paso

### 1. Obtener la rama actualizada
Asegúrate de estar en la rama correcta y tener los últimos cambios del repositorio remoto < rama > es una rama donde ya se implementó la base de datos:
```bash
git fetch
git checkout <rama>
git pull origin <rama>
```

### 2. Instalar las herramientas de Entity Framework (Solo la primera vez)
Si es tu primera vez trabajando con Entity Framework Core por consola en esta máquina, necesitas instalar las herramientas globales de .NET. Abre tu terminal y ejecuta:
```bash
dotnet tool install --global dotnet-ef
```
*(Si ya lo tienes instalado pero está desactualizado, usa `dotnet tool update --global dotnet-ef`)*

### 3. Compilar el proyecto
Antes de generar la base de datos, asegúrate de que el proyecto compila correctamente y de restaurar los paquetes NuGet (como los conectores de SQLite). En la raíz del proyecto, ejecuta:
```bash
dotnet build
```
Deberías ver un mensaje de "Build succeeded" (Compilación correcta).

### 4. Generar la Base de Datos Local (CRÍTICO)
Este es el paso más importante. Para traducir las migraciones del código a tu archivo físico de SQLite, ejecuta:
```bash
dotnet ef database update
```
**Validación:** Al finalizar este comando, debes ver un nuevo archivo llamado `sistema_cafetero.db` en la carpeta raíz del proyecto (junto a `Program.cs`). 

### 5. Ejecutar el proyecto
Una vez que el archivo `.db` existe, el proyecto está completamente operativo. Puedes iniciarlo desde Visual Studio (botón de "Play") o desde la consola con:
```bash
dotnet run
```

---

## Solución de Problemas Frecuentes

* **Error: "No executable found matching command dotnet-ef"**
  * **Solución:** Te saltaste el Paso 2. Instala la herramienta global con `dotnet tool install --global dotnet-ef`.
* **Error: "SQLite Error 1: 'no such table'" al probar la API**
  * **Solución:** La base de datos existe pero está vacía porque no aplicaste las migraciones. Detén el proyecto y ejecuta el Paso 4 (`dotnet ef database update`).
* **Visual Studio muestra errores en las dependencias (Iconos amarillos)**
  * **Solución:** Haz clic derecho en la Solución y selecciona "Restaurar paquetes NuGet", luego reconstruye el proyecto.

## Herramientas Recomendadas
Para visualizar los datos directamente en SQLite sin pasar por la API, recomendamos instalar la extensión **"SQLite Viewer"** en Visual Studio Code o descargar **"DB Browser for SQLite"**. Solo debes arrastrar el archivo `sistema_cafetero.db` hacia el programa para ver las tablas.