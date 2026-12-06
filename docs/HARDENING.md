# Versión endurecida (uso personal)

Cambios de seguridad respecto a `ersinkoc/phonebox`. Todo lo demás funciona igual: USB, Wi-Fi/Tailscale, widgets de
comandos, aprobaciones de prompts de IA y terminar procesos.

## 1. Contraseña para la API local (`127.0.0.1:8765`)

Antes, cualquier programa del equipo podía usar el puerto local sin contraseña: crear un widget de comando y ejecutarlo,
leer los tokens guardados o responder a los prompts de Claude Code haciéndose pasar por el teléfono.

Ahora:

- Al arrancar, el agente crea `local-key.txt` junto a `config.json` (`%APPDATA%\PhoneBox\` en Windows), legible solo
  por tu usuario.
- **Ajustes en el navegador:** se abren desde el icono de la bandeja (*Settings* o doble clic) o volviendo a abrir
  PhoneBox. Eso abre `/login?c=<código>` con un código de un solo uso que vale un minuto y deja una cookie `HttpOnly`,
  `SameSite=Strict` durante 30 días. Si escribes `http://127.0.0.1:8765` a mano sin esa cookie, verás una página que
  explica cómo entrar.
- **Scripts propios:** envían la clave en la cabecera `X-PhoneBox-Local-Key`:

  ```powershell
  $k = (Get-Content "$env:APPDATA\PhoneBox\local-key.txt").Trim()
  Invoke-RestMethod http://127.0.0.1:8765/api/state -Headers @{ 'X-PhoneBox-Local-Key' = $k }
  ```

- **Webhooks** (`/api/push`, `/api/notify`, `/api/goto`, `/api/refresh`) en el puerto local: ahora piden la clave de
  webhooks (`Authorization: Bearer <webhookToken>` o `?token=`), igual que por Wi-Fi, o la clave local.
- **Hooks de los agentes de IA** (`/api/hooks/*`): llevan una clave propia en la dirección (`?k=…`), derivada de la
  clave local y que solo abre los hooks. *Install hook* la escribe en el archivo del agente (por ejemplo
  `~/.claude/settings.json`); si ese archivo se comparte, lo único que se filtra es poder *pedir* una aprobación.
  Sin ella, cualquier programa del equipo podía mandar al teléfono tarjetas de aprobación inventadas. Al arrancar,
  PhoneBox reescribe una vez los hooks que ya estaban instalados para añadirles la clave; los de una distro WSL
  apagada se actualizan con *Install hook* desde los ajustes. Un hook sin clave recibe 401 y el agente de IA pregunta
  en su propia ventana, como cuando el teléfono no está.
- **Siguen abiertos sin clave:** `/login`, el favicon y un `/api/info` reducido (versión y sistema) para el instalador.
- **Revocar todo:** borra `local-key.txt` y reinicia PhoneBox. Se crea una clave nueva y se cierran todas las sesiones.

Con la cookie `SameSite=Strict`, una web externa tampoco puede disparar comandos con un `<img>` en navegadores antiguos
que no envían `Sec-Fetch-Site`.

## 2. Actualizaciones

- **Desactivadas por defecto** (`updates.auto = false`). Se instalan desde *Settings › General › Updates*.
- **Siempre con checksum:** una release sin `SHA256SUMS` no se instala.
- **Windows:** el nuevo `PhoneBoxAgent.exe` debe tener una firma Authenticode válida del mismo firmante (sujeto y
  emisor) que el que está corriendo. Si tu copia no está firmada (compilada por ti), nunca se actualiza sola; solo
  cuando la inicias a mano.
- Apunta `updates.repo` en `config.json` a **tu** repositorio; si no, las actualizaciones vendrían del autor original.

## 3. Emparejamiento por Wi-Fi

- Los códigos erróneos ya no anulan el código vigente (antes, 10 intentos de cualquiera en la red cancelaban el
  emparejamiento). El código tiene 128 bits, así que no se puede adivinar.
- El código de verificación sube de 8 a 12 caracteres (`AB12 CD34 EF56`) en el PC, el teléfono y la página de
  emparejamiento. Compáralo siempre antes de aceptar. **El agente y la app Android tienen que ser de esta versión.**

## 4. Aprobaciones: el segundo toque solo para lo arriesgado

El original marca como «alto riesgo» todo lo que no sea leer, así que casi todas las tarjetas piden dos toques y el
segundo se vuelve un reflejo. Aquí el segundo toque queda para lo que cuesta deshacer o sale del proyecto
(`RiskRules.cs`):

- comandos que borran (`rm -rf`, `Remove-Item -Recurse`, `git clean`), reescriben historia o publican (`git push`,
  `git reset --hard`, `npm publish`), tocan el sistema (`sudo`, registro, servicios, apagar), ejecutan código descargado
  (`curl … | bash`, `iex`), matan procesos, salen a otra máquina (`ssh`, nubes, bases de datos) o tocan claves y
  carpetas del sistema o de tu perfil; también los comandos de más de 1500 caracteres;
- archivos escritos fuera de la carpeta del proyecto, o sensibles dentro de ella (`.env`, `.git`, `.github/workflows`,
  certificados);
- cualquier herramienta que no sea leer, una consola o editar un archivo (MCP, subagentes, herramientas nuevas).

Una lista de patrones no reconoce todos los comandos peligrosos: la tarjeta muestra siempre el comando entero, léelo.
Para volver al comportamiento del original pon `"claude": { "doubleTapAllWrites": true }` en `config.json`.

## 5. Historial de acciones

*Ajustes › Historial de acciones* lista lo último que el teléfono le hizo hacer al PC (300 entradas): comandos
ejecutados con un toque, procesos terminados, respuestas a prompts de IA y atajos pulsados. Se guarda en
`actions.json` junto a `config.json`, solo en el PC; el teléfono no puede leerlo.

## 6. Widgets de comandos

Tres opciones nuevas en el widget *Command*:

- **Run only when tapped:** el comando no se repite solo; corre únicamente cuando lo tocas (para comandos que cambian
  algo). Sin esta opción sigue ejecutándose cada N segundos mientras el widget está a la vista.
- **Ask for a second tap:** el primer toque arma el widget y el segundo, en 4 segundos, lo ejecuta.
- **Stop it after (seconds):** tiempo límite por widget (antes fijo en 20 s; de 1 a 600).

La salida larga ahora se desplaza con el dedo y el máximo sube de 4000 a 8000 caracteres.

Mientras un comando corre, el teléfono muestra lo que va imprimiendo (el final de la salida, cada segundo) y la vista a
pantalla completa (⤢) tiene **Detener**, que mata el proceso y conserva lo impreso hasta ahí. Si un comando lanzado con
un toque tarda más de 4 segundos, al terminar avisa con una notificación breve (y el sonido de "terminado", si lo tienes
activado en Pantalla).

En el editor del widget hay un botón **Probar** junto al comando: lo ejecuta una vez en el ordenador y muestra la
salida sin tener que guardar ni mirar el teléfono. Solo existe en el puerto local; el teléfono no puede usarlo.

### Paleta de comandos

Widget nuevo (*Command palette*): una lista de comandos tuyos, uno por línea, con la forma `Nombre = comando`. El
teléfono recibe solo los nombres y pide "ejecuta la entrada N"; los comandos no salen del ordenador. Ninguna entrada se
ejecuta sola.

Si el comando usa `$env:PB_ARG` (PowerShell) o `$PB_ARG` (bash/zsh), el teléfono pide antes un texto. Ese texto llega
al comando **solo como valor de esa variable de entorno**, nunca pegado en la línea de comandos, así que unas comillas
o un `;` escritos en el teléfono son texto y nada más. Máximo 500 caracteres, sin saltos de línea. Ejemplo:

```
Ping = ping -n 2 $env:PB_ARG
Reiniciar spooler = Restart-Service spooler
Logs = Get-Content C:\logs\app.log -Tail 40
```

Ojo: lo que el comando haga con la variable es cosa suya. `Invoke-Expression $env:PB_ARG` convertiría el texto en
código; no lo uses salvo que eso sea justo lo que quieres.

### Terminal (apagada por defecto)

Widget nuevo (*Terminal*): una consola del ordenador (PowerShell en Windows, bash o zsh en Linux y macOS) en la que
escribes líneas desde el teléfono; conserva carpeta y variables entre líneas. Es lo único de PhoneBox que ejecuta lo que
el teléfono escribe en vez de lo que hay guardado en Ajustes, así que:

- No hace nada hasta que le pones un **PIN de 4 a 12 dígitos** en las opciones del widget. El PIN no se envía al
  teléfono: este solo sabe si hay uno.
- El teléfono pide el PIN cada vez que abre sesión. **Cinco PIN incorrectos la bloquean 10 minutos**, también para el
  correcto.
- La sesión se cierra sola tras N minutos sin escribir (5 por defecto), al pulsar **Bloquear**, al salir de la página o
  al reiniciar el agente. Solo hay una sesión por widget: abrir otra cierra la anterior.
- Cada línea escrita, cada apertura y cada PIN incorrecto quedan en *Historial de acciones*.
- **Detener** mata la consola con lo que esté ejecutando; la siguiente línea arranca una nueva en tu carpeta de usuario.

No es un emulador de terminal: los programas que piden teclado interactivo (editores, `ssh` con contraseña, menús) no
funcionan. Por Wi-Fi viaja cifrada como el resto del panel; aun así, un PIN de 4 dígitos protege de un vistazo o de un
toque ajeno, no de alguien con el teléfono emparejado y tiempo. Si no la usas, deja el PIN vacío o quita el widget.

## 7. Diagnóstico

*Ajustes › Diagnóstico* reúne en una tabla lo que el agente ve del enlace con el teléfono: versión y puerto, por dónde
está conectado, dispositivos por USB y problemas detectados, Wi-Fi (puerto y direcciones), los teléfonos que han
respondido con su modelo, versión de WebView y tamaño de pantalla, y qué hooks de IA están instalados. **Copiar informe**
lo deja en el portapapeles como texto. Solo se sirve en el puerto local.

## 8. Teléfonos con WebView antiguo (Galaxy J7 Prime, WebView 101)

El panel usa CSS que Chromium 101 no tiene. Ahora `cq-units.js` aplica también las reglas `@container` (los widgets
pequeños ocultan lo que no cabe), `compat.js` aporta el atributo `inert` (las tarjetas ocultas de un Smart Stack ya no
reciben toques) y hay colores planos donde se usaba `color-mix()`.

## 9. Noticias, terminal, procesos y versión del fork

- **Noticias con resumen.** El agente guarda el resumen que trae cada fuente (texto plano, sin `<script>` ni `<style>`,
  600 caracteres como mucho; se omite si es muy corto o repite el titular). Al tocar una noticia con resumen el
  teléfono abre una vista de lectura con el titular, la fuente, el resumen y **Abrir en el PC**; sin resumen se abre en
  el PC como antes. Si alguna fuente falla, la lista lo dice en una línea al final.
- **Terminal.** La opción *Comandos rápidos* (uno por línea) pone fichas sobre la línea: un toque deja el comando listo
  para editarlo o enviarlo. Los botones ↑ y ↓ recorren lo que ya enviaste en esa sesión.
- **Procesos.** La lupa filtra por nombre y la estrella guarda favoritos, que salen primero. Los favoritos se guardan
  en el teléfono.
- **Versión.** `ForkBuild` en `PhoneBox.Agent.csproj` numera las compilaciones del fork: Ajustes, la bandeja y
  Diagnóstico muestran `0.10.13-fork.3 (commit)`. Súbelo en cada tanda de cambios.
- **Misma firma en GitHub y en tu PC.** Si el repositorio tiene el secreto `PHONEBOX_DEBUG_KEYSTORE_BASE64` (tu
  `%USERPROFILE%\.android\debug.keystore` en base64), `build` firma la APK de depuración con esa llave y se instala
  encima de la que compilas en tu PC. Sin el secreto usa una llave nueva en cada ejecución, como antes.
- **Instalador en cada compilación.** `build` sube también el artifact `phonebox-setup-win-x64` con
  `PhoneBox-<versión>-win-x64-setup.exe`, el mismo instalador que acaba de probar. Instala en
  `%LOCALAPPDATA%\PhoneBox\app` (la carpeta desde la que el agente se actualiza solo), crea el acceso del menú Inicio y,
  con la tarea `autostart`, el de inicio con Windows; la configuración (`%APPDATA%\PhoneBox`) no se toca. Cierra el
  agente que esté corriendo antes de instalar. En silencio:
  `PhoneBox-0.10.13-win-x64-setup.exe /VERYSILENT /SUPPRESSMSGBOXES /TASKS=autostart`.

## Compilar y probar (Windows)

Necesitas el [.NET 10 SDK](https://dotnet.microsoft.com/download) y `adb`; para la app Android, JDK 17 y el Android
SDK 35 (por ejemplo con Android Studio).

```powershell
dotnet test agent/PhoneBox.Agent.Tests
.\scripts\install.ps1 -Apk -BuildApk -Autostart
```

Una APK compilada por ti está firmada con otra clave que la de las releases: si tenías instalada la oficial, Android
pedirá desinstalarla primero (se pierde el emparejamiento del teléfono; vuelve a emparejarlo).

## Releases propias (GitHub Actions en el fork)

Sin ningún secreto, en cada pull request y en cada push a `main` corre `build` con lo que se usa aquí: el agente de
Windows (tests, instalador y smoke test), la APK de depuración con lint y tests, y las pruebas de UI. Los agentes de
Windows ARM, Linux y macOS se compilan solo al publicar una release o lanzando `build` a mano con *Every platform*;
`ios` se lanza solo a mano. `setup` prueba los instaladores contra la última release publicada de este repositorio
cuando cambian; mientras no haya ninguna, esos trabajos se saltan.

Para publicar una release con *Actions › release › Run workflow* hacen falta estos secretos del repositorio, todos tuyos:

1. **APK:** crea una vez tu keystore y guárdalo bien (si lo pierdes, la app no se podrá actualizar):

   ```powershell
   keytool -genkeypair -v -keystore phonebox-release.jks -alias phonebox -keyalg RSA -keysize 4096 -validity 10000
   [Convert]::ToBase64String([IO.File]::ReadAllBytes("phonebox-release.jks")) | gh secret set PHONEBOX_KEYSTORE_BASE64 -R JoseCaroB/phonebox
   gh secret set PHONEBOX_STORE_PASSWORD -R JoseCaroB/phonebox
   gh secret set PHONEBOX_KEY_ALIAS -R JoseCaroB/phonebox -b phonebox
   gh secret set PHONEBOX_KEY_PASSWORD -R JoseCaroB/phonebox
   ```

2. **macOS** (la release lo exige aunque no uses Mac): `bash tools/make-macos-signing-cert.sh --set-secrets` desde Git
   Bash crea un certificado propio y guarda `MACOS_SIGNING_P12_BASE64` y `MACOS_SIGNING_P12_PASSWORD`.
3. **Windows:** sin SignPath el `PhoneBoxAgent.exe` sale sin firma Authenticode: SmartScreen avisará al instalarlo y el
   agente nunca se actualiza solo (solo desde *Settings › Updates*). Para firmarlo haría falta un certificado de firma de
   código propio (o SignPath) y la variable `SIGNPATH_SIGNING_POLICY`.
4. Activa **Pages** con origen *GitHub Actions* (Settings › Pages) para que `pages.yml` publique
   `https://josecarob.github.io/phonebox/pair/`, la página que abre el QR de emparejamiento.

Antes de cada release sube la versión en `PhoneBox.Agent.csproj` y en `android/app/build.gradle.kts` (deben coincidir).
El bucket de Scoop y los manifiestos de winget son del proyecto original y no se tocan desde el fork.
