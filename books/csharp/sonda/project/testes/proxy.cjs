const { abrir, encaminhar } = require("./borda.cjs")
const assert = require("node:assert/strict")

async function prova() {
    const vistos = new Set()
    const borda = await abrir(encaminhar)
    try {
        for (const [modo, status] of Object.entries({
            ok: 200, local: 404, ausente: 404, corte: 502, espera: 504, retorno: 200
        })) {
            const rota = modo === "retorno" ? "ok" : modo
            const r = await fetch(borda.url + "/" + rota, { signal: AbortSignal.timeout(6000) })
            const visita = r.headers.get("x-visita")
            assert.ok(visita)
            assert.equal(vistos.has(visita), false, "X-Visita repetido")
            vistos.add(visita)
            assert.equal(r.status, status)
            const prova = await fetch("http://feira:8080/passagens/" + visita,
                { method: "DELETE", signal: AbortSignal.timeout(3000) })
            assert.equal(prova.status, modo === "local" ? 404 : 200)
            if (prova.ok) assert.equal(await prova.text(), rota)
            const veio = r.headers.get("x-origem") === visita
            assert.equal(veio, status === 200 || modo === "ausente")
            if (r.ok) assert.equal((await r.json()).id, 42)
            console.log(modo, r.status, "chegou=" + prova.ok, "respondeu=" + veio, visita)
        }
    } finally { borda.fechar() }
}
prova().catch(e => { console.error(e); process.exitCode = 1 })
