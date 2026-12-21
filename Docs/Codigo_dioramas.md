# Los dioramas que se unen (prototipo)

La mecánica: cada diorama es una caja con su mundo. Al juntar dos por un lado, la pared se abre y lo de uno pasa al
otro. El primer caso es el mar y una ciudad en llamas: el agua apaga el fuego, pero si las cajas siguen unidas, inunda.

## Probarlo

Abrir `Scenes/Test_Dioramas.unity` y dar a Play (si falta, menú **Pecio › Crear escena de dioramas**).

- Arrastrar una caja la mueve; arrimada a otra, encaja; al soltarla, se unen. Tirar de ella las separa.
- Botón derecho gira la vista, la rueda acerca, R empieza de nuevo y U oculta la interfaz.

## Dónde está cada cosa

- `Code/Runtime/Dioramas/Logic` (sin Unity, con pruebas en `DioramaTests.cs`):
  - `Diorama`: una caja de 16 m en 48×48 celdas, con suelo, agua, macizos y desagües.
  - `DioramaTable`: mover, encajar, unir y separar cajas, y el agua que corre por todas. Admite más de dos cajas.
  - `Worlds`: el terreno del mar y de la ciudad, y dónde van las casas.
  - `CityFire`: arder, contagiar, apagarse, inundarse y el final de la partida.
  - `Floater`: la barca, que la corriente puede llevar de una caja a otra.
- `Code/Runtime/Dioramas`: `DioramaGame` (ratón, cámara), `BoxView` (la caja y su agua), `CityView`, `Puffs`, `DioramaHud`.
- `Art/Shaders/Diorama*.shader`: el agua, las llamas y el cristal. Lo macizo usa `Pecio/Model`.

## Capturas sin abrir el editor

`Unity -batchmode -projectPath … -executeMethod Pecio.Editor.DioramaSceneBuilder.CaptureBatch` juega una partida sola y
deja las imágenes en `Logs/Dioramas`.

## Pendiente

- Sonido y música.
- Más mundos (desierto, selva, espacio…) y más elementos que pasen de uno a otro además del agua.
- El reparto de agua no pasa en diagonal: cuatro cajas en cuadro solo se tocan por los lados.
