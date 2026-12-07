# PowerShell 7; usa banco descartável, HTTPS local e dados fictícios.
param([Parameter(Mandatory)][string]$Aplicacao, [switch]$ComoServico)

$ErrorActionPreference = 'Stop'
$origemAplicacao = (Resolve-Path -LiteralPath $Aplicacao).ProviderPath
$nomeServicoTeste = 'CasaDaMulher'
if ($ComoServico -and (Get-Service $nomeServicoTeste -ErrorAction SilentlyContinue)) {
    throw 'Já existe um serviço CasaDaMulher. Use uma máquina de teste sem essa instalação.'
}
$baseTeste = if ($ComoServico) { $env:ProgramData } else { [IO.Path]::GetTempPath() }
$raiz = Join-Path $baseTeste ('CasaDaMulherTeste-' + [guid]::NewGuid().ToString('N'))
$binario = Join-Path $origemAplicacao 'CasaMulher.Api.exe'
$dados = Join-Path $raiz 'dados'
New-Item -ItemType Directory -Path $dados -Force | Out-Null
$ambienteAnterior = @($env:ASPNETCORE_ENVIRONMENT, $env:DOTNET_ENVIRONMENT, $env:Institutional__DataDirectory)
$env:ASPNETCORE_ENVIRONMENT = 'Institutional'
$env:DOTNET_ENVIRONMENT = 'Institutional'
$env:Institutional__DataDirectory = $dados
$portaTeste = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
$portaTeste.Start()
$url = "https://localhost:$($portaTeste.LocalEndpoint.Port)"
$portaTeste.Stop()
$senha = 'TestePiloto9!'
$processo = $null
$processoRestaurado = $null
$servicoCriado = $false
$passou = $false

function Chave { [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32)) }
function Exigir($condicao, $mensagem) { if (-not $condicao) { throw $mensagem } }
function Executar($comando, $entrada) {
    if ($null -eq $entrada) { $saida = & $binario $comando }
    else { $saida = $entrada | ConvertTo-Json -Compress | & $binario $comando }
    Exigir ($LASTEXITCODE -eq 0) "Falhou o comando $comando."
    return ($saida | Select-Object -Last 1)
}

function Web($sessao, $rota, $metodo = 'GET', $corpo, $esperado = 200, $origem = $url) {
    $opcoes = @{Uri="$url$rota";Method=$metodo;WebSession=$sessao;SkipCertificateCheck=$true;SkipHttpErrorCheck=$true;
        ConnectionTimeoutSeconds=10;OperationTimeoutSeconds=25;Headers=@{Origin=$origem}}
    if ($null -ne $corpo) {
        $opcoes.ContentType = 'application/json'
        $opcoes.Body = ($corpo | ConvertTo-Json -Depth 8 -Compress)
    }
    try { $resposta = Invoke-WebRequest @opcoes }
    catch { throw "$metodo $rota falhou: $($_.Exception.Message)" }
    Exigir ($resposta.StatusCode -eq $esperado) "$metodo $rota retornou $($resposta.StatusCode), esperado $esperado."
    return $resposta
}

function EsperarServidor($sessao, $processoAtual = $null, $logErro = $null) {
    for ($i = 0; $i -lt 25; $i++) {
        if ($processoAtual -and $processoAtual.HasExited) {
            throw (Get-Content -Raw -LiteralPath $logErro)
        }
        try { [void](Web $sessao '/estado-instalacao' -esperado 204); return }
        catch { Start-Sleep -Seconds 1 }
    }
    throw 'A aplicação publicada não respondeu por HTTPS.'
}

function Totp($texto, [long]$janela = [long][Math]::Floor([DateTimeOffset]::UtcNow.ToUnixTimeSeconds() / 30)) {
    $alfabeto = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ234567'
    $bytes = [Collections.Generic.List[byte]]::new()
    $valor = 0
    $bits = 0
    foreach ($caractere in ($texto.ToUpperInvariant() -replace '[^A-Z2-7]', '').ToCharArray()) {
        $valor = ($valor -shl 5) -bor $alfabeto.IndexOf($caractere)
        $bits += 5
        if ($bits -ge 8) {
            $bits -= 8
            $bytes.Add([byte](($valor -shr $bits) -band 255))
        }
    }
    $contador = [BitConverter]::GetBytes($janela)
    if ([BitConverter]::IsLittleEndian) { [array]::Reverse($contador) }
    $hmac = [Security.Cryptography.HMACSHA1]::new($bytes.ToArray())
    try { $hash = $hmac.ComputeHash($contador) } finally { $hmac.Dispose() }
    $i = $hash[-1] -band 15
    $numero = ([int]($hash[$i] -band 127) -shl 24) -bor ([int]$hash[$i+1] -shl 16) -bor ([int]$hash[$i+2] -shl 8) -bor [int]$hash[$i+3]
    return ($numero % 1000000).ToString('D6')
}

