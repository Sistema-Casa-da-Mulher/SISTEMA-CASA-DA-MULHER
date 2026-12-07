using System.IO.Compression;
using System.Security.Cryptography;
using Microsoft.Data.Sqlite;

namespace CasaMulher.Api.Institucional;

internal sealed class BackupInstitucional(InstalacaoInstitucional instalacao, IConfiguration configuracao)
{
    private const string Banco = "casa-da-mulher.db";
    private const string Configuracao = "instalacao.json";
    private static readonly string[] ArquivosOpcionais = ["servidor.pfx", "localhost.cer"];
    private static readonly byte[] Formato = "CMDB001"u8.ToArray();
    private const int TamanhoBloco = 128 * 1024;

    public string Criar(string? destino = null)
    {
        destino ??= configuracao["Institutional:BackupDirectory"];
        if (string.IsNullOrWhiteSpace(destino) || !Path.IsPathFullyQualified(destino))
            throw new InvalidOperationException("Configure um destino absoluto para os backups.");
        if (!File.Exists(instalacao.Banco))
            throw new InvalidOperationException("O banco da instalação ainda não existe.");

        var chave = LerChave(configuracao["Institutional:BackupKey"]);
        Directory.CreateDirectory(destino);
        var final = Path.Combine(destino, $"CasaDaMulher-{DateTime.UtcNow:yyyyMMdd-HHmmssfff}-{Guid.NewGuid():N}.cmbackup");
        var temporario = final + ".parcial";
        var copiaBanco = Path.Combine(instalacao.PastaDados, $".backup-{Guid.NewGuid():N}.db");
        try
        {
            using (var origem = new SqliteConnection(instalacao.Conexao))
            using (var copia = AbrirBanco(copiaBanco, SqliteOpenMode.ReadWriteCreate))
            {
                origem.Open();
                copia.Open();
                origem.BackupDatabase(copia);
            }

            using (var arquivo = new FileStream(temporario, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var cifra = new EscritaCriptografada(arquivo, chave))
            using (var zip = new ZipArchive(cifra, ZipArchiveMode.Create, leaveOpen: true))
            {
                zip.CreateEntryFromFile(copiaBanco, Banco, CompressionLevel.Fastest);
                zip.CreateEntryFromFile(Path.Combine(instalacao.PastaDados, Configuracao), Configuracao);
                foreach (var nome in ArquivosOpcionais)
                {
                    var caminho = Path.Combine(instalacao.PastaDados, nome);
                    if (File.Exists(caminho)) zip.CreateEntryFromFile(caminho, nome);
                }
                foreach (var arquivoChave in Directory.EnumerateFiles(instalacao.Chaves, "key-*.xml"))
                    zip.CreateEntryFromFile(arquivoChave, $"chaves/{Path.GetFileName(arquivoChave)}");
            }
            File.Move(temporario, final);
            return final;
        }
        finally
        {
            File.Delete(copiaBanco);
            File.Delete(temporario);
            CryptographicOperations.ZeroMemory(chave);
        }
    }

    public static void Restaurar(string arquivo, string destino, string? chave)
    {
        if (!Path.IsPathFullyQualified(destino) || Directory.Exists(destino) || File.Exists(destino))
            throw new InvalidOperationException("Escolha um novo diretório absoluto para restaurar os dados.");

        var bytesChave = LerChave(chave);
        var pastaPai = Path.GetDirectoryName(Path.GetFullPath(destino))!;
        var temporario = Directory.CreateDirectory(Path.Combine(pastaPai, $".restauracao-{Guid.NewGuid():N}"));
        var zipTemporario = Path.Combine(temporario.FullName, "conteudo.zip");
        try
        {
            using (var entrada = File.OpenRead(arquivo))
            using (var saida = new FileStream(zipTemporario, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                Descriptografar(entrada, saida, bytesChave);

            using (var zip = ZipFile.OpenRead(zipTemporario))
            {
                Directory.CreateDirectory(Path.Combine(temporario.FullName, "chaves"));
                foreach (var item in zip.Entries)
                {
                    var nome = item.FullName;
                    if (nome is not (Banco or Configuracao) && !ArquivosOpcionais.Contains(nome)
                        && !(nome.StartsWith("chaves/key-", StringComparison.Ordinal)
                            && nome.EndsWith(".xml", StringComparison.Ordinal)
                            && Path.GetFileName(nome) == nome["chaves/".Length..]
                            && Path.GetFileName(nome).IndexOfAny(Path.GetInvalidFileNameChars()) < 0))
                    {
                        throw new InvalidDataException("O backup contém uma entrada desconhecida.");
                    }
                    item.ExtractToFile(Path.Combine(temporario.FullName, nome));
                }
            }

            var banco = Path.Combine(temporario.FullName, Banco);
            if (!File.Exists(banco) || !File.Exists(Path.Combine(temporario.FullName, Configuracao)))
                throw new InvalidDataException("O banco ou a configuração estão ausentes no backup.");
            using (var conexao = AbrirBanco(banco, SqliteOpenMode.ReadOnly))
            {
                conexao.Open();
                using var comando = conexao.CreateCommand();
                comando.CommandText = "PRAGMA integrity_check";
                if ((string?)comando.ExecuteScalar() != "ok")
                    throw new InvalidDataException("O banco recuperado não passou na verificação de integridade.");
            }
            File.Delete(zipTemporario);
            Directory.Move(temporario.FullName, destino);
        }
        finally
        {
            if (Directory.Exists(temporario.FullName)) temporario.Delete(recursive: true);
            CryptographicOperations.ZeroMemory(bytesChave);
        }
    }

    private static SqliteConnection AbrirBanco(string arquivo, SqliteOpenMode modo) => new(new SqliteConnectionStringBuilder
    {
        DataSource = arquivo,
        Mode = modo,
        Pooling = false
    }.ToString());

    private static byte[] LerChave(string? valor)
    {
        var chave = new byte[32];
        if (valor is null || !Convert.TryFromBase64String(valor, chave, out var tamanho) || tamanho != chave.Length)
            throw new InvalidOperationException("Informe a chave de recuperação do backup.");
        return chave;
    }

    private static byte[] ContextoBloco(byte[] identificador, long indice, int tamanho)
    {
        var contexto = new byte[identificador.Length + 12];
        identificador.CopyTo(contexto, 0);
        System.Buffers.Binary.BinaryPrimitives.WriteInt64LittleEndian(contexto.AsSpan(identificador.Length), indice);
        System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(contexto.AsSpan(identificador.Length + 8), tamanho);
        return contexto;
    }

    private static void Descriptografar(Stream entrada, Stream saida, byte[] chave)
    {
        using var leitor = new BinaryReader(entrada);
        using var aes = new AesGcm(chave, 16);
        var cabecalho = leitor.ReadBytes(Formato.Length);
        if (!cabecalho.AsSpan().SequenceEqual(Formato)) throw new InvalidDataException("Formato de backup inválido.");
        var identificador = leitor.ReadBytes(16);
        if (identificador.Length != 16) throw new InvalidDataException("Backup incompleto.");

        for (long indice = 0; ; indice++)
        {
            var tamanho = leitor.ReadInt32();
            if (tamanho < 0 || tamanho > TamanhoBloco) throw new InvalidDataException("Bloco de backup inválido.");
            var nonce = leitor.ReadBytes(12);
            var tag = leitor.ReadBytes(16);
            var cifrado = leitor.ReadBytes(tamanho);
            var dados = new byte[tamanho];
            aes.Decrypt(nonce, cifrado, tag, dados, ContextoBloco(identificador, indice, tamanho));
            if (tamanho == 0) break;
            saida.Write(dados);
        }
        if (entrada.ReadByte() != -1) throw new InvalidDataException("O backup contém dados após o final.");
    }

    private sealed class EscritaCriptografada : Stream
    {
        private readonly BinaryWriter _saida;
        private readonly AesGcm _aes;
        private readonly byte[] _identificador = RandomNumberGenerator.GetBytes(16);
        private long _indice;

        public EscritaCriptografada(Stream saida, byte[] chave)
        {
            _saida = new BinaryWriter(saida, System.Text.Encoding.UTF8, leaveOpen: true);
            _aes = new AesGcm(chave, 16);
            _saida.Write(Formato);
            _saida.Write(_identificador);
        }

        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void SetLength(long value) => throw new NotSupportedException();
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void Flush() => _saida.Flush();

        public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));

        public override void Write(ReadOnlySpan<byte> dados)
        {
            while (!dados.IsEmpty)
            {
                var tamanho = Math.Min(dados.Length, TamanhoBloco);
                GravarBloco(dados[..tamanho]);
                dados = dados[tamanho..];
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try { GravarBloco([]); }
                finally
                {
                    _aes.Dispose();
                    _saida.Dispose();
                }
            }
            base.Dispose(disposing);
        }

        private void GravarBloco(ReadOnlySpan<byte> dados)
        {
            var nonce = RandomNumberGenerator.GetBytes(12);
            var cifrado = new byte[dados.Length];
            var tag = new byte[16];
            _aes.Encrypt(nonce, dados, cifrado, tag, ContextoBloco(_identificador, _indice++, dados.Length));
            _saida.Write(dados.Length);
            _saida.Write(nonce);
            _saida.Write(tag);
            _saida.Write(cifrado);
        }
    }
}
