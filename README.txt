Focus VI Mod Loader 1.6.12

NOVEDADES 1.6.12
- Temporales propios: corregida la limpieza automatica. Cuando no habia
  fusion ni borrado pendiente (el caso normal), un valor nulo abortaba la
  limpieza en silencio y quedaban etapas viejas en AppData. Ahora se borran
  al terminar, al fallar y al abrir la app, conservando solo lo necesario
  para reanudar una fusion/borrado pendiente.

NOVEDADES 1.6.11
- Borrar un duplicado ya no se traba con "position axis order": si vicerpf
  no puede releer una geometria legada al desinstalar, la app reconstruye
  aislado sin ese mod, fusiona solo el borrado y verifica que los demas
  mods siguen registrados antes de limpiar.
- Fiat 147 y genericos: se quitan todas las partes visibles del donante
  derivadas de su propio modelo (vidrios, luces, interior, deformacion,
  puertas, espejos y mas), para que no se vea el auto donante superpuesto.
- Bora y GTA V: el material tire ya no se confunde con ruedas reales.
  Solo las partes wheel_* son ruedas; el ajuste al donante es uniforme y
  la app rechaza una escala deformante en vez de instalar el auto aplastado.
- Menyoo: tambien se registran vehiculos instalados fuera de Focus VI
  desde su manifiesto (por ejemplo Fiat Uno), no solo los loose propios.
- Mods instalados: fecha de instalacion visible en cada tarjeta y filtro
  por fecha (Todas, Hoy, Esta semana, Este mes) con orden Recientes o
  Antiguos. Las instalaciones nuevas guardan su fecha exacta; las viejas
  usan la fecha de sus componentes.
- Actualizador in-app: en Acerca de, "Buscar actualizaciones" consulta el
  ultimo release publico de GitHub (FocusFV/Focus-VI-Mod-Loader), sin cuenta
  ni token. Nada se descarga ni instala sin tu clic; verifica tamano y
  SHA256 si GitHub lo publica, reemplaza el exe y reabre solo.

NOVEDADES 1.6.10
- Logo animado a 60 fps: animador propio con mezcla entre frames y los
  120 frames originales del loop (antes el GIF iba a ~16 fps y se veia
  a tirones). El loop conserva su duracion, solo se mueve suave.
- Scrollbar propia oscura y fina con thumb dorado en Mods instalados,
  selector de donante y catalogo de ropa (fuera la barra clara de Windows).
- Tarjetas de Mods instalados sin letras cortadas ni textos pisados:
  nombre completo, estado en su renglon y botones en fila propia.
- Cambiar nombre de un mod instalado desde el menu ... de su tarjeta
  (solo como se ve en la biblioteca; el nombre en el trainer no cambia).

NOVEDADES 1.6.9
- Luces traseras GTA V: los addon ahora se arman con cuerpo propio, luces
  traseras rojas y delanteras claras (antes quedaban sin textura/color).
- Fiat 147 y genericos GTA IV/SA: orientacion corregida, ya no quedan
  dados vuelta ni con el donante superpuesto.
- Incluye todo lo de 1.6.8: catalogo de ropa real, borrar/reinstalar,
  una sola barrita y muchas frases de progreso.

NOVEDADES 1.6.8
- Ropa: catalogo completo de prendas de Jason y Lucia con foto real de cada prenda, buscador y filtros por personaje y tipo. Cada prenda tiene su plantilla propia (mapa UV real o textura real en remeras/shorts de Jason) y la vista previa renderiza el modelo real de la prenda con tu diseno aplicado. Nada de silueta generica. Instalacion probada hoy: remeras y shorts de Jason; el resto disena/previsualiza con plantilla real y la app lo dice claro antes de instalar.
- Organizador: cada mod instalado tiene botones Reinstalar y Borrar con confirmacion. Borrar desinstala de verdad (registro, paquete y loose) sin tocar tu archivo de origen; reinstalar usa el origen o el paquete guardado.
- Progreso: una sola barrita (sin repetir abajo) y muchas mas frases variadas por categoria y etapa, en los 5 idiomas.

NOVEDADES 1.6.7
- Disenador de ropa: elegis Jason/Lucia y tipo de prenda
  (remera, buzo, camisa, short, pantalon, pollera, vestido, top),
  exportas plantilla PNG, la editas con IA o a mano y la importas.
  Preview honesta sobre silueta, no captura del juego.
  Instalacion probada hoy: Jason remera y Jason short, con
  plantilla real de la prenda extraida de tu juego; se instala
  sola sobre la prenda lisa de ese slot. El resto queda como
  plantilla/preview hasta tener slot probado: la app lo dice
  claro y no finge un addon.
