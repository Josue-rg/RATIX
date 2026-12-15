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

La estructura de diseño definitiva y el catálogo de mapas nuevos se documentan
aquí a medida que avanzan los 8 pasos de construcción.

---

## 4. Distrito Cero — en construcción (Pasos 1-2)

Mapa Zombi de prueba, **80 × 60 m**, 12 jugadores, 24 spawns (12 supervivientes /
12 infectados). Escena: `Maps/DistritoCero/ZombieMap_01_DistritoCero.unity`.

**Estado: Pasos 1, 2, 2.1 y 2.2 completados** — blockout cerrado, cada pieza
modelada con estructura y detalle, las formas compuestas sustituidas por piezas
completas asentadas, y contenido de azoteas, coberturas y parkour añadido. La
iluminación sigue siendo provisional (sol + relleno + ambiente); el pase de arte
y luz definitivo es posterior.

### Paso 2 — modelado

| Pieza | Detalle añadido |
|---|---|
| **Muros** | Zócalo metálico en las dos caras (solo si apoyan en el suelo) y cornisa superior |
| **Losas** | Banda de borde perimetral en plataformas, entreplanta, pasarela, forjado y cubiertas |
| **Rampas** | Curva lateral maciza en ambos lados, siguiendo la pendiente |
| **Escaleras** | Zancas laterales, pasamanos y postes, alineados con la pendiente real |
| **Pilares** | Basa y capitel |
| **Cajas** | Esquineras de madera y dos flejes metálicos |
| **Coberturas / barreras** | Remate superior y zócalo |
| **Contenedores** | Prefab `P_Container`: costillas, castillos en esquinas, largueros y puertas con barras |
| **Puertas y ventanas** | Marcos metálicos con jamba, dintel, umbral, alféizar y parteluz |
| **Almacén** | Vigas y viguetas bajo la entreplanta y pórticos de cubierta; franjas antideslizantes en la pasarela |

Materiales modelados en `Maps/DistritoCero/Art/Materials` con textura, normal y
máscara (`M_Concrete_Floor`, `M_Concrete_Wall`, `M_Panel_Wall`, `M_Steel`,
`M_Container_Corrugated`, `M_Wood`, `M_Trim_Metal`). Los detalles decorativos **no
llevan collider** para no engancharse; la colisión sigue en la geometría base.

### Paso 2.1 — piezas completas y asentado

Las formas que seguían montadas por partes se sustituyeron por **mallas únicas**
modeladas con **Sculta** (`sculta-3d`), con las fuentes `.sculta` en
`Maps/DistritoCero/Art/Sculta/` y los OBJ en `Maps/DistritoCero/Meshes/`:

| Pieza | Malla completa |
|---|---|
| Escaleras | 3 variantes (6×3,0 · 6×3,2 · 8×2,6) con peldaños, zancas y pasamanos |
| Contenedores | 7 instancias de una sola malla (costillas, castillos, largueros y puertas) |
| Cajas | Variantes por tamaño exacto, con esquineras y flejes |
| Rampas | 3 variantes con losa y curvas laterales |
| Pilares | Basa, fuste y capitel en una malla |
| Marcos | Puerta de 4 m, de 3 m y ventana; sin collider |
| Barrera | Perfil jersey para coberturas |

- Se **conserva el sitio** de cada objeto: solo se corrigió la altura para que
  apoye en el suelo o en la pieza que tiene debajo.
- Los contenedores estaban 1,3 m altos (el prefab se colocó por su centro); ya
  apoyan en el suelo.
- Los duplicados hechos a mano se conservan; los que flotaban se asentaron.
- Se añadieron **3 barreras de cobertura** (plaza ×2 y patio). La del callejón
  se descartó por quedar dentro del radio de spawn.
- Materiales sólidos de base, sin UV, a la espera del pase de arte.

Menús: **`RATIX ▸ Mapas ▸ Completar piezas (Distrito Cero)`** y
**`Completar escaleras (Distrito Cero)`**.

### Paso 2.2 — contenido, azoteas y parkour

- **Escaleras del almacén corregidas:** pasan de 6 a 4,5 m de huella y se separan
  del muro sur (arranque en z = 14,5); el pie queda libre para entrar.
- **Azotea del almacén accesible:** escalera corta desde la azotea oeste (5,2 m)
  hasta la cubierta (6,25 m), con hueco en el pretil sur.
