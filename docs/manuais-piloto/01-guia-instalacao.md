# Guia de instalação

## 01. Baixe e extraia

1. **No GitHub**, abra a [pré-release do piloto](https://github.com/Sistema-Casa-da-Mulher/SISTEMA-CASA-DA-MULHER/releases/tag/v0.9.0-piloto), vá a **Assets** e baixe o ZIP com “Manuais” no nome. **No Drive**, abra a subpasta do piloto recebida do responsável e clique em **Fazer download** no ZIP.
2. Abra o Explorador de Arquivos, entre em **Downloads** e clique com o botão direito no ZIP. Escolha **Extrair Tudo** e confirme. A opção aparece no menu do arquivo ZIP conforme o [Suporte Microsoft](https://support.microsoft.com/pt-br/windows/experience/storage-filemanagement/zip-and-unzip-files).
3. Abra a pasta de destino da extração. Ela deve mostrar **Instalar Casa da Mulher.cmd**, a pasta **aplicacao** e os manuais. O Windows pode ocultar o final “.cmd”. Mantenha os arquivos juntos. Abra o instalador a partir dessa pasta.

> Recebeu um alerta sobre o arquivo? Confira o tópico 02 antes de continuar.

## 02. Entenda as duas mensagens do Windows

1. **Controle de Conta de Usuário** é a janela que pergunta se você permite mudanças no computador. Ela aparece porque o programa instala um serviço do Windows. Se você abriu o arquivo da fonte oficial em um PC autorizado, permita a instalação com uma conta que tenha permissão de administrador.
2. **SmartScreen, editor desconhecido ou bloqueio da empresa** indicam uma verificação diferente. O pacote de teste ainda não possui assinatura digital. Confira a origem do ZIP e peça orientação ao responsável ou à TI se o Windows impedir a execução. Mantenha as proteções do Windows ligadas.
3. O arquivo **.sha256** serve para conferir se os bytes do ZIP correspondem à versão publicada. Quem quiser conferir pode abrir o PowerShell, digitar `Get-FileHash -Algorithm SHA256 -LiteralPath ` e copiar o caminho completo do ZIP entre aspas em seguida. Compare toda a sequência ao valor do arquivo SHA-256. A comparação é opcional no teste individual.

## 03. Escolha o teste e a pasta de backup

1. Na pergunta **Você tem um backup para restaurar neste computador novo?**, clique em **Não** para começar com o banco vazio.
2. Na pergunta **Outros PCs vão acessar pela rede?**, clique em **Não** se vai testar sozinho. O programa fica disponível apenas nesse computador. Para testar em rede, leia o tópico 07 antes de clicar em **Sim**.
3. Em **Configurar o computador principal**, deixe a pasta de backup sugerida para o teste individual. Clique em **Continuar**. Backup é a cópia de segurança dos dados de teste. Depois de iniciar, o serviço do Windows mantém o sistema disponível mesmo com o navegador fechado.

@imagem instalador-backup.png | Janela do instalador para escolher a pasta de backup.

## 04. Crie a primeira administradora

1. A janela **Conta da administradora** vem com o código temporário já preenchido. Preencha **Nome completo** e **E-mail da administradora**. Use um nome fictício, como **Administradora Teste**, e um endereço reservado, como **adm@example.invalid**. Esse endereço funciona para o cadastro e não recebe e-mail.
2. Crie uma senha com pelo menos oito caracteres, incluindo maiúscula, minúscula, número e símbolo. Repita em **Confirme a senha** e clique em **Continuar**.
3. Guarde o identificador mostrado no aviso. A primeira conta usa **ADM-000001**. A senha é a que você escolheu. Fechou a janela ou o código expirou? Abra o atalho **Gerenciador Casa da Mulher** e escolha **Primeira conta ADM** para gerar outro.

@imagem instalador-adm.png | Formulário real de criação da ADM com código fictício na captura.

## 05. Entre e aceite o termo

1. Abra **Casa da Mulher** pela área de trabalho. Digite o **ID Institucional** e a **Senha** e clique em **Entrar no sistema**.
2. Quando o termo aparecer, role o texto até o fim, marque as confirmações e digite seu nome fictício exatamente como no cadastro.
3. Clique em **Li, entendi e aceito o termo** e depois em **Continuar para o sistema**. Se um item continuar bloqueado, confira a rolagem e as confirmações. A instalação segue para a área de segurança quando o autenticador estiver pendente.

@imagem login.png | Entrada real do piloto no navegador.

## 06. Configure o código de segurança no celular

1. Instale um aplicativo autenticador confiável pela loja oficial do celular, como [Google Authenticator](https://support.google.com/accounts/answer/1066447?hl=pt-BR). Ele gera um código que muda a cada poucos segundos.
2. Na tela **Segurança**, localize **Código de segurança** e clique em **Configurar aplicativo**. No celular, toque em **+** e escaneie o QR Code aberto no PC. Se não puder usar a câmera, escolha a opção de inserir a chave manualmente no aplicativo e use **Copiar código manual** no PC.
3. No celular, abra a conta Casa da Mulher e procure o código de seis dígitos. Digite o código atual no sistema e clique em **Ativar código de segurança**. Se trocar no meio da digitação, use o novo código.
4. Volte ao painel e confira as áreas disponíveis. Nos próximos acessos use ID, senha e, quando for solicitado, o código atual do mesmo autenticador. Guarde o celular e a senha. O QR Code e a chave manual dão acesso à geração de códigos.

@imagem seguranca.png | A tela de Segurança mostra o estado do código. Esta captura é de uma conta fictícia que já concluiu a ativação.

## 07. Teste entre dois PCs com apoio da TI

1. A TI deve preparar um endereço para o PC principal na rede, um certificado HTTPS reconhecido nos dois PCs e uma pasta de backup acessível ao serviço. DNS é o nome que aponta para o PC principal, e PFX é o arquivo de certificado que a TI fornece com sua senha.
2. No instalador do **PC principal**, responda **Sim** à pergunta sobre outros PCs e preencha a pasta de backup, o endereço HTTPS, o caminho do PFX e a senha fornecida pela TI.
3. No principal, abra **Gerenciador Casa da Mulher** e clique em **Copiar endereço**. No segundo PC, cole no navegador e salve como favorito. Ele usa o mesmo banco do principal e precisa estar na rede autorizada. Em caso de aviso de certificado, pare e chame a TI.
4. Abra sessões separadas nos dois PCs e use o exercício 07 do **Roteiro de Testes**. O modo individual usa o endereço `https://localhost:5443` apenas no próprio computador.

## 08. Comece a testar

1. Entregue o checklist com o que passou, falhou ou não pôde ser testado.
2. Para qualquer falha, informe no modelo de relato o número do procedimento e o que apareceu na tela. Use exclusivamente dados fictícios.
