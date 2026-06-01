# ─────────────────────────────────────────────────────────────────────────────
# publish-release.ps1
# Publica AlbionPacketInspector como ejecutable único, crea el ZIP y actualiza
# el GitHub Release correspondiente a la versión actual del .csproj.
#
# Uso:
#   .\publish-release.ps1              → publica + actualiza release existente
#   .\publish-release.ps1 -NewRelease  → crea un release nuevo (si cambiaste la versión)
#   .\publish-release.ps1 -SkipBuild   → solo reempaqueta y sube (build ya hecho)
# ─────────────────────────────────────────────────────────────────────────────
param(
    [switch]$NewRelease,
    [switch]$SkipBuild
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

# ── Rutas ─────────────────────────────────────────────────────────────────────
$Root       = $PSScriptRoot
$CsprojPath = Join-Path $Root "AlbionPacketInspector.csproj"
$PublishDir = Join-Path $Root "publish"
$ZipDir     = Join-Path $Root "dist"

# ── Leer versión del .csproj ──────────────────────────────────────────────────
[xml]$csproj = Get-Content $CsprojPath
$Version     = $csproj.Project.PropertyGroup.Version
if (-not $Version) { throw "No se encontró <Version> en AlbionPacketInspector.csproj" }

$Tag     = "v$Version"
$ZipName = "AlbionPacketInspector-$Tag.zip"
$ZipPath = Join-Path $ZipDir $ZipName

Write-Host ""
Write-Host "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━" -ForegroundColor Cyan
Write-Host "  Albion Packet Inspector  $Tag" -ForegroundColor White
Write-Host "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━" -ForegroundColor Cyan
Write-Host ""

# ── Paso 1: Publicar ──────────────────────────────────────────────────────────
if (-not $SkipBuild) {
    Write-Host "[ 1/3 ]  Publicando..." -ForegroundColor Yellow

    $running = Get-Process -Name "AlbionPacketInspector" -ErrorAction SilentlyContinue
    if ($running) {
        Write-Host "         Cerrando AlbionPacketInspector.exe en ejecución..." -ForegroundColor DarkGray
        $running | Stop-Process -Force
        Start-Sleep -Milliseconds 800
    }

    if (Test-Path $PublishDir) { Remove-Item $PublishDir -Recurse -Force }

    dotnet publish "$CsprojPath" `
        -c Release `
        -r win-x64 `
        --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:EnableCompressionInSingleFile=true `
        -p:DebugType=none `
        -p:DebugSymbols=false `
        -o "$PublishDir" `
        --nologo -v q

    if ($LASTEXITCODE -ne 0) { throw "dotnet publish falló (exit $LASTEXITCODE)" }

    $pdbs = Get-ChildItem $PublishDir -Filter "*.pdb" -Recurse
    if ($pdbs) {
        $pdbs | Remove-Item -Force
        Write-Host "         Eliminados $($pdbs.Count) archivo(s) .pdb residual(es)" -ForegroundColor DarkGray
    }

    Write-Host "         Publicado en: $PublishDir" -ForegroundColor DarkGray
} else {
    Write-Host "[ 1/3 ]  Build omitido (-SkipBuild)" -ForegroundColor DarkGray
}

# ── Paso 2: Crear ZIP ─────────────────────────────────────────────────────────
Write-Host "[ 2/3 ]  Empaquetando..." -ForegroundColor Yellow

if (-not (Test-Path $ZipDir)) { New-Item -ItemType Directory -Path $ZipDir | Out-Null }
if (Test-Path $ZipPath)       { Remove-Item $ZipPath -Force }

Compress-Archive -Path "$PublishDir\*" -DestinationPath $ZipPath -CompressionLevel Optimal

$SizeMB = [math]::Round((Get-Item $ZipPath).Length / 1MB, 1)
Write-Host "         $ZipName  ($SizeMB MB)" -ForegroundColor DarkGray

# ── Paso 3: GitHub Release ────────────────────────────────────────────────────
Write-Host "[ 3/3 ]  Actualizando GitHub Release..." -ForegroundColor Yellow

$releaseExists = gh release view $Tag 2>$null
if ($LASTEXITCODE -eq 0 -and -not $NewRelease) {
    Write-Host "         Release $Tag encontrado — reemplazando asset..." -ForegroundColor DarkGray
    gh release upload $Tag $ZipPath --clobber
    if ($LASTEXITCODE -ne 0) { throw "gh release upload falló" }
} else {
    Write-Host "         Creando release $Tag..." -ForegroundColor DarkGray
    gh release create $Tag $ZipPath `
        --title "Albion Packet Inspector $Tag" `
        --notes "Release $Tag" `
        --latest
    if ($LASTEXITCODE -ne 0) { throw "gh release create falló" }
}

Write-Host ""
Write-Host "  ✅  Release $Tag actualizado correctamente." -ForegroundColor Green
Write-Host "      $ZipPath" -ForegroundColor DarkGray
Write-Host ""
