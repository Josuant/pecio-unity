# Construye la bitácora de insumos de Pecio (Excel) a partir de la lista de abajo y de los JSON exportados.
import json, os
from openpyxl import Workbook
from openpyxl.styles import Font, PatternFill, Alignment, Border, Side
from openpyxl.worksheet.datavalidation import DataValidation
from openpyxl.worksheet.table import Table, TableStyleInfo
from openpyxl.formatting.rule import FormulaRule
from openpyxl.comments import Comment

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
J = lambda n: json.load(open(os.path.join(ROOT, 'Assets/_Pecio/Data/Json', n), encoding='utf-8'))
items, balance, world = J('items.json')['items'], J('balance.json'), J('world.json')
P = 'Assets/_Pecio/'

ESTADOS = ['Pendiente', 'En curso', 'Hecho', 'Bloqueado', 'Referencia']
ROLES = ['Programación', 'Arte 3D', 'Arte técnico', 'Diseño', 'Audio', 'Interfaz', 'Producción']
HITOS = ['M0 Preproducción', 'M1 Sistemas', 'M2 Arte y audio', 'M3 Equilibrio', 'M4 Vertical slice', 'M5 Steam', 'Después de la slice']
CATS = ['Modelo 3D', 'Animación', 'Material y textura', 'Shader', 'VFX', 'Música', 'Efecto de sonido', 'Código', 'Datos', 'Interfaz', 'Escena', 'Plataforma', 'Documento']

rows = []  # (cat, nombre, descripción, ruta, formato, origen en el prototipo, slice, hito, rol, estado, notas)
def R(cat, name, desc, path, fmt, src, slice_, hito, rol, estado='Pendiente', notas=''):
    rows.append([cat, name, desc, path, fmt, src, slice_, hito, rol, estado, notas])

# ---------- modelos 3D ----------
M = P + 'Art/Models/'
R('Modelo 3D', 'Barca', 'Casco de madera, vela, bandera, timón y pescante del que cuelga el buzo. Se hunde unos cm con la carga.', M + 'Boat/MDL_Boat.fbx', 'FBX', 'models.js · buildBoat()', 'Sí', 'M2 Arte y audio', 'Arte 3D')
R('Modelo 3D', 'Buzo de escafandra', 'Casco de latón con lámpara, traje, botas de plomo. Riggeado para caminar, bajar, subir, cavar y recoger.', M + 'Diver/MDL_Diver.fbx', 'FBX (rig)', 'models.js · buildDiver()', 'Sí', 'M2 Arte y audio', 'Arte 3D', notas='Silueta visible a través de rocas (shader x-ray)')
R('Modelo 3D', 'Ancla', 'Ancla que baja con el buzo y queda en el fondo durante la inmersión.', M + 'Boat/MDL_Anchor.fbx', 'FBX', 'main.js · anchorMesh', 'Sí', 'M2 Arte y audio', 'Arte 3D')
for it in items:
    if it['id'] in ('anfora_inc', 'carta_inc'):
        R('Modelo 3D', f"Tesoro · {it['name']}", 'Estado intermedio de un conjunto: muestra las piezas ya unidas.', M + f"Treasures/MDL_{it['id']}.fbx", 'FBX', 'models.js · itemModel()', 'Sí', 'M2 Arte y audio', 'Arte 3D', notas='Variantes por combinación de piezas')
        continue
    extra = ''
    if it['sockets']: extra = f"Engastes visibles para {', '.join(it['sockets'])} (hasta {it['maxSockets']})."
    if it['id'] == 'doblones': extra = 'Variantes de pila de 1 a 5 monedas.'
    R('Modelo 3D', f"Tesoro · {it['name']}", (f"{it['gridW']}×{it['gridH']} casillas, {it['baseValue']} doblones. " + extra).strip(), M + f"Treasures/MDL_{it['id']}.fbx", 'FBX', 'models.js · itemModel()', 'Sí' if it['id'] != 'cofre' else 'No', 'M2 Arte y audio', 'Arte 3D', notas='El icono del maletín se renderiza del modelo (herramienta de iconos)')
R('Modelo 3D', 'Montículo de arena', 'Marca de tesoro enterrado; se encoge al cavar.', M + 'Props/MDL_SandMound.fbx', 'FBX', 'main.js · moundGeo', 'Sí', 'M2 Arte y audio', 'Arte 3D')
R('Modelo 3D', 'Botella a la deriva', 'Versión flotante de la botella con mensaje, de vidrio verde y corcho.', M + 'Props/MDL_DriftBottle.fbx', 'FBX', 'main.js · spawnBottle()', 'Sí', 'M2 Arte y audio', 'Arte 3D', notas='Puede reutilizar el modelo del tesoro botella')
R('Modelo 3D', 'Boya de la X', 'Boya roja que marca el cofre cuando se completa la carta.', M + 'Props/MDL_XBuoy.fbx', 'FBX', 'world.js · buildDecor()', 'No', 'Después de la slice', 'Arte 3D')
for sid, name, desc, sl in [
    ('Port', 'Puerto Albor', 'Isla con muelle, Lonja, casas, palmeras y faro. Punto de venta.', 'Sí'),
    ('Colossus', 'El Coloso Dormido', 'Estatua gigante tumbada en el fondo, con la mano abierta que guarda el rubí.', 'Sí'),
    ('Wreck', 'La Garza de Plata', 'Pecio de un galeón partido, con tesoros dentro y alrededor.', 'No'),
    ('Lagoon', 'Laguna de los Guardianes', 'Laguna somera con el ídolo de jade y los koi guardianes.', 'No'),
    ('Ruins', 'Isla de las Columnas', 'Ruinas sumergidas con columnas caídas.', 'No'),
    ('Trench', 'La Garganta', 'Fosa profunda donde vive la serpiente; perlas negras.', 'No'),
    ('BlueHole', 'El Pozo Azul', 'Pozo de 32 m con cuatro repisas; se ve en sección cuando el buzo baja.', 'Sí')]:
    R('Modelo 3D', f'Lugar · {name}', desc, M + f'Sites/{sid}/', 'FBX + prefab', 'world.js · buildDecor() / height()', sl, 'M2 Arte y audio', 'Arte 3D')
