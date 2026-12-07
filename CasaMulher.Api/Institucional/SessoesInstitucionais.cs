using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using CasaMulher.Api.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Caching.Memory;

namespace CasaMulher.Api.Institucional;

internal sealed class SessoesInstitucionais(IMemoryCache cache)
{
    private const string Cookie = "__Host-CasaDaMulher";
    private static readonly TimeSpan Inatividade = TimeSpan.FromMinutes(15);
    private static readonly object ChaveSeguranca = new();

    public void Abrir(HttpContext contexto, string id, string stamp, string token, DateTime expiraEm)
    {
        cache.Set(Chave(id), stamp, new MemoryCacheEntryOptions
        {
            AbsoluteExpiration = new DateTimeOffset(expiraEm),
            SlidingExpiration = Inatividade
        });
        contexto.Response.Headers.CacheControl = "no-store";
        contexto.Response.Cookies.Append(Cookie, token, Opcoes(expiraEm));
    }

    public static Task LerCookieAsync(MessageReceivedContext contexto)
    {
        contexto.Token = contexto.Request.Cookies[Cookie];
        if (string.IsNullOrWhiteSpace(contexto.Token)) contexto.NoResult();
        return Task.CompletedTask;
    }

    public async Task ValidarAsync(TokenValidatedContext contexto)
    {
        var id = contexto.Principal?.FindFirstValue(JwtRegisteredClaimNames.Jti);
        if (id is null || !cache.TryGetValue<string>(Chave(id), out var stamp) || string.IsNullOrEmpty(stamp))
        {
            contexto.Fail("Sessão expirada.");
            return;
        }

        var acesso = contexto.HttpContext.RequestServices.GetRequiredService<IContextoAcessoEfetivoService>();
        var usuario = await acesso.ObterAsync(contexto.Principal!, contexto.HttpContext.RequestAborted);
        if (usuario is null || usuario.Usuario.SecurityStamp != stamp)
        {
            cache.Remove(Chave(id));
            contexto.Fail("Sessão revogada.");
            return;
        }
        contexto.HttpContext.Items[ChaveSeguranca] =
            usuario.Usuario.SecuritySetupRequired || (usuario.Usuario.DoisFatoresObrigatorio && !usuario.Usuario.TwoFactorEnabled);
    }

    public static bool ConfiguracaoPendente(HttpContext contexto) => contexto.Items[ChaveSeguranca] is true;

    public void Encerrar(HttpContext contexto)
    {
        var id = contexto.User.FindFirstValue(JwtRegisteredClaimNames.Jti);
        if (id is not null) cache.Remove(Chave(id));
        contexto.Response.Cookies.Delete(Cookie, Opcoes());
    }

    private static string Chave(string id) => $"sessao-institucional:{id}";

    private static CookieOptions Opcoes(DateTime? expiraEm = null) => new()
    {
        Secure = true,
        HttpOnly = true,
        SameSite = SameSiteMode.Strict,
        Path = "/",
        Expires = expiraEm
    };
}
