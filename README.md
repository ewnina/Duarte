# LMS (Loan Management System)

Nombre técnico del proyecto: `PrestamoEspecial`.

Aplicación web para gestionar préstamos personales **sin fecha de vencimiento**: el cliente paga el interés cada mes, puede abonar al capital cuando quiera, y el préstamo se mantiene vivo hasta que se salda.

Construida con ASP.NET Core MVC (.NET 10), Tailwind CSS, SQLite y Entity Framework Core. La interfaz está en español.

## Funciones

- **Clientes:** nombre, cédula, teléfonos, dirección, lugar de trabajo, "próximo a" y dos referencias.
- **Préstamos:** número automático, fecha, cliente (con autocompletado), monto, interés mensual y cuota calculada.
- **Cuotas de interés:** se generan cada mes (aniversario de la fecha del préstamo) al pulsar **Actualizar cuotas**.
- **Pagos:** un solo monto con reparto automático (primero interés pendiente, luego capital). Con el 50% del capital abonado, el interés mensual baja a la mitad.
- **Estado de cuenta** por préstamo: saldo, interés pendiente, atraso, cuotas generadas e historial de pagos.
- **Recibo de pago** impreso en una EPSON TM-U220 (ESC/POS) o con vista previa en pantalla.
- **Pagaré en PDF** con el monto en letras, firmas, testigos y firma del notario (plantilla de pagaré auténtico notarial).
- **Reportes:** cartera vigente y morosidad, con impresión y exportación a CSV (Excel).
- **Dashboard** con datos reales y **Configuración** de empresa e impresora.

## Requisitos

### Para ejecutar la aplicación ya publicada (equipo de destino)

| Requisito | Detalle |
|---|---|
| Sistema operativo | **Windows 10 u 11** (x64). La impresión directa usa el spooler de Windows y el PDF usa la fuente Times New Roman de Windows. |
| Runtime | **ASP.NET Core Runtime 10.0** (x64). Descarga: <https://dotnet.microsoft.com/download/dotnet/10.0> → "ASP.NET Core Runtime". |
| Impresora (opcional) | Instalada en Windows con su driver. En este proyecto se usó el driver "Generic / Text Only", que deja pasar los comandos ESC/POS sin modificarlos. |
| Permisos | Para instalar el servicio de Windows (Opción C): cuenta de **administrador**. Se usa el Windows PowerShell 5.1 que ya trae el sistema. |
| Navegador | Edge, Chrome o Firefox actualizados. |
| Internet | **No se necesita** para usar la aplicación (no usa CDN). |
| Espacio | Menos de 100 MB. La base de datos crece muy poco. |

### Para compilar el código (equipo de desarrollo o de publicación)

| Requisito | Detalle |
|---|---|
| **.NET SDK 10.0** | Probado con 10.0.103. Incluye el runtime. |
| **Node.js** y npm | Se recomienda 20 LTS o superior (el proyecto se desarrolló con Node 22). Solo se usa para compilar el CSS de Tailwind. |
| **Git** | Para clonar el repositorio. |
| Internet | Solo para restaurar paquetes (NuGet y npm) la primera vez. |

Verifica las versiones instaladas con:

```powershell
dotnet --list-sdks
node --version
git --version
```

## Opción A: ejecutar desde el código (desarrollo)

```powershell
git clone https://github.com/ewnina/Duarte.git
cd Duarte
npm install                  # instala Tailwind CSS
dotnet tool restore          # instala dotnet-ef (solo hace falta para crear migraciones)
dotnet build                 # compila el CSS y la aplicación

$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ASPNETCORE_URLS = "http://localhost:5250"
dotnet bin\Debug\net10.0\PrestamoEspecial.dll
```

Abre <http://localhost:5250>. La base de datos `prestamo.db` se crea sola la primera vez.

> También puedes usar `dotnet run`. En algunos equipos Windows bloquea el `.exe` generado ("Access is denied"); en ese caso ejecuta la DLL con `dotnet` como arriba.

Mientras desarrollas, `npm run watch:css` recompila los estilos al guardar.

## Opción B: desplegar en otro computador (ejecución manual con `iniciar.bat`)

El despliegue consiste en **publicar** la aplicación en una carpeta y copiarla al equipo de destino. En el destino solo hace falta el runtime, no el SDK ni Node. Para uso diario sin tener una ventana abierta, usa la **Opción C (servicio de Windows)**.

