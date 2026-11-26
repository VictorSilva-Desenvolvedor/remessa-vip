using RemessaVip.Core.Dominio;
using RemessaVip.Core.Persistencia;
using RemessaVip.Core.Regras;

namespace RemessaVip.Core.Servicos;

/// <summary>
/// Único ponto de escrita do sistema. Cada operação valida, grava e só então troca o
/// estado e publica <see cref="RankingAtualizado"/>; se gravar falhar, nada muda (INV-06).
/// Uma instância por processo, compartilhada pelo Telão e pelo Balcão (ADR-0003).
/// </summary>
public sealed class ServicoDeRanking(IRepositorio repositorio, TimeProvider relogio)
{
    private readonly Lock _trava = new();
    private readonly Stack<Guid> _lancadosNestaSessao = new();

    private IReadOnlyList<Cliente> _clientes = [];
    private ConfiguracaoApp _configuracao = ConfiguracaoApp.Padrao;
    private MesDeLancamentos _mes = MesDeLancamentos.Vazio(Competencia.Atual(relogio));
    private ResultadoFinal? _resultadoAnterior;
    private PainelDoRanking? _painel;
    private DateOnly _diaDoPainel;

    /// <summary>Disparado a cada mudança visível. Pode vir de qualquer thread: a UI deve despachar.</summary>
    public event Action<PainelDoRanking>? RankingAtualizado;

    public PainelDoRanking Painel => _painel ?? throw new InvalidOperationException("Chame Iniciar() antes.");

    public IReadOnlyList<Cliente> Clientes => _clientes;

    public ConfiguracaoApp Configuracao => _configuracao;

    /// <summary>Carrega tudo, encerra meses que ficaram abertos (PC desligado na virada) e publica.</summary>
    public void Iniciar()
    {
        PainelDoRanking painel;
        lock (_trava)
        {
            _clientes = repositorio.CarregarClientes();
            _configuracao = repositorio.CarregarConfiguracao();
            var atual = Competencia.Atual(relogio);

            foreach (var competencia in repositorio.CompetenciasGravadas().Where(c => c < atual))
            {
                var mes = repositorio.CarregarMes(competencia);
                if (!mes.Encerrada)
                {
                    repositorio.SalvarMes(Encerramento.Encerrar(mes, _clientes, _configuracao.Premios, relogio.GetLocalNow()));
                }
            }

            _mes = repositorio.CarregarMes(atual);
            _resultadoAnterior = repositorio.CarregarMes(atual.Anterior).ResultadoFinal;
            _lancadosNestaSessao.Clear();
            painel = Recalcular();
        }

        Publicar(painel);
    }

    /// <summary>
    /// RN-02. Chamado pelo App a cada minuto e antes de toda operação. Devolve <c>true</c>
    /// se o mês virou. Também republica quando a tela de campeões (RN-26) deve sumir/aparecer.
    /// </summary>
    public bool VerificarVirada()
    {
        bool virou;
        PainelDoRanking? mudou;
        lock (_trava)
        {
            virou = VirarSeNecessario();
            var anterior = _painel;
            var diaAnterior = _diaDoPainel;
            var novo = Recalcular();
            var virouODia = diaAnterior != _diaDoPainel;
            mudou = virou || virouODia || anterior?.CampeoesDoMesAnterior != novo.CampeoesDoMesAnterior ? novo : null;
        }

        if (mudou is not null)
        {
            Publicar(mudou);
        }

        return virou;
    }

    /// <summary>RN-10, RN-11. <paramref name="data"/> nula = agora.</summary>
    public ResultadoDoLancamento Lancar(Guid clienteId, int pacotes, DateTimeOffset? data = null)
    {
        ResultadoDoLancamento resultado;
        PainelDoRanking painel;
        lock (_trava)
        {
            VirarSeNecessario();
            var agora = relogio.GetLocalNow();
            var cliente = ClienteOuErro(clienteId);
            if (!cliente.Ativo)
            {
                throw new OperacaoInvalidaException("Esse cliente está inativo.");
            }

            Recusar(Validacoes.Pacotes(pacotes));
            var quando = data ?? agora;
            Recusar(Validacoes.DataDoLancamento(quando, agora));

            var posicaoAntes = PosicaoDe(cliente.Id);
            var lancamento = new Lancamento(Guid.NewGuid(), cliente.Id, pacotes, quando, Cancelado: false, CanceladoEm: null);
            var novoMes = _mes with { Lancamentos = [.. _mes.Lancamentos, lancamento] };

            repositorio.SalvarMes(novoMes);
            _mes = novoMes;
            _lancadosNestaSessao.Push(lancamento.Id);
            painel = Recalcular();

            var posicao = painel.Ranking.First(p => p.Cliente.Id == cliente.Id);
            resultado = new ResultadoDoLancamento(lancamento, cliente, posicao.TotalPacotes, posicao.Posicao, posicaoAntes);
        }

        Publicar(painel);
        return resultado;
    }

