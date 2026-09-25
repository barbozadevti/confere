namespace Confere.Tests;

// Os exemplos válidos vêm de tests/referencia/referencia.py, uma implementação independente
// escrita a partir das especificações, para a biblioteca não ser testada contra ela mesma.

public class CpfTests
{
    [Theory]
    [InlineData("529.982.247-25")]
    [InlineData("26714751362")]
    [InlineData("243.854.690-59")]
    [InlineData(" 549.092.188-90 ")]
    [InlineData("03468420340")]
    public void Aceita_cpfs_validos_com_ou_sem_pontuacao(string cpf) => Assert.True(Cpf.EhValido(cpf));

    [Theory]
    [InlineData(null, "Informe o CPF.")]
    [InlineData("   ", "Informe o CPF.")]
    [InlineData("529.982.247-2A", "O CPF só pode ter números, pontos e hífen.")]
    [InlineData("529.982.247", "O CPF tem 11 dígitos; foram informados 9.")]
    [InlineData("111.111.111-11", "CPF com todos os dígitos iguais não existe.")]
    [InlineData("529.982.247-24", "Dígitos verificadores não conferem.")]
    [InlineData("529.982.247-35", "Dígitos verificadores não conferem.")]
    public void Recusa_com_a_mensagem_certa(string? cpf, string erro)
    {
        var resultado = Cpf.Validar(cpf);
        Assert.False(resultado.Valido);
        Assert.Equal(erro, resultado.Erro);
        Assert.Null(resultado.Normalizado);
    }

    [Fact]
    public void Formata_normaliza_e_mascara_para_a_LGPD()
    {
        var r = Cpf.Validar("52998224725");
        Assert.Equal("52998224725", r.Normalizado);
        Assert.Equal("529.982.247-25", r.Formatado);
        Assert.Equal("***.982.247-**", r.Detalhes["Mascarado (LGPD)"]);
    }

    [Theory]
    [InlineData("529.982.247-25", "ES e RJ")]   // 9º dígito 7
    [InlineData("03468420340", "CE, MA e PI")] // 9º dígito 3
    [InlineData("54909218890", "SP")]          // 9º dígito 8
    public void Informa_a_regiao_fiscal_pelo_nono_digito(string cpf, string regiao) =>
        Assert.Equal(regiao, Cpf.Validar(cpf).Detalhes["Região fiscal"]);

    [Theory]
    [InlineData("123", "123")]
    [InlineData(null, "")]
    public void Formatar_e_mascarar_nao_inventam_quando_o_tamanho_e_errado(string? entrada, string esperado)
    {
        Assert.Equal(esperado, Cpf.Formatar(entrada));
        Assert.Equal("", Cpf.Mascarar(entrada));
    }

    [Fact]
    public void Calcula_os_verificadores() => Assert.Equal("25", Cpf.Verificadores("529982247"));

    [Fact]
    public void Gera_com_semente_de_forma_reproduzivel() =>
        Assert.Equal(Cpf.Gerar(new Random(7)), Cpf.Gerar(new Random(7)));
}

public class CnpjTests
{
    [Theory]
    [InlineData("11.222.333/0001-81", "Numérico", "Matriz")]
    [InlineData("12.ABC.345/01DE-35", "Alfanumérico (a partir de 2026)", "Filial 01DE")] // exemplo oficial da Receita
    [InlineData("12.abc.345/01de-35", "Alfanumérico (a partir de 2026)", "Filial 01DE")] // minúsculas são aceitas
    [InlineData("6GKCCUR125A520", "Alfanumérico (a partir de 2026)", "Filial 25A5")]
    [InlineData("UZLD1GAWW92B26", "Alfanumérico (a partir de 2026)", "Filial W92B")]
    public void Aceita_cnpjs_numericos_e_alfanumericos(string cnpj, string formato, string estabelecimento)
    {
        var r = Cnpj.Validar(cnpj);
        Assert.True(r.Valido, r.Erro);
        Assert.Equal(formato, r.Detalhes["Formato"]);
        Assert.Equal(estabelecimento, r.Detalhes["Estabelecimento"]);
    }

