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
- **Siguen abiertos sin clave:** los hooks de los agentes de IA (`/api/hooks/*`, solo *piden* aprobación; responder
  exige el teléfono o los ajustes), `/login`, el favicon y un `/api/info` reducido (versión y sistema) para el instalador.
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

Sin ningún secreto, en cada pull request y en cada push a `main` corren `build` (agente en Windows/Linux/macOS con sus
tests y smoke tests, APK de depuración con lint y tests, pruebas de UI) e `ios`. `setup` prueba los instaladores contra
la última release publicada de este repositorio; mientras no haya ninguna, esos trabajos se saltan.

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
