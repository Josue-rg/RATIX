# Desarrollo de mapas (guía para agentes y humanos)

> **Objetivo:** que cualquier persona o agente pueda crear, modificar y remasterizar
> un mapa sin romper la estética, el flujo ni el rendimiento. Los mapas son
> **escenas + prefabs + materiales en disco**; el código solo los monta y los
> ajusta desde el editor.
>
> Léase junto a [`Mapas.md`](Mapas.md) (catálogo de mapas) y
> [`Graficos.md`](Graficos.md) (calidad gráfica).

---

## 1. Reglas de oro

1. **Un mapa = una carpeta** en `Assets/RATIX/Maps/<Mapa>/` con `Art/`,
   `Prefabs/` y su escena. Lo común vive en `Maps/Shared/`.
2. **Nada se instancia por código en runtime.** Los builders de editor montan
   la escena; el runtime solo abre/cierra UI y mueve al jugador.
3. **Todo lo ajustable va al Inspector.** Velocidades, daño, spawns, tamaño de
   arena y luces son `[SerializeField]`, no constantes escondidas.
4. **Sin texto visible suelto.** Cualquier texto usa ID + `TextLocalizer`
   ([`Localizacion.md`](Localizacion.md)).
5. **No romper el batching.** La geometría nueva se marca estática y usa
   materiales con instancing.
6. **La cobertura es gameplay.** Si un objeto tiene collider y sirve para
   cubrirse, debe existir en **todos** los niveles de calidad.
7. **Cambiar una escena es cambiar el juego.** Guardar, hornear y comprobar.

---

## 2. Mapa de archivos

```
Assets/RATIX/
├── Editor/
│   ├── RATIXMapKit.cs                  ← primitivas, muros, rampas, jugador, pulido
│   ├── RATIXMapBuilder.cs              ← Foundry
│   ├── RATIXDesertMapBuilder.cs        ← Kasbah
│   ├── RATIXPierMapBuilder.cs          ← Muelle 7
│   ├── RATIXMetroMapBuilder.cs         ← Metro Línea 9
│   ├── RATIXBunkerMapBuilder.cs        ← Búnker K-9
│   ├── RATIXHaciendaMapBuilder.cs      ← Hacienda El Alba
│   ├── RATIXShipMapBuilder.cs          ← Carguero Aurora
│   ├── RATIXTempleMapBuilder.cs        ← Templo de la Niebla
│   ├── RATIXMapDetail.cs               ← remaster, detalle, luz y pausa
│   ├── RATIXSurfaceLibrary.cs          ← texturas + materiales
│   ├── RATIXShooterRemasterQueue.cs    ← remaster + horneado de los 4 Shooter
│   └── RATIXLightingTools.cs           ← preparar / hornear luz
├── Maps/
│   ├── Foundry/ Kasbah/ Pier7/ Metro9/ …
│   │   ├── Art/            (Textures, Materials, perfil de post)
│   │   ├── Prefabs/        (props propios)
│   │   └── *.unity         (escena jugable + lightmaps)
│   └── Shared/
│       ├── Prefabs/Player_FPS.prefab
│       ├── Prefabs/Detail/           ← props del remaster
│       ├── Materials/Detail/         ← acero, óxido, madera, tela…
│       ├── Textures/                 ← T_*_A / _N / _M
│       └── Lighting/                 ← LightingSettings por mapa
└── Scripts/
    ├── Gameplay/FirstPersonController.cs
    ├── Gameplay/WeaponShooter.cs
    ├── Gameplay/MapPauseMenu.cs
    ├── Graphics/GraphicsQuality.cs
    └── Graphics/QualityChip.cs
```

### Jerarquía de una escena de mapa

```
ShooterMap_XX                 ← raíz del mapa
├── Environment               ← geometría jugable (suelo, muros, edificios)
├── Lighting                  ← Sun, FillLight, Volume de postprocesado
├── Gameplay                  ← MapDefinition, Spawns, Targets
├── Detail                    ← SOLO mapas Shooter remasterizados
│   ├── Structure             ← siempre visible (incluye cobertura)
│   ├── HighDetail            ← se apaga en Bajo/Medio
│   └── UltraDetail           ← polvo, solo Ultra
Player                        ← prefab Player_FPS
HUD                           ← Crosshair + PauseMenu
EventSystem                   ← InputSystemUIInputModule
```

---

## 3. Medidas y convenciones de geometría

