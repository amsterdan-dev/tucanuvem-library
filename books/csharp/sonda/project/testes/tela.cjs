const { chromium } = require("playwright")
const assert = require("node:assert/strict")

async function verificar() {
    const navegador = await chromium.launch()
    try {
        for (const [id, status, texto] of [
            [42, 200, "A terceira margem"],
            [43, 404, "Ficha indisponível (404)"]
        ]) {
            const aba = await navegador.newPage()
            const alvo = "/livros/" + id + "?origem=cartaz"
            const api = "/api/livros/" + id
            const pedidos = []
            const respostas = []
            aba.on("request", r => pedidos.push(r.url()))
            aba.on("response", r => {
                const url = new URL(r.url())
                respostas.push([url.pathname + url.search, r.status()])
            })
            const doc = await aba.goto("http://feira:8080" + alvo + "#ficha")
            await aba.waitForFunction(() =>
                document.querySelector("#ficha").textContent !== "Consultando…",
                null, { timeout: 5000 })
            const visivel = await aba.locator("#ficha").innerText()
            console.log(respostas, visivel)
            assert.equal(doc.headers()["x-alvo"], alvo)
            assert.equal(new URL(aba.url()).hash, "#ficha")
            assert.deepEqual(respostas, [[alvo, 200], [api, status]], "par documento/ficha")
            assert.deepEqual(pedidos, ["http://feira:8080" + alvo, "http://feira:8080" + api],
                "pedidos iniciados até a leitura da ficha")
            assert.equal(await aba.locator("#ficha").isVisible(), true)
            assert.equal(visivel, texto)
            await aba.close()
        }
    } finally {
        await navegador.close()
    }
}
verificar().catch(erro => { console.error(erro); process.exitCode = 1 })
