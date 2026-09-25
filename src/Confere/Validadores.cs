using System.ComponentModel.DataAnnotations;

namespace Confere;

/// <summary>Catálogo de todos os validadores, para uso genérico (API, formulários, identificação).</summary>
public static class Validadores
{
    private sealed record Validador(string Tipo, string Nome, string Descricao, Func<string?, Resultado> Validacao, Func<Random?, string> Geracao)
        : IValidador
    {
        public Resultado Validar(string? valor) => Validacao(valor);
        public string Gerar(Random? aleatorio = null) => Geracao(aleatorio);
    }

    // Stryker disable String : nomes e descrições são texto de interface, conferidos na API e na tela.
    public static IReadOnlyList<IValidador> Todos { get; } =
    [
        new Validador(Cpf.Tipo, "CPF", "Cadastro de Pessoas Físicas, com a região fiscal de emissão.", Cpf.Validar, Cpf.Gerar),
        new Validador(Cnpj.Tipo, "CNPJ", "Cadastro Nacional da Pessoa Jurídica, numérico ou alfanumérico (2026).", Cnpj.Validar, r => Cnpj.Gerar(r)),
        new Validador(Cep.Tipo, "CEP", "Código de Endereçamento Postal, com a UF pela faixa dos Correios.", Cep.Validar, Cep.Gerar),
        new Validador(Telefone.Tipo, "Telefone", "Fixo ou celular, com DDD e UF; aceita +55 e o 0 de longa distância.", Telefone.Validar, Telefone.Gerar),
        new Validador(Email.Tipo, "E-mail", "Formato do endereço e sugestão para domínios digitados errado.", Email.Validar, Email.Gerar),
        new Validador(ChavePix.Tipo, "Chave PIX", "Identifica e valida CPF, CNPJ, celular, e-mail ou chave aleatória.", ChavePix.Validar, ChavePix.Gerar),
        new Validador(Boleto.Tipo, "Boleto", "Linha digitável ou código de barras, com banco, valor e vencimento.", Boleto.Validar, Boleto.Gerar),
        new Validador(Cartao.Tipo, "Cartão", "Verificador de Luhn e bandeira (Visa, Mastercard, Elo, Amex, Hipercard...).", Cartao.Validar, Cartao.Gerar),
        new Validador(Placa.Tipo, "Placa", "Placa de veículo no padrão antigo ou Mercosul, com a conversão.", Placa.Validar, Placa.Gerar),
        new Validador(Renavam.Tipo, "RENAVAM", "Registro Nacional de Veículos Automotores.", Renavam.Validar, Renavam.Gerar),
        new Validador(Pis.Tipo, "PIS/NIS", "PIS, PASEP, NIS ou NIT.", Pis.Validar, Pis.Gerar),
    ];
    // Stryker restore String

    public static IValidador? Por(string? tipo) =>
        Todos.FirstOrDefault(v => string.Equals(v.Tipo, tipo?.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Valida pelo tipo; tipo desconhecido gera uma falha explicando os tipos aceitos.</summary>
    public static Resultado Validar(string tipo, string? valor) =>
        Por(tipo)?.Validar(valor)
        ?? Resultado.Falha(tipo, $"Tipo desconhecido. Use: {string.Join(", ", Todos.Select(v => v.Tipo))}.");

    /// <summary>
    /// Descobre o que um valor é: roda todos os validadores e devolve os que aceitaram. Um mesmo
    /// número pode ser, por exemplo, CPF e PIS ao mesmo tempo.
    /// </summary>
    public static IReadOnlyList<Resultado> Identificar(string? valor) =>
        Todos.Select(v => v.Validar(valor)).Where(r => r.Valido).ToList();
}

/// <summary>
/// Atributo de validação para modelos (ASP.NET, Blazor, WPF...): <c>[Documento("cpf")]</c>.
/// Valores vazios passam; combine com <c>[Required]</c> quando o campo for obrigatório.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public class DocumentoAttribute(string tipo) : ValidationAttribute
{
    public string TipoDocumento { get; } = tipo;

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is null || value is string { Length: 0 })
            return ValidationResult.Success;
        var resultado = Validadores.Validar(TipoDocumento, value.ToString());
        if (resultado.Valido)
            return ValidationResult.Success;
        return new ValidationResult(ErrorMessage ?? $"{validationContext.DisplayName}: {resultado.Erro}",
            validationContext.MemberName is { } membro ? [membro] : null);
    }
}

public sealed class CpfAttribute() : DocumentoAttribute(Cpf.Tipo);
public sealed class CnpjAttribute() : DocumentoAttribute(Cnpj.Tipo);
public sealed class CepAttribute() : DocumentoAttribute(Cep.Tipo);
public sealed class TelefoneAttribute() : DocumentoAttribute(Telefone.Tipo);
public sealed class EmailBrAttribute() : DocumentoAttribute(Email.Tipo);
public sealed class ChavePixAttribute() : DocumentoAttribute(ChavePix.Tipo);
public sealed class PlacaAttribute() : DocumentoAttribute(Placa.Tipo);
