using RemessaVip.Core.Regras;
using static RemessaVip.Core.Tests.Apoio.Dados;

namespace RemessaVip.Core.Tests.Regras;

public class ValidacoesTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(200)]
    [InlineData(9999)]
    public void RN10_pacotes_de_1_a_9999_sao_validos(int pacotes)
    {
        Assert.Null(Validacoes.Pacotes(pacotes));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(10000)]
    public void RN10_pacotes_fora_da_faixa_tem_mensagem_simples(int pacotes)
    {
        Assert.Equal("Digite um número de 1 a 9.999.", Validacoes.Pacotes(pacotes));
    }

    private static readonly DateTimeOffset Agora = Em(2026, 11, 26, 15, 0);

    [Fact]
    public void RN11_dia_anterior_do_mesmo_mes_e_valido()
    {
        Assert.Null(Validacoes.DataDoLancamento(Em(2026, 11, 1, 9, 0), Agora));
        Assert.Null(Validacoes.DataDoLancamento(Agora, Agora));
    }

    [Fact]
    public void RN11_data_futura_e_recusada()
    {
        Assert.Equal("Não dá para lançar em data futura.", Validacoes.DataDoLancamento(Agora.AddMinutes(1), Agora));
    }

    [Fact]
    public void RN11_mes_anterior_e_recusado()
    {
        Assert.Equal("Só dá para lançar em dias deste mês.", Validacoes.DataDoLancamento(Em(2026, 10, 31, 18, 0), Agora));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void RN40_nome_vazio_e_recusado(string nome)
    {
        Assert.Equal("Digite o nome do cliente.", Validacoes.NomeDeCliente(nome, [], ignorarId: null));
    }

    [Fact]
    public void RN40_nome_com_mais_de_24_caracteres_e_recusado()
    {
        Assert.Equal("O nome pode ter no máximo 24 letras.",
            Validacoes.NomeDeCliente(new string('A', 25), [], ignorarId: null));
        Assert.Null(Validacoes.NomeDeCliente(new string('A', 24), [], ignorarId: null));
    }

    [Theory]
    [InlineData("Loja da Moda")]
    [InlineData("loja da moda")]
    [InlineData("  LOJA DA MODA ")]
    [InlineData("Lojá da Modã")]
    public void RN42_nome_igual_a_outro_ativo_e_recusado(string nome)
    {
        var existentes = new[] { Cliente("Loja da Moda") };

        Assert.Equal("Já existe um cliente com esse nome.", Validacoes.NomeDeCliente(nome, existentes, ignorarId: null));
    }

    [Fact]
    public void RN42_nome_de_cliente_inativo_pode_ser_reusado()
    {
        Assert.Null(Validacoes.NomeDeCliente("Loja da Moda", [Cliente("Loja da Moda", ativo: false)], ignorarId: null));
    }

    [Fact]
    public void RN42_renomear_para_o_proprio_nome_e_valido()
    {
        var loja = Cliente("Loja da Moda");

        Assert.Null(Validacoes.NomeDeCliente("LOJA DA MODA", [loja], ignorarId: loja.Id));
    }
}