    /// <summary>
    /// UX-02: cliente novo só nasce junto com o primeiro lançamento. Tudo é validado antes (nome,
    /// pacotes, data), então digitar errado e desistir não deixa cliente fantasma.
    /// </summary>
    public ResultadoDoLancamento CadastrarELancar(string nome, int pacotes, DateTimeOffset? data = null)
    {
        Cliente cliente;
        lock (_trava)
        {
            VirarSeNecessario();
            var agora = relogio.GetLocalNow();
            Recusar(Validacoes.NomeDeCliente(nome, _clientes, ignorarId: null));
            Recusar(Validacoes.Pacotes(pacotes));
            Recusar(Validacoes.DataDoLancamento(data ?? agora, agora));
            cliente = new Cliente(Guid.NewGuid(), nome.Trim(), Ativo: true, Observacao: "");
            SalvarClientes([.. _clientes, cliente]);
        }

        return Lancar(cliente.Id, pacotes, data);
    }

    /// <summary>RN-12. Só no mês aberto; cancelar de novo não muda nada.</summary>
    public Lancamento Cancelar(Guid lancamentoId)
    {
        Lancamento cancelado;
        PainelDoRanking? painel = null;
        lock (_trava)
        {
            VirarSeNecessario();
            var atual = _mes.Lancamentos.FirstOrDefault(l => l.Id == lancamentoId)
                ?? throw new OperacaoInvalidaException("Esse lançamento não é deste mês (ou não existe).");
            if (atual.Cancelado)
            {
                return atual;
            }

            cancelado = atual with { Cancelado = true, CanceladoEm = relogio.GetLocalNow() };
            var novoMes = _mes with { Lancamentos = _mes.Lancamentos.Select(l => l.Id == lancamentoId ? cancelado : l).ToList() };

            repositorio.SalvarMes(novoMes);
            _mes = novoMes;
            painel = Recalcular();
        }

        Publicar(painel);
        return cancelado;
    }

    /// <summary>RN-13: cancela o último lançamento feito nesta sessão que ainda vale. <c>null</c> se não há.</summary>
    public Lancamento? DesfazerUltimo()
    {
        Guid? alvo = null;
        lock (_trava)
        {
            VirarSeNecessario();
            while (_lancadosNestaSessao.TryPeek(out var id))
            {
                var lancamento = _mes.Lancamentos.FirstOrDefault(l => l.Id == id);
                if (lancamento is { Cancelado: false })
                {
                    alvo = id;
                    break;
                }

                _lancadosNestaSessao.Pop();
            }
        }

        if (alvo is null)
        {
            return null;
        }

        var cancelado = Cancelar(alvo.Value);
        lock (_trava)
        {
            if (_lancadosNestaSessao.TryPeek(out var topo) && topo == alvo)
            {
                _lancadosNestaSessao.Pop();
            }
        }

        return cancelado;
    }

    /// <summary>Lançamentos do dia (inclusive cancelados), do mais recente para o mais antigo.</summary>
    public IReadOnlyList<Lancamento> LancamentosDoDia(DateOnly dia)
    {
        lock (_trava)
        {
            return _mes.Lancamentos
                .Where(l => DateOnly.FromDateTime(l.DataHora.DateTime) == dia)
                .OrderByDescending(l => l.DataHora)
                .ToList();
        }
    }

    /// <summary>Histórico do cliente no mês aberto (inclusive cancelados), do mais recente para o mais antigo.</summary>
    public IReadOnlyList<Lancamento> LancamentosDoCliente(Guid clienteId)
    {
        lock (_trava)
        {
            return _mes.Lancamentos.Where(l => l.ClienteId == clienteId).OrderByDescending(l => l.DataHora).ToList();
        }
    }

