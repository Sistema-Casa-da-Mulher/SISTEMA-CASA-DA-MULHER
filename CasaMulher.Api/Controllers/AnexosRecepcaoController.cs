using System.Globalization;
using System.Security.Cryptography;
using CasaMulher.Api.Data;
using CasaMulher.Api.DTOs;
using CasaMulher.Api.Models;
using CasaMulher.Api.Security;
using CasaMulher.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;

namespace CasaMulher.Api.Controllers;

[ApiController]
[Route("api/assistidas/{assistidaId:int}/anexos-recepcao")]
[Authorize(Policy = PoliticasAcesso.AcessoRecepcao)]
public class AnexosRecepcaoController(
    AppDbContext dbContext,
    AssistidasService assistidas,
    AnexosSociaisArquivos arquivos,
    IAuditoriaService auditoria,
    SecuritySnapshotPersistenceService snapshot) : ControllerBase
{
    private const long LimiteRequisicao = AnexosSociaisArquivos.TamanhoMaximoBytes + 512 * 1024;

    [HttpGet]
    public async Task<IActionResult> Listar(int assistidaId, CancellationToken cancellationToken)
    {
        var usuario = await assistidas.ObterUsuarioAsync(User, cancellationToken);
        var erro = await VerificarFichaAsync(assistidaId, usuario, cancellationToken);
        if (erro is not null) return erro;

        var anexos = await AnexosDaFicha(assistidaId).AsNoTracking()
            .OrderByDescending(a => a.CriadoEm).ThenByDescending(a => a.Id)
            .ToListAsync(cancellationToken);
        return Ok(new { disponivel = arquivos.Disponivel, anexos = anexos.Select(MapearAnexo) });
    }

    [HttpPost]
    [RequestSizeLimit(LimiteRequisicao)]
    [RequestFormLimits(MultipartBodyLengthLimit = LimiteRequisicao)]
    public async Task<IActionResult> Enviar(
        int assistidaId, [FromForm] IFormFile? arquivo, [FromForm] string? tipo, [FromForm] string? descricao,
        CancellationToken cancellationToken)
    {
        var usuario = await assistidas.ObterUsuarioAsync(User, cancellationToken);
        var erro = await VerificarFichaAsync(assistidaId, usuario, cancellationToken);
        if (erro is not null) return erro;
        if (!arquivos.Disponivel) return StatusCode(503, new { mensagem = "Anexos indisponíveis neste servidor." });
        if (!ServicoSocialCatalogo.TiposAnexo.Contains(tipo)) return BadRequest(new { mensagem = "Escolha o tipo do documento." });
        descricao = descricao?.Trim();
        if (descricao?.Length > 200) return BadRequest(new { mensagem = "A descrição passou de 200 caracteres." });
        if (arquivo is null || arquivo.Length == 0) return BadRequest(new { mensagem = "Escolha o arquivo." });
        if (arquivo.Length > AnexosSociaisArquivos.TamanhoMaximoBytes) return BadRequest(new { mensagem = "O arquivo passa de 5 MB." });

        await using var memoria = new MemoryStream();
        await arquivo.CopyToAsync(memoria, cancellationToken);
        var dados = memoria.ToArray();
        var (validado, erroArquivo) = AnexosSociaisArquivos.Validar(arquivo.FileName, dados);
        if (validado is null) return BadRequest(new { mensagem = erroArquivo });

        var anexo = new AnexoSocial
        {
            AssistidaId = assistidaId,
            Tipo = tipo!,
            Descricao = string.IsNullOrEmpty(descricao) ? null : descricao,
            NomeArquivo = validado.NomeArquivo,
            ContentType = validado.ContentType,
            TamanhoBytes = dados.Length,
            Sha256 = AnexosSociaisArquivos.Hash(dados),
            Visibilidade = AnexoSocialVisibilidade.Recepcao,
            AutorUserId = usuario!.UserId,
            AutorIdentificador = usuario.Identificador,
            AutorNome = usuario.Nome,
            Conteudo = new AnexoSocialConteudo { Dados = arquivos.Criptografar(dados) }
        };
        if (!await arquivos.TentarGuardarAsync(dbContext, anexo, cancellationToken))
        {
            return BadRequest(new { mensagem = AnexosSociaisArquivos.MensagemEspacoCheio });
        }

        await AuditarAsync("ENVIADO", anexo, usuario,
            $"anexou o documento ({anexo.Tipo}, {anexo.ContentType}, {anexo.TamanhoBytes} bytes)");
        var resultado = await snapshot.PersistAsync("recepcao_anexo", CancellationToken.None);
        return Ok(new { anexo = MapearAnexo(anexo), avisoSnapshot = resultado.AvisoSnapshot });
    }

    [HttpGet("{anexoId:int}/arquivo")]
    public async Task<IActionResult> Baixar(int assistidaId, int anexoId, [FromQuery] bool inline, CancellationToken cancellationToken)
    {
        var usuario = await assistidas.ObterUsuarioAsync(User, cancellationToken);
        var erro = await VerificarFichaAsync(assistidaId, usuario, cancellationToken);
        if (erro is not null) return erro;

        var anexo = await AnexosDaFicha(assistidaId).AsNoTracking().Include(a => a.Conteudo)
            .SingleOrDefaultAsync(a => a.Id == anexoId, cancellationToken);
        if (anexo?.Conteudo is null) return NotFound(new { mensagem = "Documento não encontrado." });

        byte[] dados;
        try
        {
            dados = arquivos.Descriptografar(anexo.Conteudo.Dados);
        }
        catch (Exception ex) when (ex is CryptographicException or InvalidOperationException)
        {
            return StatusCode(500, new { mensagem = "Não foi possível abrir o documento." });
        }

        if (AnexosSociaisArquivos.Hash(dados) != anexo.Sha256)
        {
            return StatusCode(500, new { mensagem = "O documento guardado não confere com o original." });
        }

        await AuditarAsync(inline ? "VISUALIZADO" : "BAIXADO", anexo, usuario!,
            $"{(inline ? "visualizou" : "baixou")} o documento #{anexo.Id} ({anexo.Tipo})");
        Response.Headers.CacheControl = "no-store, max-age=0";
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        if (inline)
        {
            var disposicao = new ContentDispositionHeaderValue("inline");
            disposicao.SetHttpFileName(anexo.NomeArquivo);
            Response.Headers.ContentDisposition = disposicao.ToString();
            return File(dados, anexo.ContentType);
        }

        return File(dados, anexo.ContentType, anexo.NomeArquivo);
    }

    [HttpPost("{anexoId:int}/excluir")]
    public async Task<IActionResult> Excluir(int assistidaId, int anexoId, ExcluirAnexoRequest request, CancellationToken cancellationToken)
    {
        var usuario = await assistidas.ObterUsuarioAsync(User, cancellationToken);
        var erro = await VerificarFichaAsync(assistidaId, usuario, cancellationToken);
        if (erro is not null) return erro;

        var motivo = request.Motivo?.Trim() ?? string.Empty;
        if (motivo.Length < 5 || motivo.Length > 500) return BadRequest(new { mensagem = "Explique o motivo da exclusão (entre 5 e 500 caracteres)." });

        var alterados = await AnexosDaFicha(assistidaId).Where(a => a.Id == anexoId)
            .ExecuteUpdateAsync(atualizar => atualizar
                .SetProperty(a => a.Excluido, true)
                .SetProperty(a => a.ExcluidoEm, DateTime.UtcNow)
                .SetProperty(a => a.ExcluidoPorIdentificador, usuario!.Identificador)
                .SetProperty(a => a.MotivoExclusao, motivo), cancellationToken);
        if (alterados == 0) return NotFound(new { mensagem = "Documento não encontrado." });

        await auditoria.RegistrarAsync("RECEPCAO_ANEXO_EXCLUIDO", "AnexoRecepcao",
            anexoId.ToString(CultureInfo.InvariantCulture),
            $"{usuario!.Identificador} excluiu o documento #{anexoId} da ficha da assistida #{assistidaId}.");
        var resultado = await snapshot.PersistAsync("recepcao_anexo", CancellationToken.None);
        return Ok(new { avisoSnapshot = resultado.AvisoSnapshot });
    }

    private async Task<IActionResult?> VerificarFichaAsync(int assistidaId, UsuarioAtuante? usuario, CancellationToken cancellationToken)
    {
        if (usuario is null) return Unauthorized();
        if (usuario.Perfil is not (PerfisAcesso.Recepcao or PerfisAcesso.Adm or PerfisAcesso.Equipe)) return Forbid();

        var podeVerRestritas = AssistidasService.PodeVerRestritas(usuario.Perfil);
        var visivel = await dbContext.Assistidas.AnyAsync(a => a.Id == assistidaId && a.Ativa
            && (podeVerRestritas || !a.AcessoRestrito), cancellationToken);
        return visivel ? null : NotFound(new { mensagem = "Assistida não encontrada." });
    }

    private IQueryable<AnexoSocial> AnexosDaFicha(int assistidaId) =>
        dbContext.AnexosSociais.Where(a => a.AssistidaId == assistidaId && !a.Excluido);

    private static object MapearAnexo(AnexoSocial anexo) => new
    {
        anexo.Id,
        anexo.Tipo,
        anexo.Descricao,
        anexo.NomeArquivo,
        anexo.ContentType,
        anexo.TamanhoBytes,
        CriadoEm = DateTime.SpecifyKind(anexo.CriadoEm, DateTimeKind.Utc)
    };

    private Task AuditarAsync(string acao, AnexoSocial anexo, UsuarioAtuante usuario, string descricao) =>
        auditoria.RegistrarAsync($"RECEPCAO_ANEXO_{acao}", "AnexoRecepcao",
            anexo.Id.ToString(CultureInfo.InvariantCulture),
            $"{usuario.Identificador} {descricao} na ficha da assistida #{anexo.AssistidaId}.");
}
