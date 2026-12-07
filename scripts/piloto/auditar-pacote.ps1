param([Parameter(Mandatory)][string]$Pacote)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$caminho = (Resolve-Path -LiteralPath $Pacote).ProviderPath
$hash = (Get-FileHash -LiteralPath $caminho -Algorithm SHA256).Hash
$hashEsperado = (Get-Content -LiteralPath "$caminho.sha256" -Raw).Trim().Split(' ')[0]
if ($hash -ne $hashEsperado) { throw 'O SHA-256 não confere.' }

$obrigatorios = @('Instalar Casa da Mulher.cmd','LEIA-ME.md','piloto.ps1','versao.txt','aplicacao/appsettings.json',
    'aplicacao/CasaMulher.Api.exe','aplicacao/CasaMulher.Api.dll','aplicacao/wwwroot/index.html')
$formatosTexto = @('.html','.js','.css','.md','.txt','.config','.json','.cmd','.ps1')
$arquivosProibidos = '(?i)(?:^|/)(?:\.[^/]+|dev-status\.json|instalacao\.json|DataProtectionKeys|prints-login|prints-professora|revisao|backups?)(?:/|$)|\.(?:pdb|pfx|p12|pem|key|cer|crt|db(?:-shm|-wal)?|sqlite3?|mdb|bak|cmbackup|ps1xml|gz|br)$|(?:^|/)appsettings\.[^/]+\.json$'
$marcadoresCredenciais = '(?i)-----BEGIN (?:[A-Z]+ )?PRIVATE KEY-----|(?:gh[pousr]_[A-Za-z0-9]{30,}|github_pat_[A-Za-z0-9_]{30,}|AKIA[A-Z0-9]{16})|eyJ[A-Za-z0-9_-]{12,}\.eyJ[A-Za-z0-9_-]{12,}\.[A-Za-z0-9_-]{12,}|(?:[A-Z]:[\\/]+Users[\\/]+[^\\/"\s]+[\\/]+)'
$zip = [IO.Compression.ZipFile]::OpenRead($caminho)
try {
    $nomes = $zip.Entries | ForEach-Object { $_.FullName.Replace('\','/') }
    foreach ($nome in $obrigatorios) {
        if ($nome -cnotin $nomes) { throw "Arquivo necessário ausente: $nome" }
    }

    foreach ($entrada in $zip.Entries) {
        $nome = $entrada.FullName.Replace('\','/')
        if ($nome -match $arquivosProibidos -or $nome -match '^/|(^|/)\.\.(/|$)|:') {
            throw "Arquivo impróprio ou caminho inseguro no pacote: $nome"
        }

        if ([IO.Path]::GetExtension($nome) -in $formatosTexto) {
            $leitor = [IO.StreamReader]::new($entrada.Open())
            try { $conteudo = $leitor.ReadToEnd() } finally { $leitor.Dispose() }
            if ($conteudo -match $marcadoresCredenciais) { throw "Possível credencial ou caminho particular em $nome." }
            if ($nome -eq 'aplicacao/appsettings.json') {
                $config = $conteudo | ConvertFrom-Json
                if (@($config.PSObject.Properties.Name).Count -ne 1 -or -not $config.Logging) {
                    throw 'A configuração distribuída deve conter apenas o nível de log.'
                }
            }
        } elseif ($nome -eq 'aplicacao/CasaMulher.Api.dll') {
            $conteudoBinario = [IO.MemoryStream]::new()
            $origem = $entrada.Open()
            try { $origem.CopyTo($conteudoBinario); $bytes = $conteudoBinario.ToArray() }
            finally { $origem.Dispose(); $conteudoBinario.Dispose() }
            $ansi = [Text.Encoding]::UTF8.GetString($bytes)
            $utf16 = [Text.Encoding]::Unicode.GetString($bytes)
            $utf16Alternado = [Text.Encoding]::Unicode.GetString($bytes, 1, $bytes.Length - 1)
            foreach ($texto in @($ansi,$utf16,$utf16Alternado)) {
                if ($texto -match $marcadoresCredenciais -or $texto -match 'ContaTesteServicoSocialSeeder|social\.teste@casamulher\.local') {
                    throw 'O binário contém um marcador de desenvolvimento ou de credencial.'
                }
            }
        }
    }
    Write-Output "Auditoria aprovada: $($zip.Entries.Count) entradas. SHA-256 $hash."
} finally {
    $zip.Dispose()
}
