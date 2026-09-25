"""
Implementação de referência, independente da biblioteca C#, usada para conferir os exemplos dos testes.
Escrita a partir das especificações públicas (Receita Federal, Caixa, Denatran, Febraban e Luhn),
com código propositalmente diferente do C# para que um erro não se repita nos dois lados.

Uso: python referencia.py  -> imprime exemplos válidos e confere os exemplos conhecidos.
"""
import random


def dv_mod11_receita(valores, pesos):
    resto = sum(v * p for v, p in zip(valores, pesos)) % 11
    return 0 if resto < 2 else 11 - resto


def cpf_valido(cpf):
    d = [int(c) for c in cpf if c.isdigit()]
    if len(d) != 11 or len(set(d)) == 1:
        return False
    d1 = dv_mod11_receita(d[:9], range(10, 1, -1))
    d2 = dv_mod11_receita(d[:9] + [d1], range(11, 1, -1))
    return d[9:] == [d1, d2]


def cnpj_valido(cnpj):
    c = [x for x in cnpj.upper() if x.isalnum()]
    if len(c) != 14 or not (c[12].isdigit() and c[13].isdigit()) or len(set(c)) == 1:
        return False
    valores = [ord(x) - 48 for x in c[:12]]
    d1 = dv_mod11_receita(valores, [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2])
    d2 = dv_mod11_receita(valores + [d1], [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2])
    return c[12:] == [str(d1), str(d2)]


def pis_valido(pis):
    d = [int(c) for c in pis if c.isdigit()]
    if len(d) != 11 or len(set(d)) == 1:
        return False
    dv = 11 - sum(v * p for v, p in zip(d[:10], [3, 2, 9, 8, 7, 6, 5, 4, 3, 2])) % 11
    return d[10] == (0 if dv >= 10 else dv)


def renavam_valido(renavam):
    d = [int(c) for c in renavam.zfill(11)]
    if len(d) != 11 or len(set(d)) == 1:
        return False
    dv = sum(v * p for v, p in zip(d[:10], [3, 2, 9, 8, 7, 6, 5, 4, 3, 2])) * 10 % 11
    return d[10] == (0 if dv == 10 else dv)


def luhn_valido(numero):
    total = 0
    for i, c in enumerate(reversed(numero)):
        n = int(c)
        if i % 2 == 1:
            n *= 2
            if n > 9:
                n -= 9
        total += n
    return total % 10 == 0


def mod10(numeros):
    soma = 0
    for i, c in enumerate(reversed(numeros)):
        p = int(c) * (2 if i % 2 == 0 else 1)
        soma += p // 10 + p % 10
    return (10 - soma % 10) % 10


def pesos_2_a_9(numeros):
    return sum(int(c) * (2 + i % 8) for i, c in enumerate(reversed(numeros)))


def boleto_bancario_valido(linha):
    ld = "".join(c for c in linha if c.isdigit())
    if len(ld) != 47:
        return False
    for ini, fim in ((0, 9), (10, 20), (21, 31)):
        if mod10(ld[ini:fim]) != int(ld[fim]):
            return False
    barras = ld[0:4] + ld[32] + ld[33:47] + ld[4:9] + ld[10:20] + ld[21:31]
    dv = 11 - pesos_2_a_9(barras[:4] + barras[5:]) % 11
    return int(barras[4]) == (1 if dv in (0, 10, 11) else dv)


def arrecadacao_valida(linha):
    ld = "".join(c for c in linha if c.isdigit())
    if len(ld) != 48 or ld[0] != "8":
        return False
    m10 = ld[2] in "67"

    def dv(n):
        if m10:
            return mod10(n)
        r = pesos_2_a_9(n) % 11
        return 0 if r in (0, 1) else 11 - r

    blocos = [ld[i * 12:i * 12 + 11] for i in range(4)]
    if any(dv(b) != int(ld[i * 12 + 11]) for i, b in enumerate(blocos)):
        return False
    barras = "".join(blocos)
    return dv(barras[:3] + barras[4:]) == int(barras[3])


def gerar(funcao_valida, montar, n=4, semente=2026):
    r = random.Random(semente)
    saida = []
    while len(saida) < n:
        candidato = montar(r)
        if funcao_valida(candidato):
            saida.append(candidato)
    return saida


