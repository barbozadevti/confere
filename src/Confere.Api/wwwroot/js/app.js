"use strict";

const esc = (v) => String(v ?? "").replace(/[&<>"']/g, (c) =>
  ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));

async function api(caminho, opcoes = {}) {
  const resposta = await fetch(caminho, {
    method: opcoes.method || "GET",
    headers: opcoes.body ? { "Content-Type": "application/json" } : {},
    body: opcoes.body ? JSON.stringify(opcoes.body) : undefined,
  });
  if (resposta.status === 429) throw new Error("Muitas consultas seguidas. Aguarde um minuto.");
  const dados = await resposta.json().catch(() => null);
  if (!resposta.ok) throw new Error(dados?.title || Object.values(dados?.errors || {})[0]?.[0] || `Erro ${resposta.status}`);
  return dados;
}

let temporizador;
function avisar(mensagem) {
  const aviso = document.getElementById("aviso");
  aviso.textContent = mensagem;
  aviso.classList.add("visivel");
  clearTimeout(temporizador);
  temporizador = setTimeout(() => aviso.classList.remove("visivel"), 2200);
}

async function copiar(texto) {
  try { await navigator.clipboard.writeText(texto); avisar("Copiado."); } catch { avisar("Não foi possível copiar."); }
}

const lembrar = (chave, padrao) => { try { return localStorage.getItem(chave) ?? padrao; } catch { return padrao; } };
const guardar = (chave, valor) => { try { localStorage.setItem(chave, valor); } catch { /* sem armazenamento */ } };

let tipos = [];

// ---------- Abas ----------

document.querySelectorAll("[data-aba]").forEach((b) => b.addEventListener("click", () => {
  document.querySelectorAll("[data-aba]").forEach((x) => x.setAttribute("aria-selected", String(x === b)));
  document.querySelectorAll("[data-painel]").forEach((p) => { p.hidden = p.dataset.painel !== b.dataset.aba; });
  document.querySelector(`[data-painel="${b.dataset.aba}"] input, [data-painel="${b.dataset.aba}"] textarea`)?.focus();
}));

// ---------- Resultado ----------

function cartaoResultado(r, { titulo = null } = {}) {
  if (r.valido) {
    const sugestao = r.detalhes["Você quis dizer"];
    const detalhes = Object.entries(r.detalhes).filter(([k]) => k !== "Você quis dizer");
    return `
      <div class="cartao ok">
        <div class="veredito">
          <span class="icone" aria-hidden="true">✅</span>
          <div style="flex:1;min-width:0">
            <strong>${esc(titulo || "Válido")}</strong>
            <span class="formatado">${esc(r.formatado)}</span>
          </div>
          <button class="botao pequeno" type="button" data-copiar="${esc(r.formatado)}">Copiar</button>
        </div>
        ${sugestao ? `<div class="sugestao">⚠️ O endereço é válido, mas você quis dizer <b>${esc(sugestao)}</b>?<button class="botao pequeno" type="button" data-usar="${esc(sugestao)}">Usar</button></div>` : ""}
        <dl class="detalhes">
          ${r.normalizado !== r.formatado ? `<dt>Só o essencial</dt><dd class="mono">${esc(r.normalizado)}</dd>` : ""}
          ${detalhes.map(([k, v]) => `<dt>${esc(k)}</dt><dd class="${/Código|E\.164/.test(k) ? "mono" : ""}">${esc(v)}</dd>`).join("")}
        </dl>
      </div>`;
  }
  return `
    <div class="cartao falha">
      <div class="veredito">
        <span class="icone" aria-hidden="true">❌</span>
        <div><strong>${esc(titulo || "Inválido")}</strong><span class="motivo">${esc(r.erro)}</span></div>
      </div>
    </div>`;
}

document.addEventListener("click", (e) => {
  const botao = e.target.closest("[data-copiar]");
  if (botao) copiar(botao.dataset.copiar);
});

// ---------- Validar ----------

const campo = document.getElementById("valor");
let tipoAtual = lembrar("confere.tipo", "cpf");
let pedido = 0;

function escolherTipo(id) {
  tipoAtual = id;
  guardar("confere.tipo", id);
  document.querySelectorAll("#tipos button").forEach((b) => b.setAttribute("aria-checked", String(b.dataset.tipo === id)));
  const tipo = tipos.find((t) => t.id === id);
  document.getElementById("descricao").textContent = tipo?.descricao ?? "";
  campo.placeholder = tipo ? `Ex.: ${tipo.exemplo}` : "";
  validar();
}

async function validar() {
  const alvo = document.getElementById("resultado");
  const valor = campo.value;
  if (!valor.trim()) {
    alvo.innerHTML = `<div class="vazio">Digite ou cole um valor. A validação acontece enquanto você digita.</div>`;
    return;
  }
  const meu = ++pedido;
  try {
    const r = await api(`/api/validar/${tipoAtual}?valor=${encodeURIComponent(valor)}`);
    if (meu !== pedido) return; // chegou uma resposta mais nova
    alvo.innerHTML = cartaoResultado(r);
    alvo.querySelector("[data-usar]")?.addEventListener("click", (e) => { campo.value = e.target.dataset.usar; validar(); });
  } catch (erro) {
    alvo.innerHTML = `<div class="vazio">${esc(erro.message)}</div>`;
  }
}

let espera;
campo.addEventListener("input", () => { clearTimeout(espera); espera = setTimeout(validar, 150); });
document.getElementById("exemplo").addEventListener("click", async () => {
  const g = await api(`/api/gerar/${tipoAtual}`);
  campo.value = g.valores[0].formatado;
  validar();
});