R('Modelo 3D', 'Islas menores (×3)', 'Islotes de relleno del archipiélago.', M + 'Sites/Islets/', 'FBX', 'world.js · ISLANDS', 'No', 'Después de la slice', 'Arte 3D')
R('Modelo 3D', 'Terreno del archipiélago', 'Fondo marino modelado a mano (o esculpido) a partir del mapa de alturas del prototipo.', M + 'Terrain/', 'FBX o Terrain', 'world.js · height()', 'Sí', 'M1 Sistemas', 'Arte técnico', notas='Exportar el heightmap del prototipo como guía (PNG 16 bits)')
R('Modelo 3D', 'Rocas, corales, anémonas, algas', 'Kit de escenario submarino con variantes de color.', M + 'Props/Seabed/', 'FBX', 'world.js · buildScatter()', 'Sí', 'M2 Arte y audio', 'Arte 3D')
R('Modelo 3D', 'Koi guardianes', 'Peces grandes que nadan en círculo sobre lo que custodian.', M + 'Creatures/MDL_Koi.fbx', 'FBX (rig)', 'models.js · buildKoi()', 'No', 'Después de la slice', 'Arte 3D')
R('Modelo 3D', 'Bancos de peces', 'Peces pequeños en banco (boids).', M + 'Creatures/MDL_FishSmall.fbx', 'FBX', 'models.js · Fishes', 'Sí', 'M2 Arte y audio', 'Arte 3D')
R('Modelo 3D', 'Serpiente de La Garganta', 'Criatura larga y segmentada que persigue burbujas y muerde.', M + 'Creatures/MDL_Serpent.fbx', 'FBX (rig)', 'models.js · Serpent', 'No', 'Después de la slice', 'Arte 3D')
R('Modelo 3D', 'Gaviotas', 'Aves que sobrevuelan el diorama.', M + 'Creatures/MDL_Gull.fbx', 'FBX (rig)', 'models.js · Birds', 'No', 'M2 Arte y audio', 'Arte 3D')
R('Modelo 3D', 'Peana del diorama', 'Base de madera con moldura dorada y placa con el nombre de la zona.', M + 'Diorama/MDL_Plinth.fbx', 'FBX', 'main.js · plinth, trim, plaque', 'Sí', 'M2 Arte y audio', 'Arte 3D')
R('Modelo 3D', 'Suelo de estudio', 'Superficie sobre la que descansa la maqueta, con sombra de contacto.', M + 'Diorama/MDL_StudioFloor.fbx', 'FBX', 'main.js · floor', 'Sí', 'M2 Arte y audio', 'Arte técnico')

# ---------- animación ----------
A = P + 'Art/Animations/'
for n, d in [('Caminar en el fondo', 'Paso lento con botas de plomo'), ('Bajar y subir', 'Descenso por la manguera y ascenso'), ('Cavar', 'Remover arena con las manos'), ('Recoger', 'Agacharse y guardar en el maletín'), ('Mordisco', 'Empujón al recibir el mordisco de la serpiente'), ('Reposo', 'Respiración en el sitio, burbujas')]:
    R('Animación', f'Buzo · {n}', d, A + 'Diver/', 'FBX / Animator', 'main.js · updateDiver()', 'Sí' if n != 'Mordisco' else 'No', 'M2 Arte y audio', 'Arte 3D')
R('Animación', 'Barca · balanceo y bandera', 'Cabeceo con las olas, bandera al viento, proa alta en la ráfaga.', A + 'Boat/', 'Animator / código', 'main.js · updateBoat()', 'Sí', 'M2 Arte y audio', 'Arte técnico')
R('Animación', 'Criaturas · nado', 'Ciclos de nado para koi, peces y serpiente.', A + 'Creatures/', 'FBX', 'models.js', 'No', 'Después de la slice', 'Arte 3D')

# ---------- materiales y texturas ----------
T = P + 'Art/Materials/'
for n, d in [('Arena y roca del fondo', 'Mezcla por altura y pendiente'), ('Estratos del corte', 'Bandas de color por profundidad en las paredes de la vitrina'), ('Oro y plata', 'Metal pulido con rugosidad de miniatura'), ('Gemas y perlas', 'Translucidez y brillo'), ('Madera de la barca y la peana', 'Veta pintada a mano'), ('Vidrio de botella', 'Verde translúcido'), ('Latón del buzo', 'Metal envejecido'), ('Piedra del Coloso y ruinas', 'Piedra con algas')]:
    R('Material y textura', n, d, T, 'Material URP + texturas PNG', 'models.js / world.js', 'Sí', 'M2 Arte y audio', 'Arte 3D')