- Textos simples: progreso ameno tipo Sims segun lo que metas
  (preparando el garage, lustrando la carroceria, planchando la
  prenda, acomodando el vinilo...), siempre con "Instalando en
  <runner> - No cierres la ventana" al lado. Sin nombres de
  archivos tecnicos ni GB en pantalla. En los cinco idiomas.
- Runner inteligente: detecta el nombre real (Clancy, VIctory,
  Vodka, LMB, Darner, larp, SixM o el que uses) desde la carpeta
  y el launcher, y lo muestra en la barra, el progreso y el
  cartel final.
- Temporales propios: la app los borra sola al terminar o
  fallar, y al abrir. No toca mods instalados, partidas ni
  archivos tuyos. Si una instalacion quedo a mitad, conserva
  solo lo necesario para reanudarla.

NOVEDADES 1.6.6
- Si el modelo ya esta instalado (mismo nombre en el trainer o
  mismo archivo de origen), al tocar instalar aparece un cartel
  premium de confirmacion: Reinstalar / Cancelar, con modelo,
  nombre en el trainer y estado actual. Cancelar no toca nada.
- Nombre en el trainer sin bloqueos raros: el limite real del
  juego es 1-15 caracteres en vehiculos y 1-24 en peds, solo
  a-z, 0-9 y _. Podes tipear mayusculas, acentos, espacios,
  guiones o simbolos: la app los normaliza y te muestra como
  queda en el trainer antes de instalar. Ya no bloquea nombres
  de 1 caracter ni que empiecen con numero.

NOVEDADES 1.6.5
- Conversion visual corregida: el esqueleto y la metadata son del
  MISMO auto. Antes la carroceria GTA V se construia sobre un
  donante interno y el addon se registraba copiando otro auto, y
  se veian dos autos mezclados (puertas/vidrios corridos).
- GTA V addon nativo con vicerpf 0.16: autos de 4 puertas sobre
  feroci (puertas traseras abren), 2 puertas banshee, vans
  boxville, motos double. Modelos pesados se ajustan solos al
  limite de 65000 sin mezclar donante.
- Otros formatos (GTA IV/SA, Assetto, BeamNG, 3D): el plan quita
  puertas, capot, baul, vidrios, paragolpes e interior del
  donante y omite las ruedas del modelo, para que no se dupliquen.
- Limite honesto: pintura de un solo color; insignias, diales y
  liveries propias no se transfieren; ruedas/colision/manejo/
  sonido salen del auto base.

NOVEDADES 1.6.4
- Selector en Inicio: Vehiculo / Ropa / Mapa / Vinilo / Paquete,
  visible al abrir, cada tipo con su interfaz. Si arrastras un
  archivo sin elegir, se detecta solo y salta a su tipo.
- Vinilo suelto autonomo: arrastras un PNG (con transparencia) y
  la app sola genera el paquete ttdb/vicerpf y lo instala como
  sticker addon. Elegis slot real (luneta trasera, parabrisas
  delantero, ventanillas laterales o sunstrip), posicion en el
  lienzo, tamano/escala y nombre. Sin paso manual ni externo.
- Registro en Menyoo: cada addon de vehiculo/ped que instala la
  app queda registrado en menyooStuff/names.json por hash, con
  respaldo .bak, para que aparezca en la busqueda del trainer.
  Los addons ya instalados que falten se reparan al abrir la app.

NOVEDADES 1.6.3
- Modal de exito premium en cristal dorado, acorde a la app, sin
  MessageBox de Windows: nombre en el trainer, tiempo de
  instalacion, proximo paso y acceso a Mods instalados.
- Banderitas de idioma con banderas reales de Espana, EE. UU.,
  Brasil, Francia y China, dibujadas con sus proporciones y
  detalles (estrellas, escudo, rombo y banda).
- Textos genericos para cualquier usuario: la instalacion aislada
  dice "sin tocar tus mods instalados" en los cinco idiomas.

NOVEDADES 1.6.2
- Instalacion con progreso visible: barrita con porcentaje al copiar
  los archivos reconstruidos, etapa actual y tiempo transcurrido.
  El boton queda claramente en "Instalando... no cierres la ventana".
- Fusion segura y reanudable: si la instalacion se corta durante la
  copia grande (data/packs), queda registrada y se reanuda sola al
  reabrir la app. Antes podia quedar el mod sin registrar e invisible
  en Mods instalados.
- Verificacion antes de decir "instalado": se comprueba registro,
  loose, paquete y deployed; si algo falta, cartel de error claro.
  Al terminar bien, cartel de exito con el nombre para el trainer y
  refresco inmediato de Mods instalados.

