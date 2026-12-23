const { chromium } = require("playwright")
const assert = require("node:assert/strict")
const raiz = "http://feira:8080/mural/" + crypto.randomUUID()

async function ler(perfil, headers = {}, mural = raiz) {
    const r = await fetch(mural + "/" + perfil, { headers, signal: AbortSignal.timeout(5000) })
    return { status: r.status, tag: r.headers.get("etag"),
        politica: r.headers.get("cache-control"), vary: r.headers.get("vary"),
        marca: r.headers.get("x-execucao"), texto: await r.text() }
}

async function prova() {
    const browser = await chromium.launch()
    try {
        const aba = await browser.newPage()
        await aba.goto("http://feira:8080/livros/42")
        const [a, b, c] = await aba.evaluate(async url => {
            const marcas = []
            for (const cache of ["default", "default", "reload"]) {
                const r = await fetch(url, { cache })
                await r.text()
                marcas.push(r.headers.get("x-execucao"))
            }
            return marcas
        }, raiz + "/local")
        assert.ok(a && c)
        assert.equal(a, b)
        assert.notEqual(b, c)
    } finally { await browser.close() }

    const primeira = await ler("local")
    const outra = await ler("local")
    assert.equal(primeira.status, 200)
    assert.equal(outra.status, 200)
    assert.ok(primeira.politica?.split(",").some(p => p.trim().toLowerCase() === "private"))
    assert.ok(primeira.marca && outra.marca)
    assert.notEqual(primeira.marca, outra.marca, "O cache compartilhado reutilizou a resposta privada")
    console.log("Chromium reutilizou a resposta privada")
    async function publica(headers, titulo, mural = raiz) {
        const resposta = await ler("publico", headers, mural)
        assert.equal(resposta.status, 200, "A variante pública precisa estar disponível")
        assert.equal(resposta.texto, titulo)
        assert.ok(resposta.marca)
        return resposta
    }
    const ingles = { "Accept-Language": "en" }
    const pt = await publica({}, "A terceira margem")
    assert.equal((await publica({}, pt.texto)).marca, pt.marca)
    const en = await publica(ingles, "The third bank")
    assert.notEqual(en.marca, pt.marca)
    assert.equal((await publica(ingles, en.texto)).marca, en.marca)
    assert.equal((await publica({}, pt.texto)).marca, pt.marca)
    const inicial = await ler("validar")
    assert.equal(inicial.status, 200)
    assert.equal(inicial.texto, "A terceira margem")
    assert.ok(inicial.tag)
    const condicao = { "If-None-Match": inicial.tag }
    const igual = await ler("validar", condicao)
    assert.equal(igual.status, 304)
    assert.equal(igual.texto, "")
    assert.equal(igual.tag, inicial.tag)
    const semPrefixo = inicial.tag.replace(/^W\//, "")
    assert.notEqual(semPrefixo, inicial.tag)
    for (const valor of [semPrefixo, '"outra", ' + inicial.tag, "*"]) {
        const conhecida = await ler("validar", { "If-None-Match": valor })
        assert.equal(conhecida.status, 304)
        assert.equal(conhecida.texto, "")
    }
    const outro = await ler("validar", { ...condicao, "Accept-Language": "en" })
    assert.equal(outro.status, 200)
    assert.equal(outro.texto, "The third bank")
    assert.ok(outro.tag)
    assert.notEqual(outro.tag, inicial.tag)
    const igualEn = await ler("validar", {
        "Accept-Language": "en", "If-None-Match": outro.tag
    })
    assert.equal(igualEn.status, 304)
    assert.equal(igualEn.texto, "")
    assert.equal(igualEn.tag, outro.tag)
    assert.equal((await fetch(raiz, { method: "PUT", signal: AbortSignal.timeout(5000) })).status, 204)
    const mudou = await ler("validar", condicao)
    assert.equal(mudou.status, 200)
    assert.equal(mudou.texto, "A terceira margem revista")
    assert.ok(mudou.tag)
    assert.notEqual(mudou.tag, inicial.tag)
    const revisada = await ler("validar", { "If-None-Match": mudou.tag })
    assert.equal(revisada.status, 304)
    assert.equal(revisada.texto, "")
    assert.equal(revisada.tag, mudou.tag)
    for (const resposta of [inicial, igual, mudou, revisada]) {
        const regras = resposta.politica?.toLowerCase().split(",").map(v => v.trim())
        assert.ok(regras?.includes("private") && regras.includes("no-cache"))
        assert.ok(resposta.vary?.toLowerCase().split(",").some(v => v.trim() === "accept-language"))
    }
    assert.equal((await publica({}, pt.texto)).marca, pt.marca)
    assert.equal((await publica(ingles, en.texto)).marca, en.marca)
    const novo = await ler("publico", { "Cache-Control": "no-cache" })
    assert.equal(novo.status, 200)
    assert.equal(novo.texto, mudou.texto)
    const comum = await ler("publico")
    assert.equal(comum.status, 200)
    assert.equal(comum.texto, novo.texto)
    assert.ok(novo.marca)
    assert.notEqual(novo.marca, pt.marca)
    assert.equal(comum.marca, novo.marca)
    // Neste mural, só o português entrou no cache antes da correção.
    const segundo = "http://feira:8080/mural/" + crypto.randomUUID()
    const anterior = await publica({}, "A terceira margem", segundo)
    assert.equal((await fetch(segundo, { method: "PUT", signal: AbortSignal.timeout(5000) })).status, 204)
    const revista = await publica(ingles, "The third bank revised", segundo)
    const lia = await publica({}, anterior.texto, segundo)
    assert.ok(lia.tag && revista.tag)
    assert.equal(lia.tag, anterior.tag)
    assert.equal(lia.marca, anterior.marca)
    assert.notEqual(revista.marca, lia.marca)
    console.log("Segundo mural:", lia.tag, revista.tag)
    console.log("Vary separou idiomas, 200 → 304 → 200, cópia antiga substituída")
}
prova().catch(e => { console.error(e); process.exitCode = 1 })
