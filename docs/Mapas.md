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

### Cómo se abre o se reconstruye

- **`RATIX ▸ Mapas ▸ Abrir blockout (Distrito Cero)`**
- **`RATIX ▸ Mapas ▸ Construir blockout (Distrito Cero)`** (solo paso 1)
- **`RATIX ▸ Mapas ▸ Modelar piezas (Distrito Cero)`** (paso 2 sobre la escena abierta)
- **`RATIX ▸ Mapas ▸ Construir y modelar (Distrito Cero)`** (pasos 1-2 desde cero)

Builders: `Assets/RATIX/Editor/RATIXDistritoCeroBuilder.cs` (geometría) y
`RATIXDistritoCeroModel.cs` (modelado). El segundo es idempotente: borra el grupo
`Detail` y lo reconstruye.

### Acceso desde el lobby

El mapa está en el **carrusel Zombi** de *Crear sala* y en los *Ajustes* del hall,
con miniatura (`UI/MapThumbs/distrito_cero.png`) y nombre `value.distrito_cero`.
El carrusel tiene una sola carta: al añadir mapas se añaden cartas.

### Pendiente (pasos 3-8)

- Revisión de layout en Play Mode y ajustes de recorridos.
- Arte y materiales definitivos, props de ambiente, luz horneada y postprocesado.
- Lógica del modo (infección, rondas) y NavMesh.
