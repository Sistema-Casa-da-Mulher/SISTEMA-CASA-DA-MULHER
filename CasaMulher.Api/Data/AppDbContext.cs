using CasaMulher.Api.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace CasaMulher.Api.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<FuncionarioConvite> FuncionariosConvites => Set<FuncionarioConvite>();

    public DbSet<CodigoInstalacaoInstitucional> CodigosInstalacao => Set<CodigoInstalacaoInstitucional>();

    public DbSet<EquipeConvite> EquipeConvites => Set<EquipeConvite>();

    public DbSet<EquipeMembro> EquipeMembros => Set<EquipeMembro>();

    public DbSet<EquipeSenhaReset> EquipeSenhaResets => Set<EquipeSenhaReset>();

    public DbSet<AuditoriaEvento> AuditoriaEventos => Set<AuditoriaEvento>();

    public DbSet<EmailEvento> EmailEventos => Set<EmailEvento>();

    public DbSet<PasskeyCredential> PasskeyCredentials => Set<PasskeyCredential>();

    public DbSet<PasskeyChallenge> PasskeyChallenges => Set<PasskeyChallenge>();

    public DbSet<PasskeyReconfirmacao> PasskeyReconfirmacoes => Set<PasskeyReconfirmacao>();

    public DbSet<UserLoginIdentifier> UserLoginIdentifiers => Set<UserLoginIdentifier>();

    public DbSet<RecuperacaoSegurancaToken> RecuperacaoSegurancaTokens => Set<RecuperacaoSegurancaToken>();

    public DbSet<GitHubOAuthState> GitHubOAuthStates => Set<GitHubOAuthState>();

    public DbSet<GitHubUsuarioVinculo> GitHubUsuarioVinculos => Set<GitHubUsuarioVinculo>();

    public DbSet<TermoSigiloAceite> TermoSigiloAceites => Set<TermoSigiloAceite>();

    public DbSet<Assistida> Assistidas => Set<Assistida>();

    public DbSet<CasoJuridico> CasosJuridicos => Set<CasoJuridico>();

    public DbSet<CasoJuridicoResponsavel> CasosJuridicosResponsaveis => Set<CasoJuridicoResponsavel>();

    public DbSet<AtendimentoJuridico> AtendimentosJuridicos => Set<AtendimentoJuridico>();

    public DbSet<AtendimentoJuridicoAdendo> AtendimentosJuridicosAdendos => Set<AtendimentoJuridicoAdendo>();

    public DbSet<CasoJuridicoAcessoEmergencia> CasosJuridicosAcessosEmergencia => Set<CasoJuridicoAcessoEmergencia>();

    public DbSet<ProntuarioPsicologico> ProntuariosPsicologicos => Set<ProntuarioPsicologico>();

    public DbSet<ProntuarioPsicologicoResponsavel> ProntuariosPsicologicosResponsaveis => Set<ProntuarioPsicologicoResponsavel>();

    public DbSet<SessaoPsicologica> SessoesPsicologicas => Set<SessaoPsicologica>();

    public DbSet<SessaoPsicologicaAdendo> SessoesPsicologicasAdendos => Set<SessaoPsicologicaAdendo>();

    public DbSet<ProntuarioPsicologicoAcessoEmergencia> ProntuariosPsicologicosAcessosEmergencia => Set<ProntuarioPsicologicoAcessoEmergencia>();

    public DbSet<ProntuarioSocial> ProntuariosSociais => Set<ProntuarioSocial>();

    public DbSet<ProntuarioSocialResponsavel> ProntuariosSociaisResponsaveis => Set<ProntuarioSocialResponsavel>();

    public DbSet<AtendimentoSocial> AtendimentosSociais => Set<AtendimentoSocial>();

    public DbSet<AtendimentoSocialAdendo> AtendimentosSociaisAdendos => Set<AtendimentoSocialAdendo>();

    public DbSet<EstudoSocial> EstudosSociais => Set<EstudoSocial>();

    public DbSet<EncaminhamentoRede> EncaminhamentosRede => Set<EncaminhamentoRede>();

    public DbSet<MetaAcompanhamentoSocial> MetasAcompanhamentoSocial => Set<MetaAcompanhamentoSocial>();

    public DbSet<AnexoSocial> AnexosSociais => Set<AnexoSocial>();

    public DbSet<AnexoSocialConteudo> AnexosSociaisConteudos => Set<AnexoSocialConteudo>();

    public DbSet<ProntuarioSocialAcessoEmergencia> ProntuariosSociaisAcessosEmergencia => Set<ProntuarioSocialAcessoEmergencia>();

    public DbSet<Curso> Cursos => Set<Curso>();

    public DbSet<ProfessorCurso> ProfessoresCursos => Set<ProfessorCurso>();

    public DbSet<AssistidaCurso> AssistidasCursos => Set<AssistidaCurso>();

    public DbSet<PlanoAula> PlanosAula => Set<PlanoAula>();

    public DbSet<Chamada> Chamadas => Set<Chamada>();

    public DbSet<ChamadaRegistro> ChamadasRegistros => Set<ChamadaRegistro>();

    public DbSet<AgendaAgendamento> AgendaAgendamentos => Set<AgendaAgendamento>();

    public DbSet<AgendaAgendamentoHistorico> AgendaAgendamentosHistorico => Set<AgendaAgendamentoHistorico>();

    public DbSet<AgendaCompromisso> AgendaCompromissos => Set<AgendaCompromisso>();

    public DbSet<AgendaCompromissoPessoa> AgendaCompromissosPessoas => Set<AgendaCompromissoPessoa>();

    public DbSet<AgendaDiaEspecial> AgendaDiasEspeciais => Set<AgendaDiaEspecial>();

    public DbSet<CursoHorario> CursosHorarios => Set<CursoHorario>();

    public DbSet<AulaCancelamento> AulasCancelamentos => Set<AulaCancelamento>();

    public DbSet<AgendaRevisao> AgendaRevisoes => Set<AgendaRevisao>();

    public DbSet<ReavaliacaoRiscoPsicologica> ReavaliacoesRiscoPsicologicas => Set<ReavaliacaoRiscoPsicologica>();

    public DbSet<AgendaConfiguracao> AgendaConfiguracoes => Set<AgendaConfiguracao>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<CodigoInstalacaoInstitucional>(entity =>
        {
            entity.ToTable("CodigosInstalacao");
            entity.Property(c => c.Id).ValueGeneratedNever();
            entity.Property(c => c.Hash).HasMaxLength(64).IsRequired();
        });

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.HasIndex(u => u.AdministradoraDaInstalacao).IsUnique()
                .HasFilter("\"AdministradoraDaInstalacao\" = TRUE");
            entity.HasIndex(user => user.IdentificadorFuncionario)
                .IsUnique();

            entity.Property(user => user.Cress)
                .HasMaxLength(60);

            entity.Property(user => user.NomeCompleto)
                .HasMaxLength(160)
                .IsRequired();

            entity.Property(user => user.Perfil)
                .HasMaxLength(40)
                .IsRequired();

            entity.Property(user => user.IdentificadorFuncionario)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(user => user.EmailRecuperacao)
                .HasMaxLength(256);

            entity.Property(user => user.Crp)
                .HasMaxLength(20);
        });

        builder.Entity<UserLoginIdentifier>(entity =>
        {
            entity.ToTable("UserLoginIdentifiers");

            entity.HasIndex(identifier => identifier.Identificador)
                .IsUnique();

            entity.HasIndex(identifier => identifier.UserId);

            entity.Property(identifier => identifier.UserId)
                .HasMaxLength(80)
                .IsRequired();

            entity.Property(identifier => identifier.Identificador)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(identifier => identifier.Tipo)
                .HasMaxLength(20)
                .IsRequired();

            entity.HasOne(identifier => identifier.User)
                .WithMany(user => user.LoginIdentifiers)
                .HasForeignKey(identifier => identifier.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<FuncionarioConvite>(entity =>
        {
            entity.ToTable("FuncionariosConvites");

            entity.HasIndex(convite => convite.CodigoHash)
                .IsUnique();

            entity.HasIndex(convite => convite.Email);

            entity.Property(convite => convite.Cress)
                .HasMaxLength(60);

            entity.Property(convite => convite.NomeCompleto)
                .HasMaxLength(160)
                .IsRequired();

            entity.Property(convite => convite.Email)
                .HasMaxLength(256)
                .IsRequired();

            entity.Property(convite => convite.Perfil)
                .HasMaxLength(40)
                .IsRequired();

            entity.Property(convite => convite.IdentificadorFuncionario)
                .HasMaxLength(20)
                .IsRequired();

            entity.HasIndex(convite => convite.IdentificadorFuncionario);

            entity.Property(convite => convite.Crp)
                .HasMaxLength(20);

            entity.Property(convite => convite.CodigoHash)
                .HasMaxLength(128)
                .IsRequired();
        });

        builder.Entity<EquipeConvite>(entity =>
        {
            entity.ToTable("EquipeConvites");

            entity.HasIndex(convite => convite.CodigoEquipe)
                .IsUnique();

            entity.HasIndex(convite => convite.CodigoAtivacaoHash)
                .IsUnique();

            entity.HasIndex(convite => convite.Status);

            entity.Property(convite => convite.CodigoEquipe)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(convite => convite.CodigoAtivacaoHash)
                .HasMaxLength(128)
                .IsRequired();

            entity.Property(convite => convite.Status)
                .HasMaxLength(40)
                .IsRequired();

            entity.Property(convite => convite.CriadoPorUserId)
                .HasMaxLength(80);

            entity.Property(convite => convite.UsadoPorUserId)
                .HasMaxLength(80);

            entity.Property(convite => convite.NomeInformado)
                .HasMaxLength(160);

            entity.Property(convite => convite.PapelEquipe)
                .HasMaxLength(40)
                .IsRequired();

            entity.Property(convite => convite.FluxoTrabalho)
                .HasMaxLength(40)
                .IsRequired();

            entity.Property(convite => convite.Observacao)
                .HasMaxLength(500);
        });

        builder.Entity<EquipeMembro>(entity =>
        {
            entity.ToTable("EquipeMembros");

            entity.HasIndex(membro => membro.UserId)
                .IsUnique();

            entity.HasIndex(membro => membro.CodigoEquipe)
                .IsUnique();

            entity.Property(membro => membro.UserId)
                .HasMaxLength(80)
                .IsRequired();

            entity.Property(membro => membro.CodigoEquipe)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(membro => membro.Nome)
                .HasMaxLength(160)
                .IsRequired();

            entity.Property(membro => membro.PapelEquipe)
                .HasMaxLength(40)
                .IsRequired();

            entity.Property(membro => membro.FluxoTrabalho)
                .HasMaxLength(40)
                .IsRequired();

            entity.Property(membro => membro.GitHubUsername)
                .HasMaxLength(80);

            entity.Property(membro => membro.GitHubId)
                .HasMaxLength(80);

            entity.Property(membro => membro.ForkUrl)
                .HasMaxLength(300);
        });

        builder.Entity<EquipeSenhaReset>(entity =>
        {
            entity.ToTable("EquipeSenhaResets");

            entity.HasIndex(reset => reset.CodigoHash)
                .IsUnique();

            entity.HasIndex(reset => reset.CodigoEquipe);
            entity.HasIndex(reset => reset.ExpiraEm);

            entity.Property(reset => reset.CodigoEquipe)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(reset => reset.CodigoHash)
                .HasMaxLength(128)
                .IsRequired();

            entity.Property(reset => reset.GeradoPorUserId)
                .HasMaxLength(80)
                .IsRequired();
        });

        builder.Entity<AuditoriaEvento>(entity =>
        {
            entity.ToTable("AuditoriaEventos");

            entity.HasIndex(evento => evento.CriadoEm);
            entity.HasIndex(evento => evento.UsuarioId);
            entity.HasIndex(evento => evento.EntidadeId);

            entity.Property(evento => evento.UsuarioId).HasMaxLength(80);
            entity.Property(evento => evento.IdentificadorFuncionario).HasMaxLength(20);
            entity.Property(evento => evento.NomeFuncionario).HasMaxLength(160);
            entity.Property(evento => evento.PerfilFuncionario).HasMaxLength(40);
            entity.Property(evento => evento.Escopo).HasMaxLength(20).IsRequired();
            entity.HasIndex(evento => evento.Escopo);
            entity.Property(evento => evento.Acao).HasMaxLength(80).IsRequired();
            entity.Property(evento => evento.Entidade).HasMaxLength(80).IsRequired();
            entity.Property(evento => evento.EntidadeId).HasMaxLength(80);
            entity.Property(evento => evento.Descricao).HasMaxLength(500).IsRequired();
            entity.Property(evento => evento.IpOrigem).HasMaxLength(80);
            entity.Property(evento => evento.UserAgent).HasMaxLength(500);
        });

        builder.Entity<EmailEvento>(entity =>
        {
            entity.ToTable("EmailEventos");

            entity.HasIndex(evento => evento.CriadoEm);
            entity.HasIndex(evento => evento.Destinatario);
            entity.HasIndex(evento => evento.Tipo);
            entity.HasIndex(evento => evento.Status);

            entity.Property(evento => evento.Destinatario).HasMaxLength(256).IsRequired();
            entity.Property(evento => evento.Assunto).HasMaxLength(200).IsRequired();
            entity.Property(evento => evento.Tipo).HasMaxLength(80).IsRequired();
            entity.Property(evento => evento.Status).HasMaxLength(40).IsRequired();
            entity.Property(evento => evento.Erro).HasMaxLength(500);
        });

        builder.Entity<PasskeyCredential>(entity =>
        {
            entity.ToTable("PasskeyCredentials");

            entity.HasIndex(c => c.CredentialId).IsUnique();
            entity.HasIndex(c => c.UserId);

            entity.Property(c => c.UserId)
                .HasMaxLength(80)
                .IsRequired();

            entity.Property(c => c.NomeDispositivo)
                .HasMaxLength(120);

            entity.Property(c => c.Transports)
                .HasMaxLength(200);

            entity.Property(c => c.RpId)
                .HasMaxLength(253)
                .IsRequired();

            entity.Property(c => c.Origin)
                .HasMaxLength(253);

            entity.Property(c => c.CreatedEnvironment)
                .HasMaxLength(40);

            entity.HasOne(c => c.User)
                .WithMany(u => u.PasskeyCredentials)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<PasskeyChallenge>(entity =>
        {
            entity.ToTable("PasskeyChallenges");

            entity.HasIndex(c => c.ChallengeId).IsUnique();
            entity.HasIndex(c => c.ExpiracaoEm);

            entity.Property(c => c.ChallengeId)
                .HasMaxLength(80)
                .IsRequired();

            entity.Property(c => c.Tipo)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(c => c.UserId)
                .HasMaxLength(80);

            entity.Property(c => c.ContextoPerfil)
                .HasMaxLength(20);

            entity.Property(c => c.ContextoIdentificador)
                .HasMaxLength(20);

            entity.Property(c => c.OptionsJson)
                .IsRequired();
        });

        builder.Entity<PasskeyReconfirmacao>(entity =>
        {
            entity.ToTable("PasskeyReconfirmacoes");

            entity.HasIndex(r => r.ReconfirmacaoId).IsUnique();
            entity.HasIndex(r => r.ExpiracaoEm);

            entity.Property(r => r.ReconfirmacaoId)
                .HasMaxLength(80)
                .IsRequired();

            entity.Property(r => r.UserId)
                .HasMaxLength(80)
                .IsRequired();
        });
        builder.Entity<RecuperacaoSegurancaToken>(entity =>
        {
            entity.ToTable("RecuperacaoSegurancaTokens");
            entity.HasIndex(t => t.TokenHash).IsUnique();
            entity.HasIndex(t => t.FuncionarioId);
            entity.HasIndex(t => t.ExpiraEm);

            entity.Property(t => t.TokenHash).IsRequired().HasMaxLength(256);
            entity.Property(t => t.Tipo).IsRequired().HasMaxLength(50);
            entity.Property(t => t.EmailDestino).HasMaxLength(256);
        });

        builder.Entity<TermoSigiloAceite>(entity =>
        {
            entity.ToTable("TermoSigiloAceites");
            entity.HasIndex(t => new { t.UserId, t.VersaoTermo });
            entity.HasIndex(t => t.AceitoEm);

            entity.Property(t => t.UserId).IsRequired().HasMaxLength(450);
            entity.Property(t => t.IdentificadorFuncionario).IsRequired().HasMaxLength(80);
            entity.Property(t => t.Perfil).IsRequired().HasMaxLength(50);
            entity.Property(t => t.VersaoTermo).IsRequired().HasMaxLength(40);
            entity.Property(t => t.HashTermo).IsRequired().HasMaxLength(128);
            entity.Property(t => t.NomeAssinado).IsRequired().HasMaxLength(256);
            entity.Property(t => t.EnderecoIp).HasMaxLength(64);
            entity.Property(t => t.UserAgent).HasMaxLength(512);

            // Sem cascata: o registro do aceite é prova e não pode sumir junto com a conta.
            entity.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Assistida>(entity =>
        {
            entity.Property(a => a.AtualizadoEm).IsConcurrencyToken();
            entity.ToTable("Assistidas");
            entity.HasIndex(a => a.Cpf).IsUnique();
            entity.HasIndex(a => a.Nome);
            entity.HasIndex(a => a.EncaminhadaJuridicoEm);
            entity.HasIndex(a => a.EncaminhadaPsicologiaEm);
            entity.HasIndex(a => a.EncaminhadaAssistenciaSocialEm);

            entity.Property(a => a.Nome).IsRequired().HasMaxLength(160);
            entity.Property(a => a.Cpf).IsRequired().HasMaxLength(11);
            entity.Property(a => a.Telefone).HasMaxLength(20);
            entity.Property(a => a.ContatoSeguro).IsRequired().HasMaxLength(20);
            entity.Property(a => a.ContatoSeguroObservacao).HasMaxLength(300);
            entity.Property(a => a.Email).HasMaxLength(256);
            entity.Property(a => a.Cep).HasMaxLength(8);
            entity.Property(a => a.Endereco).HasMaxLength(200);
            entity.Property(a => a.EnderecoNumero).HasMaxLength(60);
            entity.Property(a => a.Bairro).HasMaxLength(120);
            entity.Property(a => a.Cidade).HasMaxLength(120);
            entity.Property(a => a.Uf).HasMaxLength(2);
            entity.Property(a => a.Direcionamento).HasMaxLength(60);
            entity.Property(a => a.Observacoes).HasMaxLength(1000);
            entity.Property(a => a.Origem).IsRequired().HasMaxLength(20);
            entity.Property(a => a.CadastradaPorUserId).IsRequired().HasMaxLength(450);
            entity.Property(a => a.CadastradaPorIdentificador).IsRequired().HasMaxLength(80);
            entity.Property(a => a.CadastradaPorNome).IsRequired().HasMaxLength(160);
            entity.Property(a => a.CadastradaPorEmail).HasMaxLength(256);
            entity.Property(a => a.MotivoRestricao).HasMaxLength(40);
            entity.Property(a => a.RestricaoAlteradaPorIdentificador).HasMaxLength(80);
            entity.Property(a => a.JuridicoAgendadoPorIdentificador).HasMaxLength(80);
            entity.Property(a => a.JuridicoMotivoCancelamento).HasMaxLength(500);
            entity.Property(a => a.JuridicoCanceladoPorIdentificador).HasMaxLength(80);
        });

        builder.Entity<CasoJuridico>(entity =>
        {
            entity.ToTable("CasosJuridicos");
            entity.HasIndex(c => c.AssistidaId).IsUnique();
            entity.Property(c => c.Visibilidade).IsRequired().HasMaxLength(20);
            entity.Property(c => c.Situacao).IsRequired().HasMaxLength(30);

            // Restrict: o histórico jurídico nunca some junto com o cadastro.
            entity.HasOne(c => c.Assistida)
                .WithMany()
                .HasForeignKey(c => c.AssistidaId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CasoJuridicoResponsavel>(entity =>
        {
            entity.ToTable("CasosJuridicosResponsaveis");
            entity.HasIndex(r => new { r.CasoJuridicoId, r.UserId }).IsUnique();
            entity.HasIndex(r => r.UserId);
            entity.Property(r => r.UserId).IsRequired().HasMaxLength(450);
            entity.Property(r => r.Identificador).IsRequired().HasMaxLength(80);
            entity.Property(r => r.Nome).IsRequired().HasMaxLength(160);
            entity.Property(r => r.AtribuidoPorIdentificador).IsRequired().HasMaxLength(80);

            entity.HasOne(r => r.Caso)
                .WithMany(c => c.Responsaveis)
                .HasForeignKey(r => r.CasoJuridicoId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AtendimentoJuridico>(entity =>
        {
            entity.ToTable("AtendimentosJuridicos");
            entity.HasIndex(a => a.Protocolo).IsUnique();
            entity.HasIndex(a => new { a.Ano, a.Sequencial }).IsUnique();
            entity.HasIndex(a => a.CriadoEm);
            entity.Property(a => a.Protocolo).IsRequired().HasMaxLength(20);
            entity.Property(a => a.ProfissionalUserId).IsRequired().HasMaxLength(450);
            entity.Property(a => a.ProfissionalIdentificador).IsRequired().HasMaxLength(80);
            entity.Property(a => a.ProfissionalNome).IsRequired().HasMaxLength(160);
            entity.Property(a => a.TipoDemanda).IsRequired().HasMaxLength(40);
            entity.Property(a => a.TipoDemandaOutro).HasMaxLength(120);
            entity.Property(a => a.NumeroProcesso).HasMaxLength(40);
            entity.Property(a => a.Vara).HasMaxLength(120);
            entity.Property(a => a.Encaminhamentos).HasMaxLength(200);
            entity.Property(a => a.EncaminhamentoOutro).HasMaxLength(120);
            entity.Property(a => a.Relato).IsRequired().HasMaxLength(5000);
            entity.Property(a => a.ProximoPasso).HasMaxLength(500);
            entity.Property(a => a.Situacao).IsRequired().HasMaxLength(30);

            entity.HasOne(a => a.Caso)
                .WithMany(c => c.Atendimentos)
                .HasForeignKey(a => a.CasoJuridicoId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AtendimentoJuridicoAdendo>(entity =>
        {
            entity.ToTable("AtendimentosJuridicosAdendos");
            entity.Property(a => a.Texto).IsRequired().HasMaxLength(2000);
            entity.Property(a => a.AutorUserId).IsRequired().HasMaxLength(450);
            entity.Property(a => a.AutorIdentificador).IsRequired().HasMaxLength(80);
            entity.Property(a => a.AutorNome).IsRequired().HasMaxLength(160);

            entity.HasOne(a => a.Atendimento)
                .WithMany(a => a.Adendos)
                .HasForeignKey(a => a.AtendimentoJuridicoId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<CasoJuridicoAcessoEmergencia>(entity =>
        {
            entity.ToTable("CasosJuridicosAcessosEmergencia");
            entity.HasIndex(a => new { a.CasoJuridicoId, a.UserId });
            entity.Property(a => a.UserId).IsRequired().HasMaxLength(450);
            entity.Property(a => a.Identificador).IsRequired().HasMaxLength(80);
            entity.Property(a => a.Nome).IsRequired().HasMaxLength(160);
            entity.Property(a => a.Motivo).IsRequired().HasMaxLength(500);

            entity.HasOne(a => a.Caso)
                .WithMany()
                .HasForeignKey(a => a.CasoJuridicoId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Curso>(entity =>
        {
            entity.ToTable("Cursos");
            entity.HasIndex(c => c.Nome);
            entity.Property(c => c.Nome).IsRequired().HasMaxLength(120);
        });

        builder.Entity<ProfessorCurso>(entity =>
        {
            entity.ToTable("ProfessoresCursos");
            entity.HasIndex(p => new { p.UserId, p.CursoId }).IsUnique();
            entity.Property(p => p.UserId).IsRequired().HasMaxLength(450);
            entity.HasOne(p => p.Curso).WithMany().HasForeignKey(p => p.CursoId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AssistidaCurso>(entity =>
        {
            entity.ToTable("AssistidasCursos");
            entity.HasIndex(a => new { a.AssistidaId, a.CursoId }).IsUnique();
            entity.HasIndex(a => a.CursoId);
            entity.HasOne(a => a.Assistida).WithMany(a => a.Cursos).HasForeignKey(a => a.AssistidaId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(a => a.Curso).WithMany().HasForeignKey(a => a.CursoId).OnDelete(DeleteBehavior.Restrict);
            entity.Property(a => a.Situacao).IsRequired().HasMaxLength(20).HasDefaultValue(AssistidaCursoSituacao.Cursando);
            entity.Property(a => a.MotivoSaida).HasMaxLength(300);
            entity.Property(a => a.SituacaoAlteradaPorIdentificador).HasMaxLength(80);
        });

        builder.Entity<PlanoAula>(entity =>
        {
            entity.ToTable("PlanosAula");
            entity.HasIndex(p => new { p.CursoId, p.Data });
            entity.Property(p => p.Tema).IsRequired().HasMaxLength(200);
            entity.Property(p => p.AtividadesJson).IsRequired().HasMaxLength(4000);
            entity.Property(p => p.Observacoes).HasMaxLength(2000);
            entity.Property(p => p.Origem).IsRequired().HasMaxLength(30);
            entity.Property(p => p.CriadoPorUserId).IsRequired().HasMaxLength(450);
            entity.Property(p => p.CriadoPorIdentificador).IsRequired().HasMaxLength(80);
            entity.HasOne(p => p.Curso).WithMany().HasForeignKey(p => p.CursoId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Chamada>(entity =>
        {
            entity.ToTable("Chamadas");
            entity.HasIndex(c => new { c.CursoId, c.Data }).IsUnique();
            entity.Property(c => c.Tema).HasMaxLength(200);
            entity.Property(c => c.AtividadesJson).IsRequired().HasMaxLength(4000);
            entity.Property(c => c.RegistradaPorUserId).IsRequired().HasMaxLength(450);
            entity.Property(c => c.RegistradaPorIdentificador).IsRequired().HasMaxLength(80);
            entity.Property(c => c.RegistradaPorNome).IsRequired().HasMaxLength(160);
            entity.HasOne(c => c.Curso).WithMany().HasForeignKey(c => c.CursoId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ChamadaRegistro>(entity =>
        {
            entity.ToTable("ChamadasRegistros");
            entity.HasIndex(r => new { r.ChamadaId, r.AssistidaId }).IsUnique();
            entity.Property(r => r.Status).HasMaxLength(20);
            entity.Property(r => r.Observacao).HasMaxLength(300);
            entity.HasOne(r => r.Chamada).WithMany(c => c.Registros).HasForeignKey(r => r.ChamadaId).OnDelete(DeleteBehavior.Cascade);
        });

        ConfigurarAgenda(builder);

        builder.Entity<ProntuarioPsicologico>(entity =>
        {
            entity.ToTable("ProntuariosPsicologicos");
            entity.HasIndex(p => p.AssistidaId).IsUnique();
            entity.HasIndex(p => p.Numero).IsUnique();
            entity.HasIndex(p => new { p.Ano, p.Sequencial }).IsUnique();
            entity.Property(p => p.Numero).IsRequired().HasMaxLength(20);
            entity.Property(p => p.Visibilidade).IsRequired().HasMaxLength(20);
            entity.Property(p => p.Situacao).IsRequired().HasMaxLength(30);
            entity.Property(p => p.MotivoEncerramento).HasMaxLength(40);
            entity.Property(p => p.RiscoAtual).HasMaxLength(20);
            entity.Property(p => p.ConsentimentoPorIdentificador).HasMaxLength(80);

            // Restrict: o prontuário psicológico tem guarda obrigatória e nunca some com o cadastro.
            entity.HasOne(p => p.Assistida)
                .WithMany()
                .HasForeignKey(p => p.AssistidaId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ProntuarioPsicologicoResponsavel>(entity =>
        {
            entity.ToTable("ProntuariosPsicologicosResponsaveis");
            entity.HasIndex(r => new { r.ProntuarioPsicologicoId, r.UserId }).IsUnique();
            entity.HasIndex(r => r.UserId);
            entity.Property(r => r.UserId).IsRequired().HasMaxLength(450);
            entity.Property(r => r.Identificador).IsRequired().HasMaxLength(80);
            entity.Property(r => r.Nome).IsRequired().HasMaxLength(160);
            entity.Property(r => r.Crp).HasMaxLength(20);
            entity.Property(r => r.AtribuidoPorIdentificador).IsRequired().HasMaxLength(80);

            entity.HasOne(r => r.Prontuario)
                .WithMany(p => p.Responsaveis)
                .HasForeignKey(r => r.ProntuarioPsicologicoId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<SessaoPsicologica>(entity =>
        {
            entity.ToTable("SessoesPsicologicas");
            entity.HasIndex(s => new { s.ProntuarioPsicologicoId, s.Numero }).IsUnique();
            entity.HasIndex(s => s.CriadoEm);
            entity.Property(s => s.ProfissionalUserId).IsRequired().HasMaxLength(450);
            entity.Property(s => s.ProfissionalIdentificador).IsRequired().HasMaxLength(80);
            entity.Property(s => s.ProfissionalNome).IsRequired().HasMaxLength(160);
            entity.Property(s => s.ProfissionalCrp).HasMaxLength(20);
            entity.Property(s => s.TipoAtendimento).IsRequired().HasMaxLength(30);
            entity.Property(s => s.Presenca).IsRequired().HasMaxLength(30);
            entity.Property(s => s.Modalidade).HasMaxLength(20);
            entity.Property(s => s.Demanda).HasMaxLength(500);
            entity.Property(s => s.Evolucao).HasMaxLength(5000);
            entity.Property(s => s.Plano).HasMaxLength(1000);
            entity.Property(s => s.Risco).HasMaxLength(20);
            entity.Property(s => s.EncaminhamentosExternos).HasMaxLength(200);
            entity.Property(s => s.EncaminhamentoExternoOutro).HasMaxLength(120);

            entity.HasOne(s => s.Prontuario)
                .WithMany(p => p.Sessoes)
                .HasForeignKey(s => s.ProntuarioPsicologicoId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<SessaoPsicologicaAdendo>(entity =>
        {
            entity.ToTable("SessoesPsicologicasAdendos");
            entity.Property(a => a.Texto).IsRequired().HasMaxLength(2000);
            entity.Property(a => a.AutorUserId).IsRequired().HasMaxLength(450);
            entity.Property(a => a.AutorIdentificador).IsRequired().HasMaxLength(80);
            entity.Property(a => a.AutorNome).IsRequired().HasMaxLength(160);

            entity.HasOne(a => a.Sessao)
                .WithMany(s => s.Adendos)
                .HasForeignKey(a => a.SessaoPsicologicaId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ProntuarioPsicologicoAcessoEmergencia>(entity =>
        {
            entity.ToTable("ProntuariosPsicologicosAcessosEmergencia");
            entity.HasIndex(a => new { a.ProntuarioPsicologicoId, a.UserId });
            entity.Property(a => a.UserId).IsRequired().HasMaxLength(450);
            entity.Property(a => a.Identificador).IsRequired().HasMaxLength(80);
            entity.Property(a => a.Nome).IsRequired().HasMaxLength(160);
            entity.Property(a => a.Motivo).IsRequired().HasMaxLength(500);

            entity.HasOne(a => a.Prontuario)
                .WithMany()
                .HasForeignKey(a => a.ProntuarioPsicologicoId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ProntuarioSocial>(entity =>
        {
            entity.ToTable("ProntuariosSociais");
            entity.HasIndex(p => p.AssistidaId).IsUnique();
            entity.HasIndex(p => p.Numero).IsUnique();
            entity.HasIndex(p => new { p.Ano, p.Sequencial }).IsUnique();
            entity.Property(p => p.Numero).IsRequired().HasMaxLength(20);
            entity.Property(p => p.Visibilidade).IsRequired().HasMaxLength(20);
            entity.Property(p => p.Situacao).IsRequired().HasMaxLength(30);
            entity.Property(p => p.MotivoEncerramento).HasMaxLength(40);
            entity.Property(p => p.VulnerabilidadesAtuais).HasMaxLength(200);

            // Restrict: o prontuário social nunca some junto com o cadastro.
            entity.HasOne(p => p.Assistida)
                .WithMany()
                .HasForeignKey(p => p.AssistidaId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ProntuarioSocialResponsavel>(entity =>
        {
            entity.ToTable("ProntuariosSociaisResponsaveis");
            entity.HasIndex(r => new { r.ProntuarioSocialId, r.UserId }).IsUnique();
            entity.HasIndex(r => r.UserId);
            entity.Property(r => r.Cress).HasMaxLength(60);
            entity.Property(r => r.UserId).IsRequired().HasMaxLength(450);
            entity.Property(r => r.Identificador).IsRequired().HasMaxLength(80);
            entity.Property(r => r.Nome).IsRequired().HasMaxLength(160);
            entity.Property(r => r.AtribuidoPorIdentificador).IsRequired().HasMaxLength(80);

            entity.HasOne(r => r.Prontuario)
                .WithMany(p => p.Responsaveis)
                .HasForeignKey(r => r.ProntuarioSocialId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AtendimentoSocial>(entity =>
        {
            entity.ToTable("AtendimentosSociais");
            entity.HasIndex(a => new { a.ProntuarioSocialId, a.Numero }).IsUnique();
            entity.HasIndex(a => a.RealizadoEm);
            entity.Property(a => a.ProfissionalUserId).IsRequired().HasMaxLength(450);
            entity.Property(a => a.ProfissionalIdentificador).IsRequired().HasMaxLength(80);
            entity.Property(a => a.ProfissionalNome).IsRequired().HasMaxLength(160);
            entity.Property(a => a.ProfissionalCress).HasMaxLength(60);
            entity.Property(a => a.Tipo).IsRequired().HasMaxLength(30);
            entity.Property(a => a.TipoOutro).HasMaxLength(120);
            entity.Property(a => a.Relato).IsRequired().HasMaxLength(5000);
            entity.Property(a => a.Providencias).HasMaxLength(1000);

            entity.HasOne(a => a.Prontuario)
                .WithMany(p => p.Atendimentos)
                .HasForeignKey(a => a.ProntuarioSocialId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AtendimentoSocialAdendo>(entity =>
        {
            entity.ToTable("AtendimentosSociaisAdendos");
            entity.Property(a => a.Texto).IsRequired().HasMaxLength(2000);
            entity.Property(a => a.AutorUserId).IsRequired().HasMaxLength(450);
            entity.Property(a => a.AutorIdentificador).IsRequired().HasMaxLength(80);
            entity.Property(a => a.AutorNome).IsRequired().HasMaxLength(160);

            entity.HasOne(a => a.Atendimento)
                .WithMany(a => a.Adendos)
                .HasForeignKey(a => a.AtendimentoSocialId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<EstudoSocial>(entity =>
        {
            entity.ToTable("EstudosSociais");
            entity.HasIndex(e => new { e.ProntuarioSocialId, e.Versao }).IsUnique();
            entity.Property(e => e.ComposicaoFamiliar).HasMaxLength(1000);
            entity.Property(e => e.DependentesJson).IsRequired().HasMaxLength(2000);
            entity.Property(e => e.FaixaRenda).HasMaxLength(30);
            entity.Property(e => e.SituacaoTrabalho).HasMaxLength(30);
            entity.Property(e => e.Moradia).HasMaxLength(30);
            entity.Property(e => e.Escolaridade).HasMaxLength(30);
            entity.Property(e => e.CadUnico).HasMaxLength(10);
            entity.Property(e => e.Nis).HasMaxLength(11);
            entity.Property(e => e.Beneficios).HasMaxLength(200);
            entity.Property(e => e.BeneficioOutro).HasMaxLength(120);
            entity.Property(e => e.RedeApoio).HasMaxLength(1000);
            entity.Property(e => e.Vulnerabilidades).HasMaxLength(200);
            entity.Property(e => e.Observacoes).HasMaxLength(2000);
            entity.Property(e => e.ProfissionalUserId).IsRequired().HasMaxLength(450);
            entity.Property(e => e.ProfissionalIdentificador).IsRequired().HasMaxLength(80);
            entity.Property(e => e.ProfissionalNome).IsRequired().HasMaxLength(160);

            entity.HasOne(e => e.Prontuario)
                .WithMany(p => p.Estudos)
                .HasForeignKey(e => e.ProntuarioSocialId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<EncaminhamentoRede>(entity =>
        {
            entity.ToTable("EncaminhamentosRede");
            entity.HasIndex(e => e.Data);
            entity.Property(e => e.Destino).IsRequired().HasMaxLength(30);
            entity.Property(e => e.DestinoOutro).HasMaxLength(120);
            entity.Property(e => e.Motivo).IsRequired().HasMaxLength(1000);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(30);
            entity.Property(e => e.ObservacaoStatus).HasMaxLength(500);
            entity.Property(e => e.StatusAtualizadoPorIdentificador).HasMaxLength(80);
            entity.Property(e => e.ProfissionalUserId).IsRequired().HasMaxLength(450);
            entity.Property(e => e.ProfissionalIdentificador).IsRequired().HasMaxLength(80);
            entity.Property(e => e.ProfissionalNome).IsRequired().HasMaxLength(160);

            entity.HasOne(e => e.Prontuario)
                .WithMany(p => p.EncaminhamentosRede)
                .HasForeignKey(e => e.ProntuarioSocialId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<MetaAcompanhamentoSocial>(entity =>
        {
            entity.ToTable("MetasAcompanhamentoSocial");
            entity.Property(m => m.Descricao).IsRequired().HasMaxLength(500);
            entity.Property(m => m.Situacao).IsRequired().HasMaxLength(20);
            entity.Property(m => m.CriadaPorUserId).IsRequired().HasMaxLength(450);
            entity.Property(m => m.CriadaPorIdentificador).IsRequired().HasMaxLength(80);
            entity.Property(m => m.CriadaPorNome).IsRequired().HasMaxLength(160);
            entity.Property(m => m.AtualizadaPorIdentificador).HasMaxLength(80);

            entity.HasOne(m => m.Prontuario)
                .WithMany(p => p.Metas)
                .HasForeignKey(m => m.ProntuarioSocialId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AnexoSocial>(entity =>
        {
            entity.ToTable("AnexosSociais", tabela => tabela.HasCheckConstraint("CK_AnexosSociais_Vinculo",
                """("ProntuarioSocialId" IS NOT NULL AND "AssistidaId" IS NULL) OR ("ProntuarioSocialId" IS NULL AND "AtendimentoSocialId" IS NULL AND "AssistidaId" IS NOT NULL)"""));
            entity.HasIndex(a => a.ProntuarioSocialId);
            entity.Property(a => a.Tipo).IsRequired().HasMaxLength(30);
            entity.Property(a => a.Descricao).HasMaxLength(200);
            entity.Property(a => a.NomeArquivo).IsRequired().HasMaxLength(160);
            entity.Property(a => a.ContentType).IsRequired().HasMaxLength(40);
            entity.Property(a => a.Sha256).IsRequired().HasMaxLength(64);
            entity.Property(a => a.Visibilidade).IsRequired().HasMaxLength(20);
            entity.Property(a => a.AutorUserId).IsRequired().HasMaxLength(450);
            entity.Property(a => a.AutorIdentificador).IsRequired().HasMaxLength(80);
            entity.Property(a => a.AutorNome).IsRequired().HasMaxLength(160);
            entity.Property(a => a.ExcluidoPorIdentificador).HasMaxLength(80);
            entity.Property(a => a.MotivoExclusao).HasMaxLength(500);

            entity.HasOne(a => a.Prontuario)
                .WithMany(p => p.Anexos)
                .HasForeignKey(a => a.ProntuarioSocialId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Atendimento)
                .WithMany()
                .HasForeignKey(a => a.AtendimentoSocialId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Assistida)
                .WithMany()
                .HasForeignKey(a => a.AssistidaId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AnexoSocialConteudo>(entity =>
        {
            entity.ToTable("AnexosSociaisConteudos");
            entity.HasIndex(c => c.AnexoSocialId).IsUnique();
            entity.Property(c => c.Dados).IsRequired();

            entity.HasOne(c => c.Anexo)
                .WithOne(a => a.Conteudo)
                .HasForeignKey<AnexoSocialConteudo>(c => c.AnexoSocialId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ProntuarioSocialAcessoEmergencia>(entity =>
        {
            entity.ToTable("ProntuariosSociaisAcessosEmergencia");
            entity.HasIndex(a => new { a.ProntuarioSocialId, a.UserId });
            entity.Property(a => a.UserId).IsRequired().HasMaxLength(450);
            entity.Property(a => a.Identificador).IsRequired().HasMaxLength(80);
            entity.Property(a => a.Nome).IsRequired().HasMaxLength(160);
            entity.Property(a => a.Motivo).IsRequired().HasMaxLength(500);

            entity.HasOne(a => a.Prontuario)
                .WithMany()
                .HasForeignKey(a => a.ProntuarioSocialId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // O sistema grava tudo em UTC, mas o SQLite devolve as datas sem fuso.
        // Marca como UTC na leitura para a API responder com "Z" e o navegador
        // mostrar o horário local correto.
        var utcConverter = new ValueConverter<DateTime, DateTime>(
            valor => valor,
            valor => DateTime.SpecifyKind(valor, DateTimeKind.Utc));
        var utcNullableConverter = new ValueConverter<DateTime?, DateTime?>(
            valor => valor,
            valor => valor.HasValue ? DateTime.SpecifyKind(valor.Value, DateTimeKind.Utc) : valor);

        foreach (var entityType in builder.Model.GetEntityTypes())
        {
            foreach (var property in entityType.GetProperties())
            {
                if (property.ClrType == typeof(DateTime))
                {
                    property.SetValueConverter(utcConverter);
                }
                else if (property.ClrType == typeof(DateTime?))
                {
                    property.SetValueConverter(utcNullableConverter);
                }
            }
        }
    }

    private static void ConfigurarAgenda(ModelBuilder builder)
    {
        builder.Entity<AgendaAgendamento>(entity =>
        {
            entity.ToTable("AgendaAgendamentos");
            entity.HasIndex(a => new { a.ResponsavelUserId, a.InicioUtc });
            entity.HasIndex(a => new { a.AssistidaId, a.InicioUtc });
            entity.Property(a => a.Area).IsRequired().HasMaxLength(30);
            entity.Property(a => a.Tipo).IsRequired().HasMaxLength(40);
            entity.Property(a => a.ResponsavelUserId).IsRequired().HasMaxLength(450);
            entity.Property(a => a.Situacao).IsRequired().HasMaxLength(30);
            entity.Property(a => a.Observacao).HasMaxLength(300);
            entity.Property(a => a.ChegadaEstado).HasMaxLength(20);
            entity.Property(a => a.ChegadaMarcadaPorIdentificador).HasMaxLength(80);
            entity.Property(a => a.Justificativa).HasMaxLength(300);
            entity.Property(a => a.ExcecaoMotivo).HasMaxLength(300);
            entity.Property(a => a.ExcecaoPorIdentificador).HasMaxLength(80);
            entity.Property(a => a.CriadoPorUserId).IsRequired().HasMaxLength(450);
            entity.Property(a => a.CriadoPorIdentificador).IsRequired().HasMaxLength(80);
            entity.HasOne(a => a.Assistida).WithMany().HasForeignKey(a => a.AssistidaId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AgendaAgendamentoHistorico>(entity =>
        {
            entity.ToTable("AgendaAgendamentosHistorico");
            entity.Property(h => h.Texto).IsRequired().HasMaxLength(400);
            entity.Property(h => h.PorIdentificador).IsRequired().HasMaxLength(80);
            entity.HasOne(h => h.Agendamento).WithMany(a => a.Historico).HasForeignKey(h => h.AgendaAgendamentoId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AgendaCompromisso>(entity =>
        {
            entity.ToTable("AgendaCompromissos");
            entity.HasIndex(c => new { c.DonoUserId, c.InicioUtc });
            entity.HasIndex(c => c.InicioUtc);
            entity.Property(c => c.Tipo).IsRequired().HasMaxLength(30);
            entity.Property(c => c.Titulo).IsRequired().HasMaxLength(160);
            entity.Property(c => c.DonoUserId).IsRequired().HasMaxLength(450);
            entity.Property(c => c.RegistradoPorUserId).IsRequired().HasMaxLength(450);
            entity.Property(c => c.Local).HasMaxLength(160);
            entity.Property(c => c.OrigemArea).HasMaxLength(30);
            entity.Property(c => c.Visibilidade).IsRequired().HasMaxLength(20);
            entity.Property(c => c.SituacaoAusencia).HasMaxLength(20);
            entity.Property(c => c.AusenciaConfirmadaPorIdentificador).HasMaxLength(80);
            entity.Property(c => c.Situacao).IsRequired().HasMaxLength(20);
            entity.Property(c => c.SerieId).HasMaxLength(40);
            entity.Property(c => c.Justificativa).HasMaxLength(300);
            entity.Property(c => c.ExcecaoMotivo).HasMaxLength(300);
            entity.Property(c => c.ExcecaoPorIdentificador).HasMaxLength(80);
            entity.Property(c => c.Comunicacao).HasMaxLength(20);
        });

        builder.Entity<AgendaCompromissoPessoa>(entity =>
        {
            entity.ToTable("AgendaCompromissosPessoas");
            entity.HasIndex(p => new { p.AgendaCompromissoId, p.UserId }).IsUnique();
            entity.HasIndex(p => p.UserId);
            entity.Property(p => p.UserId).IsRequired().HasMaxLength(450);
            entity.Property(p => p.Papel).IsRequired().HasMaxLength(20);
            entity.HasOne(p => p.Compromisso).WithMany(c => c.Pessoas).HasForeignKey(p => p.AgendaCompromissoId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AgendaDiaEspecial>(entity =>
        {
            entity.ToTable("AgendaDiasEspeciais");
            entity.HasIndex(d => d.Data);
            entity.Property(d => d.Tipo).IsRequired().HasMaxLength(20);
            entity.Property(d => d.Funcionamento).IsRequired().HasMaxLength(20).HasDefaultValue(AgendaFuncionamento.Normal);
            entity.Property(d => d.Titulo).IsRequired().HasMaxLength(160);
            entity.Property(d => d.Nota).HasMaxLength(300);
            entity.Property(d => d.ReabertaMotivo).HasMaxLength(300);
            entity.Property(d => d.ReabertaPorIdentificador).HasMaxLength(80);
            entity.Property(d => d.CriadoPorIdentificador).IsRequired().HasMaxLength(80);
        });

        builder.Entity<CursoHorario>(entity =>
        {
            entity.ToTable("CursosHorarios");
            entity.HasIndex(h => h.CursoId);
            entity.Property(h => h.Sala).HasMaxLength(80);
            entity.HasOne(h => h.Curso).WithMany().HasForeignKey(h => h.CursoId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<AulaCancelamento>(entity =>
        {
            entity.ToTable("AulasCancelamentos");
            entity.HasIndex(c => new { c.CursoId, c.Data });
            entity.Property(c => c.Escopo).IsRequired().HasMaxLength(20);
            entity.Property(c => c.Motivo).IsRequired().HasMaxLength(160);
            entity.Property(c => c.PorIdentificador).IsRequired().HasMaxLength(80);
        });

        builder.Entity<AgendaRevisao>(entity =>
        {
            entity.ToTable("AgendaRevisoes");
            entity.HasIndex(r => new { r.ParaUserId, r.Situacao });
            entity.Property(r => r.DeUserId).IsRequired().HasMaxLength(450);
            entity.Property(r => r.ParaUserId).IsRequired().HasMaxLength(450);
            entity.Property(r => r.Situacao).IsRequired().HasMaxLength(20);
            entity.HasOne(r => r.Agendamento).WithMany().HasForeignKey(r => r.AgendaAgendamentoId).OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<ReavaliacaoRiscoPsicologica>(entity =>
        {
            entity.ToTable("ReavaliacoesRiscoPsicologicas");
            entity.HasIndex(r => r.ProntuarioPsicologicoId);
            entity.Property(r => r.Classificacao).IsRequired().HasMaxLength(20);
            entity.Property(r => r.ProximaAcao).IsRequired().HasMaxLength(1000);
            entity.Property(r => r.ProfissionalUserId).IsRequired().HasMaxLength(450);
            entity.Property(r => r.ProfissionalIdentificador).IsRequired().HasMaxLength(80);
            entity.Property(r => r.ProfissionalNome).IsRequired().HasMaxLength(160);
            entity.HasOne(r => r.Prontuario).WithMany().HasForeignKey(r => r.ProntuarioPsicologicoId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AgendaConfiguracao>(entity =>
        {
            entity.ToTable("AgendaConfiguracoes");
        });
    }
}
