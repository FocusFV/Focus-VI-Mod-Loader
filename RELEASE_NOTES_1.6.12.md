# Focus VI Mod Loader 1.6.12

- Temporales propios: corregida la limpieza automática. Cuando no había
  fusión ni borrado pendiente, un valor nulo la abortaba en silencio y
  quedaban etapas viejas en AppData. Ahora se borran al terminar, al fallar
  y al abrir la app, conservando solo lo necesario para reanudar.
- Borrar un duplicado ya no se traba con `position axis order`: si vicerpf
  no puede releer una geometría legada al desinstalar, la app reconstruye
  aislado sin ese mod, fusiona solo el borrado y verifica que los demás
  mods siguen registrados antes de limpiar.
- Fiat 147 y genéricos: se quitan todas las partes visibles del donante
  derivadas de su propio modelo (vidrios, luces, interior, deformación,
  puertas, espejos y más), para que no se vea el auto donante superpuesto.
- Bora y GTA V: el material `tire` ya no se confunde con ruedas reales.
  Solo las partes `wheel_*` son ruedas; el ajuste al donante es uniforme y
  la app rechaza una escala deformante en vez de instalar el auto aplastado.
- Menyoo: también se registran vehículos instalados fuera de Focus VI
  desde su manifiesto (por ejemplo Fiat Uno), no solo los loose propios.
- Mods instalados: fecha de instalación visible en cada tarjeta y filtro
  por fecha (Todas, Hoy, Esta semana, Este mes) con orden Recientes o
  Antiguos.
- Actualizador in-app: en Acerca de, “Buscar actualizaciones” consulta el
  último release público de GitHub, sin cuenta ni token. Nada se descarga
  ni instala sin tu clic; verifica tamaño y SHA256 si GitHub lo publica,
  reemplaza el exe y reabre solo.

Asset para subir a la release: `Focus VI Mod Loader.zip`
(exe autónomo + `README.txt`).

SHA256:

- `Focus VI Mod Loader.exe` (30.547.968 bytes):
  `76A660A942FE22193E1DA01CA32435ECCFFFE47CCFFB3591694EA1B49DE4B436`
- `Focus VI Mod Loader.zip` (29.602.262 bytes):
  `B215EC50177632822AD4D897F4D738319F848B1AF339DEE1EC91AF4819E0A546`