# ---------- shaders ----------
S = P + 'Art/Shaders/'
R('Shader', 'Corte de la vitrina', 'Recorte por posición en mundo del bloque de 34×34 m; común a todos los materiales del mundo.', S + 'SG_DioramaClip.shadersubgraph', 'Shader Graph (subgráfico)', 'fx.js · setClip()', 'Sí', 'M0 Preproducción', 'Arte técnico', notas='Riesgo principal de rendimiento en Switch')
R('Shader', 'Paredes de estratos', 'Malla o tapa por stencil en los bordes del corte, con estratos.', S + 'SG_StrataWall.shadergraph', 'Shader Graph + Renderer Feature', 'world.js · Walls', 'Sí', 'M0 Preproducción', 'Arte técnico')
R('Shader', 'Superficie del agua', 'Color por profundidad, fresnel, brillos finos, espuma en la orilla.', S + 'SG_WaterSurface.shadergraph', 'Shader Graph', 'fx.js · waterSurface()', 'Sí', 'M1 Sistemas', 'Arte técnico')
R('Shader', 'Pared de agua', 'Cara lateral del agua en el corte de la vitrina.', S + 'SG_WaterWall.shadergraph', 'Shader Graph', 'fx.js · waterWallMat()', 'Sí', 'M1 Sistemas', 'Arte técnico')
R('Shader', 'Absorción submarina y cáusticas', 'Tinte y pérdida de luz por profundidad; cáusticas proyectadas en el fondo.', S + 'SG_Underwater.shadersubgraph', 'Shader Graph (subgráfico)', 'fx.js · uw()', 'Sí', 'M1 Sistemas', 'Arte técnico')
R('Shader', 'Silueta del buzo (x-ray)', 'Silueta dorada visible a través de rocas y paredes.', S + 'SG_XRay.shadergraph', 'Shader Graph + Renderer Feature', 'models.js · buildDiver() xray', 'Sí', 'M1 Sistemas', 'Arte técnico')
R('Shader', 'Tilt-shift y tono', 'Desenfoque de maqueta y tonemapping ACES; perfil barato para Switch.', P + 'Settings/Volumes/', 'Volume URP + pase propio', 'fx.js · Post', 'Sí', 'M2 Arte y audio', 'Arte técnico')

# ---------- VFX ----------
V = P + 'Art/VFX/'
for n, d, src, sl in [('Estela y espuma de la barca', 'Espuma en popa y salpicaduras de proa en la ráfaga', 'main.js · foam', 'Sí'), ('Burbujas del buzo', 'Columna de burbujas desde el casco', 'main.js · bubbles', 'Sí'), ('Destello de tesoro', 'Brillo dorado sobre los tesoros del fondo', 'main.js · glint', 'Sí'), ('Ondas de botella', 'Anillos en la superficie alrededor de las botellas', 'main.js · rippleGeo', 'Sí'), ('Anillo y flecha del buzo', 'Localizador siempre visible; rojo con poco aire', 'main.js · dRing, dArrow', 'Sí'), ('Pulso del sonar', 'Anillo que se expande y revela tesoros enterrados', 'main.js · sonarRing', 'No'), ('Arena al cavar', 'Nube de arena al desenterrar', '—', 'Sí'), ('Rayos de luz submarinos', 'Haces de luz en el agua', '—', 'No'), ('Anillo de destino del clic', 'Marca dorada donde se hace clic', 'main.js · tapRing', 'Sí')]:
    R('VFX', n, d, V, 'VFX Graph o Particle System', src, sl, 'M2 Arte y audio', 'Arte técnico')

# ---------- música ----------
U = P + 'Audio/'
for n, d, sl in [('Tema de día en superficie', 'Luminoso, marimba y pads; capas que entran al navegar', 'Sí'), ('Tema de noche', 'Modo dórico, más lento', 'Sí'), ('Capa submarina', 'Filtrada y lejana mientras se bucea', 'Sí'), ('Capa de profundidad', 'Dron grave para el Pozo Azul y La Garganta', 'Sí'), ('Tema de la Lonja', 'Para el maletín y la tienda', 'No'), ('Pantalla de título', 'Tema principal', 'Sí'), ('Victoria', 'Al saldar la deuda', 'No')]:
    R('Música', n, d, U + 'Music/', 'FMOD (stems WAV 48 kHz)', 'audio.js · música generativa (referencia)', sl, 'M2 Arte y audio', 'Audio')

# ---------- efectos de sonido ----------
for k, d in [('pick', 'Recoger tesoro'), ('place', 'Colocar en la cuadrícula'), ('combine', 'Combinar piezas'), ('coin', 'Monedas'), ('sell', 'Vender en la Lonja'), ('splash', 'Entrar y salir del agua'), ('bubble', 'Burbujas'), ('ping', 'Sonar'), ('bump', 'Encallar'), ('deny', 'Acción no válida'), ('dig', 'Cavar'), ('growl', 'Gruñido de la serpiente'), ('bite', 'Mordisco'), ('warn', 'Aviso de aire'), ('click', 'Clic de interfaz'), ('upgrade', 'Comprar mejora'), ('bell', 'Campana de descubrimiento')]:
    R('Efecto de sonido', f'SFX · {d}', f'Equivale a «{k}» del prototipo.', U + 'SFX/', 'FMOD (WAV 48 kHz)', f"audio.js · play('{k}')", 'Sí', 'M2 Arte y audio', 'Audio')
for d in ['Ambiente de mar (olas, viento)', 'Viento de la ráfaga', 'Recoger botella', 'Respiración en el casco', 'Pasos del buzo en arena', 'Abrir y cerrar maletín', 'Abrir la carta', 'Gaviotas']:
    R('Efecto de sonido', f'SFX · {d}', '', U + 'SFX/', 'FMOD (WAV 48 kHz)', 'audio.js · ambiente / wind()' if 'mar' in d or 'ráfaga' in d else '—', 'Sí', 'M2 Arte y audio', 'Audio')

