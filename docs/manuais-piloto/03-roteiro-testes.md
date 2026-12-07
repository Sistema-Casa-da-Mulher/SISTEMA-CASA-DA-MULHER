# Roteiro de testes

Marque cada exercício como **passou**, **falhou** ou **não testado**. Use o formulário **05 - Relatar Problema** para qualquer falha ou dúvida relevante. Faça os quatro primeiros exercícios mesmo se estiver testando sozinho.

## Essencial | 01. Instalação individual

1. Extraia o ZIP em uma pasta própria. Siga os tópicos 01 a 04 do Guia de Instalação. Escolha **Não** para restaurar backup e **Não** para acesso de outros PCs.
2. Crie **Administradora Teste** com **adm@example.invalid** e uma senha de sua escolha. Anote se algum passo exigiu ajuda.
3. **Resultado esperado**. O atalho abre o sistema. A conta **ADM-000001** foi criada e o banco começa sem assistidas.

## Essencial | 02. Entrada e código de segurança

1. Entre com a ADM, aceite o termo e configure o autenticador conforme os tópicos 05 e 06 do Guia.
2. Saia e entre outra vez com o ID, a senha e o código atual de seis dígitos.
3. **Resultado esperado**. O sistema mostra as áreas da ADM. Um código inválido gera uma mensagem e permite tentar outro código válido.

## Essencial | 03. Convite e perfil da Recepção

1. Em **Gerenciar convites**, crie **Recepção Teste** com **recepcao@example.invalid** e perfil **Recepção**. Use **Copiar link** para ativar em outro perfil do navegador.
2. Entre com a nova conta e aceite o termo se aparecer. Compare o painel com o da ADM.
3. **Resultado esperado**. A Recepção abre seus acolhimentos. A administração de convites e a auditoria da coordenação exigem permissão.

## Essencial | 04. Fichas, anexos e exclusão

1. Cadastre **Lia Oliveira Teste**, CPF de teste **529.982.247-25**, data **15/04/1992**, e **Nina Ribeiro Teste**, CPF de teste **111.444.777-35**, data **21/10/1988**. Selecione o direcionamento Serviço Social em Lia e outro encaminhamento disponível em Nina.
2. Na ficha de Lia, anexe o PDF e a imagem PNG de **Documentos fictícios**. Confira tipo, nome, visualização e download. Na de Nina, anexe o JPG e confira que aparecem apenas os arquivos dela.
3. Exclua o PNG de Lia com o motivo **Exclusão solicitada no exercício**. Reabra a ficha.
4. **Resultado esperado**. Lia mantém o PDF. Nina mantém o JPG. O PNG deixa de aparecer na ficha de Lia.

## Opcional | 05. Encaminhamento entre setores

1. Crie e use uma conta Serviço Social. Abra a fila, encontre Lia, abra o prontuário e registre **Acolhimento fictício do roteiro**. Confira o histórico.
2. Se tiver perfis disponíveis, repita com outra ficha na Psicologia ou no Jurídico e confira as permissões com a conta da Recepção.
3. **Resultado esperado**. Cada setor encontra as fichas encaminhadas que tem permissão para acessar. O relato do prontuário respeita o sigilo do atendimento.

## Opcional | 06. Agenda, cursos e relatórios

1. Marque um horário fictício na Agenda e tente criar outro item concorrente. Leia a mensagem de conflito e use outro horário se houver bloqueio.
2. Crie **Oficina Fictícia**, matricule Lia, convide uma professora vinculada ao curso e teste **Chamada**. Use **Salvar chamada** e confira o registro.
3. Na ADM, use **Relatórios** com um intervalo que inclua hoje. Imprima ou salve PDF e depois confira **Histórico de ações**.
4. **Resultado esperado**. O horário, o vínculo ao curso, a chamada e os registros de auditoria aparecem conforme o perfil.

## Avançado | 07. Dois PCs e edição simultânea

1. Com a TI, prepare o cenário em rede do Guia, tópico 07. Abra a instalação em dois PCs físicos e veja a mesma ficha com duas contas autorizadas.
2. Abra Lia nos dois PCs. Salve em um deles uma alteração fictícia. Sem reabrir a ficha no outro, tente salvar outra alteração.
3. **Resultado esperado**. A segunda tela recebe um aviso. Reabra a ficha e confirme que a primeira alteração permanece. Se a rede ou o certificado não estiverem aprovados, marque o cenário como não testado.

## Avançado | 08. Serviço, backup e recuperação

1. Faça um backup pelo gerenciador, exporte a chave e guarde a cópia e a chave em locais separados.
2. Reinicie o PC de teste e confirme que os cadastros voltaram. Se houver um segundo PC reservado para restauração, instale usando a opção de restaurar e confira conta, ficha e anexo.
3. **Resultado esperado**. O serviço responde após a reinicialização. A instalação restaurada mostra os dados da cópia e consegue abrir o anexo. Registre o horário da cópia e o que foi possível conferir.
