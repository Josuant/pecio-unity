# Barca, buzo, relieve, tesoros y Lonja en C#

C# puro, sin Unity (`noEngineReferences`), como el maletín. Es el bucle de `main.js` portado tal cual: la vista de Unity (modelos, manguera, burbujas, estela, sonidos y avisos) solo lee este estado y reacciona a sus eventos.

| Ensamblado | Carpeta | Qué hace | En el prototipo |
|---|---|---|---|
| `Pecio.World.Logic` | `Code/Runtime/World/Logic` | `Geography` (islas, lugares, fosa, Pozo Azul, puerto, salida, boyas; ruido y `Height`), `Seabed` (rejilla de 1 m y `HeightAt`, la altura exacta de la malla), `Waves` (la ola del agua), `DayClock` (el reloj del día y la luz de cada hora), `Zones` y `ZoneTracker` (en qué zona estás y qué lugares has descubierto), `ChartMap` (la carta: relieve, niebla que se descubre al navegar, alfiler de rumbo y las cuentas de la carta pequeña y la grande), los animales (`SerpentSim`, `Koi`, `FishSchools`, `Birds`), `PMath` | `world.js`: `hash2`, `vnoise`, `fbm`, `height`, `HG`, `hAt`, `addBuoy`; `fx.js`: `waveJS`; `main.js`: `S.clock`, `DAY`, `applyDay`, `zoneAt`, `updateZone`, `updateCreatures`; `chart.js`; `models.js`: `Serpent`, `Fishes`, `Birds` |
| `Pecio.Market` (ya estaba) | `Code/Runtime/Market` | Ahora también `Upgrades`: el nivel de cada mejora, lo que cuesta la siguiente y lo que da (maletín, manguera, aire, sonar, velas) | `state.js`: `UPG`, `S.ups`, `upVal` |
| `Pecio.Boat.Logic` | `Code/Runtime/Boat/Logic` | `BoatSim`: avance, freno, marcha atrás, giro, ráfaga, carga, velas, encallar, borde del mapa, balanceo con las olas, destino tocado, pescante | `main.js`: `updateBoat`, destino de `clickMove` |
| `Pecio.Camera.Logic` | `Code/Runtime/Camera/Logic` | `CameraSim`: azimut y elevación con suavizado, giros de 90°, vista cenital, zoom, órbita, centro que sigue a la barca (o a barca y buzo), base que baja con el fondo, más campo al bucear y en aguas hondas, corte en el Pozo Azul | `main.js`: `updateCamera`, `toggleView`, rueda, Z/X |
| `Pecio.Diver.Logic` | `Code/Runtime/Diver/Logic` | `DiverSim`: bajar, caminar atado a la manguera, aire (más gasto cuanto más hondo), avisos, subir a mano o sin aire (pierde lo último), destino tocado | `main.js`: `diveToggle`, `updateDiver`, `forcedAscent`, destino de `clickMove` |
| `Pecio.Treasure.Logic` | `Code/Runtime/Treasure/Logic` | `TreasureField`: los tesoros del fondo. Dónde caen (`ValidSpot`, repisas del Pozo Azul), los colocados a mano, el cofre oculto, los sueltos al azar y su reposición, el más cercano, excavar montículos, el eco del sonar. `BottleField`: las botellas a la deriva y las ✕ de sus mapas | `main.js`: `validSpot`, `spawnItem`, `holeSpot`, `spawnCommon`, `nearestItem`, `dig`, `respawnT`, `sonar`, `seaSpot`, `spawnBottle`, `updateBottles`, `catchBottle`, `MARKS` |
| `Pecio.Core.Logic` | `Code/Runtime/Core/Logic` | `Expedition`: une el fondo con el maletín, la bolsa y la Lonja. Coger (al maletín o, si no cabe, a la mano), excavar, perder lo último sin aire, devolver al mar, atracar, el cofre (y la boya) al unir la carta, la línea de ayuda. Además, cada fotograma del mundo (`StepWorld`): el reloj y los encargos del día nuevo, las botellas, el sonar y la reposición; las zonas y la carta, las mejoras compradas y las inmersiones. Los animales (`StepCreatures`): la serpiente persigue y muerde (aire, empujón y pierdes lo último que cogiste) y el rojo de los bordes (`ScreenDanger`). `Logbook`: la bitácora. `Effects`: espuma, estela, burbujas y el anillo del toque. `Telemetry`: el registro de la sesión y su informe | `main.js`: `interact`, `pickup`, `forcedAscent`, `bus.dropToWorld`, `bus.onCarta`, `updatePrompt`, `S.atPort`, `sonar`, `frame`, `updatePortTag`, `updateCreatures`, `updatePools`; `items.js`: `resizeInv`, `renderLog`; `telemetry.js` |
| `Pecio.Audio.Logic` | `Code/Runtime/Audio/Logic` | `Synth`: todo el sonido sintetizado, sin archivos: los 17 efectos, el mar (ruido marrón que respira y se apaga bajo el agua), el viento de la ráfaga y la música generativa (acordes y notas sueltas en re mayor pentatónico de día y re dórico de noche, con filtro bajo el agua, eco y bordón en lo hondo). Filtros como los de WebAudio | `audio.js` |

