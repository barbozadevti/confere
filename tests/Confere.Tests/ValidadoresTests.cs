using System.ComponentModel.DataAnnotations;

namespace Confere.Tests;

public class ValidadoresTests
{
    [Fact]
    public void Catalogo_tem_os_onze_validadores_com_tipos_unicos()
    {
        var tipos = Validadores.Todos.Select(v => v.Tipo).ToList();
        Assert.Equal(11, tipos.Count);
        Assert.Equal(tipos.Count, tipos.Distinct().Count());
        Assert.All(Validadores.Todos, v => Assert.False(string.IsNullOrWhiteSpace(v.Nome + v.Descricao)));
    }

    [Theory]
    [InlineData("CPF")]
    [InlineData(" cnpj ")]
    [InlineData("Pix")]
    public void Encontra_pelo_tipo_sem_diferenciar_maiusculas(string tipo) => Assert.NotNull(Validadores.Por(tipo));

    [Fact]
    public void Tipo_desconhecido_explica_os_aceitos()
    {
        Assert.Null(Validadores.Por("rg"));
        var r = Validadores.Validar("rg", "123");
        Assert.False(r.Valido);
        Assert.StartsWith("Tipo desconhecido. Use: cpf, cnpj, cep", r.Erro);
    }

    [Fact]
    public void Validar_pelo_tipo_usa_o_validador_certo() =>
        Assert.Equal("529.982.247-25", Validadores.Validar("cpf", "52998224725").Formatado);

    [Theory]
    [InlineData("529.982.247-25", new[] { "cpf", "pix" })]
    [InlineData("12.ABC.345/01DE-35", new[] { "cnpj", "pix" })]
    [InlineData("ana@exemplo.com", new[] { "email", "pix" })]
    [InlineData("BRA2E19", new[] { "placa" })]
    [InlineData("01310-100", new[] { "cep" })]
    [InlineData("4111 1111 1111 1111", new[] { "cartao" })]
    [InlineData("15188447294", new[] { "renavam", "pis" })] // PIS e RENAVAM têm o mesmo cálculo
    public void Identifica_o_que_o_valor_e(string valor, string[] tipos) =>
        Assert.Equal(tipos, Validadores.Identificar(valor).Select(r => r.Tipo));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("nada a ver")]
    public void Identificar_sem_resultado_devolve_lista_vazia(string? valor) => Assert.Empty(Validadores.Identificar(valor));
}

public class AtributosTests
{
    private sealed class Cliente
    {
        [Display(Name = "CPF do titular")]
        [Cpf]
        public string? Documento { get; set; }

        [Cnpj] public string? Empresa { get; set; }
        [Cep] public string? Cep { get; set; }
        [Telefone] public string? Celular { get; set; }
        [EmailBr] public string? Email { get; set; }
        [ChavePix] public string? Pix { get; set; }
        [Placa] public string? Veiculo { get; set; }
        [Documento("boleto", ErrorMessage = "Boleto inválido.")] public string? Boleto { get; set; }
    }

    private static List<ValidationResult> Validar(object modelo)
    {
        var erros = new List<ValidationResult>();
        Validator.TryValidateObject(modelo, new ValidationContext(modelo), erros, validateAllProperties: true);
        return erros;
    }

    [Fact]
    public void Modelo_valido_nao_tem_erros()
    {
        var cliente = new Cliente
        {
            Documento = "529.982.247-25", Empresa = "11.222.333/0001-81", Cep = "01310-100", Celular = "(11) 98765-4321",
            Email = "ana@exemplo.com", Pix = "ana@exemplo.com", Veiculo = "BRA2E19",
            Boleto = "34191234546789012345767890123457716000000123456",
        };
        Assert.Empty(Validar(cliente));
    }

    [Fact]
    public void Campos_vazios_passam_para_combinar_com_Required() => Assert.Empty(Validar(new Cliente { Documento = "" }));

    [Fact]
    public void Erro_usa_o_nome_de_exibicao_e_aponta_o_campo()
    {
        var erro = Assert.Single(Validar(new Cliente { Documento = "111.111.111-11" }));
        Assert.Equal("CPF do titular: CPF com todos os dígitos iguais não existe.", erro.ErrorMessage);
        Assert.Equal(["Documento"], erro.MemberNames);
    }

    [Fact]
    public void Mensagem_personalizada_tem_prioridade()
    {
        var erro = Assert.Single(Validar(new Cliente { Boleto = "123" }));
        Assert.Equal("Boleto inválido.", erro.ErrorMessage);
    }

    [Fact]
    public void Aponta_todos_os_campos_invalidos()
    {
        var erros = Validar(new Cliente { Empresa = "1", Cep = "1", Celular = "1", Email = "1", Pix = "1", Veiculo = "1" });
        Assert.Equal(["Empresa", "Cep", "Celular", "Email", "Pix", "Veiculo"], erros.SelectMany(e => e.MemberNames));
    }
}

public class DigitosTests
{
    [Theory]
    [InlineData("123.456-78", "12345678")]
    [InlineData("abc", "")]
    [InlineData(null, "")]
    [InlineData("١٢٣", "")] // dígitos árabes não contam: só ASCII
    public void Somente_mantem_digitos_ascii(string? entrada, string esperado) => Assert.Equal(esperado, Digitos.Somente(entrada));

    [Fact]
    public void Limpar_devolve_null_se_houver_caractere_nao_permitido()
    {
        Assert.Equal("123", Digitos.Limpar(" 1.2-3 ", char.IsAsciiDigit));
        Assert.Null(Digitos.Limpar("1a3", char.IsAsciiDigit));
        Assert.Null(Digitos.Limpar(null, char.IsAsciiDigit));
    }

    [Theory]
    [InlineData("7992739871", 3)]  // exemplo clássico do Luhn: 79927398713
    [InlineData("0", 0)]
    [InlineData("", 0)]
    public void Modulo10(string numeros, int dv) => Assert.Equal(dv, Digitos.Modulo10(numeros));

    [Fact]
    public void Repetidos()
    {
        Assert.True(Digitos.Repetidos("0000"));
        Assert.False(Digitos.Repetidos("0001"));
        Assert.False(Digitos.Repetidos(""));
    }
}
