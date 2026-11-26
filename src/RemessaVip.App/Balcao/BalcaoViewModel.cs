using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RemessaVip.App.Infra;
using RemessaVip.App.Telao;
using RemessaVip.Core;
using RemessaVip.Core.Regras;
using RemessaVip.Core.Servicos;

namespace RemessaVip.App.Balcao;

/// <summary>Janela do atendente: junta as abas e trata erro de gravação num lugar só (INV-06).</summary>
public sealed partial class BalcaoViewModel : ObservableObject
{
    // Texto para quem não é técnico: sem caminho de arquivo nem "tente de novo" duplicado. O motivo real
    // fica no erros.log.
    private const string TextoDaGravacaoQueFalhou =
        "Não consegui salvar. O que você acabou de fazer NÃO foi guardado e NÃO entrou no ranking. "
        + "Tente de novo; se o aviso continuar, chame quem cuida do computador.";

    private const string TextoDaViradaQueFalhou =
        "Não consegui salvar a virada do mês. O programa tenta de novo a cada minuto; "
        + "se o aviso continuar, chame quem cuida do computador.";

    private readonly ServicoDeRanking _servico;
    private bool _faixaEhDaVirada;

    [ObservableProperty]
    private string _titulo = "";

    /// <summary>Faixa vermelha fixa no topo enquanto a última gravação tiver falhado.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemErroDeGravacao))]
    private string? _erroDeGravacao;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemAvisoDePremios))]
    private string? _avisoDePremios;

    private readonly TimeProvider _relogio;

    /// <summary>Cabeçalho do Balcão: números rápidos do mês (o atendente responde "quanto tá?" de relance).</summary>
    [ObservableProperty]
    private string _resumoClientes = "0";

    [ObservableProperty]
    private string _resumoPacotes = "0";

    [ObservableProperty]
    private string _resumoLider = "—";

    [ObservableProperty]
    private string _dataDeHoje = "";

    [ObservableProperty]
    private bool _telaoAberto;

    [ObservableProperty]
    private string _situacaoDoTelao = "";

    [ObservableProperty]
    private string _textoBotaoTelao = "";

    public BalcaoViewModel(ServicoDeRanking servico, TimeProvider relogio, string pastaDados, ControleDoTelao telao)
    {
        _servico = servico;
        _relogio = relogio;
        PastaDados = pastaDados;
        Telao = telao;
        Lancar = new LancarViewModel(servico, relogio, this);
        Ranking = new RankingViewModel();
        Clientes = new ClientesViewModel(servico, this);
        MesesAnteriores = new MesesAnterioresViewModel(servico, this);
        Configuracoes = new ConfiguracoesViewModel(servico, this, telao);

        servico.RankingAtualizado += painel => NaTela(() => Atualizar(painel));
        telao.Mudou += AtualizarTelao;
        Atualizar(servico.Painel);
        AtualizarTelao();
    }

    public ControleDoTelao Telao { get; }
    public MesesAnterioresViewModel MesesAnteriores { get; }
    public ConfiguracoesViewModel Configuracoes { get; }

    /// <summary>Abre ou fecha o Telão (o monitor vem da configuração ou é escolhido sozinho).</summary>
    [RelayCommand]
    private void AlternarTelao()
    {
        if (Telao.Aberto)
        {
            Telao.Fechar();
        }
        else
        {
            Telao.Abrir();
        }
    }

    private void AtualizarTelao()
    {
        SituacaoDoTelao = $"Telão {Telao.Situacao}";
        TelaoAberto = Telao.Aberto;
        TextoBotaoTelao = Telao.Aberto ? "Fechar Telão" : "Abrir Telão";
    }

    public LancarViewModel Lancar { get; }
    public RankingViewModel Ranking { get; }
    public ClientesViewModel Clientes { get; }
    public string PastaDados { get; }

    public bool TemErroDeGravacao => ErroDeGravacao is not null;
    public bool TemAvisoDePremios => AvisoDePremios is not null;

    /// <summary>
    /// Roda uma operação do serviço. Regra violada vai para <paramref name="aoRecusar"/> (mensagem no
    /// campo); falha de disco vai para a faixa vermelha. Devolve se deu certo.
    /// </summary>
    /// <param name="deSegundoPlano">
    /// Verificação automática (sem o atendente ter feito nada): não pode apagar a faixa de uma falha
    /// de lançamento, nem sobrescrevê-la.
    /// </param>
    internal bool Executar(Action acao, Action<string> aoRecusar, bool deSegundoPlano = false)
    {
        try
        {
            acao();
            if (!deSegundoPlano || _faixaEhDaVirada)
            {
                ErroDeGravacao = null;
                _faixaEhDaVirada = false;
            }

            return true;
        }
        catch (OperacaoInvalidaException e)
        {
            aoRecusar(e.Message);
            return false;
        }
        catch (FalhaAoGravarException e)
        {
            if (deSegundoPlano && TemErroDeGravacao && !_faixaEhDaVirada)
            {
                return false;
            }

            // A causa técnica (disco cheio, arquivo preso, permissão) vai para o erros.log, não para a faixa.
            if (!deSegundoPlano || !_faixaEhDaVirada)
            {
                RegistroDeErros.Anotar(PastaDados, e);
            }

            _faixaEhDaVirada = deSegundoPlano;
            ErroDeGravacao = deSegundoPlano ? TextoDaViradaQueFalhou : TextoDaGravacaoQueFalhou;
            return false;
        }
    }

    /// <summary>RN-02, a cada minuto. Não mexe na faixa de erro de um lançamento que falhou (INV-06).</summary>
    public void VerificarVirada()
    {
        Executar(() => _servico.VerificarVirada(), _ => { }, deSegundoPlano: true);
        Lancar.AtualizarSeOutroDia();
        AtualizarData();
    }

    [RelayCommand]
    private void Desfazer() => Lancar.Desfazer();

    private void Atualizar(PainelDoRanking painel)
    {
        Titulo = painel.Titulo;
        ResumoClientes = Formatacao.Numero(painel.Ranking.Count);
        ResumoPacotes = Formatacao.Numero(painel.Ranking.Sum(p => p.TotalPacotes));
        ResumoLider = painel.Ranking.Count > 0 ? painel.Ranking[0].Cliente.NomeExibicao : "—";
        AtualizarData();
        AvisoDePremios = painel.PremiosNaoEntreguesDoMesAnterior > 0
            ? $"Há {painel.PremiosNaoEntreguesDoMesAnterior} prêmio(s) de {painel.Competencia.Anterior.NomeDoMes.ToLowerInvariant()} ainda não entregue(s)."
            : null;
        Ranking.Atualizar(painel);
        Lancar.AtualizarLancamentosDeHoje();
        Clientes.Atualizar();
        MesesAnteriores.Atualizar();
    }

    private void AtualizarData()
    {
        var texto = _relogio.GetLocalNow().ToString("dddd, d 'de' MMMM", Formatacao.Cultura);
        DataDeHoje = char.ToUpper(texto[0], Formatacao.Cultura) + texto[1..];
    }

    private static void NaTela(Action acao)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null || dispatcher.CheckAccess())
        {
            acao();
        }
        else
        {
            dispatcher.BeginInvoke(acao);
        }
    }
}
