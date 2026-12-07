(function () {
    "use strict";

    const tipos = {
        rg: "RG",
        cpf: "CPF",
        certidao: "Certidão",
        comprovante_residencia: "Comprovante de residência",
        comprovante_renda: "Comprovante de renda",
        nis_cadunico: "NIS / CadÚnico",
        boletim_ocorrencia: "Boletim de ocorrência",
        medida_protetiva: "Medida protetiva",
        laudo_relatorio: "Laudo / relatório",
        outro: "Outro"
    };
    const dialog = document.getElementById("anexosRecepcao");
    const form = document.getElementById("anexosRecepcaoForm");
    const lista = document.getElementById("listaAnexosRecepcao");
    const mensagem = document.getElementById("anexosRecepcaoMensagem");
    const previa = document.getElementById("previaAnexoRecepcao");
    const conteudoPrevia = document.getElementById("conteudoPreviaAnexoRecepcao");
    const submit = form.querySelector("button[type=submit]");
    const dataHora = new Intl.DateTimeFormat("pt-BR", { dateStyle: "short", timeStyle: "short" });
    let fichaAtual = null;
    let urlPrevia = null;

    for (const [valor, rotulo] of Object.entries(tipos)) {
        form.elements.tipo.add(new Option(rotulo, valor));
    }

    function ativa(ficha) {
        return dialog.open && ficha === fichaAtual;
    }

    function mostrarMensagem(texto, erro = false) {
        mensagem.className = texto ? (erro ? "soft-alert" : "soft-alert soft-alert--info") : "";
        mensagem.textContent = texto;
    }

    async function requisitar(url, opcoes) {
        const resposta = await CasaMulherAuth.apiFetch(url, opcoes);
        if (!resposta.ok) {
            const detalhe = await CasaMulherAssistidaForm.lerMensagemErro(resposta, "Não foi possível acessar os anexos.");
            throw new Error(detalhe);
        }
        return resposta;
    }

    async function carregar(ficha, aviso = "") {
        const resposta = await requisitar(ficha.url);
        const { anexos, disponivel } = await resposta.json();
        if (!ativa(ficha)) return;

        ficha.anexos = anexos;
        const esc = CasaMulherAssistidaForm.escapeHtml;
        lista.innerHTML = anexos.length ? anexos.map(anexo => `
            <article class="entity-card">
                <div class="entity-title">${esc(anexo.nomeArquivo)}</div>
                <div class="entity-info">${esc(tipos[anexo.tipo] || anexo.tipo)} · ${Math.ceil(anexo.tamanhoBytes / 1024)} KB · ${esc(dataHora.format(new Date(anexo.criadoEm)))}</div>
                ${anexo.descricao ? `<div class="entity-info">${esc(anexo.descricao)}</div>` : ""}
                <div class="entity-actions">
                    <button type="button" class="soft-btn soft-btn-warning" data-anexo="${anexo.id}" data-anexo-acao="ver" ${disponivel ? "" : "disabled"}>Ver</button>
                    <button type="button" class="soft-btn soft-btn-warning" data-anexo="${anexo.id}" data-anexo-acao="baixar" ${disponivel ? "" : "disabled"}>Baixar</button>
                    <button type="button" class="soft-btn soft-btn-danger" data-anexo="${anexo.id}" data-anexo-acao="excluir">Excluir</button>
                </div>
            </article>`).join("") : '<p class="soft-empty-state">Nenhum arquivo anexado a esta ficha.</p>';
        form.hidden = !disponivel;
        mostrarMensagem(disponivel ? aviso : "Envio e visualização de anexos indisponíveis neste servidor.");
    }

    async function abrir(assistida) {
        const ficha = { url: `/api/assistidas/${assistida.id}/anexos-recepcao`, anexos: [], ocupada: false };
        fichaAtual = ficha;
        fecharPrevia();
        form.reset();
        form.hidden = true;
        submit.disabled = false;
        lista.replaceChildren();
        document.getElementById("anexosRecepcaoAssistida").textContent = assistida.nome;
        mostrarMensagem("Carregando anexos...");
        dialog.showModal();
        try {
            await carregar(ficha);
        } catch (erro) {
            if (ativa(ficha)) mostrarMensagem(erro.message, true);
        }
    }

    async function enviar(evento) {
        evento.preventDefault();
        const ficha = fichaAtual;
        if (ficha.ocupada) return;
        if (form.elements.arquivo.files[0].size > 5 * 1024 * 1024) {
            mostrarMensagem("O arquivo passa de 5 MB.", true);
            return;
        }

        const dados = new FormData(form);
        ficha.ocupada = true;
        submit.disabled = true;
        mostrarMensagem("Enviando arquivo...");
        try {
            const resposta = await requisitar(ficha.url, { method: "POST", body: dados });
            if (!ativa(ficha)) return;
            form.reset();
            const { avisoSnapshot } = await resposta.json();
            await atualizarLista(ficha, "Arquivo anexado à ficha.", avisoSnapshot);
        } catch (erro) {
            if (ativa(ficha)) mostrarMensagem(erro.message, true);
        } finally {
            ficha.ocupada = false;
            if (ativa(ficha)) submit.disabled = false;
        }
    }

    async function atualizarLista(ficha, confirmacao, aviso) {
        try {
            await carregar(ficha, aviso ? `${confirmacao} ${aviso}` : confirmacao);
        } catch {
            if (ativa(ficha)) mostrarMensagem(`${confirmacao} Reabra os anexos para atualizar a lista.`, true);
        }
    }

    function fecharPrevia() {
        previa.hidden = true;
        conteudoPrevia.replaceChildren();
        if (urlPrevia) URL.revokeObjectURL(urlPrevia);
        urlPrevia = null;
    }

    async function abrirArquivo(ficha, anexo, inline) {
        const resposta = await requisitar(`${ficha.url}/${anexo.id}/arquivo${inline ? "?inline=true" : ""}`);
        const arquivo = await resposta.blob();
        if (!ativa(ficha)) return;
        const url = URL.createObjectURL(arquivo);
        if (!inline) {
            const link = document.createElement("a");
            link.href = url;
            link.download = anexo.nomeArquivo;
            link.click();
            setTimeout(() => URL.revokeObjectURL(url), 1000);
            return;
        }

        fecharPrevia();
        urlPrevia = url;
        const elemento = document.createElement(anexo.contentType === "application/pdf" ? "iframe" : "img");
        elemento.title = anexo.nomeArquivo;
        if (elemento instanceof HTMLImageElement) elemento.alt = anexo.nomeArquivo;
        elemento.src = urlPrevia;
        conteudoPrevia.append(elemento);
        previa.hidden = false;
        previa.scrollIntoView({ block: "nearest" });
    }

    async function agirNoAnexo(evento) {
        const botao = evento.target.closest("[data-anexo-acao]");
        const ficha = fichaAtual;
        if (!botao || ficha.ocupada) return;
        const anexo = ficha.anexos.find(item => item.id === Number(botao.dataset.anexo));
        if (!anexo) return;

        ficha.ocupada = true;
        try {
            if (botao.dataset.anexoAcao === "excluir") {
                const motivo = window.prompt(`Por que deseja excluir "${anexo.nomeArquivo}"?`)?.trim();
                if (motivo === undefined) return;
                if (motivo.length < 5 || motivo.length > 500) {
                    mostrarMensagem("Informe um motivo entre 5 e 500 caracteres.", true);
                    return;
                }
                const resposta = await requisitar(`${ficha.url}/${anexo.id}/excluir`, { method: "POST", body: { motivo } });
                if (!ativa(ficha)) return;
                fecharPrevia();
                const { avisoSnapshot } = await resposta.json();
                await atualizarLista(ficha, "Arquivo excluído.", avisoSnapshot);
            } else {
                mostrarMensagem("");
                await abrirArquivo(ficha, anexo, botao.dataset.anexoAcao === "ver");
            }
        } catch (erro) {
            if (ativa(ficha)) mostrarMensagem(erro.message, true);
        } finally {
            ficha.ocupada = false;
        }
    }

    document.getElementById("fecharAnexosRecepcao").addEventListener("click", () => dialog.close());
    document.getElementById("fecharPreviaAnexoRecepcao").addEventListener("click", fecharPrevia);
    dialog.addEventListener("close", () => {
        if (dialog.open) return;
        fecharPrevia();
        form.reset();
        lista.replaceChildren();
        fichaAtual = null;
    });
    form.addEventListener("submit", enviar);
    lista.addEventListener("click", agirNoAnexo);

    window.CasaMulherAnexosRecepcao = { abrir };
})();
