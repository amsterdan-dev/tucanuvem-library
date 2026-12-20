const assert = require("node:assert/strict")
const base = "http://feira:8080/listas/" + crypto.randomUUID()
const item = "/" + crypto.randomUUID()
const dados = { livro: 42, avisar: false }

async function enviar(method, caminho, status, corpo) {
    const r = await fetch(base + caminho, {
        method, signal: AbortSignal.timeout(5000),
        headers: corpo ? { "Content-Type": "application/json" } : {},
        body: JSON.stringify(corpo)
    })
    assert.equal(r.status, status, method)
    return r
}
async function contar(total) {
    assert.equal(await (await enviar("GET", "", 200)).json(), total)
}
async function prova() {
    await contar(0)
    const a = await enviar("POST", "", 201, dados)
    const b = await enviar("POST", "", 201, dados)
    assert.notEqual(a.headers.get("location"), b.headers.get("location"))
    await contar(2)
    console.log("Reenvio de POST gerou dois interesses")
    for (const r of [a, b])
        await enviar("DELETE", "/" + (await r.json()).chave, 204)
    await contar(0)
    await enviar("PUT", item, 201, dados)
    await enviar("PUT", item, 204, dados)
    await contar(1)
    const opcoes = await enviar("OPTIONS", item, 204)
    assert.match(opcoes.headers.get("allow"), /PATCH/)
    assert.equal(await (await enviar("HEAD", item, 200)).text(), "")
    for (let i = 0; i < 2; i++)
        await enviar("PATCH", item, 204, { avisar: true })
    assert.deepEqual(await (await enviar("GET", item, 200)).json(),
        { livro: 42, avisar: true })
    const ligado = { livro: 42, avisar: true }
    for (const [metodo, caminho, pedido] of [
        ["PATCH", item, {}], ["PATCH", item, { avisar: null }],
        ["PUT", item, { livro: 42 }], ["POST", "", { livro: 42 }]
    ]) {
        await enviar(metodo, caminho, 400, pedido)
        await contar(1)
        assert.deepEqual(await (await enviar("GET", item, 200)).json(), ligado)
    }
    await enviar("PATCH", item, 204, { avisar: false })
    assert.deepEqual(await (await enviar("GET", item, 200)).json(), dados)
    console.log("Omissão recusada, desligamento confirmado")
    await enviar("DELETE", item, 204)
    await enviar("DELETE", item, 404)
    await contar(0)
    console.log("PUT 201/204, PATCH preservou livro, DELETE 204/404, saldo 0")
}
prova().catch(e => { console.error(e); process.exitCode = 1 })
