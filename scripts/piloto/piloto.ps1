param([switch]$Instalar)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
[Windows.Forms.Application]::EnableVisualStyles()
$servico = 'CasaDaMulher'
$programas = Join-Path $env:ProgramFiles 'Casa da Mulher'
$dados = Join-Path $env:ProgramData 'CasaDaMulher'
$configArquivo = Join-Path $dados 'instalacao.json'
$estadoArquivo = Join-Path $dados 'versao.json'
$utf8 = New-Object Text.UTF8Encoding($false)
$nl = [Environment]::NewLine

$principal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    $argumentos = '-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File "{0}"' -f $PSCommandPath
    if ($Instalar) { $argumentos += ' -Instalar' }
    Start-Process powershell.exe -Verb RunAs -WindowStyle Hidden -ArgumentList $argumentos
    exit
}

function Avisar($texto, $erro = $false) {
    $icone = if ($erro) { 'Error' } else { 'Information' }
    [void][Windows.Forms.MessageBox]::Show($texto, 'Casa da Mulher', 'OK', $icone)
}

function Confirmar($texto) {
    return [Windows.Forms.MessageBox]::Show($texto, 'Casa da Mulher', 'YesNo', 'Question') -eq 'Yes'
}

function Formulario($titulo, $campos) {
    $janela = New-Object Windows.Forms.Form
    $janela.Text = $titulo
    $janela.StartPosition = 'CenterScreen'
    $janela.ClientSize = New-Object Drawing.Size(510, (65 + 56 * $campos.Count))
    $janela.FormBorderStyle = 'FixedDialog'
    $entradas = @{}
    $posicao = 13
    foreach ($campo in $campos) {
        $rotulo = New-Object Windows.Forms.Label
        $rotulo.Text = $campo.Rotulo
        $rotulo.AutoSize = $true
        $rotulo.Location = New-Object Drawing.Point(16, $posicao)
        $entrada = New-Object Windows.Forms.TextBox
        $entrada.Location = New-Object Drawing.Point(16, ($posicao + 21))
        $entrada.Width = 477
        $entrada.Text = [string]$campo.Valor
        $entrada.UseSystemPasswordChar = [bool]$campo.Senha
        $janela.Controls.AddRange(@($rotulo, $entrada))
        $entradas[$campo.Id] = $entrada
        $posicao += 56
    }
    $ok = New-Object Windows.Forms.Button
    $ok.Text = 'Continuar'
    $ok.Location = New-Object Drawing.Point(315, ($posicao + 10))
    $ok.Width = 85
    $ok.DialogResult = 'OK'
    $cancelar = New-Object Windows.Forms.Button
    $cancelar.Text = 'Cancelar'
    $cancelar.Location = New-Object Drawing.Point(408, ($posicao + 10))
    $cancelar.Width = 85
    $cancelar.DialogResult = 'Cancel'
    $janela.AcceptButton = $ok
    $janela.CancelButton = $cancelar
    $janela.Controls.AddRange(@($ok, $cancelar))
    try {
        if ($janela.ShowDialog() -ne 'OK') { return $null }
        $resultado = @{}
        foreach ($id in $entradas.Keys) { $resultado[$id] = $entradas[$id].Text }
        return $resultado
    } finally { $janela.Dispose() }
}

function NovaChave {
    $bytes = New-Object byte[] 32
    $gerador = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $gerador.GetBytes($bytes); return [Convert]::ToBase64String($bytes) }
    finally { $gerador.Dispose() }
}

function GravarJson($caminho, $valor) {
    $temp = "$caminho.$([Guid]::NewGuid().ToString('N')).tmp"
    [IO.File]::WriteAllText($temp, ($valor | ConvertTo-Json -Depth 12), $utf8)
    if ([IO.File]::Exists($caminho)) { [IO.File]::Replace($temp, $caminho, $null) }
    else { [IO.File]::Move($temp, $caminho) }
}

function ComandoWindows($executavel, $argumentos) {
    $saida = & $executavel @argumentos 2>&1
    if ($LASTEXITCODE -ne 0) { throw ($saida -join $nl) }
}

