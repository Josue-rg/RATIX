# Gráficos y rendimiento

> **Estado:** implementado. Cuatro niveles (**Bajo / Medio / Alto / Ultra**) con
> **Bajo por defecto**, menú de pausa en los mapas con salida al lobby y un pase
> de remaster visual aplicado a los mapas Shooter.

---

## 1. Regla básica

El juego **arranca siempre en Bajo**. Es el nivel que garantiza que el lobby y los
mapas corran en cualquier portátil y en la build WebGL. El jugador sube de nivel
cuando quiera; la elección se guarda y no vuelve a bajar sola.

| Dónde se cambia | Cómo | Cuándo se aplica |
|---|---|---|
| **Lobby ▸ Ajustes** | Fila `QUALITY`, chip `LOW / MEDIUM / HIGH / ULTRA` | Al pulsar **APPLY** y confirmar |
| **Mapa ▸ menú de pausa** (`Esc`) | Fila `GRAPHICS`, chip de calidad | Al instante, sin cerrar el menú |

En Ajustes el chip funciona como el selector de idioma: deja un valor
**pendiente** y no toca el motor hasta confirmar. En el menú de pausa se aplica
al momento porque el jugador está dentro de la partida.

`PlayerPrefs`:

| Clave | Valores | Por defecto |
|---|---|---|
| `ratix.graphics.quality` | `0` Bajo · `1` Medio · `2` Alto · `3` Ultra | `0` |

---

## 2. Qué cambia en cada nivel

Los valores viven en `GraphicsQuality.TierSettings` (código) y se aplican al
**URP asset** y a **QualitySettings**. No hay números sueltos por la lógica.

| Ajuste | Bajo | Medio | Alto | Ultra |
|---|---|---|---|---|
| Render scale | 0,80 | 1,00 | 1,00 | 1,00 |
| MSAA | 1× | 2× | 4× | 8× |
| HDR | No | Sí | Sí | Sí |
| Distancia de sombras | 25 m | 42 m | 65 m | 95 m |
| Cascadas de sombra | 1 | 2 | 4 | 4 |
| Resolución sombra sol | 512 | 1024 | 2048 | 4096 |
| Sombras suaves | No | Sí | Sí | Sí |
| Luces extra por objeto | 0 | 2 | 4 | 6 |
| Luces de píxel | 1 | 2 | 3 | 4 |
| Antialiasing (MSAA de Unity) | 0 | 2× | 4× | 8× |
| LOD bias | 0,8 | 1,2 | 1,8 | 2,5 |
| Mipmap limit (texturas) | 1 | 0 | 0 | 0 |
| Filtro anisotrópico | No | Sí | Forzado | Forzado |
| Reflection probes en tiempo real | No | Sí | Sí | Sí |
| Detalle de escena `HighDetail` | Apagado | Apagado | Encendido | Encendido |
| Detalle de escena `UltraDetail` | Apagado | Apagado | Apagado | Encendido |

> Las sombras de Bajo son **duras**; de Medio en adelante, suaves.

### 2.1 Detalle de escena por nivel

Cada mapa tiene un grupo `Detail` con tres capas:

| Grupo | Qué contiene | Nivel mínimo |
|---|---|---|
| `Detail/Structure` | Zócalos, cornisas, tuberías, pilastras, lámparas, props grandes, siluetas del fondo | Siempre |
| `Detail/HighDetail` | Rejillas, bandejas de cables, equipos de aire, manchas, charcos, props pequeños | Alto |
| `Detail/UltraDetail` | Polvo en suspensión (partículas) | Ultra |

Los **props con collider** (barriles, pallets, cajas, sacos, bancos, bolardos) viven
en `Structure`: la cobertura es la misma en todos los niveles. Solo se apaga lo
decorativo.

El componente `QualityDetail` apaga **renderers, colliders, luces y partículas**
del grupo, no el GameObject, para no perder el registro al cambiar de nivel.

---

## 3. Menú de pausa del mapa

`Esc` abre la pausa. Es una interfaz **creada en la escena** dentro de `HUD`
(Regla 5), no instanciada en runtime.