# ---------- código ----------
C = P + 'Code/Runtime/'
for mod, cls, d, src, hito in [
    ('Core', 'GameBootstrap, SceneLoader', 'Arranque, carga de escenas aditivas', 'main.js · arranque', 'M0 Preproducción'),
    ('Core', 'GameState', 'Oro, deuda, día, mejoras, descubiertos', 'state.js · S', 'M1 Sistemas'),
    ('Core', 'DayNightClock', 'Hora del día, nuevo día, luces', 'main.js · applyDay()', 'M1 Sistemas'),
    ('Data', 'ItemDatabase, ItemDef', 'Catálogo de tesoros como ScriptableObjects', 'items.js · DEFS', 'M0 Preproducción'),
    ('Inventory', 'InventoryGrid, ItemInstance', 'Cuadrícula, rotar, encajar, autocolocar, peso', 'items.js · fits(), autoPlace()', 'M0 Preproducción'),
    ('Inventory', 'CombineSystem', 'Engastes, conjuntos, pilas y valor resultante', 'items.js · combo(), valueOf()', 'M0 Preproducción'),
    ('Market', 'MarketService', 'Precios, demanda del día, encargos, vender todo', 'items.js · priceOf(), newDay()', 'M1 Sistemas'),
    ('Market', 'UpgradeService', 'Mejoras y sus niveles', 'state.js · UPG', 'M1 Sistemas'),
    ('Market', 'ConcretionCleaner', 'Limpiar concreciones (botín aleatorio)', 'items.js · act(clean)', 'M1 Sistemas'),
    ('Boat', 'BoatController', 'Navegación, inercia, carga, encallar, ir al clic', 'main.js · updateBoat()', 'M1 Sistemas'),
    ('Boat', 'GustSystem', 'Ráfaga: velocidad, agotamiento y recarga', 'main.js · updateBoat() ráfaga', 'M1 Sistemas'),
    ('Diver', 'DiverController', 'Estados bajar, bucear, subir; caminar e ir al clic', 'main.js · updateDiver()', 'M1 Sistemas'),
    ('Diver', 'AirSupply, HoseConstraint', 'Aire por profundidad, aviso, subida forzada; manguera', 'main.js · forcedAscent()', 'M1 Sistemas'),
    ('Diver', 'DigAndPickup', 'Cavar enterrados, recoger, maletín lleno', 'main.js · pickup(), dig', 'M1 Sistemas'),
    ('World', 'WorldItemSpawner', 'Tesoros colocados a mano y comunes que reaparecen', 'main.js · spawnItem(), spawnCommon()', 'M1 Sistemas'),
    ('World', 'DriftBottles, TreasureMarks', 'Botellas a la deriva y marcas de tesoro', 'main.js · updateBottles()', 'M1 Sistemas'),
    ('World', 'Sonar', 'Pulso que revela enterrados', 'main.js · sonar()', 'M3 Equilibrio'),
    ('World', 'ZoneTracker', 'Zona actual, descubrimientos, placa', 'main.js · updateZone()', 'M1 Sistemas'),
    ('Creatures', 'SerpentAI', 'Persecución y mordisco en La Garganta', 'models.js · Serpent', 'Después de la slice'),
    ('Creatures', 'FishSchool, KoiGuardians, Gulls', 'Peces en banco, koi, gaviotas', 'models.js · Fishes, buildKoi, Birds', 'M2 Arte y audio'),
    ('Camera', 'DioramaCameraRig', 'Ortográfica isométrica, giro con ratón, cenital, zoom al bucear, límites de borde', 'main.js · updateCamera()', 'M0 Preproducción'),
    ('Camera', 'DioramaClipper, StrataWalls', 'Mueve el bloque de recorte y reconstruye las paredes', 'fx.js · setClip(), world.js · Walls', 'M0 Preproducción'),
    ('Camera', 'PitCutaway', 'Corte en sección del Pozo Azul sobre el buzo', 'main.js · camS.cut', 'M1 Sistemas'),
    ('UI', 'HUD', 'Oro, deuda, carga, aire, zona, avisos', 'main.js · updateHUD()', 'M1 Sistemas'),
    ('UI', 'CaseUI, ShopUI', 'Maletín y Lonja con ratón y mando', 'items.js · renderGrid(), showInfo()', 'M1 Sistemas'),
    ('UI', 'ChartMinimap, FullChart, Waypoint', 'Carta con niebla, carta completa y rumbo', 'chart.js', 'M1 Sistemas'),
    ('UI', 'DayNightRing', 'Anillo de sol y luna, demanda del día', 'main.js · updateHUD() reloj', 'M1 Sistemas'),
    ('UI', 'PortTag, Toasts, Prompts', 'Etiqueta de la Lonja y mensajes', 'main.js · updatePortTag(), toast()', 'M1 Sistemas'),
    ('UI', 'LogbookUI', 'Bitácora: catálogo, notas, informe de pruebas', 'items.js · renderLog()', 'M3 Equilibrio'),
    ('UI', 'PhotoMode', 'Modo foto', 'main.js · togglePhoto()', 'Después de la slice'),
    ('Input', 'InputRouter', 'Clic para mover, giro de cámara, mando, táctil', 'main.js · clickMove(), axis()', 'M0 Preproducción'),
    ('Audio', 'AudioDirector', 'Puente con FMOD: estados de música por hora y profundidad', 'audio.js · mood()', 'M2 Arte y audio'),
    ('Save', 'SaveSystem', 'Guardado local y en la nube', '— (el prototipo no guarda)', 'M3 Equilibrio'),
    ('Telemetry', 'Telemetry', 'Eventos de prueba con el mismo formato que el prototipo', 'telemetry.js', 'M1 Sistemas'),
    ('Platform', 'PlatformServices', 'Steamworks y SDK de Switch tras una interfaz común', '—', 'M4 Vertical slice')]:
    R('Código', f'{mod} · {cls}', d, C + mod + '/', 'C#', src, 'No' if hito == 'Después de la slice' else 'Sí', hito, 'Programación')
R('Código', 'Editor · JsonDataImporter', 'Importa los JSON de Data/Json a ScriptableObjects', P + 'Code/Editor/Importers/', 'C# (editor)', 'tools/export_prototype.mjs', 'Sí', 'M0 Preproducción', 'Programación')
R('Código', 'Editor · IconRenderer', 'Genera los iconos del maletín a partir de los modelos', P + 'Code/Editor/', 'C# (editor)', 'models.js · IconMaker', 'Sí', 'M2 Arte y audio', 'Programación')
R('Código', 'Tests · Inventory y Combine', 'Pruebas unitarias de la cuadrícula y las combinaciones', P + 'Code/Tests/EditMode/', 'C# (NUnit)', 'items.js', 'Sí', 'M0 Preproducción', 'Programación')
R('Código', 'Herramienta · export_prototype.mjs', 'Exporta los datos del prototipo a JSON', 'Tools/export_prototype.mjs', 'Node.js', '—', 'Sí', 'M0 Preproducción', 'Programación', 'Hecho')

