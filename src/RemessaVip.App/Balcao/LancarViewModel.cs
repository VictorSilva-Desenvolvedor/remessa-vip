using System.Collections.ObjectModel;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RemessaVip.Core.Dominio;
using RemessaVip.Core.Regras;
using RemessaVip.Core.Servicos;

namespace RemessaVip.App.Balcao;

/// <summary>Qual campo deve receber o foco (a View obedece).</summary>
public enum CampoDoLancamento
{
    Cliente,
    Pacotes,
}

/// <summary>Uma sugestão da busca. <see cref="Cliente"/> nulo = "Cadastrar novo" (RN-41).</summary>
public sealed record SugestaoDeCliente(Cliente? Cliente, string Texto, string Detalhe)
{
    public bool EhCadastro => Cliente is null;
}

public sealed record LinhaDeLancamento(Guid Id, string Hora, string Cliente, string Pacotes, bool Cancelado)
{
    public bool PodeCancelar => !Cancelado;
    public string Situacao => Cancelado ? "cancelado" : "";

    /// <summary>Nome do botão para leitor de tela: sem isso todos os "Cancelar" da lista soam iguais.</summary>
    public string DescricaoDoCancelamento => $"Cancelar o lançamento das {Hora}: {Pacotes} pacotes para {Cliente}";
}

/// <summary>
/// Aba "Lançar": cliente → Enter → pacotes → Enter, só teclado, em até 5 s (docs/03-telas.md).
/// </summary>
public sealed partial class LancarViewModel : ObservableObject
{
    private const int MaximoDeSugestoes = 8;

    // 4 s era curto para ler "✓ +200 para Fulano — total 3.200 — agora em 4º (subiu 2)" com o olho no
    // cliente. Aviso de desfeito/erro tem mais o que ler e é a única pista do que mudou: fica mais.
    private static readonly TimeSpan TempoDoSucesso = TimeSpan.FromSeconds(6);
    private static readonly TimeSpan TempoDoAviso = TimeSpan.FromSeconds(8);

    private readonly ServicoDeRanking _servico;
    private readonly TimeProvider _relogio;
    private readonly BalcaoViewModel _balcao;
    private readonly DispatcherTimer _apagarMensagem;
    private DateTime _diaDaLista;

    [ObservableProperty]
    private string _busca = "";