```
HUD
└── PauseMenu        (Canvas, sortingOrder 50)
    └── Panel        (fondo oscuro 74 %)
        └── Window
            ├── ResumeButton   → CONTINUAR
            ├── QualityRow     → GRAPHICS + chip de calidad
            ├── ExitButton     → SALIR AL LOBBY
            └── Hint           → ESC · RESUME
```

Comportamiento (`MapPauseMenu`):

- Al abrir: `Time.timeScale = 0`, audio en pausa, cursor liberado y el jugador
  se desactiva (no se mueve ni dispara).
- Al cerrar: se restaura el tiempo, el audio y el bloqueo del cursor.
- **SALIR AL LOBBY** carga `Lobby` con `SceneManager.LoadScene`.

Los mapas ya traen un `EventSystem` con `InputSystemUIInputModule` para que los
botones funcionen con el Input System nuevo.

---

## 4. Arquitectura

| Archivo | Papel |
|---|---|
| `Scripts/Graphics/GraphicsQuality.cs` | Servicio estático: nivel actual, prefs, aplicación al pipeline y a QualitySettings, registro de detalles |
| `Scripts/Graphics/QualityChip.cs` | Chip de UI (botón) que cicla el nivel; pendiente en Ajustes, inmediato en pausa |
| `Scripts/Gameplay/MapPauseMenu.cs` | Abre/cierra la pausa, pausa el tiempo y sale al lobby |
| `Editor/RATIXSurfaceLibrary.cs` | Texturas procedurales **albedo + normal + metallic/smoothness** y upgrade de materiales |
| `Editor/RATIXMapDetail.cs` | Pase de remaster: materiales, detalle, luz, postprocesado y menú de pausa |
| `Editor/RATIXShooterRemasterQueue.cs` | Cola que remasteriza y hornea los 4 mapas Shooter seguidos |

El proceso completo, convenciones y trampas está en
[`Mapas-Desarrollo.md`](Mapas-Desarrollo.md).

> Los componentes del `VolumeProfile` se guardan como **sub-assets** del `.asset`
> (`RATIXMapKit.EnsureProfileComponent`). Si se crean solo con `profile.Add<T>()`
> quedan en memoria y el postprocesado se pierde al recargar la escena.

Todo respeta las reglas del proyecto:

1. **Editor visual:** prefabs, materiales, texturas y escenas en disco.
2. **Lógica / diseño:** los scripts solo aplican ajustes y abren/cierran UI.
3. **Parámetros:** los valores por nivel están en `TierSettings`; los detalles,
   en el Inspector (`QualityDetail.minimum`).
4. **Localización:** todos los textos nuevos tienen ID y `TextLocalizer`.

---

## 5. Remaster visual de los mapas Shooter

Menú **`RATIX ▸ Mapas`**:

| Opción | Qué hace |
|---|---|
| **Remaster visual (escena abierta)** | Aplica materiales + detalle + luz + pausa y prepara la luz horneada |
| **Ajustar luz y post (escena abierta)** | Reaplica sol, relleno, cielo, niebla y postprocesado sin tocar el detalle |
| **Menú de pausa (escena abierta)** | Solo crea la interfaz de pausa |
| **Remaster mapas Shooter (los 4)** | Recorre Foundry, Kasbah, Muelle 7 y Metro Línea 9 y aplica el pase |
| **Remaster + hornear mapas Shooter (los 4)** | Hace el pase completo y hornea la luz de cada mapa, uno detrás de otro |
| **Regenerar texturas y materiales** | Rehace los 12 juegos de texturas y reaplica los materiales de los 4 mapas |

### 5.1 Materiales

Se generan **texturas de 512 px** en `Maps/Shared/Textures`:

| Juego | Uso |
|---|---|
| `T_Concrete_*` | Suelos y hormigón: juntas de 1 m, poros, humedad |
| `T_Panel_*` | Muros: paneles de 2 m, tornillos, pintura saltada, regueros |
| `T_Metal_*` | Acero cepillado, juntas, remaches, arañazos |
| `T_Rust_*` | Óxido y regueros sobre acero |
| `T_Wood_*` | Tablones, vetas y nudos |
| `T_Tile_*` | Alicatado con lechada y suciedad |
| `T_Asphalt_*` | Aglomerado, grietas y manchas de aceite |
| `T_Sand_*` | Arena con ondulaciones |
| `T_Stone_*` | Sillería con musgo en las juntas |
| `T_Corrugated_*` | Contenedores con nervios y óxido |
| `T_Cloth_*` | Tela con trama |
| `T_Hazard_*` | Franjas de peligro |

