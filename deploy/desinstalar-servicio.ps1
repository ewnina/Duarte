#Requires -RunAsAdministrator
<#
  Quita el servicio de Windows de PrestamoEspecial. No borra la aplicacion ni la base de datos (prestamo.db).
#>
param(
    [string]$Nombre = "PrestamoEspecial"
)

$ErrorActionPreference = "Stop"

if (-not (Get-Service -Name $Nombre -ErrorAction SilentlyContinue)) {
    Write-Host "El servicio '$Nombre' no existe."
    return
}

Stop-Service -Name $Nombre -Force -ErrorAction SilentlyContinue
sc.exe delete $Nombre | Out-Null
Write-Host "Servicio '$Nombre' eliminado. Los datos (prestamo.db) no se tocaron."
