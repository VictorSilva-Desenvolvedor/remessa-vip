using Microsoft.Extensions.Time.Testing;
using RemessaVip.Core.Dominio;
using RemessaVip.Core.Persistencia;
using RemessaVip.Core.Tests.Apoio;
using static RemessaVip.Core.Tests.Apoio.Dados;

namespace RemessaVip.Core.Tests.Persistencia;

public sealed class BackupTests : IDisposable
{
    private readonly PastaTemporaria _pasta = new();
    private readonly FakeTimeProvider _relogio = new(Em(2026, 11, 24, 10, 0).ToUniversalTime());

    public void Dispose() => _pasta.Dispose();

    private RepositorioJson Repositorio() => new(_pasta.Caminho, _relogio);

    [Fact]
    public void Ultimo_backup_valido_e_o_mais_novo_que_abre_inteiro()
    {
        Repositorio().SalvarClientes([Cliente("Dia 24")]);
        _relogio.Advance(TimeSpan.FromDays(1));
        Repositorio().SalvarClientes([Cliente("Dia 25")]);
        _relogio.Advance(TimeSpan.FromDays(1));
        Repositorio().SalvarClientes([Cliente("Dia 26")]);

        // O backup do dia 26 foi feito antes da gravação do dia 26: guarda o estado do fim do dia 25.
        Assert.Equal(new DateOnly(2026, 11, 26), Backup.UltimoValido(_pasta.Caminho));

        File.WriteAllText(_pasta.Arquivo("backup", "2026-11-26", "clientes.json"), "{ quebrado");
        Assert.Equal(new DateOnly(2026, 11, 25), Backup.UltimoValido(_pasta.Caminho));
    }

    [Fact]
    public void Sem_backup_nao_ha_o_que_restaurar()
    {
        Assert.Null(Backup.UltimoValido(_pasta.Caminho));
    }

    [Fact]
    public void Restaurar_volta_os_arquivos_e_guarda_os_quebrados_a_parte()
    {
        Repositorio().SalvarClientes([Cliente("Bom")]);
        _relogio.Advance(TimeSpan.FromDays(1));
        Repositorio().SalvarClientes([Cliente("Ainda bom")]);
        File.WriteAllText(_pasta.Arquivo("clientes.json"), "{ quebrado");

        Backup.Restaurar(_pasta.Caminho, new DateOnly(2026, 11, 25), _relogio);

        Assert.Equal("Bom", Assert.Single(Repositorio().CarregarClientes()).NomeExibicao);
        var guardados = Directory.GetDirectories(_pasta.Arquivo("backup"), "quebrado-*");
        Assert.Contains("{ quebrado", File.ReadAllText(Path.Combine(Assert.Single(guardados), "clientes.json")));
    }

    [Fact]
    public void UX04_restaurar_mexe_so_no_arquivo_estragado()
    {
        Repositorio().SalvarClientes([Cliente("Backup")]);
        Repositorio().SalvarMes(MesDeLancamentos.Vazio(Novembro));
        _relogio.Advance(TimeSpan.FromDays(1));
        var loja = Cliente("Lançado hoje");
        Repositorio().SalvarClientes([loja]);
        File.WriteAllText(_pasta.Arquivo("meses", "2026-11.json"), "{ quebrado");

        var restaurados = Backup.Restaurar(_pasta.Caminho, new DateOnly(2026, 11, 25), _relogio);

        Assert.Equal([Path.Combine("meses", "2026-11.json")], restaurados);
        Assert.Equal("Lançado hoje", Assert.Single(Repositorio().CarregarClientes()).NomeExibicao);
        Assert.Empty(Repositorio().CarregarMes(Novembro).Lancamentos);
    }

    [Fact]
    public void Restaurar_tira_mes_que_nao_existia_no_backup()
    {
        Repositorio().SalvarClientes([Cliente("Bom")]);
        _relogio.Advance(TimeSpan.FromDays(1));
        Repositorio().SalvarMes(MesDeLancamentos.Vazio(Novembro));
        File.WriteAllText(_pasta.Arquivo("meses", "2026-11.json"), "{ quebrado");

        Backup.Restaurar(_pasta.Caminho, new DateOnly(2026, 11, 25), _relogio);

        Assert.False(File.Exists(_pasta.Arquivo("meses", "2026-11.json")));
        Assert.Empty(Repositorio().CarregarMes(Novembro).Lancamentos);
    }
}
