import {chromium} from "playwright"
import assert from "node:assert/strict"
const origem = "http://aplicacao:8080"
const navegador = await chromium.launch()
async function entrar(nome) {
  const p = await navegador.newPage({viewport:{width:320,height:760}})
  p.setDefaultTimeout(10000)
  await p.goto(origem + "/entrar")
  await p.getByLabel("Nome").fill(nome)
  await p.getByLabel("Nome").press("Enter")
  await p.waitForURL("**/mesa")
  return p
}
try {
  const p = await entrar("Clara")
  const botao = nome => p.getByRole("button",{name:nome, exact:true})
  const texto = p.getByLabel("Conversa")
  const campo = nome => p.getByLabel(nome,{exact:true})
  const salvar = async () => {
    const volta = p.waitForNavigation()
    await botao("Salvar").press("Enter")
    await volta
    await texto.waitFor()
  }
  await texto.fill("Me vê 2 de A4 75g.")
  await salvar()
  await botao("Revisar proposta").press("Enter")
  await p.getByRole("status").filter({hasText:"Confira revisão"}).waitFor()
  await texto.fill("Na semana passada foram 9 caixas. Hoje quero 3 resmas de A4 75g.")
  await campo("Código 1").fill("P75-R")
  await campo("Quantidade 1").fill("3")
  await salvar()
  await p.getByText("Prévia · 90 reais").waitFor()
  await texto.fill("Uma caixa com dez resmas de A4")
  await salvar()
  let liberar
  const espera = new Promise(resolve => { liberar = resolve })
  await p.route("**/sugestoes", async route => {
    await espera
    await route.fulfill({json:{revisao:3, resultado:{quantidade:10,unidade:"caixa"}}})
  })
  const chamada = p.waitForRequest("**/sugestoes")
  await botao("Sugerir sobre a ficha salva").press("Enter")
  await chamada
  await campo("Quantidade 1").fill("1")
  const volta = p.waitForResponse("**/sugestoes")
  liberar()
  await volta
  assert.equal(await campo("Quantidade 1").inputValue(),"1")
  assert.equal(await campo("Quantidade 1").evaluate(e => e === document.activeElement),true)
  await p.getByRole("status").filter({hasText:"Salve"}).waitFor()
  await campo("Código 1").fill("P75-C")
  await texto.fill("Uma caixa com dez resmas de A4\n75 g, Centro")
  await campo("Bairro").fill("Centro")
  await p.getByRole("checkbox").press("Space")
  await salvar()
  assert.equal(await p.getByRole("checkbox").isChecked(),true)
  await botao("Revisar proposta").press("Enter")
  await p.getByRole("status").filter({hasText:"300,00"}).waitFor()
  await botao("Aprovar internamente").press("Enter")
  await p.getByRole("status").filter({hasText:"Comprovante"}).waitFor()
  await botao("Histórico da ficha").press("Enter")
  await p.getByRole("status").filter({hasText:"Aprovação"}).waitFor()
  assert.ok(await p.evaluate(() => document.documentElement.scrollWidth <= innerWidth))
  await p.reload()
  await p.getByText("Aprovado · 300 reais").waitFor()
  assert.equal(await botao("Salvar").isDisabled(),true)
  const b = await entrar("Bia")
  assert.equal(await b.getByLabel("Conversa").inputValue(),"")
  console.log("Mesa 320 · teclado · atraso · recibo · isolamento")
} finally { await navegador.close() }