function ComandoApi($pasta, $comando, $entrada = $null) {
    $info = New-Object Diagnostics.ProcessStartInfo
    $info.FileName = Join-Path $pasta 'CasaMulher.Api.exe'
    $info.WorkingDirectory = $pasta
    $info.Arguments = $comando
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.RedirectStandardInput = $true
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $info.StandardOutputEncoding = $utf8
    $info.StandardErrorEncoding = $utf8
    $info.EnvironmentVariables['DOTNET_ENVIRONMENT'] = 'Institutional'
    $info.EnvironmentVariables['ASPNETCORE_ENVIRONMENT'] = 'Institutional'
    $info.EnvironmentVariables['Logging__LogLevel__Default'] = 'Warning'
    $processo = [Diagnostics.Process]::Start($info)
    try {
        $saida = $processo.StandardOutput.ReadToEndAsync()
        $erros = $processo.StandardError.ReadToEndAsync()
        if ($null -ne $entrada) { $processo.StandardInput.Write(($entrada | ConvertTo-Json -Compress)) }
        $processo.StandardInput.Close()
        $processo.WaitForExit()
        if ($processo.ExitCode -ne 0) { throw $erros.Result.Trim() }
        return $saida.Result.Trim()
    } finally { $processo.Dispose() }
}

function VerificarSistema($endereco) {
    for ($i = 0; $i -lt 20; $i++) {
        try {
            $resposta = Invoke-WebRequest "$($endereco.TrimEnd('/'))/estado-instalacao" -UseBasicParsing -TimeoutSec 2
            if ($resposta.StatusCode -eq 204) { return }
        } catch { Start-Sleep -Seconds 1 }
    }
    throw 'O sistema não respondeu por HTTPS. Confira o DNS, o certificado e o Visualizador de Eventos do Windows.'
}

function ConfigurarServico($pasta) {
    $binario = '"' + (Join-Path $pasta 'CasaMulher.Api.exe') + '" --environment Institutional'
    $existente = Get-CimInstance Win32_Service -Filter "Name='$servico'"
    if ($existente) {
        $alterado = Invoke-CimMethod -InputObject $existente -MethodName Change -Arguments @{PathName=$binario;StartMode='Automatic'}
    } else {
        $alterado = Invoke-CimMethod -ClassName Win32_Service -MethodName Create -Arguments @{
            Name=$servico;DisplayName='Casa da Mulher';PathName=$binario;StartName="NT SERVICE\$servico";
            StartMode='Automatic';ServiceType=[byte]16;ErrorControl=[byte]1
        }
    }
    if ($alterado.ReturnValue -ne 0) { throw "Não foi possível configurar o serviço do Windows (código $($alterado.ReturnValue))." }
    ComandoWindows sc.exe @('failure', $servico, 'reset=', '86400', 'actions=', 'restart/5000/restart/15000/restart/60000')
}

function GuardarAtalho($endereco) {
    $desktop = [Environment]::GetFolderPath('CommonDesktopDirectory')
    [IO.File]::WriteAllText((Join-Path $desktop 'Casa da Mulher.url'), "[InternetShortcut]${nl}URL=$endereco${nl}", $utf8)
    $shell = New-Object -ComObject WScript.Shell
    $link = $shell.CreateShortcut((Join-Path $desktop 'Gerenciador Casa da Mulher.lnk'))
    $link.TargetPath = (Get-Command powershell.exe).Source
    $link.Arguments = '-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File "{0}"' -f (Join-Path $programas 'piloto.ps1')
    $link.Save()
}

function LiberarRede($endereco) {
    if (-not $endereco.IsLoopback -and -not (Get-NetFirewallRule -Name 'CasaDaMulher-HTTPS' -ErrorAction SilentlyContinue)) {
        New-NetFirewallRule -Name 'CasaDaMulher-HTTPS' -DisplayName 'Casa da Mulher (rede interna)' -Direction Inbound -Action Allow -Protocol TCP -LocalPort $endereco.Port -Profile Domain,Private -RemoteAddress LocalSubnet | Out-Null
    }
}

