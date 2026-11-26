using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using RemessaVip.Core.Regras;
using RemessaVip.Core.Servicos;

namespace RemessaVip.App.Telao;

/// <summary>
/// Uma posição fixa do Telão (1º…10º). As posições não são recriadas a cada atualização: só o
/// conteúdo muda, o que permite animar "subiu" e "total mudou" na linha certa.
/// </summary>
public sealed partial class PosicaoDoTelao : ObservableObject
{
    [ObservableProperty]
    private string _posicao = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Vaga))]
    private string? _nome;

    [ObservableProperty]
    private string? _pacotes;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemEtiquetas))]
    private string? _etiquetas;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemEnvelopes))]
    private string? _envelopes;

    /// <summary>Liga por um instante quando alguém chega a esta posição vindo de baixo.</summary>
    [ObservableProperty]
    private bool _subiu;

    /// <summary>Liga por um instante quando o total desta linha muda.</summary>
    [ObservableProperty]
    private bool _totalMudou;

    /// <summary>B-02: subiu de posição desde o começo do dia (seta dourada).</summary>
    [ObservableProperty]
    private bool _subiuHoje;

    public PosicaoDoTelao(int numero)
    {
        Numero = numero;
        _posicao = Formatacao.Posicao(numero);
    }

    public int Numero { get; }
    public Guid? ClienteId { get; private set; }
    public int Total { get; private set; }
    public bool Vaga => Nome is null;
    public bool TemEtiquetas => Etiquetas is not null;
    public bool TemEnvelopes => Envelopes is not null;

    public void Aplicar(LinhaDoTelao linha)
    {
        ClienteId = linha.ClienteId;
        Total = linha.Total;
        Posicao = linha.Posicao;
        Nome = linha.Nome;
        Pacotes = linha.Pacotes;
        Etiquetas = linha.Etiquetas;
        Envelopes = linha.Envelopes;
        SubiuHoje = linha.SubiuHoje;
    }
}

/// <summary>
/// O que o Telão mostra (docs/03-telas.md). Recebe o mesmo <see cref="PainelDoRanking"/> que o
/// Balcão (INV-04) e só posiciona os textos montados por <see cref="QuadroDoTelao"/>.
/// </summary>
public sealed partial class TelaoViewModel : ObservableObject
{
    /// <summary>RN-26: alterna entre o ranking e os campeões a cada ~20 s.</summary>
    public static readonly TimeSpan IntervaloDosCampeoes = TimeSpan.FromSeconds(20);

    private static readonly TimeSpan DuracaoDoDestaque = TimeSpan.FromMilliseconds(900);

    private readonly DispatcherTimer? _alternar;
    private readonly DispatcherTimer? _apagarDestaques;
    private bool _primeiraVez = true;

    [ObservableProperty]
    private string _titulo = "";

    [ObservableProperty]
    private string _mes = "";

