# Mapas

> **Estado:** sin mapas. Los ocho mapas anteriores se borraron a propósito para
> empezar de cero con una estructura de diseño nueva.
>
> **Enfoque actual:** modo **Zombi**. Shooter y Aventura quedan en pausa hasta
> que se retomen.

---

## 1. Qué hay ahora en el proyecto

No queda ninguna escena, prefab, material ni textura de mapa. `Build Settings`
solo contiene `Lobby`, y el lobby ya no apunta a ninguna escena de mapa.

Se conserva la **base técnica** reutilizable (no pertenece a ningún mapa viejo):

| Archivo | Papel |
|---|---|
| `Editor/RATIXMapKit.cs` | Primitivas, muros con huecos, rampas, escaleras, barandillas, jugador FPS, HUD y pulido de batching |
| `Editor/RATIXMapDetail.cs` | Pase de detalle por capas, luz y postprocesado; crea el menú de pausa del HUD |
| `Editor/RATIXSurfaceLibrary.cs` | Texturas procedurales y mejora de materiales (`Upgrade`) |
| `Editor/RATIXLightingTools.cs` | Preparar y hornear la luz de la escena abierta |
| `Scripts/Gameplay/MapDefinition.cs` | Ficha del mapa: id, nombre, modo, arena y spawns |
| `Scripts/Gameplay/SpawnPoint.cs` | Punto de aparición con gizmo por equipo |
| `Scripts/Gameplay/FirstPersonController.cs` | Controlador FPS de pruebas |
| `Scripts/Gameplay/WeaponShooter.cs` | Arma de pruebas con retroceso y trazador |
| `Scripts/Gameplay/MapPauseMenu.cs` | Pausa (`Esc`), calidad gráfica y salida al lobby |

Las constantes de `RATIXMapKit`, `RATIXMapDetail` y `RATIXSurfaceLibrary` apuntan
a `Assets/RATIX/Maps/...`. Esas carpetas **se crean solas** la primera vez que se
construya un mapa nuevo; hoy no existen.

## 2. Referencias eliminadas

- Escenas, `Art/`, `Prefabs/` y `Shared/` de los 8 mapas anteriores.
- Builders de editor de cada mapa y la cola de remaster de Shooter.
- `RATIXMapFlowInstaller` (miniaturas y carruseles cableados a los mapas viejos).
- Miniaturas `UI/MapThumbs` y sus sprites en el lobby.
- Entradas de las escenas de mapa en `Build Settings`.
- Claves `value.*` de los mapas viejos en `en.json` / `es.json`.

El historial de Git conserva todo (commit `37f4394` y anteriores) por si hace
falta consultar una solución concreta; no se reutiliza como base.

## 3. Reglas que seguirán aplicando

1. **Un mapa = una carpeta** en `Assets/RATIX/Maps/<Mapa>/`.
2. **Todo en escena, prefab o asset de disco.** Nada de montar el nivel en
   `Awake()`; el builder de editor solo automatiza el montaje inicial.
3. **Parámetros en el Inspector**, no constantes escondidas.
4. **1 unidad = 1 metro**; jugador 1,80 m; ojos 1,62 m.
5. **Sin texto visible suelto**: ID + `TextLocalizer`
   ([`Localizacion.md`](Localizacion.md)).
6. **La cobertura es gameplay** y existe en todos los niveles de calidad.
7. **Nada flotante y sin caras coplanares.**

La estructura de diseño definitiva, el catálogo de mapas nuevos y el flujo de
construcción se documentarán aquí cuando se definan.
