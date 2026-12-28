# Focus VI Mod Loader

Un solo `.exe` autónomo para instalar mods en cualquier runner de GTA VI
(Clancy, VIctory, Vodka, LMB o el que uses), sin instalar nada más.

Vehículos, ropa, mapas, vinilos y paquetes de GTA, Assetto Corsa, BeamNG
y modelos 3D genéricos, con vista previa real leída desde el archivo.
Addon o reemplazo: vos elegís. El nombre que va a tener el mod en el
trainer también lo elegís vos.

**Versión actual: 1.6.12** · Windows 10/11 · Sin cuenta, sin token,
sin telemetría.

## Descargar

Bajá **`Focus VI Mod Loader.zip`** desde la
[última release](https://github.com/FocusFV/Focus-VI-Mod-Loader/releases/latest)
(o la [1.6.12](https://github.com/FocusFV/Focus-VI-Mod-Loader/releases/tag/v1.6.12)),
descomprimilo donde quieras y abrí `Focus VI Mod Loader.exe`.

No necesita Blender, Sollumz, WinRAR, 7-Zip ni Vice City Studio.
Todo lo que usa para convertir e instalar va embebido en el exe.

> Windows SmartScreen puede avisar porque el exe no está firmado con un
> certificado comercial: **Más información → Ejecutar de todas formas**.
> Si tu antivirus lo frena, revisá que el ZIP sea el de la release de
> este repo y compará el SHA256 publicado en las notas de la release.

## Primer uso

1. Abrí la app y elegí tu idioma con la banderita.
2. La primera vez te guía para detectar el **runner** (la carpeta de tu
   GTA VI / Clancy / etc.), el loader de mods *loose* y el **trainer**
   (Menyoo o Kerosene). Podés cambiar la ruta después desde la barra
   lateral.
3. Elegí qué vas a instalar: **Vehículo, Ropa, Mapa, Vinilo o Paquete**.
   Cada tipo tiene su propia pantalla.
4. Arrastrá o buscá el archivo del mod (`.zip`, `.rar`, `.7z`, `.oiv`,
   carpeta, o el modelo suelto según el tipo). La app lo lee y te
   muestra la **vista previa 3D real**: rotación, zoom, paneo e
   interior si el modelo lo trae.
5. Si es un vehículo, elegí el **auto donante** (el esqueleto del juego
   del que salen ruedas, colisión, manejo y sonido) en el selector con
   buscador, filtros por tipo y fotos reales, y escribí el **nombre
   para el trainer**.
6. Instalá y esperá a que la barra termine. **No cierres la ventana**
   mientras instala: la app verifica el resultado antes de decirte que
   quedó bien, y borra sus temporales sola al terminar o al fallar.

Si el mod ya estaba instalado, la app te avisa antes de pisarlo.

## Qué hace

- **Detecta el runner y el trainer** (Menyoo/Kerosene) y se adapta al
  nombre real de tu instalación.
- **Preview 3D real desde el archivo**, no una foto de stock: rotación,
  zoom amplio, paneo, doble clic para resetear e interior si existe.
- **Vehículos addon o reemplazo**, con nombre en el trainer elegido por
  vos y **registro automático en Menyoo** — incluso para vehículos
  instalados fuera de Focus VI, detectados desde su manifiesto.
- **Formatos de origen**: GTA V, GTA IV y GTA San Andreas, Assetto Corsa
  (`.kn5`), BeamNG (`.dae`) y modelos genéricos
  (`.obj`, `.fbx`, `.gltf`, `.glb`, `.dae`), con sus texturas
  compañeras cuando el mod las trae.
- **Ropa** con catálogo real de Jason/Lucía (75 prendas), plantilla
  propia por prenda y preview del modelo real con tu diseño.
- **Vinilos** PNG/JPG a slots reales de vidrio (luneta, parabrisas,
  laterales, sunstrip), sobre cualquier auto.
- **Mapas y paquetes** GTA VI con manifiesto.
- **Biblioteca de mods instalados**: miniatura, fecha de instalación,
  filtro por fecha (Todas, Hoy, Esta semana, Este mes) y por categoría,
  orden recientes/antiguos, renombrar el nombre visible, reinstalar y
  borrar — incluido borrar duplicados sin que un mod legado trabe el
  resto.
- **Temporales propios borrados automáticamente** al terminar, al
  fallar y al abrir la app. No toca tus mods, tus partidas ni tu
  configuración.
- **Idiomas**: español, inglés, portugués, francés y chino, con
  banderita para cambiar en cualquier momento.
- **Ayuda dentro de la app**, actualizada con cada versión.

## Actualizaciones

En **Acerca de → Buscar actualizaciones** la app consulta el último
release público de este repo, sin cuenta ni token.

Nada se descarga ni se instala sin tu clic. Si aceptás, verifica tamaño
y SHA256 cuando GitHub lo publica, reemplaza el exe y se reabre sola.
Tus mods y tu configuración no se tocan.

## Límites honestos

- Un vehículo convertido usa un **esqueleto compatible del juego** como
  donante: ruedas, colisión, manejo, sonido y acabados salen de ese
  auto base, no del mod original.
- **Pintura de un solo color**: insignias, diales y liveries completas
  no se transfieren. Las luces se tiñen (traseras rojas, delanteras
  claras), pero una textura de luz propia del mod puede no pasar.
- Modelos muy pesados se parten automáticamente; aun así, geometrías
  extremas (decenas de miles de triángulos por pieza) pueden fallar o
  verse mal. La app rechaza una escala deformante en vez de instalarte
  el auto aplastado.
- Assetto Corsa `.kn5` **encriptado por CSP** no se puede leer, y las
  texturas BC7 no tienen decodificador todavía.
- **Ropa**: la instalación está probada en remeras y shorts de Jason.
  El resto del catálogo diseña y previsualiza con plantilla real, y la
  app lo dice claro antes de instalar.
- **Online**: los addons no se suben solos a un servidor. Cada jugador
  necesita tener los mismos addons instalados, y aun así un modelo
  addon puede no sincronizarse para los demás. Los *resources* de
  servidor son otra cosa y no los instala esta app.
- Si un auto nuevo no aparece en Menyoo, reiniciá el juego o hacé
  **Ctrl+F7 / Rescan** en Menyoo para que relea el registro.

## Estructura del repo

| Archivo | Qué es |
|---|---|
| `ClancyModConverter.cs` | App principal: interfaz, instalación, biblioteca, actualizador |
| `FocusViExtra.cs` | Funciones extra: ropa, vinilos, mapas, paquetes, idiomas |
| `Preview3D.cs` | Vista previa 3D y selector de donante |
| `Generic3D.cs` | Lectura de modelos genéricos (OBJ/FBX/glTF/DAE) |
| `Legacy3D.cs` | Lectura de formatos legados (GTA SA/IV, BeamNG) |
| `ArchiveExtract.cs` | Extracción de ZIP/RAR/7z/OIV |
| `build-autonomous.ps1` | Compila el exe autónomo en Windows |
| `README.txt` | Ayuda que va dentro del ZIP de la release |
| `RELEASE_NOTES_*.md` | Notas de cada versión |
| `.github/workflows/release.yml` | Workflow que publica la release desde un tag `v*` |

## Código y build

El código fuente está en los `.cs` de este repo y
`build-autonomous.ps1` compila el exe autónomo con el compilador de
.NET Framework que trae Windows, embebiendo las dependencias y
herramientas que la app usa en runtime.

**Ojo, hoy un clon pelado no compila solo.** El script espera, fuera
del repo (ver `.gitignore`):

- Las DLL de terceros en `vendor\` (CodeWalker.Core, SharpDX,
  SharpCompress y sus dependencias, en las versiones que nombra el
  script).
- Las herramientas embebidas `vicerpf_mods.dll`, `vicerpf.exe.gz` y
  `gta6ts-core.exe.gz` en `vendor-embed\`.
- Los assets gráficos `logo*.png/.gif/.ico` y `signature.png`.
- Y compila desde una ruta fija de trabajo
  (`Documentos\ZX3-GTA6\mod-converter`), no desde la carpeta del clon.

Esos binarios y assets no se versionan acá por peso y por licencias de
terceros. Para usar la app, bajá el ZIP de la release: ya viene todo
embebido en el exe.

## Créditos

- Lector GTA V: **CodeWalker.Core** (dexyfex).
- **SharpCompress** y **SharpDX** (MIT), y el resto de dependencias
  .NET que nombra `build-autonomous.ps1`.

Proyecto de un fan, sin afiliación con Rockstar Games ni Take-Two.
GTA es marca de sus respectivos dueños. Usá mods que tengas derecho a
usar y hacé copia de tu partida antes de instalar cosas nuevas.

Developed by *FocusFV*.