function RestaurarInstalacao($pasta) {
    $form = Formulario 'Restaurar uma instalação em um PC novo' @(
        @{Id='arquivo';Rotulo='Caminho do backup .cmbackup'},
        @{Id='chave';Rotulo='Chave de recuperação';Senha=$true},
        @{Id='backup';Rotulo='Pasta onde guardar os próximos backups'})
    if ($null -eq $form) { throw 'Restauração cancelada.' }
    if (-not [IO.Path]::IsPathRooted($form.backup)) { throw 'Informe o caminho completo para guardar os próximos backups.' }
    $restaurado = Join-Path $dados ('.recuperacao-' + [Guid]::NewGuid().ToString('N'))
    [void](ComandoApi $pasta '--institucional-restaurar' @{arquivo=$form.arquivo;destino=$restaurado;chave=$form.chave})
    $config = Get-Content -LiteralPath (Join-Path $restaurado 'instalacao.json') -Raw | ConvertFrom-Json
    $endereco = [uri]$config.Institutional.PublicUrl
    $pfx = Join-Path $restaurado 'servidor.pfx'
    if (-not (Test-Path -LiteralPath $pfx)) { throw 'Esse backup não contém o certificado do servidor.' }
    $config.Kestrel.Endpoints.Https.Certificate.Path = Join-Path $dados 'servidor.pfx'
    $config.Institutional.BackupDirectory = $form.backup
    New-Item -ItemType Directory -Path $form.backup -Force | Out-Null
    ComandoWindows icacls.exe @($form.backup, '/grant:r', "NT SERVICE\${servico}:(OI)(CI)M")
    LiberarRede $endereco
    if ($endereco.IsLoopback -and (Test-Path -LiteralPath (Join-Path $restaurado 'localhost.cer'))) {
        [void](Import-Certificate -FilePath (Join-Path $restaurado 'localhost.cer') -CertStoreLocation 'Cert:\LocalMachine\Root')
        Copy-Item -LiteralPath (Join-Path $restaurado 'localhost.cer') -Destination $dados
    }
    foreach ($nome in @('casa-da-mulher.db','servidor.pfx','chaves')) {
        Move-Item -LiteralPath (Join-Path $restaurado $nome) -Destination $dados
    }
    GravarJson $configArquivo $config
    return $config
}

