using System.Globalization;

namespace CasaMulher.Api.Institucional;

internal sealed class BackupAutomatico(
    BackupInstitucional backup,
    InstalacaoInstitucional instalacao,
    IConfiguration configuracao,
    ILogger<BackupAutomatico> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var destino = configuracao["Institutional:BackupDirectory"];
        if (string.IsNullOrWhiteSpace(destino)) return;

        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        do
        {
            try
            {
                var caminho = backup.Criar(destino);
                await File.WriteAllTextAsync(Path.Combine(instalacao.PastaDados, "ultimo-backup.txt"),
                    DateTimeOffset.UtcNow.ToString("O"), stoppingToken);
                ManterHistorico(destino);
                logger.LogInformation("Backup institucional concluído: {Arquivo}.", Path.GetFileName(caminho));
            }
            catch (Exception erro) when (erro is not OperationCanceledException)
            {
                logger.LogError(erro, "Não foi possível concluir o backup institucional.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private static void ManterHistorico(string destino)
    {
        var agora = DateTime.UtcNow;
        var dias = new HashSet<DateOnly>();
        var semanas = new HashSet<(int Ano, int Semana)>();
        foreach (var arquivo in Directory.EnumerateFiles(destino, "CasaDaMulher-*.cmbackup").OrderDescending())
        {
            var componentes = Path.GetFileNameWithoutExtension(arquivo).Split('-');
            if (componentes is not [_, var data, var hora, var id] || !Guid.TryParseExact(id, "N", out _)
                || !DateTime.TryParseExact(data + hora, "yyyyMMddHHmmssfff", CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var criado))
                continue;

            var idade = agora - criado;
            if (idade < TimeSpan.FromHours(24)) continue;
            if (idade < TimeSpan.FromDays(30) && dias.Add(DateOnly.FromDateTime(criado))) continue;
            if (idade >= TimeSpan.FromDays(30) && idade < TimeSpan.FromDays(90)
                && semanas.Add((ISOWeek.GetYear(criado), ISOWeek.GetWeekOfYear(criado))))
                continue;

            File.Delete(arquivo);
        }
    }
}