### 1. Publicar (en el equipo con el SDK)

```powershell
git clone https://github.com/ewnina/Duarte.git
cd Duarte
npm install
dotnet publish -c Release -o C:\Publicar\PrestamoEspecial
```

Esto genera la carpeta `C:\Publicar\PrestamoEspecial` con la aplicación y los estilos ya compilados.

### 2. Preparar el equipo de destino

1. Instala el **ASP.NET Core Runtime 10.0 (x64)**.
2. Copia la carpeta publicada, por ejemplo a `C:\PrestamoEspecial`.
3. Instala la impresora de recibos en Windows (si aplica) y anota su nombre exacto.
4. Crea el archivo `C:\PrestamoEspecial\iniciar.bat` con este contenido:

```bat
@echo off
cd /d "%~dp0"
set ASPNETCORE_URLS=http://0.0.0.0:5000
dotnet PrestamoEspecial.dll
```

La línea `cd /d "%~dp0"` es importante: la base de datos `prestamo.db` se crea en la carpeta desde donde se inicia la aplicación.

### 3. Iniciar

Haz doble clic en `iniciar.bat` (deja la ventana abierta) y abre <http://localhost:5000>.

Al primer inicio la aplicación crea `prestamo.db` y aplica todas las migraciones automáticamente.

### 4. Acceso desde otras computadoras de la red (opcional)

Con `0.0.0.0` la aplicación escucha en todas las interfaces. En el equipo servidor, abre el puerto en el Firewall de Windows (PowerShell como administrador):

```powershell
New-NetFirewallRule -DisplayName "PrestamoEspecial" -Direction Inbound -Protocol TCP -LocalPort 5000 -Action Allow
```

Desde las otras PCs entra a `http://IP-DEL-SERVIDOR:5000` (averigua la IP con `ipconfig`). Si solo se usará en el mismo equipo, cambia la línea por `set ASPNETCORE_URLS=http://localhost:5000` y no abras el firewall.

### 5. Inicio automático (opcional)

- **Carpeta Inicio (más simple):** pulsa `Win + R`, escribe `shell:startup` y pega allí un acceso directo a `iniciar.bat`. Se ejecuta cuando el usuario inicia sesión.
- **Tarea programada:** `schtasks /Create /TN "PrestamoEspecial" /TR "C:\PrestamoEspecial\iniciar.bat" /SC ONLOGON`

Conviene que corra con el mismo usuario de Windows que tiene la impresora instalada.

## Opción C: instalar como servicio de Windows (recomendada para uso continuo)

Como servicio, la aplicación arranca sola con el equipo (sin iniciar sesión), no depende de una ventana abierta y se reinicia automáticamente si falla.

### 1. Publicar y copiar

Igual que en la Opción B: publica con `dotnet publish -c Release -o C:\Publicar\PrestamoEspecial`, instala el **ASP.NET Core Runtime 10.0 (x64)** en el equipo de destino y copia la carpeta publicada a, por ejemplo, `C:\PrestamoEspecial`. La carpeta publicada ya incluye `instalar-servicio.ps1` y `desinstalar-servicio.ps1`.

### 2. Instalar el servicio

Abre **PowerShell como administrador** y ejecuta:

```powershell
cd C:\PrestamoEspecial
powershell -ExecutionPolicy Bypass -File .\instalar-servicio.ps1
```

El script crea el servicio `PrestamoEspecial` (inicio automático, reinicio automático ante fallos), lo inicia y muestra su estado. Después abre <http://localhost:5000>.

### 3. Verificar y administrar

```powershell
Get-Service PrestamoEspecial          # estado
Stop-Service PrestamoEspecial         # detener
Start-Service PrestamoEspecial        # iniciar
Restart-Service PrestamoEspecial      # reiniciar (necesario tras cambiar appsettings.Production.json)
```

También aparece como **LMS - Loan Management System** en `services.msc`. Los errores de arranque se registran en el **Visor de eventos → Registros de Windows → Aplicación** (origen `PrestamoEspecial`).

### 4. Puerto y acceso desde la red

Por seguridad el servicio escucha solo en el propio equipo (`http://localhost:5000`). El puerto y las direcciones se cambian en `C:\PrestamoEspecial\appsettings.Production.json`:

```json
{
  "Urls": "http://0.0.0.0:5000"
}
```