function PrepararConfiguracao($pasta) {
    if (Test-Path -LiteralPath $configArquivo) {
        $existente = Get-Content -LiteralPath $configArquivo -Raw | ConvertFrom-Json
        LiberarRede ([uri]$existente.Institutional.PublicUrl)
        return $existente
    }
    if (Test-Path -LiteralPath (Join-Path $dados 'casa-da-mulher.db')) { throw 'Há dados existentes sem a configuração. Use um backup que inclua as chaves da instalação.' }
    if (Confirmar 'Você tem um backup para restaurar neste computador novo? Escolha Não para criar uma instalação vazia.') {
        return RestaurarInstalacao $pasta
    }
    $rede = Confirmar 'Outros PCs vão acessar pela rede? Escolha Não para o teste individual neste computador.'
    $campos = @(@{Id='backup';Rotulo='Pasta exclusiva para o backup desta instalação';Valor=(Join-Path $dados 'backups')})
    if ($rede) {
        $campos += @(@{Id='url';Rotulo='Endereço HTTPS informado pela TI'}, @{Id='cert';Rotulo='Caminho do certificado PFX'}, @{Id='senha';Rotulo='Senha do PFX';Senha=$true})
    }
    $opcoes = Formulario 'Configurar o computador principal' $campos
    if ($null -eq $opcoes) { throw 'Instalação cancelada.' }
    if (-not [IO.Path]::IsPathRooted($opcoes.backup)) { throw 'Informe o caminho completo da pasta de backup.' }
    $pfx = Join-Path $dados 'servidor.pfx'
    if ($rede) {
        $endereco = [uri]$opcoes.url
        if (-not $endereco.IsAbsoluteUri -or $endereco.Scheme -ne 'https' -or $endereco.HostNameType -ne 'Dns' -or $endereco.PathAndQuery -ne '/' -or $endereco.Fragment -or $endereco.UserInfo) {
            throw 'Use o endereço HTTPS completo fornecido pela TI.'
        }
        if ($opcoes.backup.StartsWith($dados + '\', [StringComparison]::OrdinalIgnoreCase)) {
            throw 'Para a instalação em rede, aponte o backup para fora da pasta principal.'
        }
        Copy-Item -LiteralPath $opcoes.cert -Destination $pfx
        $senha = $opcoes.senha
        $escuta = "https://0.0.0.0:$($endereco.Port)"
    } else {
        $endereco = [uri]'https://localhost:5443'
        $escuta = $endereco.AbsoluteUri
        $senha = NovaChave
        $cert = New-SelfSignedCertificate -DnsName 'localhost' -CertStoreLocation 'Cert:\LocalMachine\My' -Type SSLServerAuthentication -FriendlyName 'Casa da Mulher - piloto local'
        [void](Export-PfxCertificate -Cert $cert -FilePath $pfx -Password (ConvertTo-SecureString $senha -AsPlainText -Force))
        $publico = Join-Path $dados 'localhost.cer'
        [void](Export-Certificate -Cert $cert -FilePath $publico)
        [void](Import-Certificate -FilePath $publico -CertStoreLocation 'Cert:\LocalMachine\Root')
    }
    New-Item -ItemType Directory -Path $opcoes.backup -Force | Out-Null
    ComandoWindows icacls.exe @($opcoes.backup, '/grant:r', "NT SERVICE\${servico}:(OI)(CI)M")
    LiberarRede $endereco
    $config = @{
        Institutional=@{PublicUrl=$endereco.AbsoluteUri;JwtKey=(NovaChave);InviteKey=(NovaChave);AttachmentKey=(NovaChave);BackupKey=(NovaChave);BackupDirectory=$opcoes.backup}
        Kestrel=@{Endpoints=@{Https=@{Url=$escuta;Certificate=@{Path=$pfx;Password=$senha}}}}
        Logging=@{LogLevel=@{Default='Warning'}}
    }
    GravarJson $configArquivo $config
    return ($config | ConvertTo-Json -Depth 12 | ConvertFrom-Json)
}

function ConfigurarAdm($pasta, $recuperar = $false) {
    $gerar = if ($recuperar) { '--institucional-gerar-recuperacao' } else { '--institucional-gerar-codigo' }
    $acao = if ($recuperar) { '--institucional-recuperar-adm' } else { '--institucional-criar-adm' }
    $resultado = ComandoApi $pasta $gerar | ConvertFrom-Json
    $campos = @(@{Id='codigo';Rotulo='Código temporário desta instalação';Valor=$resultado.codigo})
    if (-not $recuperar) { $campos += @(@{Id='nome';Rotulo='Nome completo'}, @{Id='email';Rotulo='E-mail da administradora'}) }
    $campos += @(@{Id='senha';Rotulo='Senha com maiúscula, minúscula, número e símbolo';Senha=$true}, @{Id='confirmacao';Rotulo='Confirme a senha';Senha=$true})
    $entrada = Formulario 'Conta da administradora' $campos
    if ($null -eq $entrada) { return }
    if ($entrada.senha -cne $entrada.confirmacao) { throw 'As senhas precisam ser iguais.' }
    $entrada.Remove('confirmacao')
    $adm = ComandoApi $pasta $acao $entrada | ConvertFrom-Json
    Avisar "Entre com $($adm.identificadorFuncionario) e a senha escolhida."
}

function InstalarVersao {
    if (-not [Environment]::Is64BitOperatingSystem) { throw 'Este pacote requer Windows x64.' }
    $versao = (Get-Content -LiteralPath (Join-Path $PSScriptRoot 'versao.txt') -Raw).Trim()
    if ($versao -notmatch '^\d+\.\d+\.\d+$') { throw 'Versão do pacote inválida.' }
    $anterior = if (Test-Path -LiteralPath $estadoArquivo) { Get-Content -LiteralPath $estadoArquivo -Raw | ConvertFrom-Json }
    if ($anterior -and [version]$versao -lt [version]$anterior.Versao) { throw 'O pacote é anterior à versão instalada.' }
    if ($anterior -and -not (Confirmar "Instalar a versão $versao? Será feito um backup antes da atualização.")) { return }
    New-Item -ItemType Directory -Path $programas, $dados -Force | Out-Null
    if ((Get-Item -LiteralPath $dados).Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Use uma pasta de dados no disco local.' }
    $pasta = Join-Path $programas ("versao-$versao-" + [Guid]::NewGuid().ToString('N').Substring(0,8))
    New-Item -ItemType Directory -Path $pasta | Out-Null
    Copy-Item -Path (Join-Path $PSScriptRoot 'aplicacao\*') -Destination $pasta -Recurse
    $backup = $null
    $restaurando = $false
    if ($anterior) {
        $config = Get-Content -LiteralPath $configArquivo -Raw | ConvertFrom-Json
        if (Get-Service $servico -ErrorAction SilentlyContinue) { Stop-Service -Name $servico }
        try { $backup = ComandoApi $anterior.Pasta '--institucional-backup-atualizacao' }
        catch {
            if (Get-Service $servico -ErrorAction SilentlyContinue) { Start-Service -Name $servico }
            throw
        }
    }
    try {
        ConfigurarServico $pasta
        ComandoWindows icacls.exe @($dados, '/inheritance:r', '/grant:r', '*S-1-5-18:(OI)(CI)F', '*S-1-5-32-544:(OI)(CI)F', "NT SERVICE\${servico}:(OI)(CI)M")
        $novaConfiguracao = -not (Test-Path -LiteralPath $configArquivo)
        $config = PrepararConfiguracao $pasta
        $restaurando = $novaConfiguracao -and (Test-Path -LiteralPath (Join-Path $dados 'casa-da-mulher.db'))
        Start-Service -Name $servico
        VerificarSistema $config.Institutional.PublicUrl
        Copy-Item -LiteralPath $PSCommandPath -Destination (Join-Path $programas 'piloto.ps1') -Force
        GuardarAtalho $config.Institutional.PublicUrl
        GravarJson $estadoArquivo @{Versao=$versao;Pasta=$pasta}
    } catch {
        $falha = $_
        if ($anterior -and $backup) {
            Stop-Service -Name $servico -ErrorAction SilentlyContinue
            $restaurado = Join-Path $dados ('.retorno-' + [Guid]::NewGuid().ToString('N'))
            [void](ComandoApi $anterior.Pasta '--institucional-restaurar' @{arquivo=$backup;destino=$restaurado;chave=$config.Institutional.BackupKey})
            $quarentena = New-Item -ItemType Directory -Path (Join-Path $dados ('.versao-falhou-' + [Guid]::NewGuid().ToString('N')))
            foreach ($nome in @('casa-da-mulher.db','casa-da-mulher.db-wal','casa-da-mulher.db-shm')) {
                $item = Join-Path $dados $nome
                if (Test-Path -LiteralPath $item) { Move-Item -LiteralPath $item -Destination $quarentena.FullName }
            }
            Move-Item -LiteralPath (Join-Path $restaurado 'casa-da-mulher.db') -Destination $dados
            ConfigurarServico $anterior.Pasta
            Start-Service -Name $servico
            VerificarSistema $config.Institutional.PublicUrl
        }
        throw $falha
    }
    if (-not $anterior -and -not $restaurando) { ConfigurarAdm $pasta }
    Avisar "Casa da Mulher $versao disponível em $($config.Institutional.PublicUrl)"
}

function AbrirGerenciador {
    $estado = Get-Content -LiteralPath $estadoArquivo -Raw | ConvertFrom-Json
    $config = Get-Content -LiteralPath $configArquivo -Raw | ConvertFrom-Json
    $endereco = $config.Institutional.PublicUrl
    $ativo = (Get-Service $servico).Status
    $livre = [Math]::Round((Get-Item -LiteralPath $dados).PSDrive.Free / 1GB, 1)
    $ultimo = Join-Path $dados 'ultimo-backup.txt'
    $backup = if (Test-Path -LiteralPath $ultimo) { ([DateTimeOffset]::Parse((Get-Content -LiteralPath $ultimo -Raw))).ToLocalTime().ToString('g') } else { 'aguardando a primeira cópia' }
    $janela = New-Object Windows.Forms.Form
    $janela.Text = 'Gerenciador Casa da Mulher'
    $janela.StartPosition = 'CenterScreen'
    $janela.ClientSize = New-Object Drawing.Size(525, 263)
    $resumo = New-Object Windows.Forms.Label
    $resumo.Location = New-Object Drawing.Point(16, 14)
    $resumo.Size = New-Object Drawing.Size(490, 103)
    $resumo.Text = "Versão $($estado.Versao)  |  Serviço $ativo${nl}$endereco${nl}Disco livre $livre GB${nl}Último backup automático $backup"
    $janela.Controls.Add($resumo)
    $acoes = @(
        @{rotulo='Abrir sistema'; executar={Start-Process $endereco}},
        @{rotulo='Copiar endereço'; executar={[Windows.Forms.Clipboard]::SetText($endereco)}},
        @{rotulo='Testar conexão'; executar={VerificarSistema $endereco; Avisar 'O sistema respondeu por HTTPS.'}},
        @{rotulo='Fazer backup'; executar={Avisar (ComandoApi $estado.Pasta '--institucional-backup')}},
        @{rotulo='Primeira conta ADM'; executar={ConfigurarAdm $estado.Pasta}},
        @{rotulo='Recuperar ADM'; executar={if (Confirmar 'Redefinir a senha, encerrar sessões e reconfigurar a segurança da conta?') { ConfigurarAdm $estado.Pasta $true }}},
        @{rotulo='Transferir administração'; executar={
            if (Confirmar 'Transferir a administração da instalação para outra ADM ativa com autenticador configurado?') {
                $codigo = ComandoApi $estado.Pasta '--institucional-gerar-recuperacao' | ConvertFrom-Json
                $entrada = Formulario 'Transferir administração' @(
                    @{Id='codigo';Rotulo='Código temporário';Valor=$codigo.codigo},
                    @{Id='email';Rotulo='E-mail da nova administradora responsável'})
                if ($null -ne $entrada) {
                    $sucessora = ComandoApi $estado.Pasta '--institucional-transferir-adm' $entrada | ConvertFrom-Json
                    Avisar "Administração transferida para $($sucessora.identificadorFuncionario)."
                }
            }
        }},
        @{rotulo='Guardar chave de backup'; executar={
            $selecionar = New-Object Windows.Forms.SaveFileDialog
            $selecionar.FileName = 'chave-recuperacao-casa-da-mulher.txt'
            if ($selecionar.ShowDialog() -eq 'OK') {
                [IO.File]::WriteAllText($selecionar.FileName, $config.Institutional.BackupKey, $utf8)
                Avisar 'Guarde a chave em local protegido, separado dos backups.'
            }
        }},
        @{rotulo='Remover serviço'; executar={
            if (Confirmar 'Remover o serviço deste computador? O banco e os backups continuarão guardados.') {
                Stop-Service -Name $servico
                ComandoWindows sc.exe @('delete', $servico)
                Get-NetFirewallRule -Name 'CasaDaMulher-HTTPS' -ErrorAction SilentlyContinue | Remove-NetFirewallRule
                Avisar 'Serviço removido. Para voltar a usar os dados existentes, execute o instalador.'
                $janela.Close()
            }
        }})
    for ($i = 0; $i -lt $acoes.Count; $i++) {
        $botao = New-Object Windows.Forms.Button
        $botao.Text = $acoes[$i].rotulo
        $botao.Tag = $acoes[$i].executar
        $botao.Size = New-Object Drawing.Size(157, 35)
        $botao.Location = New-Object Drawing.Point((16 + 166 * ($i % 3)), (111 + 42 * [Math]::Floor($i / 3)))
        $botao.Add_Click({ param($origem, $evento)
            try { & $origem.Tag } catch { Avisar $_.Exception.Message $true }
        })
        $janela.Controls.Add($botao)
    }
    [void]$janela.ShowDialog()
}

try {
    if ($Instalar) { InstalarVersao }
    else { AbrirGerenciador }
} catch {
    Avisar $_.Exception.Message $true
    exit 1
}
