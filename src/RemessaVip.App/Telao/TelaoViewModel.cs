using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using RemessaVip.Core.Dominio;
using RemessaVip.Core.Regras;
using RemessaVip.Core.Servicos;

namespace RemessaVip.App.Telao;

/// <summary>Quem trocou de lugar numa atualização: <see cref="De"/> nulo = acabou de entrar no Telão.</summary>
public sealed record MovimentoNoTelao(int Para, int? De)
{
    public bool Subiu => De is null || De > Para;
}

/// <summary>
/// Uma posição fixa do Telão (1º…15º). As posições não são recriadas a cada atualização: só o
/// conteúdo muda, e a tela anima o conteúdo saindo do lugar antigo até o novo.
/// </summary>
public sealed partial class PosicaoDoTelao : ObservableObject
{
    /// <summary>Quanto dura a contagem do total subindo (1.180 → 1.380).</summary>
    public static readonly TimeSpan DuracaoDaContagem = TimeSpan.FromSeconds(1.4);

    private DispatcherTimer? _contagem;

    [ObservableProperty]
    private string _posicao = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Vaga))]
    private string? _nome;

    [ObservableProperty]
    private string? _pacotes;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemEtiquetas), nameof(TemPremio))]
    private string? _etiquetas;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemEnvelopes), nameof(TemPremio))]
    private string? _envelopes;

    /// <summary>Liga por um instante em quem chegou a esta posição vindo de baixo.</summary>
    [ObservableProperty]
    private bool _subiu;

    /// <summary>Liga por um instante quando o total desta linha muda.</summary>
    [ObservableProperty]
    private bool _totalMudou;

    /// <summary>"+200": o que acabou de entrar, mostrado subindo e sumindo ao lado do total.</summary>
    [ObservableProperty]
    private string? _acrescimo;

    /// <summary>B-02: subiu de posição desde o começo do dia (seta).</summary>
    [ObservableProperty]
    private bool _subiuHoje;

    public PosicaoDoTelao(int numero)
    {
        Numero = numero;
        _posicao = Formatacao.Posicao(numero);
        Premiada = numero <= CalculadoraDePremios.TamanhoDoTop;
    }

    public int Numero { get; }

    /// <summary>RN-24: até o 10º ganha prêmio; do 11º ao 15º aparece sem.</summary>
    public bool Premiada { get; }

    public Guid? ClienteId { get; private set; }
    public int Total { get; private set; }
    public bool Vaga => Nome is null;
    public bool TemEtiquetas => Etiquetas is not null;
    public bool TemEnvelopes => Envelopes is not null;
    public bool TemPremio => TemEtiquetas || TemEnvelopes;

    public void Aplicar(LinhaDoTelao linha)
    {
        _contagem?.Stop();
        ClienteId = linha.ClienteId;
        Total = linha.Total;
        Posicao = linha.Posicao;
        Nome = linha.Nome;
        Pacotes = linha.Pacotes;
        Etiquetas = linha.Etiquetas;
        Envelopes = linha.Envelopes;
        SubiuHoje = linha.SubiuHoje;
    }

    /// <summary>O total "corre" do valor antigo até o novo, desacelerando no fim.</summary>
    public void Contar(int de)
    {
        var para = Total;
        var final = Pacotes;
        if (de == para)
        {
            return;
        }

        var inicio = DateTime.UtcNow;
        _contagem?.Stop();
        _contagem = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        _contagem.Tick += (_, _) =>
        {
            var progresso = Math.Min(1, (DateTime.UtcNow - inicio) / DuracaoDaContagem);
            var suave = 1 - Math.Pow(1 - progresso, 3);
            Pacotes = progresso >= 1 ? final : Formatacao.Numero((int)Math.Round(de + ((para - de) * suave)));
            if (progresso >= 1)
            {
                _contagem?.Stop();
            }
        };
        Pacotes = Formatacao.Numero(de);
        _contagem.Start();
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

    /// <summary>Quanto tempo ficam ligados os destaques (dá tempo da troca de lugar terminar).</summary>
    private static readonly TimeSpan DuracaoDoDestaque = TimeSpan.FromSeconds(2.6);

    private readonly bool _animar;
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

    /// <summary>RN-53: o fundo animado escolhido nas Configurações.</summary>
    [ObservableProperty]
    private FundoDoTelao _fundo;

    /// <param name="animar">Desligado para renderizar imagens fora da tela (sem relógio de animação).</param>
    public TelaoViewModel(ServicoDeRanking servico, bool animar = true)
    {
        _animar = animar;
        var tamanhoDoPodio = CalculadoraDePremios.TamanhoDoPodio;
        var tamanhoDoTop = CalculadoraDePremios.TamanhoDoTop;
        Podio = new(Enumerable.Range(1, tamanhoDoPodio).Select(n => new PosicaoDoTelao(n)));
        Lista = new(Enumerable.Range(tamanhoDoPodio + 1, tamanhoDoTop - tamanhoDoPodio).Select(n => new PosicaoDoTelao(n)));
        QuaseLa = new(Enumerable.Range(tamanhoDoTop + 1, QuadroDoTelao.TamanhoDoTelao - tamanhoDoTop).Select(n => new PosicaoDoTelao(n)));
        PodioDosCampeoes = new(Enumerable.Range(1, tamanhoDoPodio).Select(n => new PosicaoDoTelao(n)));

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

    /// <summary>
    /// Disparado depois de aplicar uma atualização em que alguém trocou de lugar, entrou ou saiu do Telão.
    /// A tela usa para animar cada um do lugar antigo até o novo.
    /// </summary>
    public event Action<IReadOnlyList<MovimentoNoTelao>>? Reordenou;

    /// <summary>1º ao 3º.</summary>
    public ObservableCollection<PosicaoDoTelao> Podio { get; }

    /// <summary>4º ao 10º: ainda ganham prêmio.</summary>
    public ObservableCollection<PosicaoDoTelao> Lista { get; }

    /// <summary>11º ao 15º: aparecem sem prêmio, logo abaixo da linha do Top 10 (RN-24).</summary>
    public ObservableCollection<PosicaoDoTelao> QuaseLa { get; }

    public ObservableCollection<PosicaoDoTelao> PodioDosCampeoes { get; }

    public bool TemLinhaDeCorte => LinhaDeCorte is not null;
    public bool TemCampeoes => MesDosCampeoes is not null;

    private IEnumerable<PosicaoDoTelao> Posicoes => Podio.Concat(Lista).Concat(QuaseLa);

    public void Atualizar(PainelDoRanking painel)
    {
        var quadro = QuadroDoTelao.Montar(painel);
        var antes = Posicoes.Where(p => p.ClienteId is not null).ToDictionary(p => p.ClienteId!.Value, p => (p.Numero, p.Total));

        Fundo = painel.Configuracao.Telao.Fundo;
        Titulo = quadro.Titulo;
        Mes = quadro.Mes;
        Subtitulo = quadro.Subtitulo;
        LinhaDeCorte = quadro.LinhaDeCorte;
        Rodape = quadro.Rodape;
        MesAtualNoConvite = $"O ranking de {quadro.Mes.ToLowerInvariant()} já começou. Lance seus pacotes!";

        var movimentos = new List<MovimentoNoTelao>();
        foreach (var (posicao, linha) in Posicoes.Zip(quadro.Podio.Concat(quadro.Lista)))
        {
            posicao.Aplicar(linha);
            if (_primeiraVez || linha.ClienteId is not { } id)
            {
                continue;
            }

            var estava = antes.TryGetValue(id, out var anterior) ? anterior.Numero : (int?)null;
            if (estava != linha.Numero)
            {
                movimentos.Add(new MovimentoNoTelao(linha.Numero, estava));
            }

            var subiu = estava is null || estava > linha.Numero;
            var totalMudou = estava is not null && anterior.Total != linha.Total;
            if (subiu || totalMudou)
            {
                Destacar(posicao, subiu, totalMudou, estava is null ? 0 : anterior.Total);
            }
        }

        MesDosCampeoes = quadro.Campeoes?.Mes;
        TituloDosCampeoes = quadro.Campeoes?.Titulo ?? "";
        foreach (var (posicao, linha) in PodioDosCampeoes.Zip(quadro.Campeoes?.Podio ?? Enumerable.Range(1, 3).Select(LinhaDoTelao.Vazia).ToList()))
        {
            posicao.Aplicar(linha);
        }

        // Acabou de entrar pacote: mostra o ranking (não os campeões) e recomeça a contagem.
        var houveMudanca = Posicoes.Any(p => p.Subiu || p.TotalMudou) || movimentos.Count > 0;
        if (houveMudanca || !TemCampeoes)
        {
            MostrandoCampeoes = false;
            _alternar?.Stop();
            _alternar?.Start();
        }

        if (movimentos.Count > 0 && _animar)
        {
            Reordenou?.Invoke(movimentos);
        }

        _primeiraVez = false;
    }

    private void Destacar(PosicaoDoTelao posicao, bool subiu, bool totalMudou, int totalAntes)
    {
        if (_apagarDestaques is null)
        {
            return;
        }

        // Desliga antes de ligar: o gatilho da animação só dispara na passagem de falso para verdadeiro.
        posicao.Subiu = false;
        posicao.TotalMudou = false;
        if (totalMudou)
        {
            // Cancelamento também muda o total, para menos (INV-02): aí aparece "−30".
            var diferenca = posicao.Total - totalAntes;
            posicao.Acrescimo = (diferenca > 0 ? "+" : "−") + Formatacao.Numero(Math.Abs(diferenca));
            posicao.Contar(totalAntes);
        }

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
