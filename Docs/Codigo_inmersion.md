# Barca, buzo y relieve en C#

C# puro, sin Unity (`noEngineReferences`), como el maletín. Es el bucle de `main.js` portado tal cual: la vista de Unity (modelos, manguera, burbujas, estela, sonidos y avisos) solo lee este estado y reacciona a sus eventos.

| Ensamblado | Carpeta | Qué hace | En el prototipo |
|---|---|---|---|
| `Pecio.World.Logic` | `Code/Runtime/World/Logic` | `Geography` (islas, lugares, fosa, Pozo Azul, puerto, salida; ruido y `Height`), `Seabed` (rejilla de 1 m y `HeightAt`, la altura exacta de la malla), `Waves` (la ola del agua), `PMath` | `world.js`: `hash2`, `vnoise`, `fbm`, `height`, `HG`, `hAt`; `fx.js`: `waveJS` |
| `Pecio.Boat.Logic` | `Code/Runtime/Boat/Logic` | `BoatSim`: avance, freno, marcha atrás, giro, ráfaga, carga, velas, encallar, borde del mapa, balanceo con las olas, destino tocado, pescante | `main.js`: `updateBoat`, destino de `clickMove` |
| `Pecio.Diver.Logic` | `Code/Runtime/Diver/Logic` | `DiverSim`: bajar, caminar atado a la manguera, aire (más gasto cuanto más hondo), avisos, subir a mano o sin aire (pierde lo último), destino tocado | `main.js`: `diveToggle`, `updateDiver`, `forcedAscent`, destino de `clickMove` |

Cada fotograma: `boat.Step(...)` y después `diver.Step(...)`, igual que en el prototipo. Las mejoras entran como números: velas (`SailMultiplier`), manguera (`hoseLength`) y bomba (`airMax`).

## Pruebas

`DiveGoldenTests` compara con casos generados por `Tools/golden_dive.mjs`, que ejecuta las funciones de `main.js` sacadas del propio archivo (no se exportan) con sustitutos para lo que es solo dibujo:
- **Relieve, ruido y olas**: 821 puntos por todo el mapa, los lugares y las orillas, más 40 de ruido y 40 de olas.
- **16 recorridos con guion**: arrancar, ráfaga hasta agotarla, carga y velas, marcha atrás, encallar, destino tocado, borde del mapa, bajar con la barca rápida o en poco fondo, caminar y subir, manguera corta y larga, quedarse sin aire, el Pozo Azul y el destino del buzo. Se comparan posición, velocidad, rumbo, balanceo, ráfaga, aire, paso y eventos en 1.199 fotogramas, con un margen de 1e-7.
- `world.json` tiene la misma geografía que el código.

Para regenerar los casos (necesita `three` en `Reference/PrototipoWeb`, ver su README):

```bash
node Tools/golden_dive.mjs Reference/PrototipoWeb Assets/_Pecio/Code/Tests/EditMode/Golden/golden_dive.json
```

## Diferencias con el prototipo (a propósito)

- Al bajar se borra el destino que el buzo tuviera de la inmersión anterior. En el prototipo se quedaba y el buzo echaba a andar hacia él.
- Lo que pasa al quedarse sin aire o llegar a un tesoro tocado (quitar la pieza del maletín y dejarla en el fondo, desenterrar, recoger) lo decide el juego con los eventos `OutOfAir` y `ReachedItem`: `DiverSim` no conoce el inventario.

## Pendiente

- El mordisco de la serpiente: `DiverSim` ya aplica el empujón (`Bite`, `Vx`, `Vz`), pero falta portar las criaturas que lo ponen.
- Los valores de `balance.json` (barca, ráfaga, buzo, aire) están como constantes en el código; todavía no se leen del JSON.