- **Unidad = 1 metro.** No hay escala global.
- Rejilla de trabajo: **1 m** para props, **0,5 m** para detalles finos.
- Altura de jugador: **1,80 m**; ojos **1,62 m**; agachado **1,15 m**.
- Muros: **4–7 m** de alto, **0,8–1 m** de grosor.
- Pasillos jugables: mínimo **2,5 m**; puertas **2,2 m** de alto.
- Rampas: **30°–35°**, ancho mínimo **3 m**.
- Los props con collider no deben invadir **4–5 m** alrededor de un spawn.
- Los props de cobertura (barriles, cajas, sacos, pallets) deben tener al menos
  **1 m de alto** y leerse a distancia. Un saco de 0,6 m no cubre nada.

### Caras y z-fighting

- No dejar dos caras coplanares: separar **≥ 2 cm**.
- Los adornos (franjas, cristales, remates) **no llevan collider**.
- Los suelos se apoyan en `y = 0`; el suelo visual baja a `y = -0,5` con
  thickness 1 para que el top quede exacto en 0.

### Comprobación rápida

`RATIX ▸ Mapas ▸ Remasterizar escena abierta` escribe en consola los pares de
mallas coplanares ordenados por superficie (`AuditCoplanar`). La mayoría suelen
ser caras ocultas; solo hay que corregir las visibles.

### 3.1 Errores que ya corregimos (no repetirlos)

| Síntoma | Causa | Solución aplicada |
|---|---|---|
| Lámpara colgando en mitad del aire | `D_Lamp` usada en una pared sin techo | `D_WallLamp` en muros; `D_Lamp` solo bajo techo |
| Tubería separada de la pared | Abrazadera pequeña alrededor del tubo | Abrazadera que llega hasta el muro (`PipeRun` con `wallOffset`) |
| Aparato de aire flotando | Unidad de tejado colocada a 3,2 m | Al suelo, contra la pared, en `Structure` |
| Cartel de salida en mitad de la sala | Posición relativa al borde, no al muro | Pegado al muro (`x = ±(hx - 0,62)`) |
| Manchas/charcos con forma de plato | Discos perfectos y opacos | Varios discos solapados + material transparente |
| Sacos que no cubren | 0,6 m de alto | 1,15 m y collider real |
| Columnas redondas tipo templo | `Cylinder` en un mapa industrial | Pilar cuadrado de hormigón |
| Postprocesado que desaparece | `profile.Add<T>()` sin guardar | `EnsureProfileComponent` como sub-asset |

> Regla práctica: **si un objeto no toca nada, está mal**. Todo detalle debe
> apoyar en suelo, pared o techo, o colgar de un soporte visible.

---

## 4. Construcción de un mapa nuevo

1. Crear `Maps/<Nombre>/` con `Art/` y `Prefabs/`.
2. Copiar el builder más parecido (`RATIXPierMapBuilder` para un puerto, etc.)
   y renombrar la clase.
3. Ajustar:
   - `MapFolder`, `ArtFolder`, `ScenePath`, `ProfilePath`.
   - Medidas (`HX`, `HZ`, `WallH`, alturas).
   - `MapDefinition`: `mapId`, `nameKey`, `mode`, `arenaSize`, `sceneName`.
4. Añadir `value.<mapa>` en `en.json` y `es.json`.
5. Añadir el menú **Construir/Abrir** y llamar a `AddSceneToBuildSettings`.
6. **Los Shooter deben terminar con**:

```csharp
RATIXMapDetail.Apply(mapRoot, environment, definition, MapTheme.Foundry);
```

   Eso aplica materiales, detalle, luz, postprocesado y menú de pausa.
7. Ejecutar **Preparar luz horneada** y **Hornear luz**.
8. Probar en Play Mode y guardar la escena.

### Builder mínimo

```csharp
var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
var mapRoot = new GameObject("ShooterMap_XX").transform;
var environment = RATIXMapKit.Group(mapRoot, "Environment");
var lighting = RATIXMapKit.Group(mapRoot, "Lighting");

BuildArena(environment);
BuildProps(environment);
BuildLighting(lighting);

var definition = BuildGameplay(mapRoot);   // MapDefinition + SpawnPoints
RATIXMapKit.SpawnPlayer(definition);
RATIXMapKit.BuildHud();

RATIXMapDetail.Apply(mapRoot, environment, definition, MapTheme.Pier7);
RATIXMapKit.Polish(environment);
```

---

## 5. Materiales y texturas

`RATIXSurfaceLibrary` genera **12 juegos** de texturas de 512 px:

