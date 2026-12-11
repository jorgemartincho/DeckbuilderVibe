# Handover — DeckbuilderVibe

Documento funcional y técnico del prototipo. Unity 6000.6.5f1, URP 2D, objetivo Android portrait. Nombres de tipos, assets y comandos en English.

---

## 1. Estado del producto

Prototipo de **mano + drag-and-drop** en `SampleScene`. No hay combate, mapa, enemigos, reliquias, energía gastable, draw/discard piles, ni reglas de turno.

Al entrar en Play Mode, `HandManager` instancia las 8 cartas de `testDeck` en un abanico. El jugador arrastra una carta (touch / EventSystem). Si la suelta por encima de `playZoneNormalizedY` (45 % de `Screen.height`, eje Y de pantalla), se “juega”: se quita de la mano y se `Destroy`. Si no, vuelve al abanico. `damageValue` / `blockValue` / `energyCost` se pintan o viven en el ScriptableObject; **no se aplican** a ningún actor.

Editor abierto al inventario: Unity `6000.6.5f1` (`C:/Program Files/Unity/Hub/Editor/6000.6.5f1/Editor/Unity.exe`), escena activa `Assets/Scenes/SampleScene.unity`.

Intención de producto (`.cursorrules`): Android vertical 9:16, data-driven con ScriptableObjects, EventSystem táctil (nunca `OnMouseDown`/`OnMouseDrag`/`OnMouseUp`), TMP, y pooling futuro en combate.

---

## 2. Cómo correrlo

1. Abrir el proyecto con **Unity 6000.6.5f1**.
2. Escena de build: `Assets/Scenes/SampleScene.unity` (única en `EditorBuildSettings`).
3. Game view: usar aspecto vertical (referencia de UI: CanvasScaler `1080 x 2400`).
4. Play. La mano aparece al `Start` de `HandManager`.

Active Input Handling: **Input System Package** (`activeInputHandler: 1`). El EventSystem usa `InputSystemUIInputModule`, no `StandaloneInputModule`.

Android (Player Settings, no verificado en device en este handover):

- `scriptingBackend` Android = IL2CPP (`1`)
- `AndroidTargetArchitectures: 2` (ARM64)
- `AndroidMinSdkVersion: 26`
- `defaultScreenOrientation: 4` = AutoRotation, **todas** las autorotaciones permitidas (no está bloqueado a Portrait)

CLI (Editor con Pipeline):

```text
unity command --project-path "c:\Users\jorge\source\DeckbuilderVibe" editor_play
unity command --project-path "c:\Users\jorge\source\DeckbuilderVibe" simulate_playmode_pointer --x 540 --y 240 --action down
unity command --project-path "c:\Users\jorge\source\DeckbuilderVibe" simulate_playmode_pointer --x 540 --y 1600 --action move
unity command --project-path "c:\Users\jorge\source\DeckbuilderVibe" simulate_playmode_pointer --x 540 --y 1600 --action up
```

Origen de `--x` `--y`: **bottom-left**. `y=240` cae cerca de la mano; `y=1600` está en zona de play si la Game view es ~1080×2400.

---

## 3. Arquitectura

Patrón actual: **ScriptableObject de datos + MonoBehaviour de vista + MonoBehaviour de layout**. No hay capa de combate ni servicios.

```
CardData (SO)  -->  CardUI.Initialize  -->  TextMeshProUGUI / Image
                       ^
                       | HandManager (lista, Instantiate/Destroy, fan layout)
```

| Pieza | Rol |
| --- | --- |
| `CardData` | Datos estáticos. Menu `Create > Deckbuilder > Card Data`. Campos: `id`, `cardName`, `energyCost`, `cardImage`, `description`, `damageValue`, `blockValue`. |
| `CardUI` | Vista táctil. Interfaces: `IPointerDownHandler`, `IBeginDragHandler`, `IDragHandler`, `IPointerUpHandler`, `IEndDragHandler`, `IPointerEnterHandler`, `IPointerExitHandler`. `CanvasGroup.blocksRaycasts = false` durante drag. |
| `HandManager` | En `Start` recorre `testDeck` y llama `AddCardToHand`. Layout en abanico (`localPosition` / `localRotation`). `RemoveCardFromHand` destruye el GO y relayout. Comentario explícito: Instantiate/Destroy es prototipo; en combate conviene pooling. |
| `EnsureEditorPlayInput` | Solo `#if UNITY_EDITOR`. Routing de Input System en Play Mode para CLI / Game view sin foco. No corre en Android. |
| `PlayModePointerCommands` | Editor-only (`Deckbuilder.Pipeline.Editor.asmdef`). Comando canónico `simulate_playmode_pointer`. |

