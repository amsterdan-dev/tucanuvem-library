import {reais, leitura, politica, historico, revisao} from "./leitura.js"

const obter = id => document.getElementById(id)
const estreita = matchMedia("(max-width: 56rem)")
function menu() { obter("menu").open = !estreita.matches }
estreita.onchange = menu
menu()
const form = obter("edicao")
const versao = Number(form?.elements.revisao.value)
const raiz = "/orcamentos/" + form?.elements.namedItem("id").value
const janela = document.querySelector("dialog")
const painel = obter("proposta")
const retorno = obter("retorno")
const aprovar = obter("aprovar")
const ajuda = [obter("sugerir"), obter("regra")].filter(Boolean)
let editado = false
let intencao
let envio = false, rodada = 0

class SessaoMudou extends Error {}
class AntesDoEnvio extends Error {}

async function api(caminho, metodo = "POST", dados) {
  const signal = AbortSignal.timeout(30000)
  const headers = {"X-Resma-Contexto":form.dataset.contexto, "Content-Type":"application/json"}
  try {
    const sessao = await fetch("/sessao", {headers, signal, cache:"no-store"})
    if ([401,403,409].includes(sessao.status)) {
      const aviso = "A sessão mudou ou expirou. Reabra a mesa antes de continuar."
      obter("aviso").textContent = aviso
      throw new SessaoMudou(aviso)
    }
    if (!sessao.ok) throw new Error()
    headers["X-CSRF"] = (await sessao.json()).token
  } catch (erro) {
    if (erro instanceof SessaoMudou) throw erro
    throw new AntesDoEnvio("Não foi possível conferir a sessão.")
  }
  if (caminho === "/sugestoes" || caminho === "/respostas") headers["If-Match"] = `"${versao}"`
  return fetch(raiz + caminho, {method:metodo, headers, signal, cache:"no-store", body:JSON.stringify(dados)})
}

function recalcular() {
  let total = 0, itens = 0, invalido = false
  const cliente = form.elements.comprador.value
  for (const grupo of form.querySelectorAll(".linha")) {
    const produto = grupo.querySelector("select")
    const opcao = produto.selectedOptions[0]
    const d = opcao.dataset
    const preco = Number(cliente === "Ipê" ? d.ipe : cliente === "Cedro" ? d.cedro : d.preco)
    const campo = grupo.querySelector("input")
    if (!campo.validity.valid) invalido = true
    const valor = produto.value && campo.validity.valid ? Number(campo.value) * preco : 0
    if (valor) { itens++; total += valor }
    grupo.querySelector("small").textContent = produto.value ?
      produto.value + " · " + reais(preco) + " por " + d.unidade : ""
    grupo.querySelector(".parcial").textContent = valor ? reais(valor) : "—"
  }
  obter("total").textContent = invalido ? "A conferir" : itens ? reais(total) : "—"
}

function alterar(evento) {
  if (evento?.target !== form.elements.completo) form.elements.completo.checked = false
  editado = true
  intencao = null
  document.querySelector(".estado").className = "estado Rascunho"
  document.querySelector(".estado").textContent = "Não salvo"
  for (const b of ajuda) b.disabled = true
  for (const id of ["analise","politica"]) obter(id)?.replaceChildren()
  obter("rever").hidden = true
  obter("salvarAbaixo").hidden = false
  obter("salvar").className = "principal"
  obter("aviso").textContent = "Salve as alterações para atualizar o prazo e revisar a proposta."
  obter("situacao").textContent = "Alterações não salvas"
  const regra = document.querySelector(".assistente")
  if (regra && !obter("sugerir")) regra.hidden = true
  document.querySelector(".entrega").hidden = true
  document.querySelector(".assistente details")?.remove()
  recalcular()
}

if (obter("incluir")) {
  const grupos = [...form.querySelectorAll(".linha")]
  const incluir = obter("incluir")
  function atualizar() {
    incluir.hidden = grupos.every(g => !g.hidden)
  }
  for (const grupo of grupos) {
    const remover = grupo.querySelector(".excluir")
    grupo.hidden = !grupo.querySelector("select").value
    remover.hidden = false
    remover.onclick = () => {
      grupo.querySelector("select").value = ""
      grupo.querySelector("input").value = 1
      grupo.hidden = true
      atualizar()
      incluir.focus()
      alterar()
    }
  }
  incluir.onclick = () => {
    const g = grupos.find(g => g.hidden)
    g.hidden = false
    atualizar()
    g.querySelector("select").focus()
  }
  if (grupos.every(g => g.hidden)) grupos[0].hidden = false
  atualizar()
  form.oninput = alterar
  if (!versao) { obter("rever").hidden = true; obter("salvarAbaixo").hidden = false }
  if (form.dataset.erro === "sim") alterar()
  window.onbeforeunload = e => { if (editado) { e.preventDefault(); e.returnValue = true } }
  form.onsubmit = () => { window.onbeforeunload = null }
}