Los datos salen de `Data/Json`: `placements.json` (tesoros colocados), `loot.json` · `seabedCommon` (los sueltos), y el catálogo, la Lonja y las notas como en el maletín. El azar es el del prototipo (`ProtoRandom`, el Park-Miller de `world.js`).

Cada fotograma: `boat.Step(...)`, `diver.Step(...)` y `camera.Step(...)`, en ese orden, igual que en el prototipo. Las mejoras entran como números: velas (`SailMultiplier`), manguera (`hoseLength`) y bomba (`airMax`).

## Pruebas

`DiveGoldenTests` compara con casos generados por `Tools/golden_dive.mjs`, que ejecuta las funciones de `main.js` sacadas del propio archivo (no se exportan) con sustitutos para lo que es solo dibujo:
- **Relieve, ruido y olas**: 821 puntos por todo el mapa, los lugares y las orillas, más 40 de ruido y 40 de olas.
- **18 recorridos con guion**, con la cámara en todos: arrancar, ráfaga hasta agotarla, carga y velas, marcha atrás, encallar, destino tocado, borde del mapa, bajar con la barca rápida o en poco fondo, caminar y subir, manguera corta y larga, quedarse sin aire, el Pozo Azul, el destino del buzo, girar la cámara, la carta y el zoom, y un recorrido largo hasta aguas hondas. Se comparan barca, buzo, cámara (azimut, elevación, zoom, corte, centro, base, posición y encuadre) y eventos en 1.318 fotogramas, con un margen de 1e-7.
- `world.json` tiene la misma geografía que el código.

`LonjaTests` prueba lo de la Lonja y el mundo con los valores del prototipo: las mejoras de `upgrades.json` (costes, niveles y cómo se leen), comprarlas en la Lonja (el maletín crece sin perder nada), pagar la deuda (250, 1.000 o todo lo posible, y el recibo final una sola vez), el reloj (hora, noche, amanecer con encargos nuevos) y la luz de cada hora, las botellas (tres a la vista, lejos y en aguas hondas, a la deriva, recogerlas solo con el buzo a bordo, mapa o monedas, la ✕ que se borra al coger el tesoro, el primer aviso), el sonar (sin mejora, ecos, recarga y el cofre que no delata hasta unir la carta) y las boyas. Las botellas y el sonar no tienen golden: el prototipo usa `Math.random` para decidir si hay mapa.