`testDeck` **no** es el mazo de run. Es una lista serializada en la escena para validar layout y drag. El mazo real (draw pile, shuffle, energía, combate) no existe.

Assemblies:

- Runtime cards: `Assembly-CSharp` (no hay asmdef en `Assets/Scripts/Cards`).
- Pipeline: `Deckbuilder.Pipeline.Editor` — `includePlatforms: Editor`, refs `Unity.Pipeline.Attributes`, `Unity.Pipeline`, `Unity.InputSystem`, `UnityEngine.UI`.

Paquetes relevantes (`Packages/manifest.json`):

| Paquete | Versión |
| --- | --- |
| `com.unity.pipeline` | `0.8.0-exp.1` |
| `com.unity.inputsystem` | `1.20.0` |
| `com.unity.ugui` (incluye TextMesh Pro) | `2.6.0` |
| `com.unity.render-pipelines.universal` | `17.6.0` |

URP asignado por Quality level: `Assets/Settings/UniversalRP.asset`. Renderer 2D: `Assets/Settings/Renderer2D.asset`.

---

## 4. Inventario de cartas actuales

Assets en `Assets/Data/`. Arte en `Assets/Art/Sprites/Cards/`. Las 8 están en `testDeck` de SampleScene, en este orden.

| Asset | id | cardName | energyCost | damageValue | blockValue | description | Sprite |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `Strike.asset` | `card_strike` | Strike | 1 | 6 | 0 | Deal 6 damage to the target. | `Strike.png` |
| `Defend.asset` | `card_defend` | Defend | 1 | 0 | 5 | Gain 5 Block. | `Defend.jpg` |
| `QuickSlash.asset` | `card_quick_slash` | Quick Slash | 1 | 5 | 0 | Deal 5 damage. | `Quick Slash.jpg` |
| `Bash.asset` | `card_bash` | Bash | 2 | 8 | 0 | Deal 8 damage. | `Bash.jpg` |
| `HeavyStrike.asset` | `card_heavy_strike` | Heavy Strike | 2 | 12 | 0 | Deal 12 damage. | `Heavy Strike.jpg` |
| `IronWave.asset` | `card_iron_wave` | Iron Wave | 1 | 5 | 5 | Deal 5 damage. Gain 5 Block. | `Iron Wave.jpg` |
| `DodgeRoll.asset` | `card_dodge_roll` | Dodge Roll | 1 | 0 | 4 | Gain 4 Block. | `Dodge Roll.jpg` |
| `Fortify.asset` | `card_fortify` | Fortify | 1 | 0 | 8 | Gain 8 Block. | `Fortify.jpg` |

No hay tipos de carta (Attack/Skill), keywords, ni targetting en datos.

---

## 5. Escena y prefabs

### `Assets/Scenes/SampleScene.unity`

Roots:

1. **Main Camera** — ortográfica, size 5, clear color azul, `UniversalAdditionalCameraData`. Hijo: Canvas.
2. **Global Light 2D** — luz global URP 2D, intensity 1.
3. **EventSystem** — `EventSystem` + `InputSystemUIInputModule` (actions del asset por defecto del módulo, guid `ca9f5fa95ffab41fb9a615ab714db018`). `m_DragThreshold: 10`.

**Canvas** (hijo de Main Camera):

- `RenderMode` Screen Space Overlay (`0`)
- `GraphicRaycaster`
- `CanvasScaler`: Scale With Screen Size, reference `1080 x 2400`, match `0.5`
- `HandManager` en el mismo GO

**HandContainer** (hijo del Canvas):

- Anchor bottom-center, `anchoredPosition (0, 240)`, size `100×100`, pivot 0.5
- Sin hijos en Edit Mode; las cartas se instancian en runtime

Overrides de `HandManager` en escena (distintos a defaults del script):

| Campo | Escena | Default script |
| --- | --- | --- |
| `maxHorizontalSpacing` | 140 | 140 |
| `minHorizontalSpacing` | 56 | 70 |
| `maxFanAngle` | 10 | 12 |
| `arcHeight` | 32 | 28 |
| `maxCardsForFullSpread` | 8 | 5 |
| `cardUIPrefab` | `Assets/Prefabs/CardUI.prefab` | — |

### Prefab `Assets/Prefabs/CardUI.prefab`

Único prefab de juego. Root `280×400`:

