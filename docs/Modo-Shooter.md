# Modo Shooter

## Tipo
**PvP competitivo**

## Descripción
Sala donde hay **2 equipos** que se pelean con armas.

---

## Interfaz (ya construida)
**Idéntica en estructura al modo Zombi** (clonada), solo cambian los textos:

- **Pestañas**: Global · Servidor · Básico.
- **Lista de salas**: búsqueda + salas.
- **Juego rápido**: carrusel de modo (C4 - grupos, Guerra, P vs P), descripción,
  accesorios (Chaleco, Cura, C4 + pendientes) y **UNIRSE**.
- **Crear sala**: carrusel de modo, carrusel de mapa, ajustes y **CREAR**.
- **Hall**: equipos + jugadores + **armas siempre visibles** + panel **Ajustes**.

---

## Parámetros editables (por definir)
- Salud, daño/cadencia de armas, velocidad, escudo, condiciones de victoria.

## Pendiente
- Objetivo concreto de partida, arsenal, reglas de reaparición.

---

## Mapas

- **Foundry** (`shooter_foundry`): arena industrial 92 × 68 m. Edificio central
  de dos alturas con techo transitable, dos pasarelas elevadas con torres, dos
  bases simétricas y coberturas repartidas.
- **Kasbah** (`shooter_kasbah`): poblado del desierto 96 × 72 m. Plaza con pozo y
  mercadillo, cuatro casas de dos alturas con tejados transitables, callejones,
  dunas, palmeras y sacos de arena.
- **Muelle 7** (`shooter_pier7`): terminal portuario 104 × 72 m rodeado de mar.
  Patio de contenedores, dos almacenes como bases, dos grúas pórtico y pasarela
  sobre el muelle.
- **Metro Línea 9** (`shooter_metro9`): estación subterránea 84 × 60 m. Andenes
  elevados, foso de vías con un tren parado, entreplanta y vestíbulos con tornos.
- Ver [`Mapas.md`](Mapas.md).
- **Remaster visual**: los cuatro mapas Shooter llevan texturas con normal map,
  detalle geométrico, luz horneada y postprocesado. Cada mapa tiene menú de pausa
  (`Esc`) con calidad gráfica y salida al lobby. Ver [`Graficos.md`](Graficos.md).
- **Pendiente:** enlazarlos al carrusel de mapas de *Crear sala*.
