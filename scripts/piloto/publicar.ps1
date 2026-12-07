[CmdletBinding()]
param(
    [string]$Versao = '0.9.0',
    [string]$Dotnet = 'dotnet',
    [string]$Saida = (Join-Path $PSScriptRoot '../../.runtime/piloto-publicacao')
)

$ErrorActionPreference = 'Stop'
if ($Versao -notmatch '^\d+\.\d+\.\d+$') { throw 'Informe uma versão numérica, como 0.9.0.' }
$raiz = (Resolve-Path (Join-Path $PSScriptRoot '../..')).ProviderPath
New-Item -ItemType Directory -Path $Saida -Force | Out-Null
$destino = (Resolve-Path -LiteralPath $Saida).ProviderPath
$nome = "CasaDaMulher-Piloto-$Versao-win-x64"
$pasta = Join-Path $destino ($nome + '-' + [Guid]::NewGuid().ToString('N').Substring(0,8))
$app = Join-Path $pasta 'aplicacao'
& $Dotnet publish (Join-Path $raiz 'CasaMulher.Api/CasaMulher.Api.csproj') -c Release -r win-x64 --self-contained true -p:InstitutionalPackage=true "-p:Version=$Versao" -o $app
if ($LASTEXITCODE -ne 0) { throw 'Falha ao publicar a aplicação.' }

[IO.File]::WriteAllText((Join-Path $app 'appsettings.json'), '{"Logging":{"LogLevel":{"Default":"Warning"}}}')
$marcador = Join-Path $app 'wwwroot/.gitkeep'
if (Test-Path -LiteralPath $marcador) { Remove-Item -LiteralPath $marcador -Force }
$arquivos = @('piloto.ps1', 'Instalar Casa da Mulher.cmd')
foreach ($arquivo in $arquivos) {
    $origem = Join-Path $PSScriptRoot $arquivo
    if ($arquivo.EndsWith('.ps1')) {
        [IO.File]::WriteAllText((Join-Path $pasta $arquivo), [IO.File]::ReadAllText($origem), [Text.UTF8Encoding]::new($true))
    } else {
        Copy-Item -LiteralPath $origem -Destination $pasta
    }
}
Copy-Item -LiteralPath (Join-Path $raiz 'docs/piloto-instalacao.md') -Destination (Join-Path $pasta 'LEIA-ME.md')
[IO.File]::WriteAllText((Join-Path $pasta 'versao.txt'), $Versao)
$zip = Join-Path $destino ($nome + '.zip')
if (Test-Path -LiteralPath $zip) { throw "Já existe um pacote $Versao nesta pasta. Use outra versão ou outro destino." }
Compress-Archive -Path (Join-Path $pasta '*') -DestinationPath $zip -CompressionLevel Fastest
$hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
[IO.File]::WriteAllText("$zip.sha256", "$hash  $([IO.Path]::GetFileName($zip))")
& (Join-Path $PSScriptRoot 'auditar-pacote.ps1') -Pacote $zip
Write-Output $zip
Write-Output "SHA-256 $hash"
