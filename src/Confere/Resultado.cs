namespace Confere;

/// <summary>
/// Resultado de uma validação: se é válido, a forma normalizada (só o essencial), a forma
/// formatada para exibir, a mensagem de erro em português e detalhes extraídos do valor.
/// </summary>
public sealed record Resultado(
    string Tipo,
    bool Valido,
    string? Normalizado,
    string? Formatado,
    string? Erro,
    IReadOnlyDictionary<string, string> Detalhes)
{
    private static readonly IReadOnlyDictionary<string, string> Vazio = new Dictionary<string, string>();

    public static Resultado Ok(string tipo, string normalizado, string formatado, IReadOnlyDictionary<string, string>? detalhes = null) =>
        new(tipo, true, normalizado, formatado, null, detalhes ?? Vazio);

    public static Resultado Falha(string tipo, string erro) => new(tipo, false, null, null, erro, Vazio);
}

/// <summary>Contrato comum dos validadores, usado pela API e pela identificação automática.</summary>
public interface IValidador
{
    /// <summary>Identificador curto e estável (ex.: "cpf").</summary>
    string Tipo { get; }

    /// <summary>Nome para exibir (ex.: "CPF").</summary>
    string Nome { get; }

    string Descricao { get; }

    Resultado Validar(string? valor);

    /// <summary>Gera um valor válido e fictício, para testes e demonstrações.</summary>
    string Gerar(Random? aleatorio = null);
}
