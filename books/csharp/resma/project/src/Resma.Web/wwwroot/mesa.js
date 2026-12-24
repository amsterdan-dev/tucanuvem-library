async function api(url, metodo = "GET", dados, revisao) {
  const sessao = await fetch("/sessao")
  if (!sessao.ok) throw new Error("Entre novamente.")
  const {token} = await sessao.json()
  const headers = {"X-CSRF": token, "Content-Type": "application/json"}
  if (revisao != null) headers["If-Match"] = '"' + revisao + '"'
  return fetch(url, {method: metodo, headers, body: JSON.stringify(dados)})
}
const form = document.querySelector("#edicao")
const painel = document.querySelector("#proposta")
const raiz = "/orcamentos/" + form.elements.namedItem("id").value
const versao = Number(form.elements.revisao.value)
document.querySelector("#historico").onclick = async () => {
  const r = await api(raiz + "/historico")
  if (!r.ok) { painel.textContent = "Histórico indisponível."; return }
  const {eventos, recibo} = await r.json()
  painel.textContent = eventos.map(e =>
    "Revisão " + e.revisao + " · " + e.acao + " · " + e.autor).join("\n")
  if (recibo) painel.textContent += "\nComprovante " + recibo.id + " · " + recibo.total + " centavos"
}
document.querySelector("#regra")?.addEventListener("click", async () => {
  if (edicao) return
  painel.textContent = "Conferindo regra…"
  try {
    const r = await api(raiz + "/respostas", "POST")
    if (!r.ok) throw new Error()
    const c = await r.json()
    if (!edicao) painel.textContent = [c.aviso, c.usada?.frase,
      c.disponivel?.id, c.disponivel?.texto].filter(Boolean).join("\n")
  } catch { if (!edicao) painel.textContent = "Consulte a política manualmente." }
})
let edicao = 0
const aprovar = document.querySelector("#aprovar")
let intencao
document.querySelector("#rever")?.addEventListener("click", async () => {
  if (edicao) return
  aprovar.disabled = true
  try {
    const r = await api(raiz + "/revisoes?revisao=" + versao, "POST")
    if (!r.ok) throw new Error()
    const d = await r.json()
    if (edicao) return
    intencao = {documento: d.id, chave: d.chave}
    const reais = n => (n/100).toLocaleString("pt-BR",{style:"currency",currency:"BRL"})
    const c = d.foto.conta
    painel.textContent = ["Confira antes de aprovar · " + d.foto.comprador,
      ...c.parcelas.map(p => p.produto.codigo + " · " + p.linha.quantidade +
        " × " + p.produto.unidade + " · " + reais(p.linha.total)),
      "Total " + reais(c.total), d.diferenca == null ? "Primeira revisão" :
        "Variação " + reais(d.diferenca), d.foto.prazo?.entrega ?? "Retirada"].join("\n")
    aprovar.disabled = false
  } catch { painel.textContent = "Confira revisão, saldo, bairro e dúvidas." }
})
aprovar?.addEventListener("click", async () => {
  if (edicao || !intencao) return
  aprovar.disabled = true
  try {
    const r = await api(raiz + "/aprovacoes", "POST", intencao)
    if (r.status === 409) { painel.textContent = "Conflito. Consulte o histórico e refaça a revisão."; return }
    if (!r.ok) throw new Error()
    const d = await r.json()
    painel.textContent = "Comprovante " + d.id + " · " + d.total + " centavos"
  } catch {
    painel.textContent = "Resultado incerto. Repita com a mesma chave nesta aba."
    aprovar.disabled = false
  }
})
form.oninput = () => { edicao++; painel.textContent = "Salve para analisar a nova edição." }
document.querySelector("#sugerir")?.addEventListener("click", async () => {
  if (edicao) return
  painel.textContent = "Lendo…"
  try {
    const r = await api(raiz + "/sugestoes", "POST")
    if (!r.ok) throw new Error()
    const dados = await r.json()
    if (!edicao) painel.textContent = dados.revisao === versao ?
      JSON.stringify(dados.resultado, null, 2) : "Reabra a ficha."
  } catch { if (!edicao) painel.textContent = "Continue à mão." }
})
