# Gera o instalador do Remessa VIP para compartilhar.
#   powershell -ExecutionPolicy Bypass -File instalador\gerar-instalador.ps1
# Passos: publica o .exe único (publicar\RemessaVip.exe) e compila instalador\RemessaVip.iss.
# Resultado: instalador\saida\RemessaVip-Setup-<versão>.exe
# Precisa do .NET 10 SDK e do Inno Setup 6 (https://jrsoftware.org/isdl.php).

$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot

$iscc = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) {
    throw 'Inno Setup 6 não encontrado. Instale em https://jrsoftware.org/isdl.php e rode de novo.'
}

Write-Host '1/2 Publicando o programa (RemessaVip.exe)...'
dotnet publish (Join-Path $raiz 'src\RemessaVip.App') -c Release -o (Join-Path $raiz 'publicar') --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw 'Falhou ao publicar o programa.' }

Write-Host '2/2 Montando o instalador...'
& $iscc /Q (Join-Path $PSScriptRoot 'RemessaVip.iss')
if ($LASTEXITCODE -ne 0) { throw 'Falhou ao montar o instalador.' }

$saida = Get-ChildItem (Join-Path $PSScriptRoot 'saida') -Filter 'RemessaVip-Setup-*.exe' |
    Sort-Object LastWriteTime -Descending | Select-Object -First 1
Write-Host ("Pronto: {0} ({1:N0} MB)" -f $saida.FullName, ($saida.Length / 1MB))
