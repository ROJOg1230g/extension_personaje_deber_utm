# Extensión del Player Character: salto, carrera y animaciones

Tarea práctica de la Unidad 3 (Unity 6, Input System, Cinemachine 3, Animator).
Autor: Jashir Israel Zambrano Cedeño, Ingeniería en Realidad Virtual y Videojuegos, Universidad Técnica de Manabí.

Este proyecto amplía el controlador de clase (*Muestra*) con salto, carrera y una máquina de estados hecha en el Animator (Idle, Walk, Run, Jump). El movimiento relativo a la cámara y el control orbital no cambian. El personaje es Kasane Teto (`Teto_Clean.fbx`, limpiado en Blender: 1 malla y 27 materiales), con rig Humanoid.

## Cómo abrirlo
1. Clona el repositorio con Git LFS (GitHub Desktop lo hace solo) y ábrelo con Unity **6000.6.9f1**.
2. Abre `Assets/Scenes/SampleScene.unity` y pulsa **Play**.
3. Controles: **WASD** para moverte, **Shift** para correr, **Space** para saltar y el **mouse** para la cámara. También funciona con gamepad: stick izquierdo, clic del stick izquierdo y botón South.
4. En Play, **F12** guarda una captura del juego en `Capturas/` (**F11**, un segundo después).

## Archivos principales
| Archivo | Contenido |
|---|---|
| `Assets/InputCharacter.inputactions` | Acciones `Jump` (Space / Button South) y `Sprint` (Left Shift / Left Stick Press) en el Action Map `Player`. |
| `Assets/Script/PlayerCharacter/PlayerInputReader.cs` | Lee Jump (una vez por pulsación) y Sprint (mientras se mantiene). |
| `Assets/Script/PlayerCharacter/PlayerMovement.cs` | `Jump()` con altura configurable y comprobación de suelo, `Sprint()` y envío de parámetros al Animator. |
| `Assets/Character/ANimator/PlayerCharacter.controller` | Máquina de estados visual con los parámetros `isWalking`, `isRunning`, `isGrounded` y el trigger `Jump`. |
| `Assets/Script/PlayerCharacter/JumpDebugHUD.cs` | HUD de depuración para comparar las dos versiones del salto y tomar capturas (F12 / F11). |
| `Assets/Editor/TetoSetup.cs` | Herramienta de editor (menú **Tarea**) que importa a Teto y sus clips, crea los materiales, arma el Animator y coloca a Teto en la escena. Incluye **Diagnóstico de animaciones** y **Medir pies en Play**. |
| `Herramientas/` | Script de Blender que limpió el modelo y script que corrigió las texturas. |
| `Informe_Extension_Personaje.pdf` | Memoria técnica con capturas, fragmentos de código y la respuesta sobre el salto. |
| `Capturas/` | Capturas del Animator, de Input Actions y del juego, más el registro de pruebas. |

## Probar las dos versiones del salto
En `PlayerCharacter`, dentro de **Player Movement**, el campo **Check Ground Before Jump** elige la versión:
- **Activado** (versión final): solo salta desde el suelo. La altura máxima medida es 1.19 m con `jumpHeight` = 1.2.
- **Desactivado**: permite saltar en el aire. Con 2 impulsos en el aire llega a 2.72 m (con 3, a unos 3.5 m).

## Revisión final
Antes de la entrega se corrigieron estos problemas (detalle en la sección 10 del informe):
- Texturas de Teto volteadas (manchas negras en pelo y abrigo): volteadas y con relleno fuera de las islas UV.
- Piernas juntas y cruzadas al caminar: los clips usan *Copy From Other Avatar* con el avatar de `Teto.fbx`.
- Pies flotando 8 cm por el Skin Width: el modelo se baja 0.065 m.
- Salto: clip recortado a la parte en el aire (0.70 s, velocidad 0.71) y centro de masa con desfase de −0.85 m; Teto ya no se agacha en el aire ni se hunde en el suelo.
- El salto ya no se repite al aterrizar tras saltos en el aire (`ResetTrigger`).
- Consola limpia: logs de entrada opcionales, `MoveComponent.cs` con clase vacía y API de Unity 6 actualizada (0 errores y 0 avisos).