# ---------- datos ----------
D = P + 'Data/Json/'
for f, d in [('items.json', f'{len(items)} tesoros: tamaño, valor, peso, categoría, engastes, conjuntos'), ('recipes.json', 'Engastes (corona, ídolo), conjuntos (ánfora, carta), pilas, limpieza'), ('market.json', 'Demanda del día, 9 encargos, oro inicial y deuda'), ('upgrades.json', '5 mejoras con niveles y costes'), ('loot.json', 'Botín del fondo, de las concreciones y de las botellas'), ('balance.json', 'Barca, ráfaga, buzo, aire, peligros, día y noche, cámara'), ('world.json', 'Lugares, islas, repisas del Pozo Azul, puerto'), ('placements.json', 'Tesoros colocados a mano y los del Pozo Azul'), ('texts.json', 'Notas de lore y mensajes de botella')]:
    R('Datos', f, d, D + f, 'JSON', 'tools/export_prototype.mjs', 'Sí', 'M0 Preproducción', 'Diseño', 'Hecho', 'Exportado del prototipo')
R('Datos', 'ScriptableObjects de tesoros, recetas, mejoras y equilibrio', 'Generados por el importador; son la fuente de verdad en Unity', P + 'Data/', '.asset', 'Data/Json', 'Sí', 'M0 Preproducción', 'Programación')
R('Datos', 'Mapa de alturas del prototipo', 'Guía para modelar el fondo', P + 'Data/Reference/heightmap.png', 'PNG 16 bits', 'world.js · HG', 'Sí', 'M0 Preproducción', 'Programación')
R('Datos', 'Tablas de localización', 'Textos en español e inglés', P + 'Data/Localization/', 'Unity Localization', 'items.js, main.js (textos)', 'No', 'M5 Steam', 'Diseño')

# ---------- interfaz ----------
I = P + 'UI/'
for n, d, sl in [('Tipografías', 'Display con serifa y sans de interfaz, con licencia para consola', 'Sí'), ('Iconos de herramientas', 'Maletín, bitácora, vista, foto, sonido', 'Sí'), ('Fieltro del maletín', 'Textura de la cuadrícula', 'Sí'), ('Papel de la carta náutica', 'Textura y curvas de nivel', 'Sí'), ('Anillo de día y noche', 'Sol, luna y degradado', 'Sí'), ('Glifos de botones', 'Teclado, Xbox, PlayStation, Switch', 'Sí'), ('Pantalla de título y logo', 'Logo de Pecio', 'Sí')]:
    R('Interfaz', n, d, I, 'PNG / SVG / UXML', 'index.html (CSS)', sl, 'M2 Arte y audio', 'Interfaz')

# ---------- escenas ----------
E = P + 'Scenes/'
for n, d, h in [('Boot', 'Arranque y servicios', 'M0 Preproducción'), ('Title', 'Pantalla de título', 'M2 Arte y audio'), ('Archipielago', 'El diorama de la vertical slice', 'M1 Sistemas'), ('UI', 'Interfaz y audio, carga aditiva', 'M1 Sistemas'), ('Test_ClipWalls', 'Prueba técnica del corte y las paredes', 'M0 Preproducción'), ('Test_Inventory', 'Prueba del maletín con ratón y mando', 'M0 Preproducción')]:
    R('Escena', n, d, E + n + '.unity', '.unity', '—', 'Sí', h, 'Programación')

# ---------- plataforma ----------
R('Plataforma', 'Alta en el portal de desarrolladores de Nintendo', 'Cuenta, aprobación del proyecto y kit de desarrollo', '—', '—', '—', 'Sí', 'M0 Preproducción', 'Producción', notas='Pedir en la semana 1: tarda')
R('Plataforma', 'Cuenta de Steamworks y pago de Steam Direct', 'Alta de la app', '—', '—', '—', 'Sí', 'M4 Vertical slice', 'Producción', notas='Unos 100 USD por juego (aproximado)')
R('Plataforma', 'Recursos de la página de Steam', 'Cápsulas, capturas, tráiler, descripción', 'Marketing/Steam/', 'PNG / MP4', '—', 'No', 'M5 Steam', 'Producción', notas='Confirmar tamaños en la documentación de Steamworks')
R('Plataforma', 'Licencia de Unity', 'Personal o Pro según ingresos', '—', '—', '—', 'Sí', 'M0 Preproducción', 'Producción', notas='Comprobar condiciones vigentes')
R('Plataforma', 'Proyecto FMOD', 'Proyecto de audio con eventos y parámetros', 'FMOD/', 'FMOD Studio', '—', 'Sí', 'M2 Arte y audio', 'Audio')

# ---------- documentos ----------
for n, d, url in [('Documento de diseño (GDD)', 'Diseño completo del juego', 'https://claude.ai/artifact/TVqDFK3pBEkBNeCrr2BGvW'), ('Plan de paso a Unity', 'Arquitectura, look, plataformas, hitos y riesgos', 'https://claude.ai/artifact/M6yJqLre9BsPnE6drLGhsr'), ('Prototipo jugable', 'Referencia de juego, cámara y ritmo', 'https://claude.ai/artifact/JUwFou6DAcDrqiYYK9yKYU')]:
    R('Documento', n, d, url, 'Enlace', '—', 'Sí', 'M0 Preproducción', 'Producción', 'Referencia')

