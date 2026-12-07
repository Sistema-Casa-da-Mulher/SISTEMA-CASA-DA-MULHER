# Instalação do piloto técnico

Este pacote é para Windows x64 e deve ser usado apenas com fichas e documentos fictícios.

## Computador principal ou teste individual

1. Extraia o ZIP e abra **Instalar Casa da Mulher**. Aceite a elevação do Windows com uma conta autorizada.
2. Para testar sozinho, escolha **Não** quando o instalador perguntar se haverá outros PCs. O sistema fica em HTTPS no próprio computador. O instalador cria um certificado de teste para `localhost`.
3. Informe onde guardar o backup. No primeiro acesso, crie a conta ADM e defina a sua senha. O gerenciador local permite retomar a configuração caso você feche a janela.
4. Abra o atalho **Casa da Mulher**. Entre com `ADM-000001` e a senha escolhida, configure o autenticador e convide as contas de teste pelo painel.

## Teste entre computadores

Escolha **Sim** na instalação do PC principal. A TI deve fornecer um nome DNS interno que aponte para esse PC, um PFX para esse nome que seja confiável nos navegadores da rede e um destino de backup acessível ao serviço. A regra criada pelo instalador permite HTTPS apenas na sub-rede local nos perfis privado e de domínio. A TI pode ajustar a regra para redes internas distintas.

No PC principal, abra **Gerenciador Casa da Mulher** e use **Copiar endereço**. Nos demais PCs, abra esse endereço no navegador e salve como favorito ou atalho. Os convites da ADM podem ser copiados e abertos dentro da rede.

## Backup e atualização

No gerenciador, use **Guardar chave de backup** e guarde o arquivo em local protegido separado das cópias. A chave é necessária para recuperar os dados em outro PC.

Para recuperar em um PC novo, abra o mesmo instalador, escolha **Sim** na pergunta sobre restauração e informe o arquivo `.cmbackup`, a chave e a nova pasta de backups. Na rede da Casa, a TI deve apontar o nome DNS original para o novo PC. A recuperação preserva as contas e o endereço usado pelas passkeys.

Atualizações são instaladas apenas no PC principal. Compare o SHA-256 do ZIP com o valor entregue por um canal confiável e execute **Instalar Casa da Mulher** da nova versão. O instalador cria um backup antes da troca e verifica a resposta HTTPS antes de concluir.

Para autorização de dados reais, a Casa deve validar o procedimento de restauração em outro PC, a retenção e o endereço HTTPS institucional.