- **Azoteas defendibles:** pretiles de 0,9 m en los bordes este, sur y norte, y
  barandilla alrededor del lucernario.
- **Cobertura en altura:** cajas, barriles, ventiladores y palés en la azotea del
  almacén, en la azotea oeste, en la entreplanta, en la pasarela y en la
  plataforma de la plaza.
- **Parkour:**
  - pila de dos cajas (2,4 m) en la calle este → contenedor (2,6 m) → **pasarela
    de madera** → catwalk (3,2 m), con hueco en el pretil (z 10–14);
  - pila de dos cajas junto a la plataforma central para subir sin rampa;
  - escalera corta de azotea para el salto oeste → almacén.
- **Más objetos:** barriles, palés, palés apilados y barreras nuevas en patio,
  plaza, almacén y calle; cobertura extra en el catwalk.
- **Nada existente se ha movido:** todo lo nuevo vive en grupos por zona
  (`RoofDetail`, `RoofProps`, `Parkour`, `Props`, `MezzProps`, `CatwalkProps`…).

Menú: **`RATIX ▸ Mapas ▸ Contenido y azoteas (Distrito Cero)`**.

### Paso 2.3 — alineación de paredes (solo precisión)

Pase de precisión sobre las paredes que el autor estiró. **No mueve X/Z, no cambia
vanos y no toca props**: solo normaliza alturas y remates.

| Grupo | Remate común |
|---|---|
| Perímetro, patio, plaza, pretiles de azotea (almacén y oeste) | **10,70 m** |
| Almacén (interior) | 6,00 m |
| Callejón norte | 6,40 m |
| Edificio oeste (interior) | 5,00 m |
| Pretil de entreplanta | 4,00 m |
| Pretiles del catwalk | 4,70 m |

- Los **dinteles** crecen hacia arriba: el fondo del vano se conserva (patio 4,02 /
  4,04 / 6,05; plaza 5,25 / 5,16; callejón 4,45).
- Los **remates** (`_Cap`) suben con su pared; el remate huérfano del pretil
  antiguo del catwalk se eliminó.
- Las paredes interiores del almacén y del edificio oeste ya estaban parejas y se
  dejaron como estaban.

Menú: **`RATIX ▸ Mapas ▸ Alinear paredes (Distrito Cero)`**.

### Paso 2.4 — rejas de malla y puertas altas

- Los tres pretiles que el autor renombró **“Rejas”** se convirtieron en **malla
  de alambre cuadrada plateada** (`M_Reja_Malla`), visible a través pero con un
  **collider fino de 6 cm** para no poder atravesarla:
  - azotea este del almacén: **12 × 4,45 m** (cuadrícula de 10 cm);
  - catwalk sur: **30 × 2,06 m** (cuadrícula de 20 cm);
  - catwalk norte: **6 × 2,0 m** (cuadrícula de 10 cm).
  Los objetos siguen llamándose `Rejas`, así que se pueden mover o duplicar.
- Las **dos puertas altas de la plaza** (z = −5 y 6) bajaron de 5,25 / 5,16 a
  **4,20 m**, igual que las demás. Los marcos también quedaron a 4,20 m.
- El **portón del patio** (z = −21) se dejó como estaba.

Menú: **`RATIX ▸ Mapas ▸ Rejas y puertas altas (Distrito Cero)`**.

### Paso 2.5 — todo sólido

- **Todos** los renderers de `Environment` y `Detail` tienen collider: **0 sin
  collider**. Se añadieron a remates, zócalos, vigas, bordes de losa y franjas.
- **Contenedores:** collider al tamaño real de la malla (2,64 × 2,6 × 6,12), sin
  dejar pasar por costillas ni castillos.
- **Marcos de puerta:** MeshCollider del anillo; el **vano sigue libre** y las
  puertas son pasables (0 bloqueadas).
- **Ventanas:** collider de caja invisible que cierra el hueco: se ve a través,
  no se pasa.
- **Lucernario:** cristal invisible en la cubierta (6,25 m); no se cae por el hueco.
- El jugador y el HUD quedan excluidos.

Menú: **`RATIX ▸ Mapas ▸ Hacer todo sólido (Distrito Cero)`**.

### Paso 3 — color base

- **359 renderers** coloreados sin tocar luces, postprocesado, geometría ni
  colliders. Los materiales originales siguen intactos; el mapa usa **variantes
  en `Art/Materials/Color/`** que conservan textura, normal y máscara.
