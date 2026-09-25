using FsCheck;
using FsCheck.Fluent;
using FsCheck.Xunit;

namespace Confere.Tests;

/// <summary>
/// Testes de propriedade (FsCheck): em vez de alguns exemplos escolhidos à mão, cada regra é
/// verificada com centenas de entradas geradas, inclusive textos aleatórios e maliciosos.
/// </summary>
public class PropriedadesTests
{
    public static TheoryData<string> Tipos() => new(Validadores.Todos.Select(v => v.Tipo));

    /// <summary>Nenhum validador lança exceção, seja qual for a entrada (fuzzing).</summary>
    [Property(MaxTest = 500)]
    public bool Nenhum_validador_explode_com_texto_qualquer(string? texto) =>
        Validadores.Todos.All(v =>
        {
            var r = v.Validar(texto);
            return r.Valido ? r.Normalizado is not null && r.Erro is null : r.Erro is not null && r.Normalizado is null;
        });

    /// <summary>Todo valor gerado é aceito pelo próprio validador.</summary>
    [Property(MaxTest = 300)]
    public bool Gerados_sao_sempre_validos(int semente) =>
        Validadores.Todos.All(v => v.Validar(v.Gerar(new Random(semente))).Valido);

    /// <summary>A validação não depende da pontuação: validar o formatado dá o mesmo resultado.</summary>
    [Property(MaxTest = 300)]
    public bool Validar_o_formatado_da_o_mesmo_normalizado(int semente) =>
        Validadores.Todos.All(v =>
        {
            var r = v.Validar(v.Gerar(new Random(semente)));
            return v.Validar(r.Formatado).Normalizado == r.Normalizado;
        });

    /// <summary>Trocar o último dígito de um documento válido sempre o invalida (o verificador é único).</summary>
    [Property(MaxTest = 300)]
    public bool Trocar_o_digito_verificador_invalida(int semente, PositiveInt deslocamento)
    {
        var r = new Random(semente);
        var soma = deslocamento.Get % 9 + 1;
        string Trocar(string s) => s[..^1] + (char)('0' + (s[^1] - '0' + soma) % 10);
        return !Cpf.EhValido(Trocar(Cpf.Gerar(r)))
            && !Cnpj.EhValido(Trocar(Cnpj.Gerar(r, alfanumerico: semente % 2 == 0)))
            && !Pis.EhValido(Trocar(Pis.Gerar(r)))
            && !Cartao.EhValido(Trocar(Cartao.Gerar(r)));
    }

    /// <summary>O Luhn pega qualquer erro de um dígito só, em qualquer posição do cartão.</summary>
    [Property(MaxTest = 500)]
    public bool Luhn_detecta_qualquer_digito_trocado(int semente, NonNegativeInt posicao, PositiveInt deslocamento)
    {
        var numero = Cartao.Gerar(new Random(semente)).ToCharArray();
        var i = posicao.Get % numero.Length;
        numero[i] = (char)('0' + (numero[i] - '0' + deslocamento.Get % 9 + 1) % 10);
        return !Cartao.EhValido(new string(numero));
    }

    /// <summary>O Luhn pega a inversão de dois dígitos vizinhos, exceto 09 ↔ 90 (limitação conhecida).</summary>
    [Property(MaxTest = 500)]
    public bool Luhn_detecta_inversao_de_vizinhos(int semente, NonNegativeInt posicao)
    {
        var numero = Cartao.Gerar(new Random(semente)).ToCharArray();
        var i = posicao.Get % (numero.Length - 1);
        var (a, b) = (numero[i], numero[i + 1]);
        if (a == b || (a, b) is ('0', '9') or ('9', '0'))
            return true;
        (numero[i], numero[i + 1]) = (b, a);
        return !Cartao.EhValido(new string(numero));
    }

    /// <summary>A máscara da LGPD nunca revela os 3 primeiros nem os 2 últimos dígitos do CPF.</summary>
    [Property(MaxTest = 300)]
    public bool Mascara_do_cpf_esconde_as_pontas(int semente)
    {
        var cpf = Cpf.Gerar(new Random(semente));
        var mascarado = Cpf.Mascarar(cpf);
        return mascarado.StartsWith("***.") && mascarado.EndsWith("-**") && mascarado[4..11] == $"{cpf[3..6]}.{cpf[6..9]}";
    }

    /// <summary>Placa antiga → Mercosul → antiga volta ao mesmo lugar.</summary>
    [Property(MaxTest = 300)]
    public bool Conversao_de_placa_e_reversivel(NonNegativeInt numero, int semente)
    {
        var r = new Random(semente);
        var letras = string.Concat(Enumerable.Range(0, 3).Select(_ => (char)('A' + r.Next(26))));
        var antiga = $"{letras}-{numero.Get % 10000:0000}";
        var mercosul = Placa.ParaMercosul(antiga)!;
        return Placa.Validar(mercosul).Detalhes["Equivalente antigo"] == antiga;
    }

    /// <summary>O boleto gerado devolve exatamente o valor e o vencimento pedidos.</summary>
    [Property(MaxTest = 300)]
    public bool Boleto_devolve_valor_e_vencimento(PositiveInt centavos, NonNegativeInt dias, int semente)
    {
        var hoje = new DateOnly(2026, 9, 24);
        var valor = centavos.Get % 10_000_000 / 100m + 0.01m;
        var vencimento = hoje.AddDays(dias.Get % 3000);
        var r = Boleto.Validar(Boleto.GerarBancario(new Random(semente), valor, vencimento), hoje);
        return r.Valido
            && r.Detalhes["Valor"] == valor.ToString("C", new System.Globalization.CultureInfo("pt-BR"))
            && r.Detalhes["Vencimento"] == vencimento.ToString("dd/MM/yyyy");
    }

    /// <summary>Todo CEP gerado cai numa faixa e tem UF.</summary>
    [Property(MaxTest = 300)]
    public bool Cep_gerado_sempre_tem_uf(int semente) => Cep.Uf(Cep.Gerar(new Random(semente))) is not null;
}