NOVEDADES 1.6.1
- Modelos GTA V pesados: si una parte supera el limite de 65000
  triangulos/vertices por geometria, la app sola parte la geometria
  en trozos chicos sin diezmar ni perder la forma, y sigue hasta
  instalar addon o reemplazo sin paso manual.
- Addon: antes de instalar podes elegir el nombre para buscarlo en
  el trainer. Se valida (a-z, 0-9, _, maximo 15, no puede ser un
  auto del juego ni repetir un addon instalado) y queda guardado
  para ese mod.
Developed by FocusFV

QUÉ ES
Un programa para preparar e instalar mods en cualquier runner de
GTA VI: Clancy, VIctory, Vodka, LMB o el que uses. Vehículos, ropa/peds,
mapas, vinilos y paquetes GTA VI.
Es un solo .exe autónomo: no hay que instalar nada más.
No necesita Blender, ni WinRAR, ni 7-Zip, ni Vice City Studio:
detecta, previsualiza, convierte e instala solo.
Requisito único: Windows 10 u 11 (el .NET Framework que usa ya viene
incluido en Windows).

IDIOMAS
La primera vez elegís idioma con la banderita: español, inglés,
portugués, francés o chino. La banderita de la barra lateral lo
cambia cuando quieras. La Ayuda también está en los cinco idiomas.

CÓMO SE USA
1. Abrí "Focus VI Mod Loader.exe" y elegí idioma la primera vez.
2. Un asistente guía el resto: detecta el runner (si no lo
   encuentra, lo elegís en un selector con los runners detectados
   en tu PC y validación de carpeta), chequea el loader loose
   (vicerpf_mods.dll + carpeta mods\loose) y, con tu permiso, lo
   instala antes de usar. No se toca los archivos originales del juego. La sidebar muestra
   runner, trainer, loader e idioma.
3. En Inicio elegí qué querés meter (Vehículo, Ropa, Mapa,
   Vinilo o Paquete) o arrastrá el mod directo (ZIP, RAR, 7z, OIV,
   PNG o carpeta): el tipo, el juego y la categoría se detectan
   solos y abre la interfaz de ese tipo.
   - Vehículos: vista previa 3D desde el archivo, con texturas,
     piso redondo de salón y sombra; rotar arrastrando, zoom con la
     rueda, mover cámara con la ruedita, doble clic resetea,
     Exterior/Interior si el modelo trae habitáculo.
   - Ropa: disenador Jason/Lucia con plantilla PNG y preview
     sobre silueta; o foto/textura real si arrastras un ped.
   - Vinilo PNG suelto: el sticker grande, sin auto; elegís slot
     real (luneta, parabrisas, laterales o sunstrip), posición en
     el lienzo, tamaño y nombre. La app genera el paquete ttdb y
     lo instala como sticker addon, sin tocar los archivos originales del juego.
   - Mapa: foto del mod o su modelo principal, aclarado como tal.
4. Tocá el botón dorado:
   - Vehículo .zft GTA VI: loose en segundos, sin tocar los archivos originales del juego.
   - Vehículo convertible (GTA V, IV, San Andreas, Assetto Corsa,
     BeamNG o 3D genérico): convierte a .zft e instala solo.
     Addon: auto nuevo, sin tráfico, spawn con trainer por
     nombre/hash. Reemplazo: sin trainer, aparece en el tráfico y
     desactivándolo vuelve el original.
   - Ropa/ped GTA V con estructura (.ydd/.yft/.ytd, zip, oiv o
     dlc.rpf): se instala como ped addon con nombre propio; se
     spawnea/elige con trainer por nombre/hash. Sin pestaña propia
     prometida en el armario.
   - Mapa GTA V (.ymap/.ytyp con sus modelos): lugar addon en el
     punto que confirmás antes de convertir. El punto inicial es
     solo un punto de partida.
   - Paquete GTA VI (vicerpf-mod.json o layout .rpf/.ttpf/ttdb):
     se instala como paquete, sea vehículo, ropa, mapa o vinilo.
   Si un mod legado ya instalado dentro de los .rpf del juego no se
   puede releer (error de geometría de vicerpf), la app instala
   aislado y fusiona solo lo nuevo, con respaldo previo en
   mods\vicerpf\backups-focusvi, sin reconstruir ni tocar esos mods.

SELECTOR DE DONANTE / REEMPLAZO
Catálogo terrestre del juego (230 vehículos) con filtros por tipo:
compactos, sedanes, SUV, camionetas, todoterreno, deportivos,
superdeportivos, muscle, clásicos, motos, vans, camiones, buses y
especiales. El tipo es una clasificación para filtrar, no una clase
oficial del juego. Foto real de las tarjetas de Menyoo de tu runner
en 226 de 230; los 4 sin foto local (Sprayer, Spreader, Tipper y
Voyager) se indican honestos, sin dibujos inventados.

