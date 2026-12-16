#Requires -RunAsAdministrator
<#
  Instala PrestamoEspecial como servicio de Windows.
  Ejecutar como administrador desde la carpeta publicada:
      .\instalar-servicio.ps1
      .\instalar-servicio.ps1 -Usuario ".\MiUsuario"   (si el servicio debe correr con un usuario concreto)
#>
param(
    [string]$Nombre = "PrestamoEspecial",
    [string]$Usuario
)

$ErrorActionPreference = "Stop"

$exe = Join-Path $PSScriptRoot "PrestamoEspecial.exe"
if (-not (Test-Path -LiteralPath $exe)) {
    throw "No se encontro $exe. Ejecute este script desde la carpeta generada por 'dotnet publish'."
}

if (Get-Service -Name $Nombre -ErrorAction SilentlyContinue) {
    throw "El servicio '$Nombre' ya existe. Use .\desinstalar-servicio.ps1 primero, o actualice los archivos con el servicio detenido."
}

$parametros = @{
    Name           = $Nombre
    BinaryPathName = "`"$exe`""
    DisplayName    = "LMS - Loan Management System"
    Description    = "Aplicacion web de gestion de prestamos (LMS, proyecto PrestamoEspecial)."
    StartupType    = "Automatic"
}
if ($Usuario) {
    $parametros.Credential = Get-Credential -UserName $Usuario -Message "Contrasena del usuario del servicio"
}

New-Service @parametros | Out-Null

# Reiniciar automaticamente si el servicio falla (3 intentos, 1 minuto entre cada uno)
sc.exe failure $Nombre reset= 86400 actions= restart/60000/restart/60000/restart/60000 | Out-Null

Start-Service -Name $Nombre
Start-Sleep -Seconds 3
$servicio = Get-Service -Name $Nombre

$url = "http://localhost:5000"
$archivoProduccion = Join-Path $PSScriptRoot "appsettings.Production.json"
if (Test-Path -LiteralPath $archivoProduccion) {
    $urls = (Get-Content -LiteralPath $archivoProduccion -Raw | ConvertFrom-Json).Urls
    if ($urls) { $url = ($urls -split ";")[0] -replace "0\.0\.0\.0", "localhost" }
}

Write-Host ""
Write-Host "Servicio '$Nombre': $($servicio.Status)"
if ($servicio.Status -eq "Running") {
    Write-Host "Abra $url en el navegador."
} else {
    Write-Host "El servicio no inicio. Revise el Visor de eventos > Registros de Windows > Aplicacion."
}