    [Theory]
    [InlineData(null, "Informe o CNPJ.")]
    [InlineData("11.222.333/0001-8", "O CNPJ tem 14 caracteres; foram informados 13.")]
    [InlineData("11.222.333/0001-8#", "O CNPJ só pode ter letras, números, pontos, barra e hífen.")]
    [InlineData("12.ABC.345/01DE-3A", "Os dois últimos caracteres (dígitos verificadores) são sempre números.")]
    [InlineData("00.000.000/0000-00", "CNPJ com todos os caracteres iguais não existe.")]
    [InlineData("11.222.333/0001-82", "Dígitos verificadores não conferem.")]
    [InlineData("12.ABC.345/01DF-35", "Dígitos verificadores não conferem.")]
    public void Recusa_com_a_mensagem_certa(string? cnpj, string erro) => Assert.Equal(erro, Cnpj.Validar(cnpj).Erro);

    [Fact]
    public void Formata_e_informa_a_raiz()
    {
        var r = Cnpj.Validar("11222333000181");
        Assert.Equal("11.222.333/0001-81", r.Formatado);
        Assert.Equal("11222333", r.Detalhes["Raiz (empresa)"]);
        Assert.Equal("12.ABC.345/01DE-35", Cnpj.Formatar("12abc34501de35"));
        Assert.Equal("curto", Cnpj.Formatar("curto"));
    }

    [Fact]
    public void Calcula_os_verificadores_do_exemplo_da_Receita() => Assert.Equal("35", Cnpj.Verificadores("12ABC34501DE"));

    [Fact]
    public void Gera_cnpj_alfanumerico_com_letra_e_de_matriz()
    {
        var cnpj = Cnpj.Gerar(new Random(3), alfanumerico: true);
        Assert.Contains(cnpj[..8], c => char.IsAsciiLetter(c));
        Assert.Equal("0001", cnpj[8..12]);
        Assert.True(Cnpj.EhValido(cnpj));
    }
}

public class PisRenavamTests
{
    [Theory]
    [InlineData("15188447294")]
    [InlineData("055.76169.87-1")]
    [InlineData("27317784864")]
    [InlineData("60013041189")]
    public void Aceita_pis_valido(string pis) => Assert.True(Pis.EhValido(pis));

    [Theory]
    [InlineData(null, "Informe o PIS/NIS.")]
    [InlineData("1518844729X", "O PIS só pode ter números, pontos e hífen.")]
    [InlineData("1518844729", "O PIS tem 11 dígitos; foram informados 10.")]
    [InlineData("00000000000", "PIS com todos os dígitos iguais não existe.")]
    [InlineData("15188447295", "Dígito verificador não confere.")]
    public void Recusa_pis_invalido(string? pis, string erro) => Assert.Equal(erro, Pis.Validar(pis).Erro);

    [Fact]
    public void Formata_pis() => Assert.Equal("151.88447.29-4", Pis.Validar("15188447294").Formatado);

    [Theory]
    [InlineData("15188447294")]
    [InlineData("60013041189")]
    public void Aceita_renavam_valido(string renavam) => Assert.True(Renavam.EhValido(renavam));

    [Fact]
    public void Renavam_de_9_digitos_ganha_zeros_a_esquerda()
    {
        // 00 + 9 dígitos: gera com o próprio cálculo a partir de um corpo que começa com 00.
        var corpo = "0012345678";
        var renavam = corpo + Renavam.Verificador(corpo);
        var r = Renavam.Validar(renavam[2..]);
        Assert.True(r.Valido);
        Assert.Equal(renavam, r.Normalizado);
    }

    [Theory]
    [InlineData(null, "Informe o RENAVAM.")]
    [InlineData("1518844729A", "O RENAVAM só tem números.")]
    [InlineData("1518844", "O RENAVAM tem 11 dígitos; foram informados 7.")]
    [InlineData("99999999999", "RENAVAM com todos os dígitos iguais não existe.")]
    [InlineData("15188447295", "Dígito verificador não confere.")]
    public void Recusa_renavam_invalido(string? renavam, string erro) => Assert.Equal(erro, Renavam.Validar(renavam).Erro);

    /// <summary>
    /// Curiosidade encontrada pela referência em Python: com os mesmos pesos, 10·s mod 11 (RENAVAM)
    /// e 11 − s mod 11 (PIS) dão sempre o mesmo dígito. Todo PIS válido é um RENAVAM válido.
    /// </summary>
    [Fact]
    public void Pis_e_renavam_usam_calculos_equivalentes()
    {
        for (var semente = 0; semente < 500; semente++)
        {
            var pis = Pis.Gerar(new Random(semente));
            Assert.True(Renavam.EhValido(pis), pis);
        }
    }
}