// ---------- Identificar ----------

const campoIdentificar = document.getElementById("identificarValor");
let esperaIdentificar;
campoIdentificar.addEventListener("input", () => {
  clearTimeout(esperaIdentificar);
  esperaIdentificar = setTimeout(async () => {
    const alvo = document.getElementById("identificado");
    const valor = campoIdentificar.value;
    if (!valor.trim()) { alvo.innerHTML = ""; return; }
    const lista = await api(`/api/identificar?valor=${encodeURIComponent(valor)}`);
    const nome = (id) => tipos.find((t) => t.id === id)?.nome ?? id;
    alvo.innerHTML = lista.length
      ? `<div class="identificados">${lista.map((r) => cartaoResultado(r, { titulo: `Reconhecido como ${nome(r.tipo)}` })).join("")}</div>`
      : `<div class="vazio">Não reconheci. Não é um CPF, CNPJ, CEP, telefone, e-mail, chave PIX, boleto, cartão, placa, RENAVAM nem PIS válido.</div>`;
  }, 200);
});

// ---------- Lote ----------

let ultimoLote = null;

document.getElementById("conferirLote").addEventListener("click", async () => {
  const valores = document.getElementById("loteValores").value.split(/\r?\n/).filter((l) => l.trim());
  if (!valores.length) { avisar("Cole ao menos um valor."); return; }
  try {
    const lote = await api(`/api/validar/${document.getElementById("loteTipo").value}/lote`, { method: "POST", body: { valores: valores.slice(0, 1000) } });
    ultimoLote = lote;
    document.getElementById("loteResumo").innerHTML = `
      <span>${lote.total} linha(s)</span>
      <span class="ok">✅ ${lote.validos} válido(s)</span>
      <span class="falha">❌ ${lote.invalidos} inválido(s)</span>
      <span class="dup">♻️ ${lote.duplicados} repetido(s)</span>`;
    document.getElementById("loteTabela").innerHTML = `
      <div class="tabela"><table>
        <thead><tr><th>Linha</th><th>Entrada</th><th>Situação</th><th>Formatado / motivo</th></tr></thead>
        <tbody>${lote.itens.map((i) => `
          <tr class="${!i.resultado.valido ? "falha" : i.duplicado ? "dup" : ""}">
            <td>${i.linha}</td>
            <td class="mono">${esc(i.entrada)}</td>
            <td>${!i.resultado.valido ? "Inválido" : i.duplicado ? "Repetido" : "Válido"}</td>
            <td class="${i.resultado.valido ? "mono" : ""}">${esc(i.resultado.valido ? i.resultado.formatado : i.resultado.erro)}</td>
          </tr>`).join("")}</tbody>
      </table></div>`;
    document.getElementById("exportarLote").hidden = false;
  } catch (erro) { avisar(erro.message); }
});

document.getElementById("exportarLote").addEventListener("click", () => {
  if (!ultimoLote) return;
  const celula = (v) => {
    let t = String(v ?? "");
    if (/^[=+\-@]/.test(t)) t = "'" + t; // não vira fórmula no Excel
    return /[;"\n]/.test(t) ? `"${t.replace(/"/g, '""')}"` : t;
  };
  const linhas = [["Linha", "Entrada", "Situação", "Normalizado", "Formatado", "Motivo"]].concat(ultimoLote.itens.map((i) => [
    i.linha, i.entrada, !i.resultado.valido ? "Inválido" : i.duplicado ? "Repetido" : "Válido",
    i.resultado.normalizado, i.resultado.formatado, i.resultado.erro,
  ]));
  const csv = "﻿" + linhas.map((l) => l.map(celula).join(";")).join("\r\n");
  const link = Object.assign(document.createElement("a"), {
    href: URL.createObjectURL(new Blob([csv], { type: "text/csv;charset=utf-8" })),
    download: "conferencia.csv",
  });
  link.click();
  URL.revokeObjectURL(link.href);
});

// ---------- Gerador ----------

document.getElementById("gerar").addEventListener("click", async () => {
  const tipo = document.getElementById("gerarTipo").value;
  const quantidade = document.getElementById("gerarQuantidade").value || 5;
  const g = await api(`/api/gerar/${tipo}?quantidade=${quantidade}`);
  document.getElementById("gerados").innerHTML = g.valores.map((v) =>
    `<li><span>${esc(v.formatado)}</span><button class="botao pequeno" type="button" data-copiar="${esc(v.formatado)}">Copiar</button></li>`).join("");
});

// ---------- Início ----------

(async () => {
  tipos = await api("/api/validadores");
  document.getElementById("tipos").innerHTML = tipos.map((t) =>
    `<button type="button" role="radio" data-tipo="${t.id}" aria-checked="false">${esc(t.nome)}</button>`).join("");
  document.querySelectorAll("#tipos button").forEach((b) => b.addEventListener("click", () => { escolherTipo(b.dataset.tipo); campo.focus(); }));
  const opcoes = tipos.map((t) => `<option value="${t.id}">${esc(t.nome)}</option>`).join("");
  document.getElementById("loteTipo").innerHTML = opcoes;
  document.getElementById("gerarTipo").innerHTML = opcoes;
  document.getElementById("loteValores").placeholder = "529.982.247-25\n529.982.247-24\n52998224725\n111.111.111-11";
  escolherTipo(tipos.some((t) => t.id === tipoAtual) ? tipoAtual : "cpf");
  campo.focus();
})();
