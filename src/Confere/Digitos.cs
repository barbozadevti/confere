using System.Text;

namespace Confere;

/// <summary>Utilitários de limpeza de texto e cálculos de dígito verificador (módulo 10 e 11).</summary>
public static class Digitos
{
    /// <summary>Mantém só os dígitos: "123.456.789-09" vira "12345678909".</summary>
    public static string Somente(string? valor)
    {
        if (string.IsNullOrEmpty(valor))
            return "";
        var texto = new StringBuilder(valor.Length);
        foreach (var c in valor)
            if (char.IsAsciiDigit(c))
                texto.Append(c);
        return texto.ToString();
    }

    /// <summary>
    /// Remove a pontuação aceita (pontos, hífens, barras e espaços). Devolve null se sobrar algum
    /// caractere fora de <paramref name="permitido"/>, para o erro ser explícito em vez de ignorado.
    /// </summary>
    public static string? Limpar(string? valor, Func<char, bool> permitido, string pontuacao = ".-/ ")
    {
        if (valor is null)
            return null;
        var texto = new StringBuilder(valor.Length);
        foreach (var c in valor.Trim())
        {
            if (pontuacao.Contains(c))
                continue;
            if (!permitido(c))
                return null;
            texto.Append(c);
        }
        return texto.ToString();
    }

    /// <summary>Todos os caracteres iguais (ex.: "11111111111"), que passam no cálculo mas não existem.</summary>
    public static bool Repetidos(string valor) => valor.Length > 0 && valor.All(c => c == valor[0]);

    /// <summary>
    /// Módulo 11 com pesos informados, no formato da Receita Federal:
    /// resto menor que 2 vira 0; senão, 11 menos o resto.
    /// </summary>
    public static int Modulo11(ReadOnlySpan<int> valores, ReadOnlySpan<int> pesos)
    {
        var soma = 0;
        for (var i = 0; i < valores.Length; i++)
            soma += valores[i] * pesos[i];
        var resto = soma % 11;
        return resto < 2 ? 0 : 11 - resto;
    }

    /// <summary>
    /// Módulo 10 (Luhn/Febraban): pesos 2 e 1 alternados a partir da direita; produtos acima de 9
    /// somam os próprios algarismos.
    /// </summary>
    public static int Modulo10(ReadOnlySpan<char> numeros)
    {
        var soma = 0;
        var peso = 2;
        for (var i = numeros.Length - 1; i >= 0; i--)
        {
            var produto = (numeros[i] - '0') * peso;
            soma += produto > 9 ? produto - 9 : produto;
            peso = peso == 2 ? 1 : 2;
        }
        return (10 - soma % 10) % 10;
    }

    internal static int[] ParaNumeros(string digitos) => digitos.Select(c => c - '0').ToArray();

    internal static string Aleatorios(Random r, int quantidade) =>
        string.Concat(Enumerable.Range(0, quantidade).Select(_ => (char)('0' + r.Next(10))));
}
