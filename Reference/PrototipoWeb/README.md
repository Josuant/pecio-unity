# Prototipo web de Pecio (referencia)

El código del prototipo jugable en three.js (0.160) del que sale la versión de Unity. Es **solo referencia**: no se compila en Unity y está fuera de `Assets/` para que Unity no lo importe.

- Versión publicada: https://claude.ai/artifact/JUwFou6DAcDrqiYYK9yKYU
- Documento de diseño: https://claude.ai/artifact/TVqDFK3pBEkBNeCrr2BGvW
- Plan de paso a Unity: https://claude.ai/artifact/M6yJqLre9BsPnE6drLGhsr

## Qué hay en cada archivo

| Archivo | Qué contiene | Equivalente en Unity (ver bitácora, hoja Insumos) |
|---|---|---|
| `index.html` | HUD, maletín, Lonja, carta, bitácora y todo el CSS | `UI/` (UXML/USS), `CaseView` |
| `js/main.js` | Bucle de juego: barca, ráfaga, buzo, aire, cámara, tesoros del mundo, botellas, HUD | `Boat`, `Diver`, `World`, `Camera`, `UI` |
| `js/items.js` | Tesoros, maletín, combinaciones, precios, Lonja, bitácora | `Data`, `Inventory`, `Market`, `CaseSession` (ya portado) |
| `js/state.js` | Estado de la partida y mejoras | `Core/GameState`, `Market/UpgradeService` |
| `js/world.js` | Mapa de alturas, islas, lugares, Pozo Azul, decorado | `World`, terreno, `Data/Json/world.json` |
| `js/models.js` | Modelos low-poly hechos con código (barca, buzo, tesoros, criaturas) | Referencia para `Art/Models` |
| `js/fx.js` | Corte de la vitrina, agua, cáusticas, posproceso | `Art/Shaders`, `Settings/Volumes` |
| `js/chart.js` | Carta náutica: minimapa con niebla y carta completa | `UI/ChartMinimap`, `FullChart` |
| `js/audio.js` | Efectos sintetizados y música generativa por capas | FMOD, `AudioDirector` |
| `js/telemetry.js` | Registro de eventos de las pruebas de juego | `Telemetry` |

## Verlo en el navegador

Los módulos ES no cargan desde `file://`. Desde esta carpeta:

```bash
python -m http.server 8765
```

Luego abre http://localhost:8765. three.js se carga desde un CDN, así que hace falta conexión.

## Herramientas

`Tools/export_prototype.mjs`, `Tools/golden_cases.mjs` y `Tools/golden_dive.mjs` importan estos módulos con Node y necesitan `three` instalado aquí:

```bash
cd Reference/PrototipoWeb && npm install && cd ../..
node Tools/export_prototype.mjs Reference/PrototipoWeb Assets/_Pecio/Data/Json
node Tools/golden_cases.mjs Reference/PrototipoWeb Assets/_Pecio/Code/Tests/EditMode/Golden/golden_case.json
node Tools/golden_dive.mjs Reference/PrototipoWeb Assets/_Pecio/Code/Tests/EditMode/Golden/golden_dive.json
```