if __name__ == "__main__":
    conhecidos = {
        "CPF 529.982.247-25": cpf_valido("529.982.247-25"),
        "CNPJ 11.222.333/0001-81": cnpj_valido("11.222.333/0001-81"),
        "CNPJ alfanumérico da Receita 12.ABC.345/01DE-35": cnpj_valido("12.ABC.345/01DE-35"),
        "Visa 4111111111111111": luhn_valido("4111111111111111"),
        "Mastercard 5555555555554444": luhn_valido("5555555555554444"),
        "Amex 378282246310005": luhn_valido("378282246310005"),
        "Elo 6362970000457013": luhn_valido("6362970000457013"),
        "Hipercard 6062825624254001": luhn_valido("6062825624254001"),
    }
    for nome, ok in conhecidos.items():
        print(("OK  " if ok else "FALHA ") + nome)

    digitos = lambda k: lambda r: "".join(r.choice("0123456789") for _ in range(k))
    print("cpf", gerar(cpf_valido, digitos(11)))
    print("cnpj", gerar(cnpj_valido, lambda r: "".join(r.choice("0123456789ABCDEFGHJKLMNPQRSTUVWXYZ") for _ in range(12)) + digitos(2)(r)))
    print("pis", gerar(pis_valido, digitos(11)))
    print("renavam", gerar(renavam_valido, digitos(11)))
    print("luhn16", gerar(luhn_valido, lambda r: "4" + digitos(15)(r)))


def montar_boleto_bancario(banco, vencimento, valor_centavos, livre):
    """Monta a linha digitável a partir dos campos, pelo manual da Febraban."""
    import datetime
    base = datetime.date(2025, 2, 22)
    fator = 1000 + (vencimento - base).days
    sem_dv = f"{banco}9{fator:04d}{valor_centavos:010d}{livre}"
    dv = 11 - pesos_2_a_9(sem_dv) % 11
    dv = 1 if dv in (0, 10, 11) else dv
    barras = sem_dv[:4] + str(dv) + sem_dv[4:]
    c1 = barras[0:4] + barras[19:24]
    c2 = barras[24:34]
    c3 = barras[34:44]
    return f"{c1}{mod10(c1)}{c2}{mod10(c2)}{c3}{mod10(c3)}{barras[4]}{barras[5:19]}"


def montar_arrecadacao(segmento, valor_centavos, resto):
    sem_dv = f"8{segmento}6{valor_centavos:011d}{resto}"
    barras = sem_dv[:3] + str(mod10(sem_dv)) + sem_dv[3:]
    return "".join(barras[i * 11:(i + 1) * 11] + str(mod10(barras[i * 11:(i + 1) * 11])) for i in range(4))


if __name__ == "__main__":
    import datetime
    b = montar_boleto_bancario("341", datetime.date(2026, 10, 15), 123456, "1234567890123456789012345")
    print("boleto", b, boleto_bancario_valido(b))
    b2 = montar_boleto_bancario("001", datetime.date(2025, 2, 22), 9990, "0000000000000000000000001")
    print("boleto_base", b2, boleto_bancario_valido(b2))
    a = montar_arrecadacao("3", 8790, "00010000000000000000000000001")
    print("arrecadacao", a, arrecadacao_valida(a))


def montar_arrecadacao_mod11(segmento, identificador, valor, resto):
    """Arrecadação com identificador 8 ou 9: dígitos em módulo 11 (resto 0 ou 1 vira 0)."""
    def m11(n):
        r = pesos_2_a_9(n) % 11
        return 0 if r in (0, 1) else 11 - r
    sem_dv = f"8{segmento}{identificador}{valor:011d}{resto}"
    barras = sem_dv[:3] + str(m11(sem_dv)) + sem_dv[3:]
    return "".join(barras[i * 11:(i + 1) * 11] + str(m11(barras[i * 11:(i + 1) * 11])) for i in range(4))


if __name__ == "__main__":
    for seg, ident, valor, resto in (("5", "8", 15432, "12340000000000000000000000077"),
                                     ("2", "9", 777, "00000000000000000000000000001"),
                                     ("1", "7", 999, "00000000000000000000000000002")):
        if ident in "89":
            l = montar_arrecadacao_mod11(seg, ident, valor, resto)
        else:
            sem_dv = f"8{seg}{ident}{valor:011d}{resto}"
            barras = sem_dv[:3] + str(mod10(sem_dv)) + sem_dv[3:]
            l = "".join(barras[i * 11:(i + 1) * 11] + str(mod10(barras[i * 11:(i + 1) * 11])) for i in range(4))
        print("arrecadacao", ident, l, arrecadacao_valida(l))