Con `0.0.0.0` las otras computadoras de la red pueden entrar a `http://IP-DEL-SERVIDOR:5000`. Guarda el archivo, abre el puerto en el firewall (comando del paso 4 de la Opción B) y ejecuta `Restart-Service PrestamoEspecial`. Recuerda que la aplicación no tiene inicio de sesión (ver [Seguridad](#seguridad)).

### 5. Base de datos e impresora

- **Base de datos:** como servicio, `prestamo.db` se crea siempre dentro de la carpeta de la aplicación (`C:\PrestamoEspecial\prestamo.db`), no importa desde dónde arranque Windows el servicio. La cuenta del servicio necesita permiso de escritura en esa carpeta (la cuenta por defecto, Sistema local, ya lo tiene).
- **Impresora:** por defecto el servicio corre como **Sistema local**, que ve las impresoras instaladas en el equipo (por ejemplo una USB). Si el recibo no sale y aparece "No se encontró la impresora", la impresora probablemente pertenece a un usuario concreto (impresoras de red agregadas por usuario). Desinstala el servicio y vuelve a instalarlo indicando ese usuario:

```powershell
powershell -ExecutionPolicy Bypass -File .\instalar-servicio.ps1 -Usuario ".\NombreDeUsuario"
```

El script pedirá la contraseña de ese usuario de Windows.

### 6. Actualizar con el servicio instalado

```powershell
Stop-Service PrestamoEspecial
# Copiar la carpeta publicada nueva sobre C:\PrestamoEspecial,
# SIN reemplazar prestamo.db ni appsettings.Production.json (si lo modificaste)
Start-Service PrestamoEspecial
```

Haz un respaldo de `prestamo.db` antes de actualizar. Las migraciones se aplican solas al arrancar.

### 7. Desinstalar el servicio

```powershell
cd C:\PrestamoEspecial
powershell -ExecutionPolicy Bypass -File .\desinstalar-servicio.ps1
```

Elimina solo el servicio; la aplicación y los datos (`prestamo.db`) se conservan.

## Configuración inicial

Entra a **Configuración** en el menú lateral y completa:

- **Datos de la empresa:** nombre, RNC, teléfono, dirección, **ciudad** (lugar de firma y jurisdicción del pagaré), representante con su cédula, y símbolo y nombre de la moneda.
- **Impresora de recibos:** nombre **exacto** de la impresora en Windows, columnas (33 para papel de 76 mm en la TM-U220), líneas de avance y corte de papel.

Luego ve a **Pagos → Probar impresora** para imprimir un recibo de ejemplo y verificar tildes, alineación y corte.

Los valores de `appsettings.json` → `Recibo` solo se usan para crear la configuración la primera vez; después se editan desde la pantalla.

> **La impresión se hace desde el servidor.** El recibo sale por la impresora instalada en el equipo donde corre la aplicación, aunque pulses "Imprimir" desde otra PC. En el campo de impresora también se puede indicar una impresora compartida de red (`\\EQUIPO\NombreCompartido`); esto no se ha probado.

## Base de datos y respaldos

Los datos viven en un solo archivo: **`prestamo.db`**, en la carpeta de la aplicación (no se sube a Git).

Para hacer un respaldo, **cierra la aplicación** y copia el archivo:

```powershell
Copy-Item C:\PrestamoEspecial\prestamo.db "D:\Respaldos\prestamo-$(Get-Date -Format yyyyMMdd).db"
```

Para restaurar o mover los datos a otro equipo, cierra la aplicación en el destino y reemplaza su `prestamo.db` por la copia (copia también los archivos `prestamo.db-wal` y `prestamo.db-shm` si existen). Haz respaldos con frecuencia: es la única copia de la información.

## Actualizar a una versión nueva

1. Haz un respaldo de `prestamo.db`.
2. En el equipo de publicación: `git pull`, `npm install` y `dotnet publish -c Release -o C:\Publicar\PrestamoEspecial`.
3. Cierra la aplicación en el destino (si es un servicio: `Stop-Service PrestamoEspecial`).
4. Copia la carpeta publicada **sin reemplazar** `prestamo.db`.
5. Inicia de nuevo (`Start-Service PrestamoEspecial` o `iniciar.bat`). Los cambios de esquema de la base de datos se aplican solos al arrancar.

## Seguridad

**La aplicación no tiene inicio de sesión ni usuarios.** Cualquiera que pueda abrir la dirección ve y modifica todos los datos. Úsala solo en una red local de confianza, no la expongas a internet y limita el acceso con el firewall o la red. Si necesitas varios usuarios o roles, hay que agregar autenticación.

## Solución de problemas

| Problema | Causa y solución |
|---|---|
| "No se encontró la impresora '...'" | El nombre en **Configuración** debe coincidir exactamente con el de Windows (`Get-Printer` en PowerShell lo muestra). |
| La página no tiene estilos | Falta `wwwroot\css\app.css`. En desarrollo ejecuta `npm install` y `dotnet build`; en producción usa la carpeta generada por `dotnet publish`. |
| `Address already in use` | El puerto está ocupado. Cambia el puerto en `ASPNETCORE_URLS` o cierra la otra instancia. |
| "Access is denied" al ejecutar el `.exe` | Una política de Windows bloquea el ejecutable. Usa `dotnet PrestamoEspecial.dll`. |
| La aplicación no abre en otra PC | Revisa el firewall y que la dirección use `0.0.0.0` (`ASPNETCORE_URLS` en `iniciar.bat`, o `Urls` en `appsettings.Production.json` si es servicio). |
| El servicio no inicia | Mira el Visor de eventos → Aplicación (origen `PrestamoEspecial`). Causas típicas: falta el ASP.NET Core Runtime 10, el puerto está ocupado o la cuenta del servicio no puede escribir en la carpeta. |
| `instalar-servicio.ps1` dice que no se puede ejecutar scripts | Ejecútalo con `powershell -ExecutionPolicy Bypass -File .\instalar-servicio.ps1`, en una consola abierta como administrador. |
| Los datos "desaparecieron" | La aplicación se inició desde otra carpeta y creó una base nueva. Inicia siempre con `iniciar.bat` (usa `cd /d "%~dp0"`). |
| Error `PdfSharpLicenseException` al generar el pagaré | Se actualizó PDFsharp-MigraDoc. Debe quedar fijado en la versión **6.1.1** (las 6.4 en adelante exigen licencia). |
| El interés pendiente no incluye el mes recién vencido | Pulsa **Actualizar cuotas** en Pagos. Las cuotas se generan manualmente, una vez al día. |

## Personalizar el pagaré

En **Configuración → Pagaré** puedes cambiar:

- El **título** del documento (por ejemplo "RECONOCIMIENTO DE DEUDA").
- El **texto completo**: separa los párrafos con una línea en blanco y usa `**texto**` para negrita.
- **Variables** que el sistema rellena con los datos de cada préstamo, como `{{DEUDOR}}`, `{{DEUDOR_CEDULA}}`, `{{MONTO_LETRAS}}`, `{{INTERES}}`, `{{CUOTA}}`, `{{FECHA}}` o `{{LUGAR_Y_FECHA}}`. Pulsa una variable de la lista para insertarla donde está el cursor. Si escribes una variable que no existe, el sistema no guarda y te indica cuál es.
- Si el documento incluye las **firmas de testigos** y la **legalización notarial**.

**Vista previa (PDF)** genera un ejemplo con lo que tienes en pantalla, sin guardar. **Restaurar plantilla por defecto** vuelve al texto original. Los cambios aplican a todos los pagarés que se generen desde ese momento, incluso de préstamos antiguos.

## Pagaré: aviso legal

El pagaré es una plantilla estándar generada por la aplicación, no asesoría legal. Haz que un abogado la revise antes de usarla con clientes (y revisa también cualquier cambio que hagas al texto). Para un pagaré notarial formal, el notario debe completar los datos en blanco (número de acto, fecha, testigos, garantía) y firmar.

## Estructura del proyecto

```
Controllers/   Un controlador por módulo (Clientes, Prestamos, Pagos, Reportes, Configuracion, Home)
Models/        Entidades: Cliente, Prestamo, Cuota, Pago, Configuracion
Services/      Lógica de negocio, recibos ESC/POS, pagaré PDF, dashboard
Data/          AppDbContext (SQLite)
Migrations/    Migraciones de Entity Framework Core
deploy/        Scripts para instalar y quitar el servicio de Windows (se copian a la carpeta publicada)
Views/         Vistas Razor y layout estilo AdminLTE
Styles/        Fuente de Tailwind CSS (se compila a wwwroot/css/app.css)
wwwroot/       Archivos estáticos (CSS compilado y JavaScript)
```

Más detalles técnicos y reglas de negocio en [`CLAUDE.md`](CLAUDE.md).