    [ObservableProperty]
    private SugestaoDeCliente? _sugestaoSelecionada;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemClienteEscolhido))]
    private Cliente? _clienteEscolhido;

    [ObservableProperty]
    private string _resumoDoEscolhido = "";

    [ObservableProperty]
    private string _pacotes = "";

    [ObservableProperty]
    private bool _outroDia;

    [ObservableProperty]
    private DateTime? _dia;

    [ObservableProperty]
    private string? _erroCliente;

    [ObservableProperty]
    private string? _erroPacotes;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemMensagem))]
    private string? _mensagem;

    [ObservableProperty]
    private bool _mensagemDeDesfeito;

    public LancarViewModel(ServicoDeRanking servico, TimeProvider relogio, BalcaoViewModel balcao)
    {
        _servico = servico;
        _relogio = relogio;
        _balcao = balcao;
        _apagarMensagem = new DispatcherTimer { Interval = TempoDoSucesso };
        _apagarMensagem.Tick += (_, _) =>
        {
            _apagarMensagem.Stop();
            Mensagem = null;
        };
    }

    /// <summary>A View move o foco quando isto dispara.</summary>
    public event Action<CampoDoLancamento>? PedirFoco;

    public ObservableCollection<SugestaoDeCliente> Sugestoes { get; } = [];
    public ObservableCollection<LinhaDeLancamento> LancamentosDeHoje { get; } = [];

    public bool TemClienteEscolhido => ClienteEscolhido is not null;
    public bool TemMensagem => Mensagem is not null;

    public DateTime PrimeiroDiaDoMes => new(Hoje.Year, Hoje.Month, 1);
    public DateTime Hoje => _relogio.GetLocalNow().Date;

    partial void OnBuscaChanged(string value)
    {
        ErroCliente = null;
        if (ClienteEscolhido is not null && value != ClienteEscolhido.NomeExibicao)
        {
            ClienteEscolhido = null;
        }

        AtualizarSugestoes();
    }

    partial void OnOutroDiaChanged(bool value)
    {
        // O app fica ligado de um dia para o outro: relê "hoje" e o 1º dia do mês para o calendário não ficar velho.
        OnPropertyChanged(nameof(Hoje));
        OnPropertyChanged(nameof(PrimeiroDiaDoMes));
        Dia = value ? Hoje : null;
    }

    partial void OnPacotesChanged(string value) => ErroPacotes = null;

    /// <summary>Setas ↑/↓ na busca.</summary>
    public void MoverSelecao(int passo)
    {
        if (Sugestoes.Count == 0)
        {
            return;
        }

        var atual = SugestaoSelecionada is null ? -1 : Sugestoes.IndexOf(SugestaoSelecionada);
        SugestaoSelecionada = Sugestoes[Math.Clamp(atual + passo, 0, Sugestoes.Count - 1)];
    }

    /// <summary>Enter na busca: escolhe a sugestão marcada (ou cadastra) e vai para Pacotes.</summary>
    [RelayCommand]
    private void EscolherSugestao()
    {
        var escolha = SugestaoSelecionada ?? Sugestoes.FirstOrDefault();
        if (escolha is null)
        {
            ErroCliente = "Digite parte do nome do cliente.";
            return;
        }

        var cliente = escolha.Cliente;
        var cadastradoAgora = cliente is null;
        if (cliente is null
            && !_balcao.Executar(() => cliente = _servico.CadastrarCliente(Busca), erro => ErroCliente = erro))
        {
            return;
        }

        if (cadastradoAgora)
        {
            // O cadastro não dispara RankingAtualizado: sem isto, a aba Clientes não mostraria o novo
            // (e o atendente, vendo um nome errado, não acharia onde corrigir).
            _balcao.Clientes.Atualizar();
        }

        Escolher(cliente!, cadastradoAgora);
    }

    /// <summary>Clique numa sugestão.</summary>
    public void EscolherPeloMouse(SugestaoDeCliente sugestao)
    {
        SugestaoSelecionada = sugestao;
        EscolherSugestaoCommand.Execute(null);
    }

    /// <summary>Enter em Pacotes: lança, mostra a mensagem e volta para o cliente.</summary>
    [RelayCommand]
    private void Confirmar()
    {
        if (ClienteEscolhido is not { } cliente)
        {
            ErroCliente = "Escolha um cliente.";
            PedirFoco?.Invoke(CampoDoLancamento.Cliente);
            return;
        }

        // Em toda recusa o foco volta para Pacotes (inclusive quando o clique foi no botão Lançar): o erro
        // aparece embaixo dele e o atendente corrige ou aperta Enter de novo sem pegar o mouse.
        if (!int.TryParse(Pacotes.Trim(), out var pacotes))
        {
            ErroPacotes = Validacoes.Pacotes(0);
            PedirFoco?.Invoke(CampoDoLancamento.Pacotes);
            return;
        }

        if (OutroDia && Dia is null)
        {
            // Calendário esvaziado: sem este aviso o lançamento sairia com a data de hoje, sem ninguém notar.
            ErroPacotes = "Escolha o dia do lançamento ou desmarque \"Lançar em outro dia\".";
            PedirFoco?.Invoke(CampoDoLancamento.Pacotes);
            return;
        }

        var data = DataEscolhida();
        ResultadoDoLancamento? resultado = null;
        var ok = _balcao.Executar(
            () => resultado = _servico.Lancar(cliente.Id, pacotes, data),
            erro => ErroPacotes = erro);
        if (!ok || resultado is null)
        {
            PedirFoco?.Invoke(CampoDoLancamento.Pacotes);
            return;
        }

        // Lançamento de outro dia não aparece em "Lançamentos de hoje": a data na mensagem é a confirmação.
        var texto = Formatacao.MensagemDeLancamento(resultado);
        if (data is { } dataDoLancamento)
        {
            texto += $" · lançado em {dataDoLancamento:dd/MM}";
        }

        Avisar(texto, desfeito: false);
        Limpar();
    }

    /// <summary>Esc em Pacotes volta para a escolha do cliente.</summary>
    [RelayCommand]
    private void Voltar()
    {
        Pacotes = "";
        ErroPacotes = null;
        PedirFoco?.Invoke(CampoDoLancamento.Cliente);
    }

    /// <summary>Esc na busca limpa tudo.</summary>
    [RelayCommand]
    private void Limpar()
    {
        Busca = "";
        ClienteEscolhido = null;
        ResumoDoEscolhido = "";
        Pacotes = "";
        OutroDia = false;
        ErroCliente = null;
        ErroPacotes = null;
        PedirFoco?.Invoke(CampoDoLancamento.Cliente);
    }

    [RelayCommand]
    private void Cancelar(LinhaDeLancamento linha)
    {
        Lancamento? cancelado = null;
        if (_balcao.Executar(() => cancelado = _servico.Cancelar(linha.Id), erro => Avisar(erro, desfeito: true)) && cancelado is not null)
        {
            Avisar(Formatacao.MensagemDeDesfeito(cancelado, linha.Cliente), desfeito: true);
        }

        // O botão clicado some da lista ao atualizar: sem isto o teclado fica sem destino e o que o
        // atendente digitar a seguir se perde.
        PedirFoco?.Invoke(CampoDoLancamento.Cliente);
    }

    /// <summary>Ctrl+Z (RN-13).</summary>
    public void Desfazer()
    {
        Lancamento? desfeito = null;
        if (!_balcao.Executar(() => desfeito = _servico.DesfazerUltimo(), erro => Avisar(erro, desfeito: true)))
        {
            return;
        }

        Avisar(
            desfeito is null
                ? "Nada para desfazer. O Ctrl+Z só desfaz lançamentos feitos desde que o programa abriu; para os outros, use Cancelar na lista."
                : Formatacao.MensagemDeDesfeito(desfeito, NomeDe(desfeito.ClienteId)),
            desfeito: true);
    }

    /// <summary>
    /// "Lançamentos de hoje" só era refeita quando o ranking mudava: depois da meia-noite o PC ligado
    /// continuava mostrando a lista de ontem até o primeiro lançamento do dia.
    /// </summary>
    public void AtualizarSeOutroDia()
    {
        if (Hoje != _diaDaLista)
        {
            AtualizarLancamentosDeHoje();
        }
    }

    public void AtualizarLancamentosDeHoje()
    {
        _diaDaLista = Hoje;
        LancamentosDeHoje.Clear();
        foreach (var l in _servico.LancamentosDoDia(DateOnly.FromDateTime(Hoje)))
        {
            LancamentosDeHoje.Add(new LinhaDeLancamento(
                l.Id, l.DataHora.ToString("HH:mm"), NomeDe(l.ClienteId), $"+{Formatacao.Numero(l.Pacotes)}", l.Cancelado));
        }

        if (ClienteEscolhido is not null)
        {
            ResumoDoEscolhido = Resumo(ClienteEscolhido);
        }
    }

    private void Escolher(Cliente cliente, bool cadastradoAgora = false)
    {
        ClienteEscolhido = cliente;
        Busca = cliente.NomeExibicao;
        ResumoDoEscolhido = cadastradoAgora
            ? "Cliente novo, cadastrado agora. Nome errado? Corrija na aba Clientes."
            : Resumo(cliente);
        Sugestoes.Clear();
        PedirFoco?.Invoke(CampoDoLancamento.Pacotes);
    }

    private void AtualizarSugestoes()
    {
        Sugestoes.Clear();
        SugestaoSelecionada = null;
        var trecho = Busca.Trim();
        if (trecho.Length == 0 || ClienteEscolhido is not null)
        {
            return;
        }

        // Nome digitado por inteiro vem primeiro: com muitos clientes parecidos ele não pode ficar
        // fora das 8 sugestões (a ordenação é estável, o resto segue a ordem do ranking).
        var achados = _servico.Buscar(trecho)
            .OrderByDescending(c => Nomes.Iguais(c.NomeExibicao, trecho))
            .ToList();
        foreach (var cliente in achados.Take(MaximoDeSugestoes))
        {
            Sugestoes.Add(new SugestaoDeCliente(cliente, cliente.NomeExibicao, Resumo(cliente)));
        }

        if (!achados.Any(c => Nomes.Iguais(c.NomeExibicao, trecho)))
        {
            // Quem já foi inativado não aparece na busca; sem a dica, o atendente criaria um segundo
            // cadastro com o mesmo nome em vez de reativar o antigo (com o histórico).
            var existeInativo = _servico.Clientes.Any(c => !c.Ativo && Nomes.Iguais(c.NomeExibicao, trecho));
            Sugestoes.Add(new SugestaoDeCliente(
                null,
                $"＋ Cadastrar \"{trecho}\"",
                existeInativo ? "cliente novo (já existe um inativo com esse nome: para reativar, use a aba Clientes)" : "cliente novo"));
        }

        SugestaoSelecionada = Sugestoes.FirstOrDefault();
    }

    private string Resumo(Cliente cliente)
    {
        var posicao = _servico.Painel.Ranking.FirstOrDefault(p => p.Cliente.Id == cliente.Id);
        return posicao is null
            ? "ainda sem pacotes este mês"
            : $"{Formatacao.Posicao(posicao.Posicao)} · {Formatacao.Numero(posicao.TotalPacotes)} pacotes no mês";
    }

    private DateTimeOffset? DataEscolhida()
    {
        if (!OutroDia || Dia is not { } dia || dia.Date == Hoje)
        {
            return null;
        }

        var agora = _relogio.GetLocalNow();
        return new DateTimeOffset(dia.Date + agora.TimeOfDay, agora.Offset);
    }

    private string NomeDe(Guid clienteId) =>
        _servico.Clientes.FirstOrDefault(c => c.Id == clienteId)?.NomeExibicao ?? "(cliente removido)";

    private void Avisar(string texto, bool desfeito)
    {
        MensagemDeDesfeito = desfeito;
        Mensagem = texto;
        _apagarMensagem.Stop();
        _apagarMensagem.Interval = desfeito ? TempoDoAviso : TempoDoSucesso;
        _apagarMensagem.Start();
    }
}
