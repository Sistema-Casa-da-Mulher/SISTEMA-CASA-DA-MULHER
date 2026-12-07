# Piloto institucional da Casa da Mulher

A referência de regressão é o commit `1dc21a2b2cf04bbac3dd17616aad6c797a207de3`, que reúne a Agenda da organização (`2de7cbe`) e os anexos da Recepção (`2c3a77a`). A suíte da referência passou com 108 testes em .NET 8 e os mesmos 108 passaram após a atualização inicial para .NET 10, antes das mudanças específicas do piloto.

## Matriz de aceite

| Área | Cenário e resultado esperado | Evidência de entrega |
| --- | --- | --- |
| Primeiro acesso | Banco vazio, perfis institucionais, uma única instalação inicial e código temporário que não pode ser reutilizado. Recuperação local auditada. | Suíte e instalação limpa |
| Equipe institucional | Convite por perfil, ativação, login, edição, desativação, transferência de responsabilidades e revogação de acesso. | Suíte e navegador |
| Segurança | Termo de sigilo, 2FA, passkeys, recuperação por e-mail, expiração de sessão e autorização por perfil. | Suíte e navegador com HTTPS |
| Recepção | Cadastrar, buscar, editar, direcionar e remover assistida. Anexar, visualizar, baixar e excluir apenas na ficha autorizada. | Suíte e navegador em dois PCs |
| Jurídico, Psicologia e Serviço Social | Abrir e acompanhar casos e prontuários, registrar atendimentos, compartilhar pelos fluxos autorizados e conferir sigilo e acesso emergencial. | Suíte e navegador por perfil |
| Documentos | Verificar tipos aceitos, limite, criptografia, visibilidade, integridade e restauração dos anexos nos dois setores. | Suíte e restauração em outro PC |
| Agenda | Agendar, validar conflito e sigilo, confirmar etapas da recepção e configurar dias da Casa. | Suíte e navegador em dois PCs |
| Cursos e Professor | Turmas, matrículas, aulas e chamada com visibilidade de acordo com o perfil. | Suíte e navegador |
| Relatórios e auditoria | Abrir relatórios e exportações dos perfis autorizados, conferir o registro das ações e a restrição de acesso. | Suíte e navegador |
| Operação | Instalar no Windows, acessar pelo atalho, reiniciar, usar sem internet e diagnosticar indisponibilidade de rede. Confirmar a entrada manual de CEP. | Instalação limpa e dois PCs |
| Dados e atualização | Salvar em paralelo, detectar edição concorrente, lidar com falta de espaço, atualizar e restaurar em outro PC com todas as chaves. | Banco em disco, atualização e restauração |

O piloto técnico usa somente dados fictícios. A entrada de dados reais depende da validação da rede e dos certificados da Casa, da aprovação da política de backup e da autorização institucional após o ensaio de restauração.

## Evidência disponível

- A suíte existente mantém os 108 cenários da base integrada, incluindo Agenda, Recepção, Serviço Social, relatórios, permissões e regras de sigilo.
- O teste do pacote publicado roda em Windows com banco persistente descartável, inicia e reinicia o serviço com uma conta restrita do Windows, entra em HTTPS, abre a tela no Chrome quando disponível, cria a primeira ADM, rejeita o código reutilizado, confirma 2FA e termo de sigilo, bloqueia uma edição desatualizada e revoga a sessão ao sair.
- Uma segunda instância abriu o banco restaurado, autenticou a ADM e recuperou a ficha e o anexo. O SHA-256 do arquivo recuperado conferiu com o original. O ensaio de recuperação administrativa também verificou a revogação da sessão anterior.
- A validação em máquinas distintas deve conferir o instalador gráfico em Windows limpo, o certificado nos clientes, o cenário sem internet, passkeys, atualização e retorno de versão, a recuperação em outro PC e os fluxos profissionais da tabela acima.

## Distribuição do 0.9.0

O pacote de distribuição executa em modo institucional. A publicação exclui os inicializadores da conta de teste e dos dados de demonstração, configurações de desenvolvimento, símbolos de depuração e metadados das ferramentas de desenvolvimento. O script de auditoria verifica o SHA-256, os arquivos esperados e padrões de credenciais e caminhos particulares nos textos e no binário principal. O SHA-256 permite conferir a integridade do ZIP. O pacote é distribuído sem assinatura digital.

O `piloto-checklist.md` acompanha o roteiro para os testes independentes. Use `piloto-relato.md` para registrar cada problema, dificuldade ou sugestão. Envie capturas somente com dados fictícios.