- Paleta:
  - **Suelo:** asfalto oscuro; plataformas, torre de vigilancia y forjado en
    hormigón claro.
  - **Muros por zona:** perímetro gris frío; patio cálido; almacén panel azul
    industrial; edificio oeste cálido; calle gris frío; cubiertas oscuras.
  - **Contenedores:** rojo, azul, verde y óxido.
  - **Cajas:** madera; **palés y pasarela:** madera clara.
  - **Barriles:** acero y óxido; **ventiladores:** acero.
  - **Coberturas y barreras:** hormigón; **obstáculos y franjas del catwalk:**
    amarillo de peligro.
  - **Estructura:** acero; vigas y remates oscuros.
  - **Puertas:** verde; **ventanas:** azul acero; **rejas:** plata.
- Las **rejas** mantienen `M_Reja_Malla` en plata.

Menú: **`RATIX ▸ Mapas ▸ Colorear base (Distrito Cero)`**.

### Paso 4 — textura

- Las piezas modeladas en Sculpta (escaleras, rampas, contenedores, cajas,
  barriles, ventiladores, palés, pasarela, coberturas, barreras, pilares y
  marcos) reciben **UVs de caja** (2 m por repetición) guardadas en
  `Maps/DistritoCero/Meshes/UV/` y usan las texturas del proyecto conservando su
  color base.
- Muros, suelos, cubiertas, vigas y remates ya tenían textura; se mantienen.
- Las **rejas de alambre** siguen con material sólido plateado (el alambre no
  necesita textura).
- Sin cambios en luces, postprocesado, geometría ni colliders.

Menú: **`RATIX ▸ Mapas ▸ Texturizar piezas (Distrito Cero)`**.

### Paso 5 — materiales y shading

- **Mate:** hormigón, asfalto, madera y barreras (metallic 0, smoothness 0,08–0,30).
- **Brillo medio:** paneles pintados, puertas y ventanas (metallic 0,10–0,40,
  smoothness 0,28–0,45).
- **Refleja:** acero, contenedores y rejas (metallic 0,65–0,85, smoothness
  0,45–0,60).
- **Sondas de reflexión:** `Probe_Outdoor` (90 × 30 × 70 m) y
  `Probe_Warehouse` (60 × 8 × 14 m), 128 px, box projection, refresco **bajo
  demanda** (`ViaScripting`) al cambiar de horario; no se recalculan cada frame.
- Sin cambios de color, geometría ni luces.

Menú: **`RATIX ▸ Mapas ▸ Shading (Distrito Cero)`**.

### Paso 6 — cielo atardecer / anochecer / amanecer

- **Skybox propio** (`Skybox/RATIXSky`): degradado, disco y halo de sol, bruma de
  horizonte y capa de nubes con proyección planar (sin costura en el cenit).
- **Nubes 3D** modeladas con Sculpta y aplicando los pasos 1-4:
  1. **Bloqueo:** volúmenes de puffs sobre la vertical del mapa.
  2. **Modelo:** 3 mallas de nubes (`SM_Cloud_A/B/C`) de icósferas fundidas
     (`remesh` + `subsurf` + `smooth`).
  3. **Color:** shader `RATIX/Cloud` con degradado superior cálido / inferior frío
     y luz de sol envolvente.
  4. **Textura:** textura procedural de nubes (fBm periódico) usada en el skybox y
     en las nubes 3D con muestreo triplanar.
- **4 nubes** colocadas a 78–108 m, sin collider y sin proyectar sombra.
- **Presets** que ajustan sol, luna, relleno, ambiente, niebla, cielo y nubes:
  **Atardecer** (por defecto), **Anochecer** y **Amanecer**.

Menú: **`RATIX ▸ Mapas ▸ Cielo ▸ Atardecer / Anochecer / Amanecer (Distrito Cero)`**.

### Paso 7 — Sol y Luna por horario

- Dos luces direccionales: **`Sun`** y **`Moon`**. El preset decide cuál ilumina,
  su altura, color, intensidad y si proyecta sombra.
- **Atardecer:** sol a 8° con luz cálida; luna apagada.
- **Anochecer:** sol bajo el horizonte (apagado); luna llena a 45° con luz fría,
  sombras suaves y campo de estrellas.
- **Amanecer:** sol a 10° con luz rosada; luna poniente tenue y estrellas
  residuales.