    /// <summary>Busca do Balcão: ativos cujo nome contém o trecho; quem está no ranking vem primeiro.</summary>
    public IReadOnlyList<Cliente> Buscar(string trecho)
    {
        lock (_trava)
        {
            var posicoes = Painel.Ranking.ToDictionary(p => p.Cliente.Id, p => p.Posicao);
            return _clientes
                .Where(c => c.Ativo && Nomes.Contem(c.NomeExibicao, trecho))
                .OrderBy(c => posicoes.GetValueOrDefault(c.Id, int.MaxValue))
                .ThenBy(c => c.NomeExibicao, Nomes.Ordenacao)
                .ToList();
        }
    }

    /// <summary>RN-40, RN-41, RN-42.</summary>
    public Cliente CadastrarCliente(string nome)
    {
        lock (_trava)
        {
            Recusar(Validacoes.NomeDeCliente(nome, _clientes, ignorarId: null));
            var cliente = new Cliente(Guid.NewGuid(), nome.Trim(), Ativo: true, Observacao: "");
            SalvarClientes([.. _clientes, cliente]);
            return cliente;
        }
    }

    /// <summary>RN-43: o vínculo é pelo id, então o histórico acompanha.</summary>
    public Cliente Renomear(Guid clienteId, string nome)
    {
        Cliente alterado;
        lock (_trava)
        {
            var cliente = ClienteOuErro(clienteId);
            Recusar(Validacoes.NomeDeCliente(nome, _clientes, ignorarId: clienteId));
            alterado = cliente with { NomeExibicao = nome.Trim() };
            SalvarClientes(Trocar(alterado));
        }

        RecalcularEPublicar();
        return alterado;
    }

    public Cliente AlterarObservacao(Guid clienteId, string observacao)
    {
        lock (_trava)
        {
            var alterado = ClienteOuErro(clienteId) with { Observacao = observacao.Trim() };
            SalvarClientes(Trocar(alterado));
            return alterado;
        }
    }

    /// <summary>RN-40: some do Telão na hora; lançamentos ficam guardados.</summary>
    public Cliente Inativar(Guid clienteId) => MudarAtivo(clienteId, ativo: false);

    /// <summary>RN-40, RN-42: volta, se o nome não estiver em uso por outro ativo.</summary>
    public Cliente Reativar(Guid clienteId) => MudarAtivo(clienteId, ativo: true);

    /// <summary>Vale na hora para o mês aberto; meses encerrados não mudam (INV-08).</summary>
    public void AtualizarConfiguracao(ConfiguracaoApp configuracao)
    {
        if (configuracao.DiasCampeoesMesAnterior < 0 || configuracao.Premios.EnvelopesPorPosicao.Any(s => s < 0))
        {
            throw new OperacaoInvalidaException("Use só números positivos.");
        }

        Recusar(Validacoes.FraseDoRodape(configuracao.FraseRodape));
        configuracao = configuracao with { FraseRodape = configuracao.FraseRodape.Trim() };

        lock (_trava)
        {
            repositorio.SalvarConfiguracao(configuracao);
            _configuracao = configuracao;
        }

        RecalcularEPublicar();
    }

    /// <summary>Meses encerrados que têm arquivo, do mais novo para o mais antigo.</summary>
    public IReadOnlyList<Competencia> MesesEncerrados()
    {
        lock (_trava)
        {
            return repositorio.CompetenciasGravadas().Where(c => c < _mes.Competencia).OrderDescending().ToList();
        }
    }

    public MesDeLancamentos ResultadoDe(Competencia competencia)
    {
        lock (_trava)
        {
            return competencia == _mes.Competencia ? _mes : repositorio.CarregarMes(competencia);
        }
    }

    /// <summary>RN-33: grava <c>exportacoes/resultado-AAAA-MM.csv</c> e devolve o caminho.</summary>
    public string ExportarCsv(Competencia competencia)
    {
        lock (_trava)
        {
            var mes = competencia == _mes.Competencia ? _mes : repositorio.CarregarMes(competencia);
            return repositorio.SalvarExportacao(ExportacaoCsv.NomeDoArquivo(competencia), ExportacaoCsv.Gerar(mes));
        }
    }

    /// <summary>RN-34: única mudança permitida em mês encerrado (INV-03).</summary>
    public MesDeLancamentos MarcarEntrega(Competencia competencia, Guid clienteId, bool entregue)
    {
        MesDeLancamentos alterado;
        lock (_trava)
        {
            VirarSeNecessario();
            var mes = competencia == _mes.Competencia ? _mes : repositorio.CarregarMes(competencia);
            alterado = Encerramento.MarcarEntrega(mes, clienteId, entregue ? relogio.GetLocalNow() : null);
            repositorio.SalvarMes(alterado);
            if (competencia == _mes.Competencia.Anterior)
            {
                _resultadoAnterior = alterado.ResultadoFinal;
            }
        }

        RecalcularEPublicar();
        return alterado;
    }

