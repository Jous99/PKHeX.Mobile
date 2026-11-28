PKHeX Thor
==========

*[English](README.md)*
![License](https://img.shields.io/badge/License-GPLv3-blue.svg)

Editor de partidas de Pokémon (series principales) para Android, adaptado a la consola **AYN Thor**
(Android 13, Snapdragon 8 Gen 2, doble pantalla OLED y mandos integrados).

Fork de [kwsch/PKHeX.Mobile](https://github.com/kwsch/PKHeX.Mobile), migrado de Xamarin.Forms (sin soporte desde 2024) a **.NET 10 MAUI**.

Usa **PKHeX.Core 26.10.18**, así que edita partidas de todos los juegos que soporta PKHeX:

| Gen | Juegos |
|---|---|
| 1 | Rojo / Azul / Verde / Amarillo, Stadium |
| 2 | Oro / Plata / Cristal, Stadium 2 |
| 3 | Rubí / Zafiro, Esmeralda, Rojo Fuego / Verde Hoja, Colosseum, XD, Box (también tarjetas de memoria de GameCube) |
| 4 | Diamante / Perla, Platino, Oro HeartGold / Plata SoulSilver, Battle Revolution, My Pokémon Ranch |
| 5 | Negro / Blanco, Negro 2 / Blanco 2 |
| 6 | X / Y, Rubí Omega / Zafiro Alfa |
| 7 | Sol / Luna, Ultrasol / Ultraluna, Let's Go Pikachu / Eevee |
| 8 | Espada / Escudo, Diamante Brillante / Perla Reluciente, Leyendas: Arceus |
| 9 | Escarlata / Púrpura, Leyendas: Z-A |

Pokémon Champions y Pokémon Winds / Waves solo aparecen en PKHeX.Core como juegos de origen: ningún PKHeX
permite editar sus partidas todavía.

También: archivos de Pokémon individuales (.pk\*, \*.ck3, \*.xk3, \*.bk4, \*.pb7…) y conversión entre generaciones.
Las partidas de Switch tienen que estar descifradas ("main" de Checkpoint/JKSM o de un emulador).

**No apoyamos ni toleramos hacer trampas a costa de otros. No uses Pokémon modificados en combates o intercambios con quien no sepa que lo están.**

## Novedades respecto a PKHeX.Mobile

### Para la AYN Thor
* **Control total con el mando**: la cruceta/stick mueve el foco, que se ve con un borde rojo.
  | Botón | Menú principal | Editor de partida | Editor de Pokémon |
  |---|---|---|---|
  | A | Abrir partida | Acciones del hueco | Editar campo |
  | B | Atrás | Salir (avisa si hay cambios) | Volver |
  | L1 / R1 | – | Caja anterior / siguiente | Pestaña anterior / siguiente |
  | X | – | Copiar hueco al panel activo | Informe de legalidad |
  | Y | Buscar partidas | Colocar el panel activo en el hueco | Legalizar |
  | Start | Abrir archivo… | Guardar | Hecho |
  | Select | Ajustes | Caja / Equipo / Trucos | – |
* **Pantalla inferior** (API Presentation de Android): muestra el sprite grande, el set Showdown y el informe
  de legalidad del Pokémon seleccionado, más la leyenda de controles. Se puede desactivar en Ajustes.
* **Diseño horizontal** para la pantalla de 1920×1080: caja 6×5 y panel activo a la vez.
* **Tema AMOLED** (negro puro) y sprites escalados "pixel perfect" (sin borrosidad).
* **QR desde imagen** (la Thor no tiene cámara): importa un QR desde una captura o imagen.
* **APK solo arm64**, AOT perfilado y R8: más pequeño y arranque más rápido.

### Partidas de emuladores
* Búsqueda automática en segundo plano en carpetas típicas (memoria interna y microSD):
  `PKHeX`, `RetroArch/saves`, `ROMs`, `melonDS`, `Saves`, `Download`… Configurable en Ajustes.
  Filtra por extensión y tamaño antes de leer (el original leía cada archivo completo en el hilo de la UI).
* **Guardar en el sitio**: sobrescribe la partida original (escritura atómica) dejando antes una copia en
  `/PKHeX/backups`. También se puede exportar una copia a `/PKHeX/exports/<fecha>/`.
* Requiere el permiso "Acceso a todos los archivos" (la app lleva a la pantalla de Android para concederlo).

### Rendimiento y correcciones
* Los sprites de la caja (y su análisis de legalidad) se generan fuera del hilo de la UI.
* La legalidad del editor se recalcula en segundo plano con retardo, no en cada lectura de binding.
* Corregido el intercambio rojo/azul en sprites modificados (Android decodifica en RGBA, el código esperaba BGRA).
* Caché de recursos segura entre hilos; ya no se lista el manifiesto de recursos en cada carga.
* "Editar" un hueco escribe el resultado de vuelta en ese hueco.
* "Legalizar" funciona: ahora se inicializan los textos de cintas (en el original fallaba siempre).
* Confirmación real al salir con cambios sin guardar (antes no funcionaba).
* Sin dependencias de pago: se eliminan Syncfusion (y su clave de licencia), Acr.UserDialogs, Fody y ZXing.Mobile.

## Compilar

Requisitos: .NET 10 SDK con el workload `maui-android`, JDK 17 y Android SDK (API 36).

```powershell
dotnet workload install maui-android
.\build.ps1
```

El APK firmado queda en `artifacts\com.jous.pkhexthor-Signed.apk`. `build.ps1` usa, si existe, una toolchain
local en `%LOCALAPPDATA%\pkhex-toolchain` (`dotnet\`, `jdk\`, `android-sdk\`); se puede cambiar con la
variable `PKHEX_TOOLCHAIN`. El APK va firmado con la clave de depuración: para distribuirlo, firma con tu
propia clave (`-p:AndroidKeyStore=true -p:AndroidSigningKeyStore=...`).

## Publicar una release

El repositorio principal está en Forgejo y se replica a GitHub (`github.com/Jous99/PKHeX.Mobile`). El workflow
[`.github/workflows/release.yml`](.github/workflows/release.yml) se ejecuta en los **runners de GitHub**: cuando una
etiqueta `vX.Y.Z` llega a GitHub por el espejo, compila el APK y publica la misma release (APK + SHA-256 + changelog)
**en GitHub y en Forgejo**. Nunca borra ni sobrescribe releases anteriores.

1. Añade la sección de la versión a `CHANGELOG.md` (`## [2.1.0] - AAAA-MM-DD`).
2. `git tag -a v2.1.0 -m "PKHeX Thor 2.1.0"` y `git push origin v2.1.0`.

Secretos en GitHub (*Settings → Secrets and variables → Actions*): `FORGEJO_TOKEN` (token de Forgejo con
`write:repository`; sin él solo se publica en GitHub) y, para una firma estable que permita actualizar sin
desinstalar, `ANDROID_KEYSTORE_BASE64`, `ANDROID_KEYSTORE_PASSWORD`, `ANDROID_KEY_ALIAS` y `ANDROID_KEY_PASSWORD`
(cómo crear el keystore: ver el [README en inglés](README.md#signing-key-important)).

## Instalar en la Thor

1. Copia el APK a la consola (o `adb install -r com.jous.pkhexthor-Signed.apk`).
2. Ábrelo y pulsa **Conceder acceso** → activa "Permitir acceso para gestionar todos los archivos".
3. Pulsa **Buscar partidas** (Y). Si tus partidas están en otra carpeta, añádela en Ajustes.

## Notas

* **Legalizar** usa AutoMod del submódulo `external/PKHeX-Plugins`
  ([santacrab2/PKHeX-Plugins](https://github.com/santacrab2/PKHeX-Plugins), MIT), fijado a la release que corresponde
  a PKHeX.Core. Clona con `git clone --recursive` (o `git submodule update --init`; `build.ps1` lo hace solo).
  Para actualizar: sube `PKHeX.Core` en los dos `.csproj` y mueve el submódulo a la etiqueta equivalente.
  Si AutoMod no encuentra un encuentro legal, el Pokémon no se toca y se muestra el motivo.
* Los sprites vienen de PKHeX (`PKHeX.Drawing.PokeSprite` / `PKHeX.Drawing.Misc`, 26.10.18, GPLv3), adaptados a SkiaSharp.
* La pantalla inferior se detecta automáticamente; si el sistema la reserva para otra app, PKHeX funciona igual
  en la pantalla superior.

## Licencia

GPLv3, igual que el proyecto original. Créditos: Kaphotics y colaboradores de PKHeX / PKHeX.Mobile.