- El skybox dibuja el **disco del sol o de la luna** según el horario, con fase,
  cráteres, halo y estrellas procedurales.

### Paso 8 — aire: niebla, humo, vapor, lluvia y rayos

- **Niebla baja** (`GroundMist`): 130 partículas suaves sobre el mapa.
- **Humo** en las chimeneas del almacén (`Smoke_VentA/B`).
- **Vapor** en la tubería oeste y en el callejón (`Steam_PipeWest`, `Steam_Alley`).
- **Polvo en suspensión** (`DustMotes`) que brilla dentro de los haces.
- **Lluvia** opcional (`Rain`, 1.500 gotas) con menús **ON/OFF**.
- **Rayos de luz** volumétricos (`RATIX/LightShaft`): 5 conos aditivos en la
  claraboya y en las puertas sur/norte; se orientan con el sol o la luna y se
  activan según el horario.
- **Luminarias prácticas:** 7 lámparas con pantalla metálica y bombilla emisiva
  (almacén, edificio oeste, patio, plaza y callejón).
- **Postproceso global** (`PostFX`): Bloom, tonemapping ACES, contraste, saturación
  y viñeta. El bloom se ajusta por horario.

Menús:
**`RATIX ▸ Mapas ▸ Aire ▸ Construir atmósfera (Distrito Cero)`**,
**`Lluvia ON`** y **`Lluvia OFF`**.

## Controles de prueba

| Tecla | Acción |
|---|---|
| `WASD` | Mover |
| Ratón | Mirar |
| **Shift (mantener)** | Agacharse mientras se mantiene; al soltar se levanta |
| `Espacio` | Saltar |
| Clic | Disparar |
| `Esc` | Pausa (continuar, calidad o salir al lobby) |

### Cómo se abre o se reconstruye

- **`RATIX ▸ Mapas ▸ Abrir blockout (Distrito Cero)`**
- **`RATIX ▸ Mapas ▸ Construir blockout (Distrito Cero)`** (solo paso 1)
- **`RATIX ▸ Mapas ▸ Modelar piezas (Distrito Cero)`** (paso 2 sobre la escena abierta)
- **`RATIX ▸ Mapas ▸ Construir y modelar (Distrito Cero)`** (pasos 1-2 desde cero)

Builders: `Assets/RATIX/Editor/RATIXDistritoCeroBuilder.cs` (geometría) y
`RATIXDistritoCeroModel.cs` (modelado). El segundo es idempotente: borra el grupo
`Detail` y lo reconstruye.

### Acceso desde el lobby

Hay **dos versiones** del mapa en el carrusel Zombi de *Crear sala* y en los
*Ajustes* del hall:

| Carta | Escena | Clave de nombre | Miniatura |
|---|---|---|---|
| Distrito Cero (atardecer) | `ZombieMap_01_DistritoCero` | `value.distrito_cero` | `UI/MapThumbs/distrito_cero.png` |
| Distrito Cero · Día | `ZombieMap_02_DistritoCeroDia` | `value.distrito_cero_dia` | `UI/MapThumbs/distrito_cero_dia.png` |

Cada panel tiene su `MapLauncher` con las escenas en el mismo orden que las cartas
del carrusel.

### Versión Día (más iluminada)

Copia del mapa original sin cambios de layout, con iluminación diurna:

- Sol alto (`52°`), luz cálida blanca (intensidad `2.1`) y relleno frío `0.8`.
- Ambiente trilight más claro (`1.55`), niebla más ligera (`0.0016`) y azulada.
- Cielo azul despejado con nubes blancas; luna y estrellas apagadas.
- Perfil de postproceso, cielo, nubes, haces y niebla **propios** (`*_Dia`),
  para no modificar el atardecer original. Solo queda activo el haz de la claraboya.
- `MapDefinition`: `mapId = zombie_distrito_cero_dia`, `nameKey = value.distrito_cero_dia`,
  `sceneName = ZombieMap_02_DistritoCeroDia`.

Menú: **`RATIX ▸ Mapas ▸ Distrito Cero ▸ Crear o actualizar versión Día`**
(regenera la escena, los materiales `_Dia`, la miniatura y las 2 cartas del Lobby;
idempotente).

### Pendiente

- Revisión de layout en Play Mode y ajustes de recorridos.
- Horneado de luces y ajuste fino de la exposición por horario.
- Lógica del modo (infección, rondas), NavMesh, audio y efectos de disparo.
