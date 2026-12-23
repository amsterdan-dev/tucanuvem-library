const { chromium } = require("playwright")
const assert = require("node:assert/strict")
const raiz = "http://feira:8080/mural/" + crypto.randomUUID()

async function ler(perfil, headers = {}) {
    const r = await fetch(raiz + "/" + perfil, { headers, signal: AbortSignal.timeout(5000) })
    return { status: r.status, tag: r.headers.get("etag"),
        politica: r.headers.get("cache-control"),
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
    const pt = await ler("publico")
    assert.ok(pt.marca)
    assert.equal((await ler("publico")).marca, pt.marca)
    const en = await ler("publico", { "Accept-Language": "en" })
    assert.notEqual(en.marca, pt.marca)
    assert.notEqual(en.texto, pt.texto)
    const inicial = await ler("validar")
    assert.equal(inicial.status, 200)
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
    assert.notEqual(mudou.tag, inicial.tag)
    assert.match(mudou.texto, /revista/)
    assert.equal((await ler("publico")).texto, pt.texto)
    const novo = await ler("publico", { "Cache-Control": "no-cache" })
    assert.equal(novo.texto, mudou.texto)
    const comum = await ler("publico")
    assert.equal(comum.status, 200)
    assert.equal(comum.texto, novo.texto)
    assert.ok(novo.marca)
    assert.notEqual(novo.marca, pt.marca)
    assert.equal(comum.marca, novo.marca)
    // A leitura sem instrução especial deve reutilizar a nova resposta.
    console.log("Vary separou idiomas, 200 → 304 → 200, cópia antiga substituída")
}
prova().catch(e => { console.error(e); process.exitCode = 1 })