`MundoTests` prueba las zonas (cada lugar, la placa de profundidad y rumbo, descubrir sin anunciar el puerto de salida), la carta (niebla al empezar y al navegar, borde difuminado, alfiler y las cuentas de las dos cartas), la bitácora (objetivos, lugares, catálogo sin los trozos, notas leídas), la serpiente (patrulla, persigue cerca de la fosa, muerde una vez y descansa, quita aire y te hace soltar lo último), los koi, los peces que se apartan, las gaviotas y los efectos (estela, espuma de la ráfaga, burbujas que suben, anillo del toque, chapoteo). Peces, gaviotas y efectos usan su propio azar: en el prototipo comparten `rnd` con todo lo demás.

`SesionTests` comprueba que `balance.json` dice lo mismo que las constantes del código, el registro y el informe de la sesión (con las mismas claves de JSON que el prototipo), el modo foto y el sintetizador (suena, no satura, acaba cada efecto, silencio, música y bordón, filtros y `setTargetAtTime`).

`TreasureTests` compara la colocación de los tesoros con el prototipo. El generador lee la lista de `main.js` y ejecuta `validSpot`, `holeSpot` y `spawnCommon` con la semilla 12345. Las 79 piezas (38 a mano, 9 del Pozo Azul, el cofre, 28 sueltas y 3 repuestas) salen en el mismo sitio, con el mismo giro y la misma fase, en el mismo orden. También comprueba que `placements.json` es esa lista; solo cambia el redondeo a centímetros, y el rubí sigue en la mano del Coloso. El resto se prueba a mano: coger, no caber, botellas con nota, excavar manteniendo E o al llegar tocando, perder lo último sin aire, devolver al mar, la carta que descubre el cofre y atracar en la Lonja.

Para regenerar los casos (necesita `three` en `Reference/PrototipoWeb`, ver su README):

```bash
node Tools/golden_dive.mjs Reference/PrototipoWeb Assets/_Pecio/Code/Tests/EditMode/Golden/golden_dive.json
```

## Escena de prueba (`Pecio › Crear escena de inmersión`)

Monta `Scenes/Test_Dive.unity` con formas provisionales. Las vistas solo leen las simulaciones:

| Componente | Ensamblado | Qué hace |
|---|---|---|
| `DiveGame` | `Pecio.Core` | Bucle: entrada (teclado, mando, ratón), `Step` de barca, buzo y cámara, avisos |
| `DiveHud` | `Pecio.Core` | HUD provisional: la zona y su placa, día y hora, aire, ráfaga, profundidad, velocidad, doblones, deuda (con su barra), carga, sonar, la etiqueta de la Lonja sobre el muelle (o en el borde, con la distancia), la ayuda de lo que se puede hacer, los avisos, el rojo de los bordes con la serpiente cerca o poco aire, y el recibo final al saldar la deuda |
| `ChartView` | `Pecio.Core` | La carta pequeña (abajo a la derecha, gira con la cámara) y la grande con M: niebla, lugares, botellas, ✕, alfiler (clic para marcar, botón derecho para quitarlo) |
| `LogbookView` | `Pecio.Core` | La bitácora con J o H: objetivos, lugares, catálogo de tesoros y mensajes de las botellas |
| `CreaturesView` | `Pecio.World` | La serpiente de La Garganta, los dos koi, los bancos de peces y las gaviotas (formas provisionales) |
| `VitrinaView` | `Pecio.World` | Los cortes de la vitrina: la tierra en estratos desde el fondo hasta la base y la columna de agua encima, en los cuatro lados del bloque |
| `WaterFx` | `Pecio.World` | Pasa a los sombreadores el tiempo de las olas, la luz del día, el centro de la vitrina y las alturas del fondo |
| `AudioDirector` | `Pecio.Audio` | En la cámara, junto al `AudioListener`: suma el `Synth` a la mezcla en `OnAudioFilterRead` |
| `EffectsView` | `Pecio.Core` | Espuma de la estela y de la ráfaga, burbujas del buzo, el anillo dorado donde tocas y el anillo y la flecha sobre el buzo (rojos con poco aire) |
| `TreasureView` | `Pecio.Treasure` | Tesoros provisionales (forma y color por pieza), montículos que encogen al excavar y destellos que parpadean, más débiles cuanto más hondo o si están enterrados |
| `CaseView` | `Pecio.UI` | El maletín de siempre: con Tab o I fuera del puerto, en modo recogida si algo no cabe, y como Lonja al atracar, con tres pestañas: Mejoras, Encargos y Deuda |
| `BottleView` | `Pecio.Treasure` | Botellas provisionales que se mecen, sus ondas y las ✕ rojas de los mapas sobre el agua |
| `BuoyView` | `Pecio.World` | Las boyas del puerto y la roja del cofre, que sale al unir la carta |
| `DayLightView` | `Pecio.World` | La luz según la hora: color e intensidad de la lámpara, luz ambiente, fondo y el farol de la barca, que se enciende de noche |
| `SeabedView` | `Pecio.World` | Malla del fondo (misma rejilla y triangulación que `Seabed.HeightAt`) con los colores de `tcol` en una textura |
| `WaterView` | `Pecio.World` | Superficie del mar que sigue al bloque y ondula con `Waves.Height` |
| `BoatView` · `DiverView` | `Pecio.Boat` · `Pecio.Diver` | Modelos de cajas con las medidas del prototipo; piernas y manguera |
| `DioramaCamera` | `Pecio.Camera` | Aplica `CameraSim` a la cámara ortográfica |

