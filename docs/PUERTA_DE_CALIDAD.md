# Comprobar que la puerta de calidad realmente bloquea (SDGCC-69)

Objetivo: demostrar que un PR con una prueba rota **no se puede fusionar**.

1. Crear una rama desde `develop`: `git checkout -b test/SDGCC-69-puerta-de-calidad`.
2. Agregar este archivo `Tests/PuertaDeCalidadTemporal.cs` (SOLO en esta rama, nunca en `develop`):

   ```csharp
   using Xunit;

   namespace sistema_gestion_cafetera.Tests
   {
       public class PuertaDeCalidadTemporal
       {
           [Fact]
           public void DebeFallar_ParaComprobarQueCIBloquea()
           {
               Assert.True(false, "Prueba rota a propósito (SDGCC-69).");
           }
       }
   }
   ```
3. `git add . && git commit -m "test(SDGCC-69): prueba rota a proposito" && git push -u origin HEAD`.
4. Abrir un PR hacia `develop`. **Capturar pantalla**: el check `Compilar y probar` en rojo y el botón
   *Merge* deshabilitado ("Merging is blocked").
5. Cerrar el PR **sin fusionar** y borrar la rama.
6. Repetir el paso 4 con un PR sano: check en verde y *Merge* habilitado (segunda captura).
7. Adjuntar ambas capturas a la subtarea SDGCC-69 en Jira.