- `RectTransform`, `CanvasRenderer`, `Image` (fondo beige, raycast **on**), `CanvasGroup`, `CardUI`
- Hijos: `Art` (`Image` → `cardImage`), `NameText`, `EnergyCostText`, `DescriptionText` (`TextMeshProUGUI`; raycast off en el coste)
- `CardUI`: `dragScale 1.12`, `hoverScale 1.06`, `returnDuration 0.18`, `playZoneNormalizedY 0.45`

---

## 6. CLI Unity Pipeline

Paquete stock: `com.unity.pipeline` `0.8.0-exp.1`. Comandos de puntero de este proyecto: `Assets/Scripts/Editor/Pipeline/PlayModePointerCommands.cs`.

### Canónico: `simulate_playmode_pointer`

```text
unity command --project-path "c:\Users\jorge\source\DeckbuilderVibe" simulate_playmode_pointer --x <px> --y <px> --action down|move|up|click --button left|right|middle
```

- Requiere Play Mode (`editor_play`). Si no: `{ success: false, error: "Play Mode is not running..." }`.
- Inyecta `StateEvent` en `Mouse.current`, mantiene el botón pulsado entre `move`s (estado estático `s_LeftHeld` / right / middle), llama `InputSystem.Update()` y `InputSystemUIInputModule.Process()`.
- Fuerza `Application.runInBackground = true`, `BackgroundBehavior.IgnoreFocus`, `EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView`.

### Deprecado: `simulate_pointer`

El `simulate_pointer` **del paquete** encola un mouse `StateEvent` y `InputSystem.Update()`. En Editor ese Update es de tipo Editor salvo routing correcto; el `move` lee el buffer del Editor y **suelta el press**. No arrastra `CardUI`.

En este proyecto el mismo nombre está re-registrado y **reenvía** a `simulate_playmode_pointer`, con `Debug.LogWarning`. `PromoteProjectSimulatePointer` (`InitializeOnLoad`) reordena el cache de `CommandRegistry` para que gane el handler del package `Deckbuilder.Pipeline.Editor` frente al del paquete Unity.

**Regla:** llamar siempre `simulate_playmode_pointer`. No usar el comando stock aunque `simulate_pointer` reenvíe.

### `EnsureEditorPlayInput`

`RuntimeInitializeOnLoadMethod(AfterSceneLoad)` en Editor:

- Mouse virtual `PlayModePipelinePointer`; es `Mouse.current` si el cursor **no** está sobre Game view.
- Eventos nativos del mouse OS se marcan `handled` para no pisar la inyección CLI (el OS suele escribir `(0,0)` released).
- Si el cursor está sobre Game view, se re-habilita el mouse nativo.
- Snapshot del estado player entre updates para que `StateEvent.From(Mouse.current)` no lea el buffer Editor entre llamadas CLI.
- `EventSystem.SendMessage("OnApplicationFocus", true)` para que el módulo UI procese sin foco de ventana.

---

## 7. Decisiones técnicas y trampas

1. **EventSystem, no OnMouse\***. Obligatorio para Android. `CardUI` cubre down/begin/drag/up/end/enter/exit.
2. **Input System only.** `activeInputHandler: 1`. UI module = `InputSystemUIInputModule`.
3. **Asset de Input Settings** (`Assets/Settings/InputSystem.inputsettings.asset`, cableado en `EditorBuildSettings` `com.unity.input.settings`): `UpdateMode = ProcessEventsInDynamicUpdate` (`m_UpdateMode: 1`), `BackgroundBehavior = IgnoreFocus`, `EditorInputBehaviorInPlayMode = AllDeviceInputAlwaysGoesToGameView`. Play Mode vuelve a aplicar IgnoreFocus + AllDeviceInputAlwaysGoesToGameView.
4. **Origen de coordenadas CLI:** bottom-left. `CardUI.IsInPlayZone` usa `eventData.position.y >= Screen.height * 0.45` (mitad superior de pantalla si Y crece hacia arriba).
5. **Canvas Overlay colgado de Main Camera.** Overlay no usa la cámara; el parentesco es del template 2D, no un World Space canvas.
6. **Jugar = Destroy.** No hay pila de descarte ni efectos. Fallback `Destroy` si `HandManager` es null.
7. **Tap sin drag:** `TryResolveDrop` no hace nada si `_isDragging` es false (evita “jugar” con un tap).
8. **`simulate_pointer` stock no arrastra cartas.** Usar el canónico. El alias deprecado existe para no romper scripts viejos.
9. **Portrait de producto vs Player Settings.** `.cursorrules` dice 9:16; scaler es `1080×2400` (9:20); orientación del player es AutoRotation.
10. **`EnsureEditorPlayInput` vive en runtime assembly** pero está vacío fuera del Editor. No añadir lógica de juego ahí.
11. **Allocations:** `HandManager` instancia en `Start`; `CardUI` no aloca en `Update` (el retorno a mano es coroutine con `unscaledDeltaTime`).