async function consultar(caminho, destino, mostrar) {
  if (editado) return
  const area = obter(destino)
  area.textContent = "Consultando a IA…"
  area.setAttribute("aria-busy", "true")
  for (const b of ajuda) b.disabled = true
  try {
    const r = await api(caminho)
    if (r.status === 429) {
      if (!editado) area.textContent = "Há outra análise em andamento. Tente novamente em instantes."
      return
    }
    if (!r.ok && r.status !== 412) throw new Error()
    const d = r.ok ? await r.json() : null
    const atual = d?.revisao === versao
    if (editado) return
    if (!atual) area.textContent = "O orçamento mudou. Reabra antes de analisar."
    else mostrar(area, destino === "politica" ? d : d.resultado)
  } catch {
    if (!editado) area.textContent = "A consulta falhou. Continue manualmente ou tente de novo."
  } finally {
    area.removeAttribute("aria-busy")
    for (const b of ajuda) b.disabled = editado
  }
}
obter("sugerir")?.addEventListener("click", () => consultar("/sugestoes", "analise", leitura))
obter("regra")?.addEventListener("click", () => consultar("/respostas", "politica", politica))

function abrir(titulo) {
  obter("titulo").textContent = titulo
  painel.textContent = "Carregando…"
  retorno.textContent = ""
  if (aprovar) {
    aprovar.hidden = true
    aprovar.textContent = "Aprovar internamente"
  }
  intencao = null
  janela.showModal()
  return ++rodada
}

obter("historico")?.addEventListener("click", async () => {
  const vez = abrir("Histórico do orçamento")
  try {
    const r = await api("/historico", "GET")
    if (!r.ok) throw new Error()
    const dados = await r.json()
    if (janela.open && vez === rodada) historico(painel, dados)
  } catch (erro) {
    if (vez === rodada) painel.textContent = erro instanceof SessaoMudou ?
      erro.message : "Histórico indisponível. Tente novamente."
  }
})

obter("rever")?.addEventListener("click", async () => {
  if (editado) return
  const vez = abrir("Confira antes de aprovar")
  try {
    const r = await api("/revisoes?revisao=" + versao)
    if (vez !== rodada) return
    if (!r.ok) {
      const motivo = r.status === 422 ? await r.json() : null
      if (vez !== rodada || !janela.open) return
      painel.textContent = motivo ?? "Reabra o orçamento e confira a versão salva."
      return
    }
    const d = await r.json()
    if (vez !== rodada || !janela.open || editado) return
    revisao(painel, d)
    intencao = {documento:d.id, chave:d.chave}
    aprovar.hidden = false
  } catch (erro) {
    if (vez === rodada) painel.textContent = erro instanceof SessaoMudou ?
      erro.message : "Não foi possível revisar. Tente novamente."
  }
})

janela.oncancel = e => { if (envio) e.preventDefault() }
aprovar?.addEventListener("click", async () => {
  if (!intencao || editado || envio) return
  envio = true
  retorno.textContent = "Confirmando…"
  aprovar.disabled = true
  const fechar = janela.querySelector("button")
  fechar.disabled = true
  try {
    const r = await api("/aprovacoes", "POST", intencao)
    if (r.ok) { location.reload(); return }
    if (r.status >= 500) throw new Error()
    intencao = null
    aprovar.hidden = true
    painel.replaceChildren()
    retorno.textContent = "A aprovação foi recusada. Confira sua conta, reabra o orçamento e consulte o histórico."
  } catch (erro) {
    if (erro instanceof SessaoMudou) {
      intencao = null
      aprovar.hidden = true
      painel.replaceChildren()
      retorno.textContent = erro.message + " Esta tentativa não foi enviada. Confira o histórico da conta original."
      return
    }
    retorno.textContent = erro instanceof AntesDoEnvio ?
      erro.message + " Esta tentativa não foi enviada. Tente novamente aqui." :
      "Não recebemos a confirmação. Repita aqui com os mesmos dados ou consulte o histórico."
    aprovar.textContent = "Repetir confirmação"
  } finally {
    envio = false
    fechar.disabled = aprovar.disabled = false
  }
})