# ---------- avance registrado ----------
NOTA_C = 'Pruebas en verde con dotnet test (737/737, 5 dic 2026); falta pasarlas en el Test Runner de Unity'
AVANCE = {
    'Data · ItemDatabase, ItemDef': ('En curso', 'Code/Runtime/Data: ItemDef, ItemCatalog, reglas; CatalogJson lee los JSON. ' + NOTA_C),
    'Inventory · InventoryGrid, ItemInstance': ('En curso', NOTA_C),
    'Inventory · CombineSystem': ('En curso', NOTA_C),
    'Market · MarketService': ('En curso', 'Precios, encargos, vender, chatarra, deuda. ' + NOTA_C),
    'Market · ConcretionCleaner': ('En curso', 'Incluido en MarketService.TryClean. ' + NOTA_C),
    'UI · CaseUI, ShopUI': ('En curso', 'CaseSession (lógica, 21 pruebas en verde con dotnet) + CaseView con UI Toolkit (UI/Uxml/UI_Case.uxml, UI/Uss/Case.uss). Falta: probar en Unity, iconos, mejoras y deuda en la Lonja'),
    'Test_Inventory': ('En curso', 'Se genera con el menú Pecio › Crear escena de prueba del maletín'),
    'Tests · Inventory y Combine': ('En curso', 'Tests/EditMode: cuadrícula, combinar, Lonja y ~700 casos de paridad (golden_case.json). También: dotnet test Tools/CoreTests'),
}
for r in rows:
    if r[1] in AVANCE: r[9], r[10] = AVANCE[r[1]]
R('Código', 'Herramienta · golden_cases.mjs', 'Calcula con el prototipo los casos de referencia de las pruebas', 'Tools/golden_cases.mjs', 'Node.js', 'items.js', 'Sí', 'M0 Preproducción', 'Programación', 'Hecho')

# =========================================================
wb = Workbook()
F = 'Arial'
H = Font(name=F, bold=True, color='FFFFFF'); HF = PatternFill('solid', fgColor='3A2619')
base = Font(name=F, size=10); thin = Side(style='thin', color='D9CDB8')
def header(ws, r, cols, widths):
    for i, (c, w) in enumerate(zip(cols, widths), 1):
        x = ws.cell(r, i, c); x.font = H; x.fill = HF; x.alignment = Alignment(vertical='center', wrap_text=True)
        ws.column_dimensions[x.column_letter].width = w
    ws.row_dimensions[r].height = 30

# ---------- Insumos ----------
ws = wb.active; ws.title = 'Insumos'
cols = ['ID', 'Categoría', 'Nombre', 'Descripción', 'Ruta en Unity', 'Formato', 'Origen en el prototipo', 'En la slice', 'Hito', 'Responsable', 'Estado', 'Notas']
header(ws, 1, cols, [10, 17, 34, 52, 44, 20, 32, 10, 20, 15, 13, 36])
pref = {'Modelo 3D': 'MOD', 'Animación': 'ANI', 'Material y textura': 'MAT', 'Shader': 'SHD', 'VFX': 'VFX', 'Música': 'MUS', 'Efecto de sonido': 'SFX', 'Código': 'COD', 'Datos': 'DAT', 'Interfaz': 'UI', 'Escena': 'ESC', 'Plataforma': 'PLT', 'Documento': 'DOC'}
cnt = {}
for i, r in enumerate(rows, 2):
    cnt[r[0]] = cnt.get(r[0], 0) + 1
    ws.cell(i, 1, f"{pref[r[0]]}-{cnt[r[0]]:03d}")
    for j, v in enumerate(r, 2):
        c = ws.cell(i, j, v); c.font = base; c.alignment = Alignment(vertical='top', wrap_text=True)
    ws.cell(i, 1).font = Font(name=F, size=10, bold=True)
    if r[3].startswith('http'): ws.cell(i, 5).hyperlink = r[3]; ws.cell(i, 5).font = Font(name=F, size=10, color='1F5FBF', underline='single')
last = len(rows) + 1
tab = Table(displayName='Insumos', ref=f'A1:L{last}'); tab.tableStyleInfo = TableStyleInfo(name='TableStyleLight1', showRowStripes=True)
ws.add_table(tab); ws.freeze_panes = 'D2'
for col, opts in [('B', CATS), ('H', ['Sí', 'No']), ('I', HITOS), ('J', ROLES), ('K', ESTADOS)]:
    dv = DataValidation(type='list', formula1=f"=Listas!${'ABCDE'[['B','H','I','J','K'].index(col)]}$2:${'ABCDE'[['B','H','I','J','K'].index(col)]}${len(opts)+1}", allow_blank=True)
    ws.add_data_validation(dv); dv.add(f'{col}2:{col}{last + 200}')
for est, color in [('Hecho', 'DDEFD9'), ('En curso', 'FFF2CC'), ('Bloqueado', 'F8D7D2'), ('Referencia', 'E8E8E8')]:
    ws.conditional_formatting.add(f'K2:K{last + 200}', FormulaRule(formula=[f'$K2="{est}"'], fill=PatternFill('solid', fgColor=color)))

# ---------- Listas (valores de los desplegables) ----------
wl = wb.create_sheet('Listas')
for j, (name, opts) in enumerate([('Categorías', CATS), ('En la slice', ['Sí', 'No']), ('Hitos', HITOS), ('Responsables', ROLES), ('Estados', ESTADOS)], 1):
    c = wl.cell(1, j, name); c.font = H; c.fill = HF; wl.column_dimensions[c.column_letter].width = 24
    for i, o in enumerate(opts, 2): wl.cell(i, j, o).font = base
hito_desc = ['dic 2026', 'ene–feb 2027', 'ene–mar 2027', 'feb–abr 2027', '18 abr 2027', 'abr–may 2027', '—']
wl.cell(1, 7, 'Fechas de los hitos').font = H; wl.cell(1, 7).fill = HF; wl.column_dimensions['G'].width = 20
for i, d in enumerate(hito_desc, 2): wl.cell(i, 7, d).font = base