| Textura | Uso |
|---|---|
| `T_Concrete_*` | suelos, hormigón, juntas de 1 m |
| `T_Panel_*` | muros con paneles de 2 m y tornillos |
| `T_Metal_*` | acero cepillado, remaches, arañazos |
| `T_Rust_*` | óxido y regueros |
| `T_Wood_*` | tablones, vetas, nudos |
| `T_Tile_*` | alicatado con lechada |
| `T_Asphalt_*` | aglomerado, grietas, aceite |
| `T_Sand_*` | arena con ondulaciones |
| `T_Stone_*` | sillería con musgo |
| `T_Corrugated_*` | contenedores con nervios |
| `T_Cloth_*` | tela |
| `T_Hazard_*` | franjas de peligro |

Cada juego tiene **albedo (`_A`)**, **normal (`_N`)** y **máscara metálico/liso
(`_M`)**. La textura es neutra y el color sale de `_BaseColor`.

Reglas:

- **No tocar** `VM_*` (arma), `M_Tracer`, agua, cristales ni emisivos.
- Si el color base es muy oscuro, `Upgrade` lo sube para que la textura no lo
  aplaste a negro.
- Para un material nuevo: crear `.mat` URP/Lit en `Art/Materials`, llamar a
  `RATIXSurfaceLibrary.Upgrade(mat)` y ajustar tiling en el Inspector.
- Añadir un material nuevo al remaster = añadir su receta en
  `RATIXSurfaceLibrary.KindFromName` y `RecipeFor`.

---

## 6. Detalle del remaster (`RATIXMapDetail`)

### 6.1 Capas de calidad

| Grupo | Contenido | Nivel mínimo |
|---|---|---|
| `Structure` | zócalos, cornisas, tuberías, pilastras, lámparas, **toda la cobertura** | Siempre |
| `HighDetail` | rejillas, bandejas, equipos de aire, manchas, charcos | Alto |
| `UltraDetail` | polvo en suspensión | Ultra |

`QualityDetail` apaga renderers, colliders, luces y partículas del grupo. **No
desactiva el GameObject**, para no perder el registro al cambiar de nivel.

### 6.2 Colocación segura

- `PlaceIfFree` lanza un rayo al suelo, apoya el prop y comprueba con
  `Physics.CheckBox` que no se solape.
- `Clear` deja 4–5 m libres alrededor de cada spawn.
- Los props con collider deben ir a `Structure` (cobertura igual en todos los
  niveles).
- Los adornos sin collider pueden ir a `HighDetail`.
- **No colgar lámparas de cables en el aire** si no hay techo: usar
  `D_WallLamp` (aplique) en muros y `D_Lamp` (colgante) solo bajo techos.

### 6.3 Añadir un prop nuevo

1. Crear el prefab en `Maps/Shared/Prefabs/Detail/`.
2. Materiales en `Maps/Shared/Materials/Detail/`.
3. Añadirlo a las listas de `EnsurePrefabs`.
4. Colocarlo con `PlaceIfFree` en `BuildThemeProps` / `BuildMidFieldProps`.
5. Elegir capa: `Structure` si tiene collider, `HighDetail` si es decorativo.
6. Si es cobertura, comprobar que mide al menos 1 m de alto.

---

## 7. Luz y postprocesado

| Elemento | Regla |
|---|---|
| Sol | Direccional **Realtime**, ángulo bajo, sombras suaves |
| Relleno | Direccional sin sombras, opuesto al sol |
| Ambiente | **Flat** por mapa (color frío/cálido); no depender del skybox para iluminar |
| Lámparas | Emisivo + punto **Baked** |
| Post | `Volume` con perfil **en disco** (`sharedProfile`) |
| Horneado | `ProgressiveGPU`, resolución 4, atlas 512 |

> ⚠️ **Trampa conocida:** `profile.Add<T>()` deja el componente con
> `HideAndDontSave`. Hay que guardarlo como sub-asset con
> `RATIXMapKit.EnsureProfileComponent<T>`. Si no, el perfil queda vacío y el
> postprocesado desaparece al recargar.
>
> ⚠️ **Otra trampa:** `volume.profile = asset` crea una copia en memoria. Usar
> siempre `volume.sharedProfile = asset`.

### Reconstruir vs. remasterizar

- **Reconstruir** un mapa borra luz horneada y light probes.
- **Remasterizar** solo añade detalle y reajusta luz; también invalida el
  horneado si añade geometría.
- Después de cualquiera de los dos: **Preparar + Hornear**.

### Comandos

| Menú | Uso |
|---|---|
| `RATIX ▸ Mapas ▸ Remaster visual (escena abierta)` | pase completo + preparar |
| `RATIX ▸ Mapas ▸ Ajustar luz y post (escena abierta)` | solo sol/ambiente/post |
| `RATIX ▸ Mapas ▸ Remaster + hornear mapas Shooter (los 4)` | cola completa |
| `RATIX ▸ Mapas ▸ Preparar luz horneada` | UV2, GI, probes, settings |
| `RATIX ▸ Mapas ▸ Hornear luz` | bake |
| `RATIX ▸ Mapas ▸ Remasterizar escena abierta` | batching + informe z-fighting |

