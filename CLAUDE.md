# CLAUDE.md

Nombre visible de la app: **LMS (Loan Management System)**; el nombre técnico (carpeta, namespaces, servicio de Windows) sigue siendo `PrestamoEspecial`. Aplicación web ASP.NET Core MVC (.NET 10) para gestionar préstamos personales sin fecha de vencimiento: clientes, préstamos, cuotas de interés mensuales, pagos, recibos en impresora térmica/matriz de puntos (EPSON TM-U220), pagaré en PDF, reportes y dashboard. La interfaz y los textos están en español.

## Comandos

```powershell
dotnet build                      # también compila el CSS (target BuildTailwind si existe node_modules)
dotnet bin\Debug\net10.0\PrestamoEspecial.dll   # ejecutar (http://localhost:5250 con ASPNETCORE_URLS)
npm install                       # una sola vez (Tailwind CLI)
npm run build:css                 # Styles/app.css -> wwwroot/css/app.css (minificado)
npm run watch:css                 # recompila al guardar mientras se desarrolla
dotnet tool restore               # instala dotnet-ef (herramienta local del proyecto)
dotnet tool run dotnet-ef migrations add NombreDelCambio
```

- En este equipo Windows bloquea ejecutar el `.exe` generado ("Access is denied"), por lo que `dotnet run` falla: ejecutar la DLL con `dotnet`.
- `dotnet-ef migrations add` compila **antes** de generar la migración: después hay que volver a hacer `dotnet build`, o la app arranca con `PendingModelChangesWarning`.
- No hay proyecto de pruebas automáticas; se verifica levantando la app y probando por HTTP/navegador.

## Arquitectura

- `Controllers/` + `Views/`: MVC clásico. Un controlador por módulo: Clientes, Prestamos, Pagos, Reportes, Configuracion, Home (dashboard).
- `Models/`: entidades EF (`Cliente`, `Prestamo`, `Cuota`, `Pago`, `Configuracion`).
- `Data/AppDbContext.cs`: SQLite (`prestamo.db`, cadena `ConnectionStrings:Default`). Las migraciones (`Migrations/`) se aplican solas al iniciar (`Database.Migrate()` en `Program.cs`).
- `Services/` (registrados como scoped en `Program.cs`):
  - `CuentaPrestamoService`: **toda la lógica de negocio**: genera cuotas, reparte pagos, calcula el resumen (`Resumir`) y el estado. Cualquier pantalla que muestre saldos debe usar `Resumir`, no recalcular.
  - `DashboardService`, `ConfiguracionService`, `ReciboService` (ESC/POS + vista previa), `RawPrinter` (winspool.drv, impresión RAW), `PagareService` (PDF con PDFsharp/MigraDoc), `NumeroALetras`.
- Layout estilo AdminLTE con Tailwind CSS v4: `Views/Shared/_Layout` + `_Sidebar`, `_Navbar`, `_ContentHeader`, `_Footer`. Clases de componentes (`card`, `btn-*`, `table-admin`, `small-box`, `badge`...) están en `Styles/app.css`. JS sin jQuery ni Bootstrap en `wwwroot/js/` (`layout.js`, `prestamos.js`, `dashboard.js`).
- `ViewData["Title"]` y `ViewData["Breadcrumb"]` (`IEnumerable<(string, string?)>`) alimentan el encabezado de contenido.

## Reglas de negocio (no cambiar sin confirmar con el dueño del negocio)

- Interés mensual = `Monto × Interes%` (`Prestamo.Cuota`), sobre el capital **original**. Frecuencia siempre mensual.
- El préstamo no vence; vive hasta que saldo de capital = 0 y no hay interés pendiente.
- Un mes de interés se genera en cada aniversario de `Prestamo.Fecha` (`Fecha.AddMonths(n)`).
- Etapa 1: mientras el capital abonado < 50% del monto original, la cuota es `Cuota`. Etapa 2 (≥ 50%): `Cuota / 2` fija hasta saldar.
- Las cuotas se **generan manualmente** (botón "Actualizar cuotas" en Pagos / estado de cuenta; idempotente) y se guardan en la tabla `Cuotas`. Registrar un pago actualiza antes las cuotas de ese préstamo.
- Un pago es un solo monto con reparto automático: primero interés pendiente (cuota más antigua primero), el resto a capital. Se rechaza si excede lo que se debe.
- Atrasado = al menos una cuota con pendiente > 0. Saldo, interés pendiente, meses de atraso, etapa y estado **se derivan** de Cuotas y Pagos, no se guardan. Eliminar un pago reproduce todos los pagos (`AplicarPagos`).
- Cada `Pago` guarda `SaldoCapitalDespues` e `InteresPendienteDespues` para que el recibo refleje el momento del pago.
- Con cuotas o pagos, un préstamo solo permite cambiar el cliente; no se elimina si tiene pagos. Un cliente con préstamos no se elimina.