`ProtoSpace` pasa de las coordenadas del prototipo (three.js, mano derecha) a las de Unity invirtiendo z, para que la imagen sea la misma que en el navegador. Las simulaciones siguen en coordenadas del prototipo.

Controles: WASD o flechas para navegar o caminar, Shift para la ráfaga, Espacio para bucear o subir, E para coger, excavar (mantener) o atracar en la Lonja, Q para el sonar (cuando se compra), Tab o I para el maletín (I o Escape lo cierran), clic para ir a un punto o a un tesoro (doble clic: con ráfaga), Z y X para girar la cámara, C para la vista cenital, M para la carta, J o H para la bitácora (con el botón «Informe de la sesión»), P para el modo foto (arrastrar gira la cámara libre, la rueda hace zoom; P o Escape para salir), N para silenciar, la rueda para el zoom y el botón derecho para orbitar. Con el maletín, la carta grande, la bitácora o el recibo final abiertos la partida se para (el reloj también). En `DiveGame`, «Doblones de más» da oro al empezar para probar las mejoras y la deuda.

La escena no lleva EventSystem: con la entrada clásica de Unity, un EventSystem se queda el teclado y no llega al maletín. Sin él, UI Toolkit lee el teclado y el mando por su cuenta.

El agua de `fx.js` está en `Art/Shaders` (sin probar aún en el editor): `Pecio/Ground` para el fondo y la tierra de los cortes (luz, sombras y el parche bajo el agua: azul con la profundidad, cáusticas y color de lo hondo), `Pecio/Water` para la superficie (transparencia según el fondo, Fresnel, destellos, chispas de noche, espuma en la orilla y borde de la vitrina) y `Pecio/WaterWall` para las paredes de agua. Todo lo de fuera del bloque se recorta (en `DiveGame`, «Clip To Vitrina»). Los tesoros, la barca y los animales siguen con el Lit de URP: sin cáusticas.

El pase final de `fx.js` (Post) es `StudioPostFeature` en el Universal Renderer, con el sombreador `Hidden/Pecio/StudioPost`: desenfoque tilt-shift en dos pases, exposición según la hora, ACES, gamma, saturación, viñeta y grano. Solo actúa en cámaras con `StudioPost`, que recibe de `CameraSim` el desenfoque (según la elevación y el modo foto). El rojo de peligro sigue como viñeta en el HUD. «Pecio › Configurar URP» y «Crear escena de inmersión» añaden el pase al renderer si falta.

La mesa y el zócalo de nogal (main.js: floor, plinth, trim) son `StudioView`: un zócalo de nogal barnizado (Complex Lit con capa de barniz) de 1,8 m con un filo de latón, sobre una mesa `Pecio/StudioFloor` con la sombra suave del zócalo y el fundido a oscuro lejos del bloque. Siguen al centro y bajan con `CameraSim.BaseY`, como la vitrina.