---

## 8. Deuda y siguientes pasos

- Sustituir `testDeck` + spawn en `Start` por mazo de run (draw pile, shuffle, mano, discard).
- Object pooling / reciclaje de `CardUI` (ya advertido en `HandManager`).
- Resolver `damageValue` / `blockValue` / `energyCost` contra un modelo de combate (jugador, enemigos, energía).
- Enemigos y reliquias como ScriptableObjects (previsto en reglas; **cero** assets/scripts hoy).
- Bloquear orientación a Portrait; alinear Game view y scaler a 9:16 (`1080×1920`) si ese es el target real.
- Extraer `Assembly-CSharp` de cartas a un asmdef runtime si crece el código.
- Limpieza: `Assets/Temp/pipeline-screenshots/`, `Assets/TextMesh Pro/Examples & Extras/` (template).
- `companyName: DefaultCompany`; sin keystore Android.
- Verificar drag táctil en device; el path CLI es Editor-only.

---

## 9. Archivos clave con rutas

| Ruta | Qué es |
| --- | --- |
| `c:\Users\jorge\source\DeckbuilderVibe\.cursorrules` | Reglas del repo (móvil, EventSystem, pipeline pointer). |
| `c:\Users\jorge\source\DeckbuilderVibe\Packages\manifest.json` | Dependencias. |
| `c:\Users\jorge\source\DeckbuilderVibe\ProjectSettings\ProjectVersion.txt` | `6000.6.5f1`. |
| `c:\Users\jorge\source\DeckbuilderVibe\ProjectSettings\ProjectSettings.asset` | Input handler, Android, orientación. |
| `c:\Users\jorge\source\DeckbuilderVibe\ProjectSettings\EditorBuildSettings.asset` | SampleScene + Input Settings. |
| `c:\Users\jorge\source\DeckbuilderVibe\Assets\Scripts\Cards\CardData.cs` | SO de carta. |
| `c:\Users\jorge\source\DeckbuilderVibe\Assets\Scripts\Cards\CardUI.cs` | Drag / play zone. |
| `c:\Users\jorge\source\DeckbuilderVibe\Assets\Scripts\Cards\HandManager.cs` | testDeck, layout, Instantiate/Destroy. |
| `c:\Users\jorge\source\DeckbuilderVibe\Assets\Scripts\EditorPlayMode\EnsureEditorPlayInput.cs` | Routing Play Mode (Editor). |
| `c:\Users\jorge\source\DeckbuilderVibe\Assets\Scripts\Editor\Pipeline\PlayModePointerCommands.cs` | `simulate_playmode_pointer` + alias deprecado. |
| `c:\Users\jorge\source\DeckbuilderVibe\Assets\Scripts\Editor\Pipeline\Deckbuilder.Pipeline.Editor.asmdef` | Assembly Editor pipeline. |
| `c:\Users\jorge\source\DeckbuilderVibe\Assets\Prefabs\CardUI.prefab` | Prefab de carta. |
| `c:\Users\jorge\source\DeckbuilderVibe\Assets\Scenes\SampleScene.unity` | Única escena de juego. |
| `c:\Users\jorge\source\DeckbuilderVibe\Assets\Data\*.asset` | 8 CardData. |
| `c:\Users\jorge\source\DeckbuilderVibe\Assets\Art\Sprites\Cards\` | 8 sprites (`Strike.png` + 7 `.jpg`). |
| `c:\Users\jorge\source\DeckbuilderVibe\Assets\Settings\InputSystem.inputsettings.asset` | Settings Input System. |
| `c:\Users\jorge\source\DeckbuilderVibe\Assets\Settings\InputSystem_Actions.inputactions` | Actions del proyecto (el módulo UI de la escena apunta al asset default del paquete). |
| `c:\Users\jorge\source\DeckbuilderVibe\Assets\Settings\UniversalRP.asset` | Asset URP. |
| `c:\Users\jorge\source\DeckbuilderVibe\Assets\Settings\Renderer2D.asset` | Renderer 2D. |

Árbol de scripts (sin `.meta`):

```text
Assets/Scripts/
  Cards/
    CardData.cs
    CardUI.cs
    HandManager.cs
  EditorPlayMode/
    EnsureEditorPlayInput.cs
  Editor/Pipeline/
    PlayModePointerCommands.cs
    Deckbuilder.Pipeline.Editor.asmdef
```