try {
    if ($ComoServico) {
        $aplicacaoTeste = Join-Path $raiz 'aplicacao'
        Copy-Item -LiteralPath $origemAplicacao -Destination $aplicacaoTeste -Recurse
        $binario = Join-Path $aplicacaoTeste 'CasaMulher.Api.exe'
    }
    $pfx = Join-Path $dados 'servidor.pfx'
    $rsa = [Security.Cryptography.RSA]::Create(2048)
    $pedido = [Security.Cryptography.X509Certificates.CertificateRequest]::new('CN=localhost', $rsa, [Security.Cryptography.HashAlgorithmName]::SHA256, [Security.Cryptography.RSASignaturePadding]::Pkcs1)
    $cert = $pedido.CreateSelfSigned([DateTimeOffset]::UtcNow.AddDays(-1), [DateTimeOffset]::UtcNow.AddDays(1))
    $senhaPfx = Chave
    [IO.File]::WriteAllBytes($pfx, $cert.Export('Pfx', $senhaPfx))
    $pin = [Convert]::ToBase64String([Security.Cryptography.SHA256]::HashData($rsa.ExportSubjectPublicKeyInfo()))
    $cert.Dispose()
    $rsa.Dispose()
    $chaveBackup = Chave
    @{
        Institutional=@{PublicUrl=$url;JwtKey=(Chave);InviteKey=(Chave);AttachmentKey=(Chave);BackupKey=$chaveBackup;BackupDirectory=(Join-Path $raiz 'backups')}
        Kestrel=@{Endpoints=@{Https=@{Url=$url;Certificate=@{Path=$pfx;Password=$senhaPfx}}}}
        Logging=@{LogLevel=@{Default='Warning'}}
    } | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $dados 'instalacao.json')

    [void](Executar '--institucional-preparar')
    $primeiro = Executar '--institucional-gerar-codigo' | ConvertFrom-Json
    $form = @{codigo=$primeiro.codigo;senha=$senha;nome='Administradora Teste';email='adm@example.invalid'}
    $adm = Executar '--institucional-criar-adm' $form | ConvertFrom-Json
    Exigir ($adm.identificadorFuncionario -eq 'ADM-000001') 'O primeiro cadastro não recebeu o perfil esperado.'
    $form | ConvertTo-Json -Compress | & $binario '--institucional-criar-adm' 2>$null
    Exigir ($LASTEXITCODE -ne 0) 'O código inicial foi aceito novamente.'

    if ($ComoServico) {
        $caminho = '"{0}" --environment Institutional --Institutional:DataDirectory "{1}"' -f $binario, $dados
        $registro = Invoke-CimMethod -ClassName Win32_Service -MethodName Create -Arguments @{
            Name=$nomeServicoTeste;DisplayName='Casa da Mulher (validação temporária)';PathName=$caminho;
            StartName="NT SERVICE\$nomeServicoTeste";StartMode='Automatic';ServiceType=[byte]16;ErrorControl=[byte]1}
        Exigir ($registro.ReturnValue -eq 0) "Não foi possível registrar o serviço de teste ($($registro.ReturnValue))."
        $servicoCriado = $true
        & icacls.exe $raiz '/grant:r' "NT SERVICE\${nomeServicoTeste}:(OI)(CI)M" | Out-Null
        Exigir ($LASTEXITCODE -eq 0) 'Não foi possível dar acesso ao serviço de teste.'
        Start-Service $nomeServicoTeste
    } else {
        $opcoes = @{FilePath=$binario;WorkingDirectory=(Split-Path -Parent $binario);WindowStyle='Hidden';PassThru=$true;
            RedirectStandardOutput=(Join-Path $raiz 'api.log');RedirectStandardError=(Join-Path $raiz 'api.err')}
        $processo = Start-Process @opcoes
    }
    $a = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
    $b = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
    EsperarServidor $a $processo (Join-Path $raiz 'api.err')
    [void](Web $a '/index.html')
    $chrome = Join-Path $env:ProgramFiles 'Google\Chrome\Application\chrome.exe'
    if (Test-Path -LiteralPath $chrome) {
        $perfil = Join-Path $raiz 'navegador'
        $chromeArgs = @('--headless','--disable-gpu','--disable-background-networking','--no-first-run',
            "--user-data-dir=$perfil","--ignore-certificate-errors-spki-list=$pin",'--dump-dom',"$url/index.html")
        & node -e 'const {spawnSync}=require("node:child_process");const [exe,...args]=process.argv.slice(1);const r=spawnSync(exe,args,{encoding:"utf8",windowsHide:true,timeout:25000}); if(r.status!==0||!r.stdout?.includes(''id="formLogin"''))process.exit(1);' -- $chrome @chromeArgs
        Exigir ($LASTEXITCODE -eq 0) 'O Chrome não abriu a tela de login publicada.'
    }
    [void](Web $a '/equipe.html' -esperado 404)
    [void](Web $a '/api/portal-eqp/status' -esperado 404)
    Write-Output 'HTTPS e arquivos publicados verificados.'

    $login = @{identificador='ADM-000001';senha=$senha}
    [void](Web $a '/api/auth/login' 'POST' $login -origem 'https://externo.example' -esperado 403)
    $resposta = Web $a '/api/auth/login' 'POST' $login
    Exigir (-not ($resposta.Content | ConvertFrom-Json).token) 'O login retornou um token ao JavaScript.'
    Exigir (($resposta.Headers['Set-Cookie'] -join '') -match 'httponly') 'A sessão não foi emitida como cookie HttpOnly.'
    [void](Web $a '/api/auth/me')
    Write-Output 'Sessão institucional verificada.'
    [void](Web $a '/api/assistidas' -esperado 403)
    $inicio2fa = (Web $a '/api/auth/2fa/iniciar-configuracao' 'POST').Content | ConvertFrom-Json
    [void](Web $a '/api/auth/2fa/confirmar' 'POST' @{codigo=(Totp $inicio2fa.chaveManual)})
    $termo = (Web $a '/api/termo-sigilo').Content | ConvertFrom-Json
    if ($termo.confirmacoes.Count) {
        [void](Web $a '/api/termo-sigilo/aceitar' 'POST' @{
            versao=$termo.versao; nomeAssinado='Administradora Teste';
            confirmacoes=@($termo.confirmacoes | ForEach-Object { $true })
        })
    }
    $loginB = (Web $b '/api/auth/login' 'POST' $login).Content | ConvertFrom-Json
    [void](Web $b '/api/auth/login-2fa' 'POST' @{loginTemporario=$loginB.loginTemporario;codigo=(Totp $inicio2fa.chaveManual)})
    Exigir (((Web $a '/api/assistidas').Content | ConvertFrom-Json).Count -eq 0) 'A instalação fictícia começou com fichas.'
    Write-Output '2FA, termo de sigilo e banco vazio verificados.'

    $cadastro = @{nome='Assistida Fictícia';cpf='52998224725';encaminharJuridico=$true;semTelefoneSeguro=$true;enderecoSigiloso=$true}
    $ficha = (Web $a '/api/assistidas' 'POST' $cadastro -esperado 201).Content | ConvertFrom-Json
    $rota = "/api/assistidas/$($ficha.id)"
    $cadastro.versaoCadastro = $ficha.versaoCadastro
    $cadastro.nome = 'Primeira Edição'
    [void](Web $a $rota 'PUT' $cadastro)
    $cadastro.nome = 'Segunda Edição'
    [void](Web $b $rota 'PUT' $cadastro -esperado 409)
    Exigir (((Web $b $rota).Content | ConvertFrom-Json).nome -eq 'Primeira Edição') 'A segunda edição sobrescreveu a ficha.'
    $rotaAnexos = "$rota/anexos-recepcao"
    $pdfTeste = Join-Path $raiz 'documento-ficticio.pdf'
    [IO.File]::WriteAllText($pdfTeste, "%PDF-1.4" + [Environment]::NewLine + 'Documento ficticio do piloto')
    $upload = @{Uri="$url$rotaAnexos";Method='Post';WebSession=$a;SkipCertificateCheck=$true;SkipHttpErrorCheck=$true;
        ConnectionTimeoutSeconds=10;Headers=@{Origin=$url};Form=@{arquivo=(Get-Item -LiteralPath $pdfTeste);tipo='outro'}}
    $envio = Invoke-WebRequest @upload
    Exigir ($envio.StatusCode -eq 200) "Envio de anexo retornou $($envio.StatusCode)."
    $anexo = ($envio.Content | ConvertFrom-Json).anexo
    $baixado = Join-Path $raiz 'anexo-baixado.pdf'
    Invoke-WebRequest -Uri "$url$rotaAnexos/$($anexo.id)/arquivo" -WebSession $a -SkipCertificateCheck -ConnectionTimeoutSeconds 10 -OutFile $baixado
    Exigir ((Get-FileHash $pdfTeste).Hash -eq (Get-FileHash $baixado).Hash) 'O anexo devolvido difere do original.'

    [void](Web $b '/api/sessao/sair' 'POST' -esperado 204)
    [void](Web $b '/api/auth/me' -esperado 401)
    Write-Output 'Conflito de gravação e revogação de sessão verificados.'
    $copia = Executar '--institucional-backup'
    $destino = Join-Path $raiz 'restaurado'
    [void](Executar '--institucional-restaurar' @{arquivo=$copia;destino=$destino;chave=$chaveBackup})
    Exigir (Test-Path -LiteralPath (Join-Path $destino 'casa-da-mulher.db')) 'O banco não foi restaurado.'
    Exigir (Test-Path -LiteralPath (Join-Path $destino 'servidor.pfx')) 'O PFX não foi restaurado.'
    $env:Institutional__DataDirectory = $destino
    $urlOriginal = $url
    $portaTeste.Start()
    $url = "https://localhost:$($portaTeste.LocalEndpoint.Port)"
    $portaTeste.Stop()
    $configRestaurada = Join-Path $destino 'instalacao.json'
    $config = Get-Content -LiteralPath $configRestaurada -Raw | ConvertFrom-Json
    $config.Institutional.PublicUrl = $url
    $config.Institutional.BackupDirectory = Join-Path $raiz 'backups-da-restauracao'
    $config.Kestrel.Endpoints.Https.Url = $url
    $config.Kestrel.Endpoints.Https.Certificate.Path = Join-Path $destino 'servidor.pfx'
    $config | ConvertTo-Json -Depth 12 | Set-Content -LiteralPath $configRestaurada
    $restauracaoArgs = @{FilePath=$binario;WorkingDirectory=(Split-Path -Parent $binario);WindowStyle='Hidden';PassThru=$true;
        RedirectStandardOutput=(Join-Path $raiz 'restaurado.log');RedirectStandardError=(Join-Path $raiz 'restaurado.err')}
    $processoRestaurado = Start-Process @restauracaoArgs
    $r = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
    EsperarServidor $r $processoRestaurado (Join-Path $raiz 'restaurado.err')
    $loginRestaurado = (Web $r '/api/auth/login' 'POST' $login).Content | ConvertFrom-Json
    [void](Web $r '/api/auth/login-2fa' 'POST' @{loginTemporario=$loginRestaurado.loginTemporario;codigo=(Totp $inicio2fa.chaveManual)})
    Exigir (((Web $r $rota).Content | ConvertFrom-Json).nome -eq 'Primeira Edição') 'A ficha não voltou do backup.'
    $arquivoRecuperado = Join-Path $raiz 'anexo-restaurado.pdf'
    Invoke-WebRequest -Uri "$url$rotaAnexos/$($anexo.id)/arquivo" -WebSession $r -SkipCertificateCheck -ConnectionTimeoutSeconds 10 -OutFile $arquivoRecuperado
    Exigir ((Get-FileHash $pdfTeste).Hash -eq (Get-FileHash $arquivoRecuperado).Hash) 'O anexo restaurado difere do original.'
    Write-Output 'A segunda instância abriu a ficha e devolveu o anexo restaurado.'
    $recuperacao = Executar '--institucional-gerar-recuperacao' | ConvertFrom-Json
    $recuperada = Executar '--institucional-recuperar-adm' @{codigo=$recuperacao.codigo;senha='NovaSenhaTeste9!'} | ConvertFrom-Json
    Exigir ($recuperada.identificadorFuncionario -eq 'ADM-000001') 'A conta ADM não foi recuperada.'
    [void](Web $r '/api/auth/me' -esperado 401)
    Write-Output 'Recuperação administrativa e revogação da sessão anterior verificadas.'
    if ($ComoServico) {
        $url = $urlOriginal
        Restart-Service $nomeServicoTeste
        EsperarServidor $a
        Write-Output 'Serviço Windows com conta restrita iniciou e voltou após reiniciar.'
    }
    Write-Output 'Piloto OK: publicação Windows, SQLite em disco, ADM, HTTPS, CSRF, sessão, 2FA, sigilo, conflito de edição, backup e recuperação.'
    $passou = $true
} finally {
    if ($processo -and -not $processo.HasExited) { Stop-Process -Id $processo.Id }
    if ($processoRestaurado -and -not $processoRestaurado.HasExited) { Stop-Process -Id $processoRestaurado.Id }
    if ($servicoCriado) {
        Stop-Service -Name $nomeServicoTeste -ErrorAction SilentlyContinue
        & sc.exe delete $nomeServicoTeste | Out-Null
    }
    $env:ASPNETCORE_ENVIRONMENT, $env:DOTNET_ENVIRONMENT, $env:Institutional__DataDirectory = $ambienteAnterior
    if ($passou) {
        $alvo = (Resolve-Path -LiteralPath $raiz).ProviderPath
        $pai = (Resolve-Path -LiteralPath $baseTeste).ProviderPath.TrimEnd('\')
        if ([IO.Path]::GetDirectoryName($alvo).TrimEnd('\') -eq $pai -and
            [IO.Path]::GetFileName($alvo) -match '^CasaDaMulherTeste-[0-9a-f]{32}$') {
            Remove-Item -LiteralPath $alvo -Force -Recurse -ErrorAction SilentlyContinue
        }
    }
}