MODS INSTALADOS
Filtro por Vehículos, Ropa, Mapas, Vinilos u Otros, buscador,
miniaturas reales/generadas, activar/desactivar loose o toda la
categoría, abrir carpeta y borrar con confirmación. Los mods que
están dentro de los archivos del juego se muestran sin interruptor:
desde acá no se pueden desactivar. Las pruebas temporales no se
listan como mods.

LÍMITES HONESTOS
- Una textura de ropa suelta sin estructura de ped no alcanza.
- El vinilo solo va en slots de vidrio reales (luneta trasera,
  parabrisas delantero, ventanillas laterales, sunstrip): no hay
  slot honesto de carrocería, capó ni paragolpes. La posición y el
  tamaño son dentro del lienzo de ese slot.
- Un mapa GTA V necesita confirmar el punto; puede quedar flotando
  o enterrado si el punto no es el correcto.
- GTA V: vicerpf usa esqueleto/materiales/ruedas/colisión de un
  donante interno; la pintura puede quedar de un solo color y
  algunos autos muy pesados fallan por límite de geometría.
- GTA IV/SA, Assetto, BeamNG y genéricos: carrocería sobre el
  esqueleto del donante; ruedas, colisión, manejo, sonido y
  acabados salen del donante; texturas propias pueden no
  transferirse completas.
- Assetto .kn5 encriptado por CSP no se puede leer.
- Algunas texturas BC7 no se decodifican en la preview; el programa
  usa la mejor textura difusa disponible y colores plausibles.
- Si algo falla, el informe dice qué pasó y no se afirma que quedó
  instalado. Nunca se reconstruye los archivos originales del juego.

VELOCIDAD Y CACHÉ
Extracción y preview se cachean en %LOCALAPPDATA%\FocusVIModLoader.

CRÉDITOS
- Lector de archivos GTA V: CodeWalker.Core, de dexyfex
  (https://github.com/dexyfex/CodeWalker)
- Archivos comprimidos: SharpCompress (licencia MIT)
- SharpDX / SharpDX.Mathematics (licencia MIT)
- Focus VI Mod Loader: FocusFV

ENGLISH SUMMARY
Focus VI Mod Loader 1.6.6 installs vehicle, clothing/ped, map,
vinyl and GTA VI package mods in any GTA VI runner, from a single
standalone .exe. First run asks for language (Spanish, English,
Portuguese, French or Chinese); change it anytime from the sidebar
flag. Vehicles get a real 3D preview with showroom floor; clothing
shows its real texture, vinyls the sticker, maps a photo or main
model. Add-on vehicles spawn with a trainer; replacements appear in
traffic. Loose clothing textures without ped structure cannot be
installed honestly. A loose PNG vinyl installs by itself: pick a
real glass slot (rear/front windscreen, side windows, sunstrip),
position and size. Home has a Vehicle/Clothing/Map/Vinyl/Package
selector; dragging a file auto-detects its type. Addons are
registered in Menyoo (names.json) so they show in trainer search.

RESUMO EM PORTUGUÊS
O Focus VI Mod Loader 1.6.4 instala mods de veículos, roupas/peds,
mapas, vinis e pacotes GTA VI em qualquer runner, em um único .exe.
Na primeira vez você escolhe o idioma (espanhol, inglês, português,
francês ou chinês) e pode trocar na bandeirinha lateral. Veículos
têm preview 3D real com piso de salão; roupas mostram a textura
real, vinis o adesivo e mapas foto ou modelo principal. Addon usa
trainer; substituição aparece no tráfego.

RÉSUMÉ EN FRANÇAIS
Focus VI Mod Loader 1.6.4 installe des mods de véhicules,
vêtements/peds, cartes, vinyles et paquets GTA VI dans tout runner,
depuis un seul .exe autonome. Au premier lancement, choisissez la
langue (espagnol, anglais, portugais, français ou chinois) ;
changez-la à tout moment avec le drapeau latéral. Les véhicules ont
un aperçu 3D réel avec sol de salon ; les vêtements montrent leur
texture réelle, les vinyles l’autocollant, les cartes une photo ou
le modèle principal.

中文摘要
Focus VI Mod Loader 1.6.4 可在任意 GTA VI runner 中安装车辆、服装/
ped、地图、贴纸和 GTA VI 包模组，只需一个独立 .exe。首次运行选择语言
（西班牙语、英语、葡萄牙语、法语或中文），之后可随时用侧边栏旗帜切换。
车辆有带展厅圆台的真实 3D 预览；服装显示真实纹理，贴纸显示贴纸本身，
地图显示照片或主模型。附加车辆用 trainer 生成；替换车辆会出现在交通中。
