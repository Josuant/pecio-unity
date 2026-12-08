# Pecio (Unity)

Juego de buceo en busca de tesoros, con vista isométrica de diorama en corte. Es el paso a Unity 6 (URP) del prototipo web.

- `Assets/_Pecio/`: el proyecto. Las carpetas y la forma de nombrar archivos están en `Docs/Pecio_Bitacora_Insumos.xlsx`, hoja «Estructura Unity».
- `Assets/_Pecio/Data/Json/`: datos exportados del prototipo.
- `Assets/_Pecio/Code/`: código C#. La lógica del maletín y la Lonja está explicada en `Docs/Codigo_maletin.md`; la de la barca, el buzo y el relieve, en `Docs/Codigo_inmersion.md`.
- `Docs/`: la bitácora de insumos y las notas técnicas.
- `Reference/PrototipoWeb/`: el código del prototipo web en three.js (solo referencia, fuera de `Assets/`). Su `README.md` dice qué hay en cada archivo y a qué parte de Unity corresponde.
- `Tools/`: el exportador del prototipo, los casos de referencia, la bitácora y las pruebas fuera de Unity.

Para correr las pruebas sin Unity:

```bash
dotnet test Tools/CoreTests
```