La placa de latón (main.js: plaque, drawPlaque) es `PlaqueView`: UI Toolkit dibuja en una textura de 1024 × 128 el degradado de latón, el marco, los remaches, el nombre de la zona en mayúsculas (Georgia del sistema, en lugar de Marcellus) y la línea de profundidad y coordenadas. Va en la cara del zócalo que mira a la cámara y se reescribe solo al cambiar de zona, como en el prototipo.

El entorno de los reflejos (fx.js: makeEnv) es `StudioEnv` (C# puro, con prueba): la esfera oscura en degradado y los tres paneles de luz. `StudioEnvBaker` lo hornea en `Art/Textures/Env_Estudio.exr`, un cubemap HDR con convolución especular de Unity, y la escena lo usa como reflejo por defecto; la luz ambiente sigue siendo la de tres colores. El menú «Pecio › Hornear entorno de reflejos» lo rehace.

El decorado del mundo (world.js: `buildScatter` y `buildDecor`) es `WorldDecor`, sin Unity: replica las geometrías de three que usa el prototipo (`ProtoGeometry`: caja, cilindro, cono, esfera, cápsula, toro, plano, dodecaedro e icosaedro, con los mismos vértices, normales y orden de caras, más `T`, `merge`, `jitter` y `white`) y monta, con el mismo azar (semilla 12345, primero el arrecife y luego los decorados, en el orden del prototipo):

- el arrecife del fondo: cerebros, platos, ramas, hierba, anémonas, rocas y tubos (los del pozo y la garganta brillan), repartidos por todo el mapa con las reglas de profundidad, manchas y sitios de `buildScatter`;
- Puerto Albor: el muelle (14 tablas, pilotes, noray, caja y salvavidas), cuatro casas, el puesto de la Lonja con su toldo a rayas, tres vecinos, la torre del faro y ocho palmeras; las palmeras de las otras islas y un vecino más;
- la Isla de las Columnas: ocho columnas (algunas rotas) con sus basas y capiteles, el dintel y tres columnas caídas;
- el Coloso Dormido, boca arriba, con el musgo a manchas de ruido (el rubí ya descansa en su mano: se quita el pedestal provisional);
- La Garza de Plata: quilla, cuadernas (tres rotas), tablas, popa, cubierta, mástil caído, cañones y el cofre abierto, con 70 monedas alrededor.

`DecorView` lo pasa a Unity (z invertida y caras al revés): las piezas fijas son mallas fusionadas con colores de vértice y el arrecife se dibuja por instancias (`Graphics.RenderMeshInstanced`, cada pieza con su color, como los `InstancedMesh`), solo lo que cae en la vitrina. Todo usa el sombreador `Pecio/Decor` (colores de vértice, color por instancia, el vaivén de la hierba de `SWAY`, brillo propio y el corte y el parche bajo el agua de `uw`).

La luz del faro (world.js: linterna y haz) es `LighthouseView`, con las medidas de `Lighthouse` (la torre está en el decorado, junto al centro de la isla del puerto, `PORT` + (3,2, 3,6)): la linterna brilla más de noche y el haz, un cono aditivo de 9 m con el sombreador `Pecio/Beam` (recortado a la vitrina), gira a 0,6 rad/s y solo se ve de noche. Para probar la noche sin esperar, `DiveGame` tiene en «Pruebas» la hora al empezar.

Falta respecto al prototipo: los modelos de `models.js` de los peces, la serpiente y los pájaros, que siguen siendo formas provisionales (la barca, el buzo y los tesoros ya son de Meshy). El decorado se dibuja con luz difusa (sin el brillo especular del `MeshStandardMaterial`), y las monedas, que en el prototipo son metálicas, aquí son doradas pero mates.

## Diferencias con el prototipo (a propósito)

- Al bajar se borra el destino que el buzo tuviera de la inmersión anterior. En el prototipo se quedaba y el buzo echaba a andar hacia él.
- La comba de la manguera se queda apoyada sobre el fondo; en el prototipo se metía bajo la arena.
- Lo que pasa al quedarse sin aire o llegar a un tesoro tocado (quitar la pieza del maletín y dejarla en el fondo, desenterrar, recoger) lo decide `Expedition` con los eventos `OutOfAir` (y `LostOnAscent`) y `ReachedItem`: `DiverSim` no conoce el inventario.
- Los tesoros sueltos salen con el azar recién sembrado (12345). En el prototipo el mismo azar ya se había gastado montando el decorado, así que el reparto concreto es otro, aunque con las mismas reglas.
- Las ✕ de los mapas de las botellas salen en la carta, como en el prototipo, y además flotan sobre el agua encima del tesoro (provisional, para encontrarlas en las pruebas).
- Si no encuentra sitio para una botella, el prototipo lo vuelve a intentar sin parar en el mismo fotograma; aquí lo intenta una vez por botella que falte y sigue en el siguiente.
- Pagar la deuda da un aviso («Pagas 250 al astillero Medusa. Quedan…») y comprar sin oro dice cuánto falta; en el prototipo los botones solo se apagaban.
- La luz del día escala la luz que ya tiene la escena (a las 8:38, la hora de salida, queda igual) en vez de copiar las intensidades de three.js. El agua, las cáusticas y la exposición aún no cambian con la hora.
- Tab abre el maletín pero no lo cierra: dentro, Tab pasa el foco a los botones (para teclado y mando). Se cierra con I, Escape o «Cerrar».

- El informe de la sesión se guarda como JSON en `Informes/` dentro de `Application.persistentDataPath` y «Copiar informe» lo deja en el portapapeles. El registro apunta además cuándo entras y sales del modo foto (`photo_on`, `photo_off`).
- Los osciladores de diente de sierra y cuadrada se suavizan (PolyBLEP) para que no pitén; WebAudio los da ya limpios. El ruido sale al momento en vez de un búfer de 3 s.
- Estilo anime pintado (el objetivo visual elegido), primera parte, solo agua y luz:
  - el agua deja ver lo de debajo deformado por las olas: `Pecio/Water` lee la imagen y la profundidad de la escena (activadas en `Pecio_URP`), y la pared de agua de la vitrina va ahora después del agua;
  - bajo el agua, la sombra del sol es blanda según la profundidad (`PecioShadows.hlsl`, 8 muestras) y azulada, y las cáusticas no entran en ella;
  - las sombras llegan a 190 m con un mapa de 4096 (antes 50 m, menos que la distancia de la cámara, y casi no se veían).
  - la superficie tiene rizado fino a pinceladas (ruido estirado que se desplaza) con vetas claras hacia el sol;
  - la barca deja ondas (`Wake`, en `World/Logic`: anillos que nacen en la proa, se abren a 1,7 m/s y duran 3,2 s; parada, uno cada 1,6 s). `WaterFx.SetWake` las pasa a `Pecio/Water`, que las suma: cada anillo deja una línea tenue y donde se juntan (la V de la estela) sale la cresta blanca.
  - lo hundido lleva musgo (`PecioMoss` en `PecioUnderwater.hlsl`): manchas verdes de borde limpio en dos tonos en las caras que miran hacia arriba, desde medio metro bajo el agua, y motas oscuras en todas. Cuánto admite cada pieza: `_Moss` del material, por el alfa del color de vértice y, en el arrecife, del de la instancia (`DecorView.MossOf`: roca entera, corales poco, hierba, anémonas y tubos nada). El fondo, con un poco (0,35). Los modelos importados podrán usar la misma función.
  - la luz del sol va por escalones (`PecioToon`: tres tonos de borde casi limpio) en `Pecio/Decor` y `Pecio/Ground`;
  - el pase final tiene una gradación de color (`Grade` en `PecioStudioPost.shader`, fuerza en `StudioPost.grade`; 0 = la del prototipo): el verde va hacia el turquesa, las sombras de lo frío se tiñen de azul marino y algo más de contraste. Lo cálido (la mesa, la madera, la arena) casi no cambia. Son unas cuentas en el sombreador en lugar de una textura LUT.
  - la espuma de la estela del prototipo, suavizada: más tenue (alfa 0,34 frente a 0,55) y se apaga a lo largo de su vida en vez de desaparecer de golpe (`EffectsView`). La lógica de `Effects` no cambia.
  - filtro pictórico (Kuwahara de cuatro cuadrantes, cuarto pase de `PecioStudioPost.shader`, antes del tilt-shift): aplana las superficies en manchas de color con los bordes nítidos y devuelve encima los destellos, que el filtro se comería. Radio en `StudioPost.paint` (3 px a 1080 de alto; 0 lo quita).
- Modelos de verdad (los de Meshy):
  - se dejan en `Art/Models/<carpeta>` como FBX. `PecioModelImporter` (Editor/Importers) saca las texturas que el FBX trae dentro a `<Modelo>.fbm`, vuelve a importar y pasa sus materiales a `Pecio/Model` con esa textura;
  - `Pecio/Model` es el sombreador de los modelos con textura: luz por escalones, sombra blanda y azul bajo el agua, brillo de borde limpio para metal y gemas (`_Specular`, que se activa si el material venía metálico), musgo (`_Moss`) y parche bajo el agua; recorta a la vitrina si `_Clip`;
  - según la carpeta: `Boat/` y `Diver/` sin recorte ni musgo; `Treasures/` y `Props/` recortados con algo de musgo (0,4); `Sites/`, `Diorama/` y `Terrain/` recortados con todo el musgo; el resto, recortado sin musgo;
  - la barca: `BoatView.model` (lo rellena `Pecio › Crear escena de inmersión` con el primer modelo de `Art/Models/Boat`), con `modelScale`, `modelYaw` y `modelOffset` para ajustar escala, frente y altura. Sin modelo, sigue la de cajas;
  - la barca de verdad: `Art/Models/Boat/FishingSailboat` (de Meshy, 20 000 triángulos, textura de 1024). `BoatView` respeta el giro y la escala que trae la raíz del FBX y les suma los suyos;
  - la entrada automática (`MeshyInbox`, Editor/Importers): el zip descargado de Meshy (o sus archivos sueltos) se deja en `MeshyEntrada/<carpeta>/`, en la raíz del proyecto y fuera de git (`Boat`, `Diver`, `Treasures`, `Props`, `Creatures` o `Sites`). Con el editor abierto, cada 2 s: descomprime, da un nombre corto al modelo (`MeshyNames.Clean`: «Meshy_AI_fishing_sailboat_model_20261207_image-to-3d-texture» → `FishingSailboat`), guarda los originales en `MeshyEntrada/_Hechos/<Nombre>` y lanza Blender sin ventana (`Tools/Meshy/meshy_prepare.py`), que junta las mallas, reduce los triángulos, pone lo más largo a lo largo del frente, lo escala y coloca el origen según la carpeta (`MeshyNames.Presets`; la barca: 3,4 m de eslora y la quilla a 0,25 m bajo el agua) y reduce las texturas de color y metal. El resultado va a `Art/Models/<carpeta>/<Nombre>/` (`<Nombre>.fbx`, `_Color.png`, `_Metal.png`), donde `PecioModelImporter` lo encuentra por nombre. Deja una vista previa con una flecha roja en el frente (`_Hechos/<Nombre>/<Nombre>_vista.png`);
  - el frente es +Y en Blender, −Z local en Unity (la proa del prototipo). Qué punta es la proa no se puede saber solo: si sale al revés, `Pecio › Meshy › Girar 180°` con el modelo seleccionado lo rehace desde los originales. Blender se busca en `Program Files/Blender Foundation` o se elige en `Pecio › Meshy › Elegir Blender…`;
  - generar desde aquí: con la CLI de Meshy (`npm install -g meshy-cli@0.8`, `meshy auth login --device`) se pide el modelo, se descargan el FBX, `base_color` y `metallic` con el mismo nombre (`<Nombre>.fbx`, `<Nombre>.png`, `<Nombre>_metallic.png`) y se dejan en `MeshyEntrada/<carpeta>/<Nombre>/`. Primero el cofre: `Art/Models/Treasures/Cofre` (texto a 3D, 30 créditos; 3,8 M → 3000 triángulos). Después los otros 23 tesoros en modo juego (`--model-type smart-topology --ai-model meshy-t2 --target-polycount 3000`, y la textura con `--texture-prompt` que diga colores y materiales de cada pieza: sin ellos sale de cualquier color), 15 créditos cada uno;
  - los tesoros usan su modelo si lo hay: la carpeta se llama como el objeto (`Cofre` ↔ `cofre`, `PerlaNegra` ↔ `perla_negra`; `TreasureModels.Matches`). `Pecio › Crear escena de inmersión` pone en `TreasureView.models` todos los de `Art/Models/Treasures`, y `TreasureView` lo monta con su lado más largo al tamaño que tenía en el prototipo (`TreasureModels.Length`: la tabla de models.js; el cofre, 2,5 → 1,25 m con su escala 0,5; sin dato, lo de la caja provisional) y la base en el suelo. Lo que el prototipo tumba en el fondo (ídolo, ánfora y sus piezas, cáliz, bota) se tumba (`TreasureModels.Lies`); los tres trozos de carta comparten `CartaTrozo`. Sin modelo, la pieza provisional de siempre;
  - el buzo de Meshy (`Art/Models/Diver/Buzo`): texto a 3D en modo juego (5 + 10 créditos), con esqueleto de Meshy (rigging, 5 créditos; 1,5 m, 24 huesos, 12 500 triángulos) y sus animaciones de caminar y correr. No pasa por `MeshyInbox`: juntar mallas o reducir triángulos rompería el esqueleto. `Tools/Meshy/meshy_rig.py` (Blender sin ventana) deja el personaje sin texturas dentro (`Buzo.fbx`, `Buzo_Color.png`, `Buzo_Metal.png`) y las animaciones solo con el esqueleto (`Buzo_Caminar.fbx`, `Buzo_Correr.fbx`). `PecioModelImporter` importa lo de `Art/Models/Diver` con animación «legacy» y no busca texturas en los FBX que solo traen animación. `Pecio › Crear escena de inmersión` pone en `DiverView` el modelo (`buzoModel`) y el clip de caminar (`walkClip`); `DiverView` no lo reproduce solo, sino que pone su tiempo al paso de `DiverSim.Walk` (un ciclo del clip por vuelta del seno de las piernas del prototipo), así que anda cuando el buzo anda y se para cuando se para. Los personajes con esqueleto de Meshy miran a +Z: `modelYaw` = 180. La manguera sale de la mochila (`modelBack`). Sin modelo, el buzo de cajas con sus piernas;
  - los mapas de relieve y rugosidad de Meshy no se usan (el estilo es plano); el de metal decide dónde brilla (`_MetalMap` de `Pecio/Model`).


## Pendiente

- Probar en Play todo lo nuevo: la Lonja (mejoras, deuda, recibo), el día y la noche, las botellas, el sonar y la boya, las zonas y la etiqueta de la Lonja, la carta, la bitácora, los animales y el mordisco, y los efectos. Antes hay que rehacer la escena (Pecio › Crear escena de inmersión) para que tenga las vistas nuevas.
- Probar en el editor los sombreadores del agua y la vitrina, el pase final de imagen y los modelos de verdad.
- Los valores de `balance.json` (barca, ráfaga, buzo, aire) siguen como constantes en el código; `SesionTests` avisa si el JSON y el código dejan de coincidir.