---

## 8. Controles del jugador

Viven en `FirstPersonController` y en `Assets/InputSystem_Actions.inputactions`.

| Tecla | Acción |
|---|---|
| `WASD` | mover |
| Ratón | mirar |
| `Shift` | agacharse (toggle) |
| `Espacio` | saltar |
| `C` | sin acción |
| Clic | disparar |
| `Esc` | menú de pausa |

Regla: **no hay sprint**. La velocidad base es la única velocidad de pie; el
agachado reduce la velocidad. Cualquier cambio de tecla se hace en el asset de
input, no con `Keyboard.current` en el controlador (salvo Escape del menú).

---

## 9. Localización

- Los nombres de mapa usan `value.<mapa>`.
- El HUD de los mapas no lleva texto; el menú de pausa usa `pause.*` y
  `quality.*`.
- Cualquier texto nuevo: ID + `TextLocalizer` + clave en `en.json` y `es.json`.
- `RATIX ▸ Localización ▸ 2. Ver faltantes` antes de cerrar la tarea.

---

## 10. Rendimiento

- Batching estático + instancing.
- Las lámparas son **Baked**.
- `renderScale`, sombras, MSAA y luces extra los controla `GraphicsQuality`.
- Detalle caro apagado en Bajo.
- Presupuesto orientativo por mapa: **≤ ~2.500 renderers** totales y **≤ 50 MB**
  de luz horneada.
- La build WebGL no debe pasar de ~50 MB por mapa si se puede evitar.

---

## 11. QA antes de dar un mapa por terminado

1. ¿La escena abre sin errores y está guardada?
2. ¿El jugador aparece en el spawn principal y no cae al vacío?
3. ¿Todos los suelos, rampas y escaleras tienen collider continuo?
4. ¿Hay objetos flotando sin apoyo (lámparas, toldos, props)?
5. ¿Hay caras coplanares visibles? (informe de solapes)
6. ¿Los props de cobertura miden ≥ 1 m y están en `Structure`?
7. ¿Las paredes grandes tienen zócalo/cornisa y no se solapan?
8. ¿La luz está horneada y las lámparas encienden?
9. ¿`Esc` abre pausa, cambia calidad y vuelve al lobby?
10. ¿Localización sin faltantes?
11. ¿Rendimiento estable en Bajo?

### Verificación con MCP

```
Unity MCP → abrir escena → Play → game_view
Unity MCP → eval: contar renderers, luces, lightmaps
Unity MCP → scene_view / cámara temporal para capturas
```

---

## 12. Cómo pedir cambios a un agente (plantilla)

> Trabaja **solo** en `Assets/RATIX/Maps/<Mapa>`.
> Lee `docs/Mapas-Desarrollo.md` y respeta las capas `Structure` / `HighDetail`.
> No cambies el flujo de UI ni la localización sin ID.
> Antes de terminar: guarda la escena, prepara y hornea la luz, y pásame capturas
> en Play Mode desde el spawn y desde el centro.
> Si tocas geometría, dime qué objetos moviste y por qué.

Checklist para el agente:

- [ ] ¿Tocó solo los objetos pedidos?
- [ ] ¿Movió cobertura a `Structure`?
- [ ] ¿Evitó flotantes y z-fighting?
- [ ] ¿Rehorneó?
- [ ] ¿Documentó el cambio?

---

## 13. Historial de decisiones

| Fecha | Cambio | Motivo |
|---|---|---|
| 2026-11 | Remaster Shooter v2: texturas + normal, detalle, luz y post | Subir el listón visual sin salir de primitivas |
| 2026-11 | `QualityDetail` por capas | Que Bajo corra en WebGL sin perder cobertura |
| 2026-11 | Perfiles de post como sub-assets | El post se perdía al recargar |
| 2026-11 | Props de cobertura a `Structure` | La jugabilidad no puede depender del nivel |
| 2026-11 | Agacharse en `Shift`, sin sprint | Petición de diseño |
| 2026-11 | Sacos más grandes y detalles sin flotar | Legibilidad y cobertura real |
| 2026-11 | Normales suavizadas en piedra, teja y contenedor | Evitar el aspecto de «cojín» / ola |
| 2026-11 | Vigas de Kasbah a media altura | No parecían flotar sobre el muro |
| 2026-11 | Tintes oscuros de zócalo/cornisa aclarados | Las bandas negras parecían huecos |