## Detalles que ya dieron problemas

- SQLite/EF: no se pueden agregar (`Sum`) ni ordenar decimales en SQL; cargar a memoria y sumar. `string.Contains` es sensible a mayúsculas: usar `EF.Functions.Like`.
- Cultura fija `en-US` (`UseRequestLocalization` en `Program.cs`) para que `1000.50` y `10,000.50` funcionen igual en cualquier equipo. Los `<input type="number">` envían punto decimal.
- `@section Scripts` no funciona dentro de vistas parciales; declararla en la vista que usa el parcial.
- PDFsharp-MigraDoc está fijado en **6.1.1** (MIT). Las versiones 6.4+ exigen licencia y lanzan `PdfSharpLicenseException`; no actualizar. La 6.1.1 no trae resolutor de fuentes: `PagareService` usa uno propio que lee Times New Roman de la carpeta de fuentes de Windows.
- Tailwind v4 escanea `Views/**/*.cshtml` y `wwwroot/js/**/*.js` (ver `@source` en `Styles/app.css`). Las clases solo existen si aparecen literales en esos archivos. Hay que tener `wwwroot/css/app.css` generado para ver estilos.
- Impresión: el texto se envía en RAW (ESC/POS, página de códigos PC850) a la impresora de Windows indicada en Configuración. Funciona solo si la app corre en la PC donde está instalada la impresora. Pantalla Pagos → "Probar impresora" imprime un recibo de ejemplo.
- Configuración (empresa, RNC, ciudad, moneda, impresora, columnas) vive en la tabla `Configuraciones` y se edita desde la UI. Los valores de `appsettings.json` → `Recibo` solo se usan para crear la fila inicial.
- Servicio de Windows: `Program.cs` usa `UseWindowsService()` (no hace nada al ejecutar desde consola). Un servicio arranca con directorio de trabajo `System32`, por eso la ruta de SQLite se resuelve contra `ContentRootPath` (que en un servicio es la carpeta de la app) y no contra el directorio actual. En desarrollo no cambia nada: la BD sigue en la raíz del proyecto.
- `appsettings.Production.json` fija `Urls` (por defecto `http://localhost:5000`; el servicio corre en Production). `deploy/*.ps1` se copia a la carpeta publicada (ver el `<None ... CopyToPublishDirectory>` del `.csproj`); mantenerlos en **ASCII** porque Windows PowerShell 5.1 lee los `.ps1` sin BOM como ANSI. Ver README, Opción C.
- Pagaré configurable: el texto vive en `Configuracion.PagareTexto` (null = `PagareService.PlantillaPorDefecto`), con título y opciones de testigos/notario. Los párrafos se separan con línea en blanco, `**negrita**` y variables `{{NOMBRE}}`; la lista oficial está en `PagareService.Variables` (agregar ahí y en `CrearVariables` al crear una nueva). Se valida que no haya variables desconocidas. Configuración → Pagaré tiene vista previa en PDF (usa lo que hay en pantalla sin guardar) y "Restaurar plantilla".
- Paginación: `Models/Paginado<T>` (`De` en memoria, `DeAsync` con Skip/Take) + parcial `_Paginacion` (recibe `IPaginacion`; conserva `q` y demás parámetros de la URL). Parámetros `pagina` y `tamano` (10/25/50/100, 0 = todos). Clientes pagina en SQL; Préstamos, Cobranza y reportes en memoria porque saldos y estados se calculan en `Resumir`. En los reportes, "Imprimir" recarga con `tamano=0&imprimir=true` (el `[data-autoprint]` dispara `window.print()` en `layout.js`) para imprimir todas las filas; los totales siempre son del reporte completo.
- Datos de prueba: Configuración → "Datos de prueba" (solo en `Development`, controlador `DatosPruebaController`, servicio `DatosPruebaService`). Genera 11 clientes/11 préstamos/24 pagos usando la lógica real; los clientes llevan `DondeTrabaja = "DATOS DE PRUEBA"` y "Borrar" elimina solo esos. `GenerarCuotasAsync` y `RegistrarPagoAsync` aceptan una fecha opcional para simular historial.
- `prestamo.db*` contiene datos reales de clientes: nunca se versiona (`.gitignore`).
