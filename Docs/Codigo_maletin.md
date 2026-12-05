# Maletín y Lonja en C#

C# puro, sin depender de Unity (`noEngineReferences`), para poder probarlo en el editor y fuera de él.

| Ensamblado | Carpeta | Qué hace |
|---|---|---|
| `Pecio.Data` | `Code/Runtime/Data` | `ItemDef`, `ItemCatalog`, reglas de engaste, conjuntos y pilas, `MarketConfig`, `OrderDef` |
| `Pecio.Data.Json` | `Code/Runtime/Data/Json` | `CatalogJson`: lee `Data/Json/*.json` (Newtonsoft) |
| `Pecio.Inventory` | `Code/Runtime/Inventory` | `ItemInstance`, `ItemFactory`, `Valuation` (valor, peso, nombre), `InventoryGrid` (encajar, girar, autocolocar, ordenar, ampliar), `CombineSystem` |
| `Pecio.Market` | `Code/Runtime/Market` | `MarketService` (demanda, encargos, precio, vender, chatarra, limpiar, deuda), `Purse`, `IRandomSource` |
| `Pecio.Tests.EditMode` | `Code/Tests/EditMode` | Pruebas NUnit |

## Pruebas

- **Paridad con el prototipo** (`GoldenParityTests`): 719 casos calculados con `items.js` por `Tools/golden_cases.mjs`. Cubren valor, peso y nombre de 36 piezas; 432 precios, combinando demanda y encargos; los 225 pares posibles de combinación; y el autocolocado en maletines de 6×5 y 8×6.
- **Comportamiento**: hay 42 pruebas más. Cubren la cuadrícula, las combinaciones (incluidos los rechazos y el «no hay hueco») y la Lonja (encargos de un solo uso, chatarra, limpieza con azar fijo, deuda).

Para correrlas:
- **En Unity:** Window › General › Test Runner › EditMode. Hace falta el paquete `com.unity.nuget.newtonsoft-json`.
- **Sin Unity:** `dotnet test Tools/CoreTests`, con el SDK de .NET 8.

Si se cambia una regla del prototipo, hay que regenerar los casos de referencia:

```bash
node Tools/golden_cases.mjs ../pecio Assets/_Pecio/Code/Tests/EditMode/Golden/golden_case.json
```

## Diferencias con el prototipo (a propósito)

- Los encargos son datos (`itemIds`, `minGems`, `minCount`), no código JS. El exportador los traduce.
- La vista previa de «Vender todo» descuenta los encargos que ya se usaron. En el prototipo contaba dos veces el mismo encargo si llevabas dos piezas que lo cumplían.
- El azar se inyecta (`IRandomSource`), así que el día y la limpieza de concreciones se pueden reproducir con una semilla.
- «3 doblónes» → «3 doblones». La errata también está corregida en el `items.js` local del prototipo.

## Igual que en el prototipo (revisar en diseño)

- La ánfora incompleta pesa siempre 1,6 kg, tenga las piezas que tenga.
- Vender chatarra no cuenta como pieza vendida en las estadísticas.

## Pantalla del maletín (UI Toolkit)

| Pieza | Dónde | Qué hace |
|---|---|---|
| `CaseSession` | `Code/Runtime/UI/Logic` (`Pecio.UI.Logic`, sin Unity) | Estado de la pantalla: seleccionar, coger, soltar con vista previa (hueco, combinar, bloqueado), girar, cursor de mando, vender, limpiar, devolver al mar, cerrar. Avisos y sonidos como eventos. |
| `CaseView` | `Code/Runtime/UI/Case` (`Pecio.UI`) | Dibuja la sesión y le pasa la entrada. Ratón y táctil: arrastrar, tocar para soltar, clic derecho o R para girar. Teclado y mando: cruceta mueve el cursor, A coge y suelta, B cancela; X gira e Y es la acción principal si está el Input System. |
| `UI_Case.uxml`, `Case.uss`, `PecioTheme.tss` | `UI/Uxml`, `UI/Uss` | Maqueta y estilo, con los colores del prototipo. |
| `ItemIconSet` | `Code/Runtime/UI/Case` | Iconos por id. Mientras no existan, cada pieza se dibuja como un bloque de color por categoría con sus iniciales. |
| `PecioJsonData` | `Code/Runtime/Data/Unity` | Los JSON como TextAssets, hasta que exista el importador a ScriptableObjects. |
| `CaseSandbox`, `TestSceneBuilder` | `Code/Runtime/UI/Case`, `Code/Editor` | Banco de pruebas, y el menú **Pecio › Crear escena de prueba del maletín** que monta `Scenes/Test_Inventory.unity`. |

Para probarla: menú **Pecio › Crear escena de prueba del maletín** y luego Play. La barra de arriba a la izquierda cambia entre maletín, Lonja, recoger una pieza que no cabe y día nuevo.
