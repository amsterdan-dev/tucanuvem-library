const assert = require("node:assert/strict")
const base = "http://feira:8080/listas/" + crypto.randomUUID()
const item = "/" + crypto.randomUUID()
const dados = { livro: 42, avisar: false }

async function enviar(method, caminho, status, corpo) {
    const r = await fetch(base + caminho, {
        method, signal: AbortSignal.timeout(5000),
        headers: corpo ? { "Content-Type": "application/json" } : {},
        body: typeof corpo === "string" ? corpo : JSON.stringify(corpo)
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
    const chaves = []
    for (const r of [a, b]) {
        const { chave } = await r.json()
        assert.ok(chave)
        assert.equal(r.headers.get("location"), new URL(base).pathname + "/" + chave)
        assert.deepEqual(await (await enviar("GET", "/" + chave, 200)).json(), dados)
        chaves.push(chave)
    }
    assert.notEqual(chaves[0], chaves[1])
    await contar(2)
    console.log("Reenvio de POST gerou dois interesses")
    for (const chave of chaves)
        await enviar("DELETE", "/" + chave, 204)
    await contar(0)
    const criado = await enviar("PUT", item, 201, dados)
    assert.equal(criado.headers.get("location"), new URL(base).pathname + item)
    assert.deepEqual(await (await enviar("GET", item, 200)).json(), dados,
        "O primeiro PUT gravou outra escolha")
    await contar(1)
    const ligado = { livro: 42, avisar: true }
    for (const estado of [dados, ligado, ligado, dados]) {
        await enviar("PUT", item, 204, estado)
        assert.deepEqual(await (await enviar("GET", item, 200)).json(), estado,
            "PUT respondeu sem substituir o estado")
        await contar(1)
    }
    const opcoes = await enviar("OPTIONS", item, 204)
    const metodos = opcoes.headers.get("allow").split(",").map(m => m.trim()).sort()
    assert.deepEqual(metodos, ["DELETE", "GET", "HEAD", "OPTIONS", "PATCH", "PUT"])
    assert.equal(await (await enviar("HEAD", item, 200)).text(), "")
    for (let i = 0; i < 2; i++) {
        await enviar("PATCH", item, 204, { avisar: true })
        assert.deepEqual(await (await enviar("GET", item, 200)).json(), ligado)
        await contar(1)
    }
    for (const [metodo, caminho, pedido] of [
        ["PATCH", item, '{"avisar":true,"avisar":false}'],
        ["PATCH", item, {}], ["PATCH", item, { avisar: null }],
        ["PUT", item, { livro: 42 }], ["POST", "", { livro: 42 }],
        ["PUT", item, { livro: 43, avisar: false }],
        ["POST", "", { livro: 43, avisar: false }]
    ]) {
        await enviar(metodo, caminho, 400, pedido)
        await contar(1)
        assert.deepEqual(await (await enviar("GET", item, 200)).json(), ligado)
    }
    await enviar("PATCH", item, 204, { avisar: false })
    assert.deepEqual(await (await enviar("GET", item, 200)).json(), dados)
    await contar(1)
    console.log("Omissão recusada, desligamento confirmado")
    await enviar("DELETE", item, 204)
    await enviar("GET", item, 404)
    await enviar("PATCH", item, 404, { avisar: true })
    await enviar("DELETE", item, 404)
    await contar(0)
    console.log("PUT 201/204, PATCH preservou livro, DELETE 204/404, saldo 0")
}
prova().catch(e => { console.error(e); process.exitCode = 1 })
