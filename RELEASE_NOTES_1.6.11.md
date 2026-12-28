# Focus VI Mod Loader 1.6.11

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

- `Focus VI Mod Loader.exe` (30.547.456 bytes):
  `46E7A663B2F4ACC13A573E4679625E92A599DF9694DD794A345D1328ADDC1C6E`
- `Focus VI Mod Loader.zip` (29.601.897 bytes):
  `2AC4CFAC37FAD5A75C06890F7CBA677E9440E4124FF17327AB6AAD0764F43960`
