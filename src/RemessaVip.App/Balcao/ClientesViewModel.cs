using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using RemessaVip.Core.Dominio;
using RemessaVip.Core.Regras;
using RemessaVip.Core.Servicos;

namespace RemessaVip.App.Balcao;

public sealed record LinhaDeCliente(Cliente Cliente, string Nome, string Situacao, string NoMes)
{
    public bool Inativo => !Cliente.Ativo;
}

public sealed record LinhaDeHistorico(Guid Id, string Quando, string Pacotes, bool Cancelado, bool Confirmando = false)
{
    public string Situacao => Cancelado ? "cancelado" : "";

    /// <summary>UX-03: dá para cancelar qualquer lançamento do mês aberto, não só os de hoje.</summary>
    public bool PodeCancelar => !Cancelado && !Confirmando;

    public string DescricaoDoCancelamento => $"Cancelar o lançamento de {Quando}: {Pacotes} pacotes";
}

/// <summary>Aba "Clientes": cadastrar, renomear (RN-43), observação, inativar/reativar (RN-40).</summary>
public sealed partial class ClientesViewModel : ObservableObject
{
    private readonly ServicoDeRanking _servico;
    private readonly BalcaoViewModel _balcao;

    [ObservableProperty]
    private string _filtro = "";

    [ObservableProperty]
    private bool _mostrarInativos;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemSelecionado), nameof(TextoBotaoAtivo))]
    private LinhaDeCliente? _selecionado;

    [ObservableProperty]
    private string _nomeEditado = "";

    [ObservableProperty]
    private string _observacaoEditada = "";

    [ObservableProperty]
    private string _novoNome = "";

    /// <summary>Recusa do cadastro, mostrada junto da caixa "Novo cliente" (o painel de detalhe pode estar vazio).</summary>
    [ObservableProperty]
    private string? _erroNovoNome;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TemMensagem))]
    private string? _mensagem;

    [ObservableProperty]
    private bool _mensagemDeErro;

    public ClientesViewModel(ServicoDeRanking servico, BalcaoViewModel balcao)
    {
        _servico = servico;
        _balcao = balcao;
    }

    public ObservableCollection<LinhaDeCliente> Lista { get; } = [];
    public ObservableCollection<LinhaDeHistorico> Historico { get; } = [];

    public bool TemSelecionado => Selecionado is not null;
    public bool TemMensagem => Mensagem is not null;
    public string TextoBotaoAtivo => Selecionado?.Cliente.Ativo == false ? "Reativar" : "Inativar (sai do Telão)";

    partial void OnFiltroChanged(string value) => Atualizar();

    partial void OnMostrarInativosChanged(bool value) => Atualizar();

    partial void OnNovoNomeChanged(string value) => ErroNovoNome = null;

    partial void OnSelecionadoChanged(LinhaDeCliente? oldValue, LinhaDeCliente? newValue)
    {
        // "Nome salvo" de um cliente não pode ficar parado embaixo de outro. Atualizar() recria a linha do
        // mesmo cliente (mesmo Id) a cada mudança: aí a mensagem fica.
        if (oldValue?.Cliente.Id != newValue?.Cliente.Id)
        {
            Mensagem = null;
        }
    }

    partial void OnSelecionadoChanged(LinhaDeCliente? value)
    {
        NomeEditado = value?.Cliente.NomeExibicao ?? "";
        ObservacaoEditada = value?.Cliente.Observacao ?? "";
        _confirmandoCancelamento = null;
        RecarregarHistorico();
    }

    private Guid? _confirmandoCancelamento;

    private void RecarregarHistorico()
    {
        Historico.Clear();
        if (Selecionado is not { } linha)
        {
            return;
        }

        foreach (var l in _servico.LancamentosDoCliente(linha.Cliente.Id))
        {
            Historico.Add(new LinhaDeHistorico(l.Id, l.DataHora.ToString("dd/MM HH:mm"), $"+{Formatacao.Numero(l.Pacotes)}",
                l.Cancelado, Confirmando: l.Id == _confirmandoCancelamento));
        }
    }

    /// <summary>UX-01/UX-03: primeiro clique só pergunta, na própria linha.</summary>
    [RelayCommand]
    private void PedirCancelamento(LinhaDeHistorico linha)
    {
        _confirmandoCancelamento = linha.Id;
        RecarregarHistorico();
    }

    [RelayCommand]
    private void DesistirDoCancelamento()
    {
        _confirmandoCancelamento = null;
        RecarregarHistorico();
    }

    [RelayCommand]
    private void CancelarLancamento(LinhaDeHistorico linha)
    {
        _confirmandoCancelamento = null;
        RemessaVip.Core.Dominio.Lancamento? cancelado = null;
        if (_balcao.Executar(() => cancelado = _servico.Cancelar(linha.Id), Erro) && cancelado is not null)
        {
            Ok($"Lançamento de {linha.Quando} ({linha.Pacotes}) cancelado. Lançou errado? Lance de novo o valor certo na aba Lançar.");
        }

        RecarregarHistorico();
    }

    public void Atualizar()
    {
        var idSelecionado = Selecionado?.Cliente.Id;
        var posicoes = _servico.Painel.Ranking.ToDictionary(p => p.Cliente.Id);
        var filtro = Filtro.Trim();

        Lista.Clear();
        foreach (var cliente in _servico.Clientes
                     .Where(c => MostrarInativos || c.Ativo)
                     .Where(c => filtro.Length == 0 || Nomes.Contem(c.NomeExibicao, filtro))
                     .OrderBy(c => c.NomeExibicao, Nomes.Ordenacao))
        {
            var noMes = posicoes.TryGetValue(cliente.Id, out var p)
                ? $"{Formatacao.Posicao(p.Posicao)} · {Formatacao.Numero(p.TotalPacotes)}"
                : "—";
            Lista.Add(new LinhaDeCliente(cliente, cliente.NomeExibicao, cliente.Ativo ? "" : "inativo", noMes));
        }

        Selecionado = Lista.FirstOrDefault(l => l.Cliente.Id == idSelecionado);
    }

    [RelayCommand]
    private void Cadastrar()
    {
        Cliente? novo = null;
        if (_balcao.Executar(() => novo = _servico.CadastrarCliente(NovoNome), erro => ErroNovoNome = erro) && novo is not null)
        {
            NovoNome = "";
            Filtro = "";
            Atualizar();
            Selecionado = Lista.FirstOrDefault(l => l.Cliente.Id == novo.Id);
            Ok($"Cadastrado: {novo.NomeExibicao}");
        }
    }

    [RelayCommand]
    private void SalvarNome()
    {
        if (Selecionado is not { } linha)
        {
            return;
        }

        if (_balcao.Executar(() => _servico.Renomear(linha.Cliente.Id, NomeEditado), Erro))
        {
            Ok("Nome salvo. O Telão já mostra o nome novo.");
        }
    }

    [RelayCommand]
    private void SalvarObservacao()
    {
        if (Selecionado is not { } linha)
        {
            return;
        }

        if (_balcao.Executar(() => _servico.AlterarObservacao(linha.Cliente.Id, ObservacaoEditada), Erro))
        {
            Atualizar();
            Ok("Observação salva.");
        }
    }

    [RelayCommand]
    private void AlternarAtivo()
    {
        if (Selecionado is not { } linha)
        {
            return;
        }

        var reativar = !linha.Cliente.Ativo;
        var ok = _balcao.Executar(
            () =>
            {
                if (reativar)
                {
                    _servico.Reativar(linha.Cliente.Id);
                }
                else
                {
                    _servico.Inativar(linha.Cliente.Id);
                }
            },
            // Nome repetido (RN-42): "Já existe um cliente com esse nome." sozinho não diz o que fazer.
            erro => Erro(reativar && HaOutroAtivoComEsseNome(linha)
                ? $"Não deu para reativar. {erro} Renomeie um dos dois e tente de novo."
                : erro));

        if (ok)
        {
            if (!reativar && !MostrarInativos)
            {
                MostrarInativos = true;
            }

            Atualizar();
            Selecionado = Lista.FirstOrDefault(l => l.Cliente.Id == linha.Cliente.Id);
            Ok(reativar
                ? $"{linha.Nome} voltou ao ranking."
                : $"{linha.Nome} saiu do Telão. Os lançamentos continuam guardados. Foi sem querer? Clique em Reativar.");
        }
    }

    private bool HaOutroAtivoComEsseNome(LinhaDeCliente linha) =>
        _servico.Clientes.Any(c => c.Ativo && c.Id != linha.Cliente.Id && Nomes.Iguais(c.NomeExibicao, linha.Nome));

    private void Ok(string texto)
    {
        MensagemDeErro = false;
        Mensagem = texto;
    }

    private void Erro(string texto)
    {
        MensagemDeErro = true;
        Mensagem = texto;
    }
}
