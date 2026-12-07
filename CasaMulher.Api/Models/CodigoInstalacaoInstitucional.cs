namespace CasaMulher.Api.Models;

public sealed class CodigoInstalacaoInstitucional
{
    public int Id { get; set; }
    public string Hash { get; set; } = string.Empty;
    public DateTime ExpiraEm { get; set; }
    public bool Recuperacao { get; set; }
}
