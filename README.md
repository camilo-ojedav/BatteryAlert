# BatteryAlert

`BatteryAlert` es una aplicación de escritorio para Windows (WinForms, .NET 8) que se ejecuta en la bandeja del sistema y muestra alertas de carga de batería configurables.

## Qué hace

- Muestra un icono en la barra de tareas con el **porcentaje de batería**.
- Cambia color del icono según estado de carga:
  - Rojo: batería baja sin cargador.
  - Amarillo: rango intermedio.
  - Verde: batería alta.
- Detecta cambios de batería/energía usando notificaciones del sistema (`RegisterPowerSettingNotification`).
- Lanza alerta verde al 100% y alertas personalizadas por porcentaje.

## Funcionalidades principales

- Menú contextual del icono:
  - `Configuraciones`
  - `Alertas`
  - `Salir`
- Ventana **Configuraciones**:
  - Tamaño de fuente de alertas.
  - Reglas de cierre para alerta 100% y otras alertas.
  - Posición de alerta (grilla 3x3).
  - Selección de pantalla(s) para mostrar alertas.
  - Botón para identificar pantallas.
  - Previsualización de alerta normal y de 100%.
- Ventana **Alertas**:
  - Lista de porcentajes activos con habilitar/deshabilitar.
  - Eliminar alertas (excepto 100%).
  - Añadir nuevas alertas y ordenarlas automáticamente.
  - Deslizador de 2 puntos para definir umbrales de color (rojo/amarillo/verde).

## Opciones de desarrollador (solo IDE)

Cuando ejecutas desde el IDE con depuración adjunta:

- `Lanzar alerta del 100%`
- `Comprobar funcionamiento de detección de batería` (TEST 2)
- `Reiniciar configuraciones`
- `Reiniciar alertas` (deja solo la de 100%)

Estas opciones no se muestran en el ejecutable final normal.

## Persistencia de configuraciones y alertas

El estado se guarda automáticamente en `BatteryAlertState.json`:

- En ejecución desde IDE (debug): en la **raíz del proyecto**.
- En ejecutable compilado: en `C:\BatteryAlertState.json`.

> Recomendado: no versionar este archivo en Git (es estado local).

## Ejecutables (Releases)

Los ejecutables precompilados (`.exe`) se publican en la sección **Releases** del repositorio.

## Requisitos para desarrollo

- Windows 10/11
- .NET 8 SDK
- Visual Studio 2022 (recomendado) con carga de trabajo de escritorio .NET

## Ejecutar en local

```powershell
dotnet restore
dotnet run --project .\BatteryAlert.csproj
```

## Publicar `.exe` standalone (sin instalador)

```powershell
dotnet publish .\BatteryAlert.csproj -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true /p:PublishTrimmed=false /p:DebugType=None /p:DebugSymbols=false
```

Salida:

`.\bin\Release\net8.0-windows\win-x64\publish\BatteryAlert.exe`

## Personalizar el comando de compilación/publicación

Puedes adaptar estas partes según tu necesidad:

- `-c Release`:
  - `Release` para distribución.
  - `Debug` para pruebas rápidas.
- `-r win-x64`:
  - `win-x64` (PC 64-bit común),
  - `win-arm64` (ARM),
  - `win-x86` (32-bit).
- `--self-contained true`:
  - `true`: incluye runtime .NET (más grande, no requiere .NET instalado).
  - `false`: más liviano, requiere runtime .NET en el equipo destino.
- `/p:PublishSingleFile=true`:
  - `true`: genera un solo `.exe`.
  - `false`: genera varios archivos.
- `/p:PublishTrimmed=false`:
  - `false` recomendado para WinForms (evita recortes agresivos).
  - `true` reduce tamaño, pero puede romper comportamiento si no se prueba bien.

Ejemplo alternativo (más liviano, requiere .NET instalado):

```powershell
dotnet publish .\BatteryAlert.csproj -c Release -r win-x64 --self-contained false /p:PublishSingleFile=true
```