    private Cliente MudarAtivo(Guid clienteId, bool ativo)
    {
        Cliente alterado;
        lock (_trava)
        {
            var cliente = ClienteOuErro(clienteId);
            if (cliente.Ativo == ativo)
            {
                return cliente;
            }

            if (ativo)
            {
                Recusar(Validacoes.NomeDeCliente(cliente.NomeExibicao, _clientes, ignorarId: clienteId));
            }

            alterado = cliente with { Ativo = ativo };
            SalvarClientes(Trocar(alterado));
        }

        RecalcularEPublicar();
        return alterado;
    }

    /// <summary>Encerra o mês guardado se o relógio já está noutro. Chamar dentro da trava.</summary>
    private bool VirarSeNecessario()
    {
        var atual = Competencia.Atual(relogio);
        if (atual <= _mes.Competencia)
        {
            return false;
        }

        var encerrado = Encerramento.Encerrar(_mes, _clientes, _configuracao.Premios, relogio.GetLocalNow());
        repositorio.SalvarMes(encerrado);

        _resultadoAnterior = atual.Anterior == encerrado.Competencia
            ? encerrado.ResultadoFinal
            : repositorio.CarregarMes(atual.Anterior).ResultadoFinal;
        _mes = repositorio.CarregarMes(atual);
        _lancadosNestaSessao.Clear();
        return true;
    }

    private void SalvarClientes(IReadOnlyList<Cliente> clientes)
    {
        repositorio.SalvarClientes(clientes);
        _clientes = clientes;
    }

    private List<Cliente> Trocar(Cliente alterado) =>
        _clientes.Select(c => c.Id == alterado.Id ? alterado : c).ToList();

    private Cliente ClienteOuErro(Guid clienteId) =>
        _clientes.FirstOrDefault(c => c.Id == clienteId)
        ?? throw new OperacaoInvalidaException("Cliente não encontrado.");

    private int? PosicaoDe(Guid clienteId) =>
        _painel?.Ranking.FirstOrDefault(p => p.Cliente.Id == clienteId)?.Posicao;

    private static void Recusar(string? mensagem)
    {
        if (mensagem is not null)
        {
            throw new OperacaoInvalidaException(mensagem);
        }
    }

    /// <summary>Monta o painel a partir do estado. Chamar dentro da trava.</summary>
    private PainelDoRanking Recalcular()
    {
        var ranking = CalculadoraDeRanking.Calcular(_clientes, _mes.Lancamentos, _mes.Competencia, _configuracao.Premios);
        var campeoes = CampeoesDoMesAnterior.DeveMostrar(relogio.GetLocalNow(), _configuracao.DiasCampeoesMesAnterior, _resultadoAnterior)
            ? _resultadoAnterior
            : null;

        // B-02: o ranking como estava à meia-noite de hoje, para a seta de "subiu hoje".
        var agora = relogio.GetLocalNow();
        var comecoDoDia = new DateTimeOffset(agora.Date, agora.Offset);
        var rankingDoComecoDoDia = CalculadoraDeRanking.Calcular(
            _clientes, _mes.Lancamentos.Where(l => l.DataHora < comecoDoDia).ToList(), _mes.Competencia, _configuracao.Premios);
        _diaDoPainel = DateOnly.FromDateTime(agora.DateTime);

        _painel = new PainelDoRanking(
            _mes.Competencia,
            ranking,
            _configuracao.MostrarLinhaDeCorte ? LinhaDeCorte.Calcular(ranking) : null,
            campeoes,
            _resultadoAnterior?.FaltamEntregar ?? 0,
            _configuracao)
        {
            PosicaoNoComecoDoDia = rankingDoComecoDoDia.ToDictionary(p => p.Cliente.Id, p => p.Posicao),
        };
        return _painel;
    }

    private void RecalcularEPublicar()
    {
        PainelDoRanking painel;
        lock (_trava)
        {
            painel = Recalcular();
        }

        Publicar(painel);
    }

    private void Publicar(PainelDoRanking? painel)
    {
        if (painel is not null)
        {
            RankingAtualizado?.Invoke(painel);
        }
    }
}
