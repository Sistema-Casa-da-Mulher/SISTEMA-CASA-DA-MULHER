using CasaMulher.Api.Data;
using CasaMulher.Api.DTOs;
using CasaMulher.Api.Institucional;
using CasaMulher.Api.Models;
using CasaMulher.Api.Security;
using CasaMulher.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CasaMulher.Api.Controllers;

[ApiController]
[Authorize(Policy = PoliticasAcesso.SomenteAdm)]
[Route("api/funcionarios")]
public partial class FuncionariosController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IAuditoriaService _auditoriaService;
    private readonly IRedefinicaoSenhaEmailService _redefinicaoSenhaEmailService;
    private readonly IMasterUserService _masterUserService;
    private readonly IContextoAcessoEfetivoService _contextoAcesso;
    private readonly SecuritySnapshotPersistenceService _securitySnapshot;

    public FuncionariosController(
        AppDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IAuditoriaService auditoriaService,
        IRedefinicaoSenhaEmailService redefinicaoSenhaEmailService,
        IMasterUserService masterUserService,
        IContextoAcessoEfetivoService contextoAcesso,
        SecuritySnapshotPersistenceService securitySnapshot)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _roleManager = roleManager;
        _auditoriaService = auditoriaService;
        _redefinicaoSenhaEmailService = redefinicaoSenhaEmailService;
        _masterUserService = masterUserService;
        _contextoAcesso = contextoAcesso;
        _securitySnapshot = securitySnapshot;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<FuncionarioAdminResponse>>> Listar()
    {
        if (!await PodeGerenciarFuncionariosInstitucionaisAsync())
        {
            return Forbid();
        }

        var funcionarios = await _dbContext.Users
            .Where(usuario => usuario.Perfil != PerfisAcesso.Equipe)
            .OrderBy(usuario => usuario.IdentificadorFuncionario)
            .ToListAsync();

        return Ok(funcionarios.Select(MapearFuncionario));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<FuncionarioAdminResponse>> ObterPorId(string id)
    {
        if (!await PodeGerenciarFuncionariosInstitucionaisAsync())
        {
            return Forbid();
        }

        var funcionario = await _userManager.FindByIdAsync(id);

        if (funcionario is null)
        {
            return NotFound(new { mensagem = "Funcionário não encontrado." });
        }

        if (EhContaEquipe(funcionario))
        {
            return NotFound(new { mensagem = "Funcionario nao encontrado." });
        }

        return Ok(MapearFuncionario(funcionario));
    }

    [HttpPatch("{id}/desativar")]
    public async Task<ActionResult<FuncionarioAdminResponse>> Desativar(string id)
    {
        if (!await PodeGerenciarFuncionariosInstitucionaisAsync())
        {
            return Forbid();
        }

        var funcionario = await _userManager.FindByIdAsync(id);

        if (funcionario is null)
        {
            return NotFound(new { mensagem = "Funcionário não encontrado." });
        }

        if (EhContaEquipe(funcionario))
        {
            return NotFound(new { mensagem = "Funcionario nao encontrado." });
        }

        if (!await PodeExecutarAcaoFuncionarioAsync(funcionario))
        {
            return Forbid();
        }

        var bloqueioDesativacao = await ValidarDesativacaoSeguraAsync(funcionario);

        if (bloqueioDesativacao is not null)
        {
            return bloqueioDesativacao;
        }

        funcionario.Ativo = false;
        var desativacao = await _userManager.UpdateSecurityStampAsync(funcionario);
        if (!desativacao.Succeeded)
            return Conflict(new { mensagem = "Não foi possível desativar o funcionário. Atualize a página e tente novamente." });
        await _auditoriaService.RegistrarAsync(
            "FUNCIONARIO_DESATIVADO",
            "ApplicationUser",
            funcionario.Id,
            $"Desativou o funcionário {funcionario.IdentificadorFuncionario} ({funcionario.Email}).");

        return Ok(await PersistirEMapearFuncionarioAsync(funcionario, "employee_disabled"));
    }

    [HttpPatch("{id}/reativar")]
    public async Task<ActionResult<FuncionarioAdminResponse>> Reativar(string id)
    {
        if (!await PodeGerenciarFuncionariosInstitucionaisAsync())
        {
            return Forbid();
        }

        var funcionario = await _userManager.FindByIdAsync(id);

        if (funcionario is null)
        {
            return NotFound(new { mensagem = "Funcionário não encontrado." });
        }

        if (EhContaEquipe(funcionario))
        {
            return NotFound(new { mensagem = "Funcionario nao encontrado." });
        }

        if (!await PodeExecutarAcaoFuncionarioAsync(funcionario))
        {
            return Forbid();
        }

        funcionario.Ativo = true;
        await _userManager.UpdateAsync(funcionario);
        await _auditoriaService.RegistrarAsync(
            "FUNCIONARIO_REATIVADO",
            "ApplicationUser",
            funcionario.Id,
            $"Reativou o funcionário {funcionario.IdentificadorFuncionario} ({funcionario.Email}).");

        return Ok(await PersistirEMapearFuncionarioAsync(funcionario, "employee_reactivated"));
    }

    [HttpPatch("{id}/alterar-perfil")]
    public async Task<ActionResult<FuncionarioAdminResponse>> AlterarPerfil(string id, AlterarPerfilFuncionarioRequest request)
    {
        if (!await PodeGerenciarFuncionariosInstitucionaisAsync())
        {
            return Forbid();
        }

        var novoPerfil = request.Perfil.Trim().ToLowerInvariant();

        if (!PerfisAcesso.EhFuncionarioInstitucionalValido(novoPerfil))
        {
            return BadRequest(new { mensagem = "Perfil inválido." });
        }

        var funcionario = await _userManager.FindByIdAsync(id);

        if (funcionario is null)
        {
            return NotFound(new { mensagem = "Funcionário não encontrado." });
        }

        if (EhContaEquipe(funcionario))
        {
            return NotFound(new { mensagem = "Funcionario nao encontrado." });
        }

        if (!await PodeExecutarAcaoFuncionarioAsync(funcionario, novoPerfil))
        {
            return Forbid();
        }

        if (funcionario.AdministradoraDaInstalacao && novoPerfil != PerfisAcesso.Adm)
        {
            return Conflict(new { mensagem = "Transfira a administração da instalação para outra ADM antes de alterar este perfil." });
        }

        if (!await _roleManager.RoleExistsAsync(novoPerfil))
        {
            await _roleManager.CreateAsync(new IdentityRole(novoPerfil));
        }

        var perfilAnterior = funcionario.Perfil;
        await using var transacao = HttpContext.RequestServices?.GetService<InstalacaoInstitucional>() is not null
            ? await _dbContext.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, HttpContext.RequestAborted)
            : null;
        var rolesAtuais = await _userManager.GetRolesAsync(funcionario);

        if (rolesAtuais.Count > 0)
        {
            var removidas = await _userManager.RemoveFromRolesAsync(funcionario, rolesAtuais);
            if (transacao is not null && !removidas.Succeeded)
                return Conflict(new { mensagem = "Não foi possível retirar o perfil anterior." });
        }

        var adicionada = await _userManager.AddToRoleAsync(funcionario, novoPerfil);
        if (transacao is not null && !adicionada.Succeeded)
            return Conflict(new { mensagem = "Não foi possível atribuir o perfil indicado." });

        funcionario.Perfil = novoPerfil;
        funcionario.DoisFatoresObrigatorio = PerfilExigeDoisFatores(novoPerfil);
        if (transacao is null)
        {
            await _userManager.UpdateAsync(funcionario);
        }
        else
        {
            if (!(await _userManager.UpdateSecurityStampAsync(funcionario)).Succeeded)
                return Conflict(new { mensagem = "Não foi possível atualizar o perfil. Tente novamente." });
            await transacao.CommitAsync(HttpContext.RequestAborted);
        }
        await _auditoriaService.RegistrarAsync(
            "PERFIL_ALTERADO",
            "ApplicationUser",
            funcionario.Id,
            $"Alterou perfil de {funcionario.IdentificadorFuncionario} de {perfilAnterior} para {novoPerfil}.");

        return Ok(await PersistirEMapearFuncionarioAsync(funcionario, "employee_profile_changed"));
    }

    [HttpPost("{id}/resetar-senha")]
    public async Task<ActionResult<ResetarSenhaFuncionarioResponse>> ResetarSenha(string id)
    {
        return await EnviarRedefinicaoSenhaPorEmail(id);
    }

    [HttpPost("{id}/enviar-redefinicao-senha")]
    public async Task<ActionResult<ResetarSenhaFuncionarioResponse>> EnviarRedefinicaoSenha(string id)
    {
        return await EnviarRedefinicaoSenhaPorEmail(id);
    }

    private async Task<ActionResult<ResetarSenhaFuncionarioResponse>> EnviarRedefinicaoSenhaPorEmail(string id)
    {
        if (!await PodeGerenciarFuncionariosInstitucionaisAsync())
        {
            return Forbid();
        }

        var funcionario = await _userManager.FindByIdAsync(id);

        if (funcionario is null)
        {
            return NotFound(new { mensagem = "Funcionário não encontrado." });
        }

        if (EhContaEquipe(funcionario))
        {
            return NotFound(new { mensagem = "Funcionario nao encontrado." });
        }

        if (!await PodeExecutarAcaoFuncionarioAsync(funcionario))
        {
            return Forbid();
        }

        var resultadoEmail = await _redefinicaoSenhaEmailService.EnviarAsync(funcionario);
        await _auditoriaService.RegistrarAsync(
            "REDEFINICAO_SENHA_SOLICITADA",
            "ApplicationUser",
            funcionario.Id,
            $"Solicitou redefinição de senha para {funcionario.IdentificadorFuncionario} ({funcionario.Email}). Status do e-mail: {resultadoEmail.StatusEmail ?? "Não informado"}.");

        return Ok(new ResetarSenhaFuncionarioResponse
        {
            Mensagem = resultadoEmail.EmailEnviado
                ? "Link de redefinição enviado para o e-mail do funcionário."
                : resultadoEmail.AvisoEmail ?? "Não foi possível enviar o link de redefinição de senha.",
            EmailEnviado = resultadoEmail.EmailEnviado,
            StatusEmail = resultadoEmail.StatusEmail,
            AvisoEmail = resultadoEmail.AvisoEmail
        });
    }

    [HttpPost("{id}/resetar-2fa")]
    public async Task<IActionResult> ResetarDoisFatores(string id)
    {
        if (!await PodeGerenciarFuncionariosInstitucionaisAsync())
        {
            return Forbid();
        }

        var funcionario = await _userManager.FindByIdAsync(id);

        if (funcionario is null)
        {
            return NotFound(new { mensagem = "Funcionário não encontrado." });
        }

        if (EhContaEquipe(funcionario))
        {
            return NotFound(new { mensagem = "Funcionario nao encontrado." });
        }

        if (!await PodeExecutarAcaoFuncionarioAsync(funcionario))
        {
            return Forbid();
        }

        await _userManager.SetTwoFactorEnabledAsync(funcionario, false);
        await _userManager.ResetAuthenticatorKeyAsync(funcionario);
        await _auditoriaService.RegistrarAsync(
            "DOIS_FATORES_RESETADO",
            "ApplicationUser",
            funcionario.Id,
            $"Redefiniu o autenticador 2FA do funcionário {funcionario.IdentificadorFuncionario} ({funcionario.Email}).");

        var snapshot = await _securitySnapshot.PersistAsync(
            "employee_2fa_reset_by_admin",
            CancellationToken.None);

        return Ok(new
        {
            mensagem = "Autenticador redefinido com sucesso.",
            snapshotPersistido = snapshot.SnapshotPersistido,
            avisoSnapshot = snapshot.AvisoSnapshot
        });
    }

    private async Task<FuncionarioAdminResponse> PersistirEMapearFuncionarioAsync(
        ApplicationUser funcionario,
        string origemSnapshot)
    {
        var snapshot = await _securitySnapshot.PersistAsync(
            origemSnapshot,
            CancellationToken.None);
        var response = MapearFuncionario(funcionario);
        response.SnapshotPersistido = snapshot.SnapshotPersistido;
        response.AvisoSnapshot = snapshot.AvisoSnapshot;
        return response;
    }

    private static FuncionarioAdminResponse MapearFuncionario(ApplicationUser funcionario)
    {
        return new FuncionarioAdminResponse
        {
            Id = funcionario.Id,
            IdentificadorFuncionario = funcionario.IdentificadorFuncionario,
            NomeCompleto = funcionario.NomeCompleto,
            Email = funcionario.Email ?? string.Empty,
            Perfil = funcionario.Perfil,
            Ativo = funcionario.Ativo,
            DoisFatoresAtivo = funcionario.TwoFactorEnabled,
            DoisFatoresObrigatorio = funcionario.DoisFatoresObrigatorio,
            DeveTrocarSenha = funcionario.DeveTrocarSenha,
            CriadoEm = funcionario.CriadoEm
        };
    }

    private async Task<bool> PodeGerenciarFuncionariosInstitucionaisAsync()
    {
        return await _contextoAcesso.PodeGerenciarAreaInstitucionalAsync(
            User,
            HttpContext.RequestAborted);
    }

    private async Task<bool> PodeExecutarAcaoFuncionarioAsync(ApplicationUser funcionario, string? novoPerfil = null)
    {
        if (EhContaEquipe(funcionario))
        {
            return false;
        }

        if (await UsuarioAtualEhMasterAsync())
        {
            return true;
        }

        var contexto = await _contextoAcesso.ObterAsync(User, HttpContext.RequestAborted);
        if (contexto is null
            || !string.Equals(contexto.Perfil, PerfisAcesso.Adm, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (string.Equals(funcionario.Perfil, PerfisAcesso.Adm, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (string.Equals(novoPerfil, PerfisAcesso.Adm, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return true;
    }

    private async Task<bool> UsuarioAtualEhMasterAsync()
    {
        return await _contextoAcesso.EhMasterAsync(User, HttpContext.RequestAborted);
    }

    private async Task<ActionResult?> ValidarDesativacaoSeguraAsync(ApplicationUser funcionario)
    {
        if (_masterUserService.EhSuperAdminInstitucional(funcionario))
        {
            return BadRequest(new { mensagem = "Nao e possivel desativar o super admin master configurado." });
        }

        if (!string.Equals(funcionario.Perfil, PerfisAcesso.Adm, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var existeOutroAdmAtivo = await _dbContext.Users.AnyAsync(usuario =>
            usuario.Id != funcionario.Id
            && usuario.Ativo
            && usuario.Perfil == PerfisAcesso.Adm);

        if (existeOutroAdmAtivo)
        {
            return null;
        }

        return BadRequest(new { mensagem = "Nao e possivel desativar o ultimo super admin ativo." });
    }

    private static bool EhContaEquipe(ApplicationUser funcionario)
    {
        return string.Equals(funcionario.Perfil, PerfisAcesso.Equipe, StringComparison.OrdinalIgnoreCase)
            || funcionario.IdentificadorFuncionario.StartsWith("EQP-", StringComparison.OrdinalIgnoreCase);
    }

    private static bool PerfilExigeDoisFatores(string perfil)
    {
        return string.Equals(perfil, PerfisAcesso.Adm, StringComparison.OrdinalIgnoreCase)
            || string.Equals(perfil, PerfisAcesso.Juridico, StringComparison.OrdinalIgnoreCase)
            || string.Equals(perfil, PerfisAcesso.Psicologia, StringComparison.OrdinalIgnoreCase)
            || string.Equals(perfil, PerfisAcesso.AssistenteSocial, StringComparison.OrdinalIgnoreCase);
    }
}