# ---------- Estructura de Unity ----------
wt = wb.create_sheet('Estructura Unity')
header(wt, 1, ['Carpeta', 'Qué contiene', 'Convención de nombres', 'Ejemplo'], [52, 58, 34, 40])
tree = [
    ('PecioUnity/', 'Raíz del repositorio (Git + LFS)', '—', '—'),
    ('├─ Assets/', 'Proyecto de Unity', '—', '—'),
    ('│  ├─ _Pecio/', 'Todo lo propio del juego; el guion bajo lo deja arriba y lo separa de paquetes de terceros', '—', '—'),
    ('│  │  ├─ Art/Models/Boat · Diver · Treasures · Sites · Props · Creatures · Diorama · Terrain', 'Modelos FBX', 'MDL_<Nombre>.fbx', 'MDL_corona.fbx'),
    ('│  │  ├─ Art/Animations/Diver · Boat · Creatures', 'Clips y Animator Controllers', 'ANI_<Personaje>_<Acción>', 'ANI_Diver_Dig.anim'),
    ('│  │  ├─ Art/Materials/', 'Materiales URP', 'M_<Nombre>', 'M_GoldPolished.mat'),
    ('│  │  ├─ Art/Textures/', 'Texturas', 'T_<Nombre>_<Mapa>', 'T_Sand_BaseColor.png'),
    ('│  │  ├─ Art/Shaders/', 'Shader Graph y subgráficos', 'SG_<Nombre>', 'SG_DioramaClip.shadersubgraph'),
    ('│  │  ├─ Art/VFX/', 'Partículas y VFX Graph', 'VFX_<Nombre>', 'VFX_BoatWake.vfx'),
    ('│  │  ├─ Audio/Banks/', 'Bancos compilados de FMOD (los genera FMOD Studio)', '—', 'Master.bank'),
    ('│  │  ├─ Code/Runtime/Core · Data · Inventory · Market · Boat · Diver · World · Creatures · Camera · UI · Input · Audio · Save · Telemetry · Platform', 'Código del juego, un ensamblado por carpeta (.asmdef)', 'Pecio.<Módulo>', 'Pecio.Inventory.asmdef'),
    ('│  │  ├─ Code/Editor/Importers/', 'Herramientas de editor: importador de JSON, iconos', 'Pecio.Editor', 'JsonDataImporter.cs'),
    ('│  │  ├─ Code/Tests/EditMode · PlayMode', 'Pruebas NUnit', 'Pecio.Tests.<Módulo>', 'InventoryGridTests.cs'),
    ('│  │  ├─ Data/Json/', 'JSON exportados del prototipo (entrada del importador)', 'minúsculas', 'items.json'),
    ('│  │  ├─ Data/Items · Recipes · Upgrades · Loot · Balance · Market · World', 'ScriptableObjects generados: la fuente de verdad en Unity', '<Tipo>_<id>', 'Item_corona.asset'),
    ('│  │  ├─ Data/Localization/', 'Tablas de textos', '—', 'Strings_es.asset'),
    ('│  │  ├─ Data/Reference/', 'Material de referencia: heightmap del prototipo', '—', 'heightmap.png'),
    ('│  │  ├─ Prefabs/Boat · Diver · Treasures · Sites · Creatures · UI', 'Prefabs listos para escena', 'PF_<Nombre>', 'PF_Treasure_corona.prefab'),
    ('│  │  ├─ Scenes/', 'Boot, Title, Archipielago, UI y escenas de prueba', '<Nombre> / Test_<Nombre>', 'Test_ClipWalls.unity'),
    ('│  │  ├─ Settings/URP · Input · Volumes', 'Assets de pipeline (uno por plataforma), Input Actions, perfiles de posproceso', '<Tipo>_<Plataforma>', 'URP_Switch.asset'),
    ('│  │  └─ UI/Fonts · Icons · Uxml · Uss · Textures', 'Interfaz con UI Toolkit', 'UI_<Pantalla>', 'UI_Case.uxml'),
    ('│  ├─ Plugins/', 'FMOD para Unity, Steamworks.NET', '—', '—'),
    ('│  └─ ThirdParty/', 'Paquetes de terceros de la Asset Store', '—', '—'),
    ('├─ FMOD/', 'Proyecto de FMOD Studio (fuera de Assets)', '—', 'Pecio.fspro'),
    ('├─ Packages/ · ProjectSettings/', 'Generadas por Unity: van en Git', '—', '—'),
    ('├─ Docs/', 'Esta bitácora, notas técnicas', '—', 'Pecio_Bitacora_Insumos.xlsx'),
    ('├─ Tools/', 'Scripts fuera de Unity: exportador del prototipo', '—', 'export_prototype.mjs'),
    ('└─ Builds/ · Library/ · Temp/ · Logs/', 'Generadas: fuera de Git (.gitignore)', '—', '—'),
]
for i, r in enumerate(tree, 2):
    for j, v in enumerate(r, 1):
        c = wt.cell(i, j, v); c.font = Font(name='Consolas' if j == 1 else F, size=10); c.alignment = Alignment(vertical='top', wrap_text=True)
wt.freeze_panes = 'A2'

