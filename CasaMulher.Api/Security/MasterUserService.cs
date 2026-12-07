using CasaMulher.Api.Models;
using CasaMulher.Api.Institucional;

namespace CasaMulher.Api.Security;

public class MasterUserService : IMasterUserService
{
    private readonly IConfiguration _configuration;

    internal bool Institucional { get; }

    public MasterUserService(IConfiguration configuration, IWebHostEnvironment? ambiente = null)
    {
        _configuration = configuration;
        Institucional = ambiente?.IsEnvironment(InstalacaoInstitucional.Ambiente) == true;
    }

    public string SuperAdminIdentificador =>
        Institucional ? string.Empty : _configuration["Seguranca:Master:SuperAdminIdentificador"] ?? "ADM-000003";

    public string EquipeOwnerCodigo =>
        _configuration["Seguranca:Master:EquipeOwnerCodigo"] ?? "EQP-000001";

    public bool EhSuperAdminInstitucional(ApplicationUser? usuario)
    {
        return usuario is not null
            && usuario.Ativo
            && string.Equals(usuario.Perfil, PerfisAcesso.Adm, StringComparison.OrdinalIgnoreCase)
            && (Institucional ? usuario.AdministradoraDaInstalacao
                : string.Equals(usuario.IdentificadorFuncionario, SuperAdminIdentificador, StringComparison.OrdinalIgnoreCase));
    }

    public bool EhEquipeOwnerPrincipal(string? codigoEquipe)
    {
        return !string.IsNullOrWhiteSpace(codigoEquipe)
            && string.Equals(codigoEquipe, EquipeOwnerCodigo, StringComparison.OrdinalIgnoreCase);
    }

    public bool EhEquipeOwnerPrincipal(EquipeMembro? membro)
    {
        return membro is not null
            && membro.Ativo
            && string.Equals(membro.PapelEquipe, EquipePapeis.Owner, StringComparison.OrdinalIgnoreCase)
            && EhEquipeOwnerPrincipal(membro.CodigoEquipe);
    }
}
