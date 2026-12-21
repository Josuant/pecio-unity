# Los dioramas que se unen (prototipo)

La mecánica: cada diorama es una caja con su mundo. Al juntar dos por un lado, la pared se abre y lo de uno pasa al
otro. El primer caso es el mar y una ciudad en llamas: el agua apaga el fuego, pero si las cajas siguen unidas, inunda.
El desierto cierra el círculo: su arena se bebe la inundación y, con bastante agua, brota un oasis y aflora una ruina.
Se gana con el fuego apagado, la ciudad seca y el oasis florecido.

## Probarlo

Abrir `Scenes/Test_Dioramas.unity` y dar a Play (si falta, menú **Pecio › Crear escena de dioramas**).

- Arrastrar una caja la mueve; arrimada a otra, encaja; al soltarla, se unen. Tirar de ella las separa.
- Botón derecho gira la vista, la rueda acerca, R empieza de nuevo y U oculta la interfaz.

## Dónde está cada cosa

- `Code/Runtime/Dioramas/Logic` (sin Unity, con pruebas en `DioramaTests.cs`):
  - `Diorama`: una caja de 16 m en 48×48 celdas, con suelo, agua, macizos, desagües y subsuelo.
  - `Cave`: el subsuelo de una caja.
  - `DioramaTable`: mover, encajar, unir y separar cajas, y el agua que corre por todas. Admite más de dos cajas.
  - `Worlds`: el terreno del mar, la ciudad y el desierto, y dónde van las casas.
  - `CityFire`: arder, contagiar, apagarse, inundarse y el final de la partida.
  - `Oasis`: lo que brota donde la arena está húmeda (`Diorama.Soaked`, que llena `DioramaTable`) y cuándo florece.
  - `Floater`: la barca, que la corriente puede llevar de una caja a otra.
- `Code/Runtime/Dioramas`: `DioramaGame` (ratón, cámara), `BoxView` (la caja y su agua), `CityView`, `DesertView`, `SeaView` (faro, arrecife y peces), `Cutaway` (lo enterrado que se ve en los cortes), `Puffs`, `DioramaHud`.
- `Art/Shaders/Diorama*.shader`: el agua, las llamas y el cristal. Lo macizo usa `Pecio/Model`.

El agua necesita la profundidad de lo opaco **antes** de lo transparente, y el renderer del proyecto la copia después
(`m_CopyDepthMode: 1`). Por eso la cámara de esta escena lleva `StudioPost.depthForWater`; sin él, el agua no ve el fondo.

## La caja es un cubo

16 m de lado por casi 17 de alto (`BoxView`): 1 de zócalo (`Plinth`), 6,5 de tierra o mar (`Depth`) y 9,4 de cristal
(`GlassHeight`). La altura 0 de la simulación queda en `BoxView.Zero`, no en el zócalo.

Lo hondo es solo para la vista. El agua que corre sigue teniendo 2,4 m, y el resto del mar es agua quieta
(`Diorama.Below`): si contase, al abrir la pared caería sobre la ciudad varias veces más agua y no habría dilema. En el
sombreador del agua, el fondo de la caja va escrito a mano (1 m): si cambia `Plinth`, hay que cambiarlo también ahí.

## El subsuelo

Las cajas también se comunican por debajo. Cada una puede tener un `Cave`: huecos comunicados con el agua a la misma
altura en todos, y galerías que llegan a los cuatro lados a la misma altura (`Cave.Mouth`). `DioramaTable.Under` pasa el
agua de una a otra según el desnivel. El agua no se crea ni se pierde: hay pruebas de ello.

- **Ciudad:** lo que tragan las bocas de la calle va a la alcantarilla y la bodega (unos 33 m³). Al llenarse dejan de
  tragar y, si el agua de abajo empuja desde más alto, la devuelven a la calle.
- **Mar:** no tiene `Cave`; su orilla da a las galerías de la otra caja y las llena.
- **Desierto:** el agua cae a la caverna, y desde ahí moja la arena por debajo (`WickFrom`), primero la hondonada. Sirve
  hasta la mitad de lo que puede beber la arena: ayuda al oasis, pero no lo hace florecer sola.

Se ve en los cortes: `Cutaway` dibuja los huecos y la forma del agua, y `DioramaUnder.shader` la enseña hasta su altura.

## Capturas

Con el editor abierto, menú **Pecio › Capturar dioramas**. Sin él, `Unity -batchmode -projectPath … -executeMethod Pecio.Editor.DioramaSceneBuilder.CaptureBatch` juega una partida sola y
deja las imágenes en `Logs/Dioramas`.

## Pendiente

- Sonido y música.
- Más mundos (selva, espacio…) y más elementos que pasen de uno a otro además del agua.
- El reparto de agua no pasa en diagonal: cuatro cajas en cuadro solo se tocan por los lados.
