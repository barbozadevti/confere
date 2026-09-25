using System.ComponentModel.DataAnnotations;

namespace Confere.Tests;

/// <summary>
/// Casos de borda apontados pelo relatório de cobertura: caminhos que nenhum exemplo "comum" exercitava.
/// </summary>
public class BordasTests
{
    // Contas de arrecadação em módulo 11 (identificador 8 e 9), montadas pela referência em Python.
    // Antes destes testes, o cálculo em módulo 11 da arrecadação nunca tinha sido executado.
    private const string OrgaoPublicoModulo11 = "858600000012543212340005000000000000000000000779";
    private const string SaneamentoReferencia = "829500000009077700000001000000000000000000000019";
    private const string PrefeituraReferencia = "817600000001099900000003000000000000000000000026";

    [Fact]
    public void Arrecadacao_em_modulo_11_com_valor()
    {
        var r = Boleto.Validar(OrgaoPublicoModulo11);
        Assert.True(r.Valido, r.Erro);
        Assert.Equal("Órgãos governamentais", r.Detalhes["Segmento"]);
        Assert.Equal("R$ 154,32", r.Detalhes["Valor"]);
        Assert.Equal(OrgaoPublicoModulo11, Boleto.Validar(r.Detalhes["Código de barras"]).Normalizado);
    }

    [Theory]
    [InlineData(SaneamentoReferencia, "Saneamento")]  // identificador 9: módulo 11, valor de referência
    [InlineData(PrefeituraReferencia, "Prefeituras")] // identificador 7: módulo 10, valor de referência
    public void Arrecadacao_com_valor_de_referencia(string linha, string segmento)
    {
        var r = Boleto.Validar(linha);
        Assert.True(r.Valido, r.Erro);
        Assert.Equal(segmento, r.Detalhes["Segmento"]);
        Assert.Equal("Referência (não é o valor em reais)", r.Detalhes["Valor"]);
    }

    [Fact]
    public void Arrecadacao_em_modulo_11_aponta_o_bloco_errado() =>
        Assert.Equal("O dígito do 1º bloco não confere. Confira a digitação.",
            Boleto.Validar("858600000011543212340005000000000000000000000779").Erro);

    [Fact]
    public void Codigo_de_barras_de_arrecadacao_com_erros()
    {
        var codigo = Boleto.Validar(OrgaoPublicoModulo11).Detalhes["Código de barras"];
        Assert.Equal("O dígito verificador geral não confere.", Boleto.Validar(codigo[..3] + '0' + codigo[4..]).Erro);
        Assert.Equal("Identificador de valor inválido (3º dígito deve ser 6, 7, 8 ou 9).", Boleto.Validar("85" + '1' + codigo[3..]).Erro);
    }

    [Fact]
    public void Boleto_de_banco_desconhecido_e_sem_vencimento()
    {
        // Monta um código de barras com banco 999 e fator 0000 (à vista) e confere pelo próprio DV.
        var semDv = "9999" + "0000" + "0000012345" + new string('1', 25);
        for (var dv = 1; dv <= 9; dv++)
        {
            var r = Boleto.Validar(semDv[..4] + dv + semDv[4..], new DateOnly(2026, 9, 24));
            if (!r.Valido)
                continue;
            Assert.Equal("999", r.Detalhes["Banco"]);
            Assert.Equal("Sem vencimento (à vista)", r.Detalhes["Vencimento"]);
            Assert.Equal("R$ 123,45", r.Detalhes["Valor"]);
            return;
        }
        Assert.Fail("Nenhum DV geral de 1 a 9 foi aceito.");
    }

    [Theory]
    [InlineData("2025-02-21", 9999)]
    [InlineData("2025-02-22", 1000)]
    [InlineData("2000-07-03", 1000)]
    public void Fator_das_datas_nas_duas_bases(string data, int fator) => Assert.Equal(fator, Boleto.Fator(DateOnly.Parse(data)));

    [Fact]
    public void Geradores_funcionam_sem_semente()
    {
        Assert.All(Validadores.Todos, v => Assert.True(v.Validar(v.Gerar()).Valido, v.Tipo));
        Assert.True(Cnpj.EhValido(Cnpj.Gerar(alfanumerico: true)));
        Assert.True(Boleto.EhValido(Boleto.GerarArrecadacao()));
        Assert.True(Telefone.EhValido(Telefone.Gerar(null, celular: false)));
        Assert.True(Cartao.EhValido(Cartao.Gerar(null, "American Express")));
    }

    [Fact]
    public void Amex_com_37_e_formatado_em_4_6_5()
    {
        string? amex37 = null;
        for (var s = 0; amex37 is null; s++)
            if (Cartao.Gerar(new Random(s), "American Express") is { } n && n.StartsWith("37"))
                amex37 = n;
        Assert.Equal(3, Cartao.Formatar(amex37).Split(' ').Length);
    }

    [Fact]
    public void Luhn_recusa_textos_e_numeros_curtos()
    {
        Assert.False(Cartao.Luhn("0"));
        Assert.False(Cartao.Luhn("4111a11111111111"));
    }

    [Fact]
    public void Atalhos_EhValido_de_todos_os_tipos()
    {
        Assert.True(Cep.EhValido("01310-100"));
        Assert.True(Email.EhValido("a@b.com"));
        Assert.True(Placa.EhValido("BRA2E19"));
        Assert.True(ChavePix.EhValido("+5511987654321"));
        Assert.True(Boleto.EhValido(Boleto.GerarBancario()));
        Assert.False(Telefone.EhCelular("123"));
    }

    [Theory]
    [InlineData("123")]
    [InlineData(null)]
    public void Formatar_devolve_a_entrada_quando_nao_da_para_formatar(string? entrada)
    {
        Assert.Equal(entrada ?? "", Cep.Formatar(entrada));
        Assert.Equal(entrada ?? "", Pis.Formatar(entrada));
        Assert.Equal(entrada ?? "", Telefone.Formatar(entrada));
        Assert.Equal(entrada ?? "", Cnpj.Formatar(entrada));
    }

    [Fact]
    public void Cnpj_com_letra_no_ultimo_digito_verificador() =>
        Assert.Equal("Os dois últimos caracteres (dígitos verificadores) são sempre números.", Cnpj.Validar("12ABC34501DE3A").Erro);

    private sealed class Pedido
    {
        [Cep] public int Numero { get; set; }
    }

    [Fact]
    public void Atributo_converte_valores_que_nao_sao_texto_e_funciona_sem_propriedade()
    {
        var pedido = new Pedido { Numero = 1310100 }; // vira "1310100": 7 dígitos
        var erros = new List<ValidationResult>();
        Validator.TryValidateObject(pedido, new ValidationContext(pedido), erros, true);
        Assert.Equal("Numero: O CEP tem 8 dígitos; foram informados 7.", Assert.Single(erros).ErrorMessage);

        // Validação avulsa, sem propriedade: o erro não aponta membro nenhum.
        var resultado = new DocumentoAttribute("cep").GetValidationResult("1", new ValidationContext(new object()));
        Assert.Empty(resultado!.MemberNames);
    }
}