Cada juego tiene **albedo**, **normal** (`_N`) y máscara **metálico/liso** (`_M`).
La textura es neutra: el color sigue saliendo de `_BaseColor`, así cada mapa
mantiene su paleta. Los materiales del arma (`VM_*`), el trazador, el agua, los
cristales y los emisivos **no se tocan**.

### 5.2 Detalle geométrico

- **Perímetro:** zócalo, cornisa, dos líneas de tubería con abrazaderas,
  conductos, bandeja de cables, pilastras metálicas, rejillas y equipos de aire.
- **Edificios interiores:** el pase detecta paredes grandes, comprueba que la
  cara tenga 2 m libres delante y le añade zócalo, cornisa, tubería, rejilla y
  lámpara. En Kasbah cambia tuberías por vigas de madera y toldos.
- **Suelo:** líneas de seguridad, línea discontinua central, manchas de aceite y
  charcos.
- **Props:** barriles, pallets, cajas, sacos, vasijas, bancos, bolardos, rollos de
  cuerda, faroles, señales y carteles de salida. Siempre con `CheckBox` para no
  atravesar geometría y dejando 4-5 m libres alrededor de los spawns.
- **Fondo:** chimeneas, bloques, torre de agua, dunas, minarete, grúas, silos y
  túneles fuera del área jugable para dar escala.
- **Atmósfera:** polvo en suspensión (Ultra).

### 5.3 Luz y postprocesado

| Pieza | Cambio |
|---|---|
| Sol | Ángulo bajo, color cálido/frío por tema, sombras suaves |
| Relleno | Luz direccional azulada sin sombras |
| Cielo | Tinte, exposición y atmosfera por mapa |
| Niebla | Exponencial cuadrática, densidad y color por mapa |
| Lámparas | Emisivos + punto **Baked** (se hornean con el mapa) |
| Volumen | Bloom, ACES, contraste, saturación, viñeta, grano y aberración |

> Al remasterizar se ejecuta **Preparar luz horneada**. Falta **Hornear luz**
> (`RATIX ▸ Mapas ▸ Hornear luz`) para que las lámparas nuevas iluminen.
> También existe **`RATIX ▸ Mapas ▸ Remaster + hornear mapas Shooter (los 4)`**,
> que hace todo el proceso seguido, mapa a mapa.

---

## 5.4 Textos nuevos

| ID | EN | ES |
|---|---|---|
| `quality.low` | LOW | BAJO |
| `quality.medium` | MEDIUM | MEDIO |
| `quality.high` | HIGH | ALTO |
| `quality.ultra` | ULTRA | ULTRA |
| `pause.title` | PAUSED | PAUSA |
| `pause.resume` | RESUME | CONTINUAR |
| `pause.exit` | EXIT TO LOBBY | SALIR AL LOBBY |
| `pause.quality` | GRAPHICS | GRÁFICOS |
| `pause.quality_hint` | QUALITY | CALIDAD |
| `pause.hint` | ESC · RESUME | ESC · CONTINUAR |

---

## 6. Rendimiento

- **Batching estático** en toda la geometría nueva (`BatchingStatic`).
- Los detalles con collider proyectan sombra; los decorativos no.
- `enableInstancing` en todos los materiales.
- Las lámparas son **Baked**: dejan de costar por frame.
- Bajo reduce render scale, sombras, luces extra y texturas: lo primero que se
  apaga es `HighDetail`, no la estructura del mapa.
- Objetivo de frame rate: 60 en Bajo, 120 en el resto.

### Checklist antes de publicar

1. ¿El nivel por defecto sigue siendo **Bajo**?
2. ¿`RATIX ▸ Localización ▸ Ver faltantes` sale limpio?
3. ¿Los 4 mapas Shooter tienen luz horneada después del remaster?
4. ¿La build WebGL sigue por debajo de ~50 MB?
5. ¿Se probó `Esc` → SALIR AL LOBBY en un mapa?
