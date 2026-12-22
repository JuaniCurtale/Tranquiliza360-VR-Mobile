# Tranquiliza360 VR Mobile

Aplicación de realidad virtual móvil para Android, pensada para adultos mayores y niños acompañados por un supervisor. La persona elige escenarios de calma mirando esferas y manteniendo la mirada durante unos segundos.

## Qué hace

- Muestra una pantalla de bienvenida con una práctica de mirada antes de entrar al menú.
- Presenta tres escenarios: **Playa**, **Costa/Bosque** y **Cielo Estrellado**.
- Cada escenario cambia el skybox y reproduce un audio.
- La selección se hace con la mirada: un rayo desde la cámara y 2 segundos de espera.
- Una esfera naranja (`BotonMenu`) permite volver al menú; se crea automáticamente si no existe.
- Registra la telemetría del dispositivo y las acciones del usuario en dos CSV, y los sube a Google Drive al cerrar la sesión o pasarla a segundo plano.

## Requisitos

- Unity **6000.6.0f1** con el módulo de compilación Android.
- Teléfono Android con giroscopio (probado en un moto g24).
- Un Apps Script de Google publicado como aplicación web para recibir los CSV. La URL se configura en `Assets/DriveUploader.cs`.

## Cómo abrirlo y probarlo

1. Abrir el proyecto en Unity 6000.6.0f1.
2. Abrir la escena `Assets/Scenes/SampleScene.unity`.
3. Presionar **Play** en el editor. Como no hay giroscopio, se activa el control con arrastre del mouse.
4. Para Android, usar el menú **Build > Build Android APK** o **Build > Build Android Debug APK**.
   - Salida: `Builds/Tranquiliza360.apk` y `Builds/Tranquiliza360-debug.apk`.
   - Los APK no se suben al repositorio (están en `.gitignore`).
   - `Assets/Editor/BuildAndroid.cs` también permite compilar en modo batch con `-executeMethod BuildAndroid.Build`.

## Controles

| Acción | Cómo se hace |
|---|---|
| Completar la bienvenida | Mirar el círculo central y sostener la mirada 2,5 s |
| Elegir un escenario | Mirar una esfera y sostener la mirada 2 s |
| Volver al menú | Mirar la esfera naranja de abajo y sostener la mirada 2 s |
| Calibrar la vista | Es automático al iniciar (calibración inicial) y al volver al menú (`GyroVR.Recenter()`) |

Si el dispositivo no tiene giroscopio, se puede mirar arrastrando con el mouse (editor) o con el dedo (teléfono).

## Registros

### Eventos de usuario (`eventos_usuario.csv`)

Columnas: `Timestamp_s,Evento,Objeto,Duracion_s,Notas`

| Evento | Cuándo se registra |
|---|---|
| `sesion_inicio` | Al iniciar la aplicación |
| `dispositivo_info` | Al iniciar la sesión: modelo, sistema operativo e ID del dispositivo |
| `bienvenida_mostrada` | Aparece la pantalla de bienvenida |
| `bienvenida_completada` | Se completa la práctica de mirada |
| `menu_mostrado` | Se muestra el menú de escenarios |
| `mirada_inicio` | Se empieza a mirar un botón válido |
| `mirada_fin` | Se deja de mirar antes de completar la selección (incluye la duración) |
| `mirada_seleccion` | Se completa la mirada de 2 s y se confirma la selección (incluye la duración) |
| `escenario_seleccionado` | Se activa el escenario elegido |
| `menu_regreso` | Se vuelve al menú desde un escenario |
| `sesion_fin` | Se cierra la aplicación o se pasa a segundo plano |

Al cerrar o pausar la app, el archivo se guarda en `Application.persistentDataPath` y se sube a Drive como `EventosUsuario_AAAAMMDD_HHMMSS.csv`.

### Telemetría (`vr_telemetry_log.csv`)

Columnas: `Timestamp_s,FPS,latIMU,latRender,latPantalla,IMU_Hz,BatteryTemp_C,AngularVelocity_deg_s,DriftAngle_Degrees`

Se registra una fila por segundo (`VRTelemetryLogger`) y se sube a Drive como `telemetry_AAAAMMDD_HHMMSS.csv`.

## Estructura de scripts

| Script | Rol |
|---|---|
| `Assets/VRSelector.cs` | Selección por mirada, cambio de escenario y vuelta al menú |
| `Assets/GyroVR.cs` | Rotación con giroscopio, calibración inicial y control por arrastre |
| `Assets/BienvenidaVR.cs` | Pantalla de bienvenida y práctica de mirada (se autoinstala) |
| `Assets/UserEventLogger.cs` | Registro de acciones del usuario y subida a Drive |
| `Assets/VRTelemetryLogger.cs` | Registro de telemetría del dispositivo y subida a Drive |
| `Assets/DriveUploader.cs` | Envío de los CSV al Apps Script de Google Drive |
| `Assets/VRReturnToMenu.cs` | Versión anterior del botón de volver al menú (no está en la escena) |
| `Assets/Editor/BuildAndroid.cs` | Compilación Android desde el menú o por línea de comandos |

## Flujo de una sesión

1. `BienvenidaVR` oculta el menú y muestra la práctica de mirada.
2. Al completarla, `VRSelector.MostrarMenu()` muestra las tres esferas.
3. `VRSelector.Update()` detecta la mirada y, a los 2 s, activa el escenario o vuelve al menú.
4. `GyroVR` mantiene la vista centrada en el menú y se recalibra al volver.
5. `UserEventLogger` y `VRTelemetryLogger` guardan sus CSV y los suben a Drive al cerrar o pausar.
