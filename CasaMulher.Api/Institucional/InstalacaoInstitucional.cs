using CasaMulher.Api.Data;
using CasaMulher.Api.Security;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace CasaMulher.Api.Institucional;

internal sealed record InstalacaoInstitucional(string PastaDados, Uri Endereco)
{
    public const string Ambiente = "Institutional";
    public const string NomeServico = "CasaDaMulher";

    public string Banco => Path.Combine(PastaDados, "casa-da-mulher.db");
    public string Chaves => Path.Combine(PastaDados, "chaves");
    public string Conexao => new SqliteConnectionStringBuilder
    {
        DataSource = Banco,
        ForeignKeys = true,
        DefaultTimeout = 15,
        Pooling = true
    }.ToString();

    public static InstalacaoInstitucional Carregar(WebApplicationBuilder builder)
    {
        var pasta = builder.Configuration["Institutional:DataDirectory"]
            ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "CasaDaMulher");
        if (!Path.IsPathFullyQualified(pasta) || pasta.StartsWith(@"\\", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Configure um diretório absoluto no disco local para os dados da Casa da Mulher.");
        }

        builder.Configuration.AddJsonFile(Path.Combine(pasta, "instalacao.json"), optional: false);
        if (!Uri.TryCreate(builder.Configuration["Institutional:PublicUrl"], UriKind.Absolute, out var endereco)
            || endereco.Scheme != Uri.UriSchemeHttps || endereco.HostNameType != UriHostNameType.Dns
            || endereco.AbsolutePath != "/" || endereco.UserInfo.Length > 0
            || endereco.Query.Length > 0 || endereco.Fragment.Length > 0)
        {
            throw new InvalidOperationException("Configure o endereço HTTPS da instalação com um nome DNS e sem caminho.");
        }

        var instalacao = new InstalacaoInstitucional(Path.GetFullPath(pasta), endereco);
        builder.Configuration["Frontend:BaseUrl"] = endereco.GetLeftPart(UriPartial.Authority);
        builder.Configuration["WEBAUTHN_RP_ID"] = endereco.IdnHost;
        builder.Configuration["WEBAUTHN_ORIGINS"] = endereco.GetLeftPart(UriPartial.Authority);
        var chaveJwt = builder.Configuration["Institutional:JwtKey"];
        var chaveConvites = builder.Configuration["Institutional:InviteKey"];
        if (!ChaveValida(chaveJwt) || !ChaveValida(builder.Configuration["Institutional:AttachmentKey"])
            || !ChaveValida(builder.Configuration["Institutional:BackupKey"]) || !ChaveValida(chaveConvites))
        {
            throw new InvalidOperationException("As chaves exclusivas desta instalação estão ausentes ou inválidas.");
        }
        builder.Configuration["Jwt:Key"] = chaveJwt;
        builder.Configuration["Jwt:Issuer"] = endereco.GetLeftPart(UriPartial.Authority);
        builder.Configuration["Jwt:Audience"] = "CasaDaMulher.Institutional";
        builder.Configuration["Convites:HashSecret"] = chaveConvites;
        Directory.CreateDirectory(instalacao.Chaves);
        return instalacao;
    }

    public async Task PrepararBancoAsync(IServiceProvider servicos)
    {
        await using var escopo = servicos.CreateAsyncScope();
        var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.OpenConnectionAsync();
        try
        {
            await using var comando = db.Database.GetDbConnection().CreateCommand();
            comando.CommandText = "SELECT sqlite_version()";
            var versao = Version.Parse((string)(await comando.ExecuteScalarAsync())!);
            if (versao < new Version(3, 51, 3))
            {
                throw new InvalidOperationException($"A versão SQLite {versao} do pacote precisa ser atualizada antes de ativar o WAL.");
            }
            comando.CommandText = "PRAGMA journal_mode=WAL";
            var modo = await comando.ExecuteScalarAsync();
            if (!string.Equals(modo as string, "wal", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Não foi possível ativar o WAL. Verifique o acesso ao disco local.");
            }
            await db.Database.MigrateAsync();
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }

        var perfis = escopo.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var perfil in PerfisAcesso.FuncionariosInstitucionais)
        {
            if (await perfis.RoleExistsAsync(perfil)) continue;
            var resultado = await perfis.CreateAsync(new IdentityRole(perfil));
            if (!resultado.Succeeded && !await perfis.RoleExistsAsync(perfil))
            {
                throw new InvalidOperationException($"Não foi possível preparar o perfil institucional {perfil}.");
            }
        }
    }

    public static bool ArquivoLegado(string? caminho)
    {
        var nome = Path.GetFileName(caminho);
        return nome is not null && (nome.StartsWith("equipe", StringComparison.OrdinalIgnoreCase)
            || nome.StartsWith("owner-recovery", StringComparison.OrdinalIgnoreCase)
            || nome.StartsWith("portal-eqp", StringComparison.OrdinalIgnoreCase)
            || caminho?.Contains("/ide-rascunhos/", StringComparison.OrdinalIgnoreCase) == true);
    }

    private static bool ChaveValida(string? chave) =>
        chave is not null && Convert.TryFromBase64String(chave, new byte[32], out var tamanho) && tamanho == 32;
}

internal sealed class ControladoresInstitucionais : Microsoft.AspNetCore.Mvc.ApplicationParts.IApplicationFeatureProvider<ControllerFeature>
{
    public void PopulateFeature(IEnumerable<Microsoft.AspNetCore.Mvc.ApplicationParts.ApplicationPart> parts, ControllerFeature feature)
    {
        foreach (var controlador in feature.Controllers.ToArray())
        {
            var apenasLegado = controlador.Name.StartsWith("Equipe", StringComparison.Ordinal)
                || controlador.Name is "PortalEqpController" or "HomologacaoController";
            if (apenasLegado) feature.Controllers.Remove(controlador);
        }
    }
}
