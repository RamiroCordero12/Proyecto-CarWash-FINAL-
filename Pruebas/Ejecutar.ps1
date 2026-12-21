param([switch]$ConBaseDeDatos)
$ErrorActionPreference = 'Stop'
$raizProyecto = Split-Path -Parent $PSScriptRoot
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$msbuild = & $vswhere -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
if (-not $msbuild) { throw 'No se encontro MSBuild. Instala Visual Studio con desarrollo de escritorio .NET y el paquete de destino .NET Framework 4.7.2.' }
& $msbuild (Join-Path $raizProyecto 'Proyecto CarWash.sln') /t:Build /p:Configuration=Debug /nologo /verbosity:minimal
if ($LASTEXITCODE -ne 0) { throw 'Fallo la compilacion del proyecto.' }
$csc = Join-Path (Split-Path -Parent $msbuild) 'Roslyn\csc.exe'
$binGui = Join-Path $raizProyecto 'GUI\bin\Debug'
$binPruebas = Join-Path $PSScriptRoot 'bin'
New-Item -ItemType Directory -Path $binPruebas -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $binGui 'GUI.exe') -Destination $binPruebas -Force
Get-ChildItem -LiteralPath $binGui -Filter '*.dll' | Copy-Item -Destination $binPruebas -Force
$exe = Join-Path $binPruebas 'PruebasCorrecciones.exe'
$argumentos = @('/nologo', '/target:exe', "/out:$exe")
foreach ($referencia in @('GUI.exe', 'CarWash.BE.dll', 'BLL.dll', 'DAL.dll')) {
    $argumentos += '/reference:' + (Join-Path $binGui $referencia)
}
foreach ($referencia in @('System.Configuration.dll', 'System.Windows.Forms.dll', 'System.Drawing.dll', 'System.Data.dll', 'System.Xml.Linq.dll')) {
    $argumentos += '/reference:' + $referencia
}
$argumentos += Join-Path $PSScriptRoot 'PruebasCorrecciones.cs'
& $csc @argumentos
if ($LASTEXITCODE -ne 0) { throw 'Fallo la compilacion de las pruebas.' }
Copy-Item -LiteralPath (Join-Path $raizProyecto 'GUI\App.config') -Destination ($exe + '.config') -Force
$opciones = @()
if ($ConBaseDeDatos) { $opciones += '--database' }
& $exe @opciones
if ($LASTEXITCODE -ne 0) { throw 'Fallo una comprobacion.' }

# El mismo ejecutable con otro nombre usa otra configuracion sin recompilar.
$sinConfig = Join-Path $binPruebas 'SinConfiguracion.exe'
Copy-Item -LiteralPath $exe -Destination $sinConfig -Force
& $sinConfig --sin-config
if ($LASTEXITCODE -ne 0) { throw 'Fallo la prueba de configuracion faltante.' }
$alternativa = Join-Path $binPruebas 'ConfiguracionAlternativa.exe'
Copy-Item -LiteralPath $exe -Destination $alternativa -Force
'<configuration><connectionStrings><add name="CarWashDB" connectionString="Data Source=servidor-prueba;Initial Catalog=BasePrueba;Integrated Security=True" providerName="System.Data.SqlClient" /></connectionStrings></configuration>' | Set-Content -LiteralPath ($alternativa + '.config') -Encoding UTF8
& $alternativa --config-alternativa
if ($LASTEXITCODE -ne 0) { throw 'Fallo la prueba de configuracion alternativa.' }
Write-Output 'Todas las comprobaciones terminaron correctamente.'