    [ObservableProperty]
    private string _subtitulo = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemLinhaDeCorte))]
    private string? _linhaDeCorte;

    [ObservableProperty]
    private string _rodape = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemCampeoes))]
    private string? _mesDosCampeoes;

    [ObservableProperty]
    private string _tituloDosCampeoes = "";

    [ObservableProperty]
    private string _mesAtualNoConvite = "";

    [ObservableProperty]
    private bool _mostrandoCampeoes;

    /// <param name="animar">Desligado para renderizar imagens fora da tela (sem relógio de animação).</param>
    public TelaoViewModel(ServicoDeRanking servico, bool animar = true)
    {
        Podio = new(Enumerable.Range(1, 3).Select(n => new PosicaoDoTelao(n)));
        Lista = new(Enumerable.Range(4, 7).Select(n => new PosicaoDoTelao(n)));
        PodioDosCampeoes = new(Enumerable.Range(1, 3).Select(n => new PosicaoDoTelao(n)));

        if (animar)
        {
            _alternar = new DispatcherTimer { Interval = IntervaloDosCampeoes };
            _alternar.Tick += (_, _) => MostrandoCampeoes = TemCampeoes && !MostrandoCampeoes;
            _alternar.Start();

            _apagarDestaques = new DispatcherTimer { Interval = DuracaoDoDestaque };
            _apagarDestaques.Tick += (_, _) => ApagarDestaques();
        }

        servico.RankingAtualizado += painel =>
        {
            var dispatcher = System.Windows.Application.Current?.Dispatcher;
            if (dispatcher is null || dispatcher.CheckAccess())
            {
                Atualizar(painel);
            }
            else
            {
                dispatcher.BeginInvoke(() => Atualizar(painel));
            }
        };
        Atualizar(servico.Painel);
    }

    public ObservableCollection<PosicaoDoTelao> Podio { get; }
    public ObservableCollection<PosicaoDoTelao> Lista { get; }
    public ObservableCollection<PosicaoDoTelao> PodioDosCampeoes { get; }

    public bool TemLinhaDeCorte => LinhaDeCorte is not null;
    public bool TemCampeoes => MesDosCampeoes is not null;

    private IEnumerable<PosicaoDoTelao> Posicoes => Podio.Concat(Lista);

    public void Atualizar(PainelDoRanking painel)
    {
        var quadro = QuadroDoTelao.Montar(painel);
        var antes = Posicoes.Where(p => p.ClienteId is not null).ToDictionary(p => p.ClienteId!.Value, p => (p.Numero, p.Total));

        Titulo = quadro.Titulo;
        Mes = quadro.Mes;
        Subtitulo = quadro.Subtitulo;
        LinhaDeCorte = quadro.LinhaDeCorte;
        Rodape = quadro.Rodape;
        MesAtualNoConvite = $"O ranking de {quadro.Mes.ToLowerInvariant()} já começou. Lance seus pacotes!";

        var houveMudanca = false;
        foreach (var (posicao, linha) in Posicoes.Zip(quadro.Podio.Concat(quadro.Lista)))
        {
            posicao.Aplicar(linha);
            if (_primeiraVez || linha.ClienteId is not { } id)
            {
                continue;
            }

            var estavaAbaixo = !antes.TryGetValue(id, out var anterior) || anterior.Numero > linha.Numero;
            var totalMudou = anterior.Total != linha.Total;
            if (estavaAbaixo || totalMudou)
            {
                Destacar(posicao, estavaAbaixo, totalMudou);
                houveMudanca = true;
            }
        }

        MesDosCampeoes = quadro.Campeoes?.Mes;
        TituloDosCampeoes = quadro.Campeoes?.Titulo ?? "";
        foreach (var (posicao, linha) in PodioDosCampeoes.Zip(quadro.Campeoes?.Podio ?? Enumerable.Range(1, 3).Select(LinhaDoTelao.Vazia).ToList()))
        {
            posicao.Aplicar(linha);
        }

        // Acabou de entrar pacote: mostra o ranking (não os campeões) e recomeça a contagem.
        if (houveMudanca || !TemCampeoes)
        {
            MostrandoCampeoes = false;
            _alternar?.Stop();
            _alternar?.Start();
        }

        _primeiraVez = false;
    }

    private void Destacar(PosicaoDoTelao posicao, bool subiu, bool totalMudou)
    {
        if (_apagarDestaques is null)
        {
            return;
        }

        // Desliga antes de ligar: o gatilho da animação só dispara na passagem de falso para verdadeiro.
        posicao.Subiu = false;
        posicao.TotalMudou = false;
        posicao.Subiu = subiu;
        posicao.TotalMudou = totalMudou;
        _apagarDestaques.Stop();
        _apagarDestaques.Start();
    }

    private void ApagarDestaques()
    {
        _apagarDestaques?.Stop();
        foreach (var posicao in Posicoes)
        {
            posicao.Subiu = false;
            posicao.TotalMudou = false;
        }
    }
}
