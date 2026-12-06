# Barca, buzo y relieve en C#

C# puro, sin Unity (`noEngineReferences`), como el maletín. Es el bucle de `main.js` portado tal cual: la vista de Unity (modelos, manguera, burbujas, estela, sonidos y avisos) solo lee este estado y reacciona a sus eventos.

| Ensamblado | Carpeta | Qué hace | En el prototipo |
|---|---|---|---|
| `Pecio.World.Logic` | `Code/Runtime/World/Logic` | `Geography` (islas, lugares, fosa, Pozo Azul, puerto, salida; ruido y `Height`), `Seabed` (rejilla de 1 m y `HeightAt`, la altura exacta de la malla), `Waves` (la ola del agua), `PMath` | `world.js`: `hash2`, `vnoise`, `fbm`, `height`, `HG`, `hAt`; `fx.js`: `waveJS` |
| `Pecio.Boat.Logic` | `Code/Runtime/Boat/Logic` | `BoatSim`: avance, freno, marcha atrás, giro, ráfaga, carga, velas, encallar, borde del mapa, balanceo con las olas, destino tocado, pescante | `main.js`: `updateBoat`, destino de `clickMove` |
| `Pecio.Camera.Logic` | `Code/Runtime/Camera/Logic` | `CameraSim`: azimut y elevación con suavizado, giros de 90°, vista cenital, zoom, órbita, centro que sigue a la barca (o a barca y buzo), base que baja con el fondo, más campo al bucear y en aguas hondas, corte en el Pozo Azul | `main.js`: `updateCamera`, `toggleView`, rueda, Z/X |
| `Pecio.Diver.Logic` | `Code/Runtime/Diver/Logic` | `DiverSim`: bajar, caminar atado a la manguera, aire (más gasto cuanto más hondo), avisos, subir a mano o sin aire (pierde lo último), destino tocado | `main.js`: `diveToggle`, `updateDiver`, `forcedAscent`, destino de `clickMove` |

Cada fotograma: `boat.Step(...)`, `diver.Step(...)` y `camera.Step(...)`, en ese orden, igual que en el prototipo. Las mejoras entran como números: velas (`SailMultiplier`), manguera (`hoseLength`) y bomba (`airMax`).

## Pruebas

`DiveGoldenTests` compara con casos generados por `Tools/golden_dive.mjs`, que ejecuta las funciones de `main.js` sacadas del propio archivo (no se exportan) con sustitutos para lo que es solo dibujo:
- **Relieve, ruido y olas**: 821 puntos por todo el mapa, los lugares y las orillas, más 40 de ruido y 40 de olas.
- **18 recorridos con guion**, con la cámara en todos: arrancar, ráfaga hasta agotarla, carga y velas, marcha atrás, encallar, destino tocado, borde del mapa, bajar con la barca rápida o en poco fondo, caminar y subir, manguera corta y larga, quedarse sin aire, el Pozo Azul, el destino del buzo, girar la cámara, la carta y el zoom, y un recorrido largo hasta aguas hondas. Se comparan barca, buzo, cámara (azimut, elevación, zoom, corte, centro, base, posición y encuadre) y eventos en 1.318 fotogramas, con un margen de 1e-7.
- `world.json` tiene la misma geografía que el código.

Para regenerar los casos (necesita `three` en `Reference/PrototipoWeb`, ver su README):

```bash
node Tools/golden_dive.mjs Reference/PrototipoWeb Assets/_Pecio/Code/Tests/EditMode/Golden/golden_dive.json
```

## Escena de prueba (`Pecio › Crear escena de inmersión`)

Monta `Scenes/Test_Dive.unity` con formas provisionales. Las vistas solo leen las simulaciones:

| Componente | Ensamblado | Qué hace |
|---|---|---|
| `DiveGame` | `Pecio.Core` | Bucle: entrada (teclado, mando, ratón), `Step` de barca, buzo y cámara, avisos |
| `DiveHud` | `Pecio.Core` | HUD provisional: aire, ráfaga, profundidad, velocidad, avisos y controles |
| `SeabedView` | `Pecio.World` | Malla del fondo (misma rejilla y triangulación que `Seabed.HeightAt`) con los colores de `tcol` en una textura |
| `WaterView` | `Pecio.World` | Superficie del mar que sigue al bloque y ondula con `Waves.Height` |
| `BoatView` · `DiverView` | `Pecio.Boat` · `Pecio.Diver` | Modelos de cajas con las medidas del prototipo; piernas y manguera |
| `DioramaCamera` | `Pecio.Camera` | Aplica `CameraSim` a la cámara ortográfica |

`ProtoSpace` pasa de las coordenadas del prototipo (three.js, mano derecha) a las de Unity invirtiendo z, para que la imagen sea la misma que en el navegador. Las simulaciones siguen en coordenadas del prototipo.

Controles: WASD o flechas para navegar o caminar, Shift para la ráfaga, Espacio para bucear o subir, clic para ir a un punto (doble clic: con ráfaga), Z y X para girar la cámara, C para la carta, la rueda para el zoom y el botón derecho para orbitar.

Falta respecto al prototipo: el corte de la vitrina (solo se ve el bloque de 34 m), el agua de `fx.js` (color por profundidad y cáusticas), los modelos, las burbujas, la estela, el sonido y el anillo y la flecha sobre el buzo.

## Diferencias con el prototipo (a propósito)

- Al bajar se borra el destino que el buzo tuviera de la inmersión anterior. En el prototipo se quedaba y el buzo echaba a andar hacia él.
- La comba de la manguera se queda apoyada sobre el fondo; en el prototipo se metía bajo la arena.
- Lo que pasa al quedarse sin aire o llegar a un tesoro tocado (quitar la pieza del maletín y dejarla en el fondo, desenterrar, recoger) lo decide el juego con los eventos `OutOfAir` y `ReachedItem`: `DiverSim` no conoce el inventario.

## Pendiente

- El mordisco de la serpiente: `DiverSim` ya aplica el empujón (`Bite`, `Vx`, `Vz`), pero falta portar las criaturas que lo ponen.
- Los valores de `balance.json` (barca, ráfaga, buzo, aire) están como constantes en el código; todavía no se leen del JSON.
