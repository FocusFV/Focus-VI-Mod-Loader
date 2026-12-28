# Focus VI Mod Loader

Un solo `.exe` autónomo para instalar mods en cualquier runner de GTA VI
(Clancy, VIctory, Vodka, LMB o el que uses), sin instalar nada más.

Vehículos, ropa, mapas y vinilos de GTA, Assetto Corsa, BeamNG y modelos 3D,
con vista previa real desde el archivo. Addon o reemplazo: vos elegís.

## Descargar

Bajá `Focus VI Mod Loader.zip` desde la última release de GitHub, descomprimilo
y abrí `Focus VI Mod Loader.exe`. Windows 10/11; no necesita Blender,
Sollumz, WinRAR, 7-Zip ni Vice City Studio.

## Actualizaciones

Desde la versión 1.6.11, en **Acerca de → Buscar actualizaciones** la app
consulta el último release público de este repo, sin cuenta ni token.
Nada se descarga ni se instala sin tu clic. Verifica tamaño y SHA256 si
GitHub lo publica, reemplaza el exe y se reabre sola. Tus mods y tu
configuración no se tocan.

## Qué hace

- Detecta el runner y el trainer (Menyoo/Kerosene).
- Preview 3D real desde el archivo, con rotación, zoom e interior si existe.
- Vehículos addon o reemplazo, con nombre en el trainer elegido por vos.
- Registro automático en Menyoo, incluso para vehículos instalados fuera
  de Focus VI desde su manifiesto.
- Ropa con catálogo real de Jason/Lucía, plantilla propia y preview del
  modelo real con tu diseño.
- Vinilos PNG/JPG a slots reales de vidrio, sobre cualquier auto.
- Mapas y paquetes GTA VI con manifiesto.
- Biblioteca de mods instalados con miniatura, fecha de instalación,
  filtro por fecha/categoría, orden recientes/antiguos, renombrar visible,
  reinstalar y borrar.
- Temporales propios borrados automáticamente al terminar o fallar.
- Idiomas: español, inglés, portugués, francés y chino, con banderita.

## Límites honestos

- GTA V addon usa un esqueleto compatible del juego: ruedas, colisión,
  manejo, sonido y acabados salen de ese auto base.
- Pintura de un solo color; insignias, diales y liveries completas no se
  transfieren.
- Assetto Corsa `.kn5` encriptado por CSP no se puede leer.
- Ropa: instalación probada en remeras/shorts de Jason; el resto diseña y
  previsualiza con plantilla real y la app lo dice claro.
- Los addons no se suben solos a un servidor online: cada jugador necesita
  tenerlos instalados.

## Código y build

El código fuente está en los `.cs` de este repo. `build-autonomous.ps1`
compila el exe autónomo en Windows con el compilador de .NET Framework,
embebiendo las dependencias y herramientas que la app usa en runtime.
Esos binarios de terceros y los assets gráficos no se versionan acá;
ver `.gitignore`.

Créditos: lector GTA V CodeWalker.Core (dexyfex); SharpCompress y SharpDX (MIT).

Developed by *FocusFV*.
