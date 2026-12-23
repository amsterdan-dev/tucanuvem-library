const { chromium } = require("playwright")
const assert = require("node:assert/strict")

async function prova() {
    const navegador = await chromium.launch()
    try {
        for (const [porta, balcao, trilha, leu] of [
            [8082, false, ["GET"], false],
            [8082, true, ["OPTIONS"], false],
            [8081, true, ["OPTIONS", "GET"], true],
            [8080, true, ["GET"], true]
        ]) {
            const id = crypto.randomUUID()
            const aba = await navegador.newPage()
            const caminho = "/quiosque?caso=" + id + (balcao ? "&balcao" : "")
            await aba.goto("http://feira:" + porta + caminho)
            await aba.waitForFunction(() =>
                document.querySelector("#saida").textContent !== "Carregando",
                null, { timeout: 5000 })
            const saida = aba.locator("#saida")
            assert.equal(await saida.isVisible(), true, "o resultado do quiosque está oculto")
            const texto = await saida.innerText()
            const r = await fetch("http://feira:8080/trilhas/" + id,
                { method: "DELETE", signal: AbortSignal.timeout(3000) })
            const pedidos = await r.json()
            console.log(porta, pedidos.join("+"), texto)
            assert.deepEqual(pedidos, trilha)
            assert.equal(texto, leu ? "A terceira margem" : "Sem leitura")
            await aba.close()
        }
    } finally { await navegador.close() }
}
prova().catch(e => { console.error(e); process.exitCode = 1 })