# ---------- Tesoros (datos del JSON + vínculo al modelo) ----------
wi = wb.create_sheet('Tesoros')
header(wi, 1, ['id', 'Nombre', 'Ancho', 'Alto', 'Casillas', 'Valor base', 'Valor por casilla', 'Peso (kg)', 'Categoría', 'Engastes', 'Conjunto', 'Estado del modelo'], [16, 28, 8, 8, 10, 12, 14, 10, 14, 28, 12, 16])
for i, it in enumerate(items, 2):
    v = [it['id'], it['name'], it['gridW'], it['gridH'], f'=C{i}*D{i}', it['baseValue'], f'=IF(E{i}=0,0,F{i}/E{i})', it['weightKg'], it['category'], ', '.join(it['sockets']), it['set'] or '',
         f'=IFERROR(INDEX(Insumos[Estado],MATCH("Tesoro · "&B{i},Insumos[Nombre],0)),"—")']
    for j, x in enumerate(v, 1):
        c = wi.cell(i, j, x); c.font = Font(name=F, size=10, color='0000FF' if j in (3, 4, 6, 8) else '000000')
    wi.cell(i, 7).number_format = '#,##0'; wi.cell(i, 6).number_format = '#,##0'
wi.cell(len(items) + 3, 1, 'Fuente: Assets/_Pecio/Data/Json/items.json (exportado del prototipo). Valor por casilla = valor base / casillas; doblones = valor de una moneda.').font = Font(name=F, size=9, italic=True)
wi.freeze_panes = 'C2'

# ---------- Equilibrio ----------
we = wb.create_sheet('Equilibrio')
header(we, 1, ['Grupo', 'Parámetro', 'Valor en el prototipo', 'Valor en Unity', 'Notas'], [14, 26, 22, 18, 52])
notes = {('boat', 'maxSpeed'): 'La ráfaga se usó unas 3 veces por minuto: probar +15–20 %', ('air', 'baseSeconds'): 'Solo da tensión en profundidad (Pozo Azul)',
         ('gust', 'speedMultiplier'): 'Bien valorado en la prueba 3'}
r = 2
for grp, kv in balance.items():
    if grp == 'meta': continue
    for k, v in kv.items():
        we.cell(r, 1, grp).font = base; we.cell(r, 2, k).font = base
        c = we.cell(r, 3, v if isinstance(v, (int, float)) else json.dumps(v, ensure_ascii=False)); c.font = Font(name=F, size=10, color='0000FF')
        c2 = we.cell(r, 4, f'=C{r}'); c2.font = base
        we.cell(r, 5, notes.get((grp, k), '')).font = base
        r += 1
we.cell(r + 1, 1, 'Fuente: Assets/_Pecio/Data/Json/balance.json. Columna D: escribe aquí el valor nuevo (por defecto copia el del prototipo); azul = dato de entrada.').font = Font(name=F, size=9, italic=True)
we.freeze_panes = 'C2'

# ---------- Léeme (portada con resumen) ----------
wr = wb.create_sheet('Léeme', 0)
wr.column_dimensions['A'].width = 24
for col in 'BCDEFG': wr.column_dimensions[col].width = 14
wr['A1'] = 'Pecio — Bitácora de insumos para Unity'; wr['A1'].font = Font(name=F, size=16, bold=True)
wr['A2'] = 'Todo lo que hace falta para la vertical slice: modelos, animación, materiales, shaders, VFX, audio, código, datos, interfaz, escenas, plataforma y documentos.'
wr['A2'].font = Font(name=F, size=10); wr.merge_cells('A2:G2'); wr['A2'].alignment = Alignment(wrap_text=True); wr.row_dimensions[2].height = 30
guide = ['Cómo usarla:', '• Insumos: una fila por pieza. Cambia «Estado» y «Responsable» con los desplegables; añade filas al final de la tabla y se amplía sola.',
         '• Estructura Unity: árbol de carpetas y convención de nombres.', '• Tesoros y Equilibrio: datos exportados del prototipo. En Equilibrio, la columna «Valor en Unity» es la editable.',
         '• Listas: valores de los desplegables y fechas de los hitos.', 'Ejemplo de fila: MOD-001 · Modelo 3D · Barca · Pendiente · Arte 3D · M2 Arte y audio.']
for i, g in enumerate(guide, 4):
    wr.cell(i, 1, g).font = Font(name=F, size=10, bold=(i == 4)); wr.merge_cells(start_row=i, start_column=1, end_row=i, end_column=7)
R0 = 11
hdr = ['Categoría', 'Total', 'En la slice'] + ESTADOS[:4]
for j, h in enumerate(hdr, 1):
    c = wr.cell(R0, j, h); c.font = H; c.fill = HF
for i, cat in enumerate(CATS, R0 + 1):
    wr.cell(i, 1, cat).font = base
    wr.cell(i, 2, f'=COUNTIFS(Insumos[Categoría],$A{i})').font = base
    wr.cell(i, 3, f'=COUNTIFS(Insumos[Categoría],$A{i},Insumos[En la slice],"Sí")').font = base
    for k, est in enumerate(ESTADOS[:4], 4):
        wr.cell(i, k, f'=COUNTIFS(Insumos[Categoría],$A{i},Insumos[Estado],{wr.cell(R0, k).column_letter}${R0})').font = base
tot = R0 + len(CATS) + 1
wr.cell(tot, 1, 'Total').font = Font(name=F, size=10, bold=True)
for k in range(2, 8):
    L = wr.cell(tot, k).column_letter; c = wr.cell(tot, k, f'=SUM({L}{R0 + 1}:{L}{tot - 1})'); c.font = Font(name=F, size=10, bold=True)
wr.cell(tot + 1, 1, 'Avance (hechos / total)').font = Font(name=F, size=10, bold=True)
c = wr.cell(tot + 1, 2, f'=IF(B{tot}=0,0,F{tot}/B{tot})'); c.number_format = '0.0%'; c.font = Font(name=F, size=10, bold=True)
wr.cell(tot + 3, 1, 'Los documentos y el prototipo están marcados como «Referencia» y no cuentan como pendientes.').font = Font(name=F, size=9, italic=True)

out = os.path.join(ROOT, 'Docs/Pecio_Bitacora_Insumos.xlsx'); os.makedirs(os.path.dirname(out), exist_ok=True)
wb.save(out); print(out, len(rows), 'insumos')
