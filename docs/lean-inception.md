# Lean Inception: Confere

> Decisões de produto do Confere no formato Lean Inception (Paulo Caroli):
> visão → escopo → personas → jornadas → funcionalidades → sequenciamento → MVP.

---

## 1. Visão do produto

**Para** times de software brasileiros que recebem CPF, CNPJ, CEP, telefone, boleto e chave PIX em formulários e planilhas
**cujo** problema é validar tudo isso com código copiado da internet, sem testes, com mensagens genéricas ("inválido") e já desatualizado (CNPJ alfanumérico de 2026, novo fator de vencimento do boleto de 2025),
**o Confere** é uma biblioteca .NET, uma API e um site
**que** valida, formata e explica cada documento em português, identifica o que um valor é e confere listas inteiras.
**Diferente de** trechos de código avulsos e pacotes sem testes,
**o nosso produto** tem cada regra conferida por uma implementação independente, testes de propriedade e testes de mutação acima de 98%.

## 2. O produto É / NÃO É / FAZ / NÃO FAZ

| É | NÃO É |
|---|---|
| Uma biblioteca .NET pronta para NuGet | Uma consulta à Receita Federal (não diz se o CPF está regular) |
| Uma API e um site para testar ao vivo | Um serviço de busca de endereço por CEP (sem ViaCEP) |
| Um gerador de dados fictícios para testes | Um gerador de documentos "reais" |

| FAZ | NÃO FAZ |
|---|---|
| Valida pelo dígito verificador e pelas regras de formato | Guarda o que é digitado |
| Explica o erro ("o dígito do 2º campo do boleto não confere") | Aceita pagamento ou emite boleto |
| Formata, normaliza e mascara (LGPD) | Valida RG e CNH (regras variam por estado; ainda) |
| Identifica o tipo de um valor colado | Consulta situação cadastral |
| Confere listas com contagem de repetidos | |

## 3. Objetivos do produto

1. **Confiança**: cada regra é testada contra uma fonte independente, não contra ela mesma.
2. **Mensagens úteis**: o usuário final sabe o que corrigir.
3. **Atualizado**: CNPJ alfanumérico (julho de 2026) e fator de vencimento reiniciado (fevereiro de 2025).
4. **Fácil de adotar**: `Cpf.Validar`, `[Cpf]` no modelo ou uma chamada HTTP.

## 4. Personas

### Rafael, desenvolvedor back-end (27 anos)
- **Necessidades:** validar documentos em DTOs sem escrever regra; saber que o código é confiável.

### Júlia, analista de dados (33 anos)
- **Comportamento:** recebe planilhas de clientes com CPFs digitados de todo jeito.
- **Necessidades:** colar uma coluna e saber quais estão errados ou repetidos.

### Marcos, analista de QA (30 anos)
- **Necessidades:** CPFs, CNPJs, boletos e cartões fictícios que passem na validação, para testes.

### Dona Lúcia, atendente (54 anos)
- **Necessidades:** saber, ao digitar o CPF do cliente, se errou algum número, e qual é o problema.

## 5. Jornadas

**Rafael protege um cadastro**
1. Instala o pacote e marca `[Required, Cpf]` e `[Cep]` no modelo.
2. A API devolve 400 com "CPF: dígitos verificadores não conferem" no campo certo.

**Júlia limpa a base**
1. Abre **Em lote**, escolhe CPF e cola 800 linhas.
2. Vê 742 válidos, 41 inválidos e 17 repetidos; exporta o CSV e devolve para o comercial.

**Marcos prepara a homologação**
1. Abre o **Gerador**, pede 50 boletos e 50 CNPJs alfanuméricos.
2. Copia para o script de carga de dados.

**Dona Lúcia confere um boleto**
1. Cola a linha digitável em **O que é isso?**.
2. Vê banco, valor e vencimento, ou "o dígito do 3º campo não confere".

## 6. Funcionalidades

| # | Funcionalidade | Persona |
|---|---|---|
| F1 | CPF com região fiscal e máscara LGPD | Rafael, Lúcia |
| F2 | CNPJ numérico e alfanumérico (2026) | Rafael |
| F3 | CEP com UF pela faixa dos Correios | Rafael |
| F4 | Telefone com DDD, UF e E.164 | Rafael, Lúcia |
| F5 | E-mail com sugestão de correção de domínio | Lúcia |
| F6 | Chave PIX (identifica o tipo) | Rafael |
| F7 | Boleto bancário e de arrecadação (banco, valor, vencimento) | Lúcia |
| F8 | Cartão (Luhn e bandeira) | Rafael |
| F9 | Placa antiga/Mercosul, RENAVAM, PIS | Rafael |
| F10 | Atributos DataAnnotations | Rafael |
| F11 | Gerador de dados fictícios | Marcos |
| F12 | Identificar "o que é isso?" | Lúcia |
| F13 | Conferência em lote com CSV | Júlia |
| F14 | API com Swagger e limite por IP | Rafael |
| F15 | Qualidade: referência independente, propriedades, cobertura e mutação no CI | Todos |
| F16 | Pacote publicado no NuGet.org | Rafael |
| F17 | RG, CNH, título de eleitor | Rafael |
| F18 | Consulta de CEP (ViaCEP), opcional | Lúcia |
| F19 | Pacote npm com as mesmas regras para o front-end | Rafael |

## 7. Sequenciador

| Onda | Funcionalidades | Resultado |
|---|---|---|
| **1: Documentos** ✅ | F1, F2, F9, F15 | Núcleo confiável e testado |
| **2: Contato e pagamento** ✅ | F3–F8 | Todos os campos de um cadastro e de uma cobrança |
| **3: Uso diário** ✅ | F10–F14 | Atributos, API, site, lote e gerador |
| 4: Distribuição | F16, F19 | NuGet e npm |
| 5: Mais documentos | F17, F18 | RG, CNH, título e endereço |

✅ = implementado nesta versão.

## 8. Canvas do MVP

| Bloco | Conteúdo |
|---|---|
| **Proposta** | Validar documentos brasileiros com confiança e mensagens claras. |
| **Personas** | Rafael (dev) e Júlia (dados) |
| **Funcionalidades** | 11 validadores, atributos, API, lote e gerador |
| **Resultado esperado** | Zero regra de validação copiada no código do time; bases limpas em minutos. |
| **Métricas** | Cobertura ≥ 95% e nota de mutação ≥ 80% como portões do CI (hoje: 100% e acima de 98%). |
