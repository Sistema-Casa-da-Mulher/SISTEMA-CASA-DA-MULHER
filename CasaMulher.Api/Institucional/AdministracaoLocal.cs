using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CasaMulher.Api.Data;
using CasaMulher.Api.Models;
using CasaMulher.Api.Security;
using CasaMulher.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CasaMulher.Api.Institucional;

internal sealed class AdministracaoLocal(
    AppDbContext db,
    UserManager<ApplicationUser> usuarios,
    IAuditoriaService auditoria)
{
    private const int CodigoId = 1;

    public async Task<int> ExecutarAsync(string comando)
    {
        try
        {
            var resultado = comando switch
            {
                "--institucional-gerar-codigo" => await GerarCodigoAsync(recuperacao: false),
                "--institucional-gerar-recuperacao" => await GerarCodigoAsync(recuperacao: true),
                "--institucional-criar-adm" => await AplicarCodigoAsync(await LerFormularioAsync(), recuperacao: false),
                "--institucional-recuperar-adm" => await AplicarCodigoAsync(await LerFormularioAsync(), recuperacao: true),
                "--institucional-transferir-adm" => await TransferirAsync(await LerFormularioAsync()),
                _ => throw new InvalidOperationException("Operação institucional desconhecida.")
            };
            Console.WriteLine(JsonSerializer.Serialize(resultado, JsonSerializerOptions.Web));
            return 0;
        }
        catch (Exception erro) when (erro is InvalidOperationException or JsonException)
        {
            Console.Error.WriteLine(erro.Message);
            return 1;
        }
    }

    public async Task<object> GerarCodigoAsync(bool recuperacao)
    {
        await using var transacao = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        if (recuperacao)
        {
            if (!await db.Users.AnyAsync(u => u.AdministradoraDaInstalacao && u.Ativo && u.Perfil == PerfisAcesso.Adm))
                throw new InvalidOperationException("A administradora da instalação não está disponível para recuperação.");
        }
        else if (await db.Users.AnyAsync())
        {
            throw new InvalidOperationException("O primeiro acesso já foi configurado.");
        }

        var codigo = Convert.ToHexString(RandomNumberGenerator.GetBytes(12));
        var registro = await db.CodigosInstalacao.FindAsync(CodigoId);
        if (registro is null)
        {
            registro = new CodigoInstalacaoInstitucional { Id = CodigoId };
            db.CodigosInstalacao.Add(registro);
        }
        registro.Hash = Hash(codigo);
        registro.ExpiraEm = DateTime.UtcNow.AddMinutes(15);
        registro.Recuperacao = recuperacao;
        await db.SaveChangesAsync();
        await transacao.CommitAsync();
        return new { codigo, expiraEm = registro.ExpiraEm };
    }

    public async Task<object> AplicarCodigoAsync(Formulario formulario, bool recuperacao)
    {
        var codigo = formulario.Codigo?.Trim().ToUpperInvariant();
        if (codigo?.Length != 24 || string.IsNullOrWhiteSpace(formulario.Senha) || formulario.Senha.Length > 256)
            throw new InvalidOperationException("Informe o código e uma senha válida.");

        await using var transacao = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var registro = await ValidarCodigoAsync(codigo, recuperacao);

        ApplicationUser conta;
        if (recuperacao)
        {
            conta = await db.Users.SingleOrDefaultAsync(u => u.AdministradoraDaInstalacao && u.Ativo && u.Perfil == PerfisAcesso.Adm)
                ?? throw new InvalidOperationException("A administradora da instalação não está disponível.");
            var token = await usuarios.GeneratePasswordResetTokenAsync(conta);
            Verificar(await usuarios.ResetPasswordAsync(conta, token, formulario.Senha));
            Verificar(await usuarios.SetTwoFactorEnabledAsync(conta, false));
            Verificar(await usuarios.ResetAuthenticatorKeyAsync(conta));
            Verificar(await usuarios.SetLockoutEndDateAsync(conta, null));
            conta.SecuritySetupRequired = true;
            conta.PasskeyReconfirmadoEm = null;
            Verificar(await usuarios.UpdateAsync(conta));
            await db.PasskeyCredentials.Where(p => p.UserId == conta.Id).ExecuteDeleteAsync();
            await db.PasskeyChallenges.Where(p => p.UserId == conta.Id).ExecuteDeleteAsync();
            await db.PasskeyReconfirmacoes.Where(p => p.UserId == conta.Id).ExecuteDeleteAsync();
            await db.RecuperacaoSegurancaTokens.Where(p => p.FuncionarioId == conta.Id).ExecuteDeleteAsync();
        }
        else
        {
            if (await db.Users.AnyAsync()) throw new InvalidOperationException("O primeiro acesso já foi configurado.");
            var nome = formulario.Nome?.Trim();
            var email = formulario.Email?.Trim();
            if (string.IsNullOrWhiteSpace(nome) || nome.Length > 160 || string.IsNullOrWhiteSpace(email) || email.Length > 256)
                throw new InvalidOperationException("Informe seu nome completo e e-mail.");
            conta = new ApplicationUser
            {
                UserName = "ADM-000001",
                IdentificadorFuncionario = "ADM-000001",
                AdministradoraDaInstalacao = true,
                NomeCompleto = nome,
                Email = email,
                Perfil = PerfisAcesso.Adm,
                SecuritySetupRequired = true,
                DoisFatoresObrigatorio = true
            };
            Verificar(await usuarios.CreateAsync(conta, formulario.Senha));
            Verificar(await usuarios.AddToRoleAsync(conta, PerfisAcesso.Adm));
        }

        db.CodigosInstalacao.Remove(registro);
        await db.SaveChangesAsync();
        await auditoria.RegistrarAsync(recuperacao ? "INSTALACAO_ADM_RECUPERADA" : "INSTALACAO_ADM_CRIADA",
            "ApplicationUser", conta.Id, $"Configuração local da conta {conta.IdentificadorFuncionario}.",
            identificadorReferencia: conta.IdentificadorFuncionario);
        await transacao.CommitAsync();
        return new { conta.IdentificadorFuncionario, conta.Email };
    }

    private async Task<object> TransferirAsync(Formulario formulario)
    {
        var codigo = formulario.Codigo?.Trim().ToUpperInvariant();
        if (codigo?.Length != 24 || string.IsNullOrWhiteSpace(formulario.Email))
            throw new InvalidOperationException("Informe o código e o e-mail da nova responsável.");

        await using var transacao = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var registro = await ValidarCodigoAsync(codigo, recuperacao: true);
        var anterior = await db.Users.SingleAsync(u => u.AdministradoraDaInstalacao);
        var sucessora = await usuarios.FindByEmailAsync(formulario.Email.Trim());
        if (sucessora is null || sucessora.Id == anterior.Id || !sucessora.Ativo
            || sucessora.Perfil != PerfisAcesso.Adm || !sucessora.TwoFactorEnabled)
        {
            throw new InvalidOperationException("A nova responsável precisa ser uma ADM ativa com o autenticador configurado.");
        }

        anterior.AdministradoraDaInstalacao = false;
        Verificar(await usuarios.UpdateSecurityStampAsync(anterior));
        sucessora.AdministradoraDaInstalacao = true;
        Verificar(await usuarios.UpdateSecurityStampAsync(sucessora));
        db.CodigosInstalacao.Remove(registro);
        await auditoria.RegistrarAsync("INSTALACAO_ADM_TRANSFERIDA", "ApplicationUser", sucessora.Id,
            $"Administração local transferida de {anterior.IdentificadorFuncionario} para {sucessora.IdentificadorFuncionario}.",
            identificadorReferencia: sucessora.IdentificadorFuncionario);
        await transacao.CommitAsync();
        return new { sucessora.IdentificadorFuncionario, sucessora.Email };
    }

    private async Task<CodigoInstalacaoInstitucional> ValidarCodigoAsync(string codigo, bool recuperacao)
    {
        var registro = await db.CodigosInstalacao.FindAsync(CodigoId);
        if (registro is null || registro.Recuperacao != recuperacao || registro.ExpiraEm <= DateTime.UtcNow
            || !CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(registro.Hash), Encoding.ASCII.GetBytes(Hash(codigo))))
        {
            throw new InvalidOperationException("Código incorreto ou expirado. Gere um novo código.");
        }
        return registro;
    }

    private static string Hash(string codigo) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(codigo)));

    private static void Verificar(IdentityResult resultado)
    {
        if (!resultado.Succeeded)
            throw new InvalidOperationException(string.Join(" ", resultado.Errors.Select(e => e.Description)));
    }

    private static async Task<Formulario> LerFormularioAsync() =>
        JsonSerializer.Deserialize<Formulario>(await Console.In.ReadToEndAsync(), JsonSerializerOptions.Web)
        ?? throw new InvalidOperationException("Preencha o formulário de administração local.");

    internal sealed record Formulario(string? Codigo, string? Nome, string? Email, string? Senha);
}
