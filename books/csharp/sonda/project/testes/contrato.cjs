const assert = require("node:assert/strict")
const base = "http://feira:8080"
const pedir = (rota, opcoes = {}) =>
    fetch(base + rota, { signal: AbortSignal.timeout(5000), ...opcoes })

const tipoDe = r => r.headers.get("content-type")?.split(";")[0].trim().toLowerCase()

async function lerFicha(r) {
    if (r.status !== 200) throw Error("Status " + r.status)
    const tipo = tipoDe(r)
    if (tipo !== "application/json") throw Error("Tipo inesperado " + tipo)
    const livro = await r.json()
    if (livro?.id !== 42 || typeof livro.titulo !== "string" || !livro.titulo.trim())
        throw Error("Estrutura inesperada")
    return livro
}

async function prova() {
    const antiga = await pedir("/atalho", { redirect: "manual" })
    assert.equal(antiga.status, 302)
    assert.equal(antiga.headers.get("location"), "/livros/42")
    const html = await pedir("/atalho")
    assert.equal(html.status, 200)
    assert.ok(html.redirected)
    await assert.rejects(lerFicha(html), /Tipo inesperado text\/html/)
    for (const amostra of [
        { id: 43, titulo: "A terceira margem" },
        { id: 42 },
        { id: 42, titulo: "   " }
    ]) await assert.rejects(lerFicha(Response.json(amostra)), /Estrutura inesperada/)
    console.log("302 seguido de 200 HTML recusado")

    const falta = await pedir("/fichas/43")
    assert.equal(falta.status, 404)
    assert.equal(tipoDe(falta), "application/problem+json")
    const problema = await falta.json()
    assert.equal(problema.status, 404)
    assert.equal(problema.type, "https://feira.test/problemas/ficha-ausente")
    const metodo = await pedir("/fichas/42", { method: "DELETE" })
    assert.equal(metodo.status, 405)
    assert.ok(metodo.headers.get("allow")?.split(",").some(m => m.trim() === "GET"))
    const xml = await pedir("/fichas/42", { headers: { Accept: "application/xml" } })
    assert.equal(xml.status, 406)
    const fixa = await pedir("/api/livros/42", { headers: { Accept: "application/xml" } })
    assert.equal((await lerFicha(fixa)).titulo, "A terceira margem")
    const alternativa = await pedir("/fichas/42", {
        headers: { Accept: "application/xml, application/json;q=0.5" }
    })
    assert.ok(alternativa.headers.get("vary")?.toLowerCase().split(/, */).includes("accept"))
    assert.equal((await lerFicha(alternativa)).titulo, "A terceira margem")

    const enviar = (tipo, body = JSON.stringify({ id: 42 })) =>
        pedir("/fichas/conferir", { method: "POST", headers: { "Content-Type": tipo }, body })
    for (const corpo of ["{}", '{"id":43,"id":42}']) {
        const invalida = await enviar("application/json", corpo)
        assert.equal(invalida.status, 400, "identificador ausente ou duplicado")
        assert.equal((await invalida.json()).status, 400)
    }
    assert.equal((await enviar("application/json", '{"id":43}')).status, 404)
    console.log("XML exclusivo 406, JSON alternativo 200, entrada ambígua 400")
    assert.equal((await enviar("text/plain")).status, 415)
    const certo = await lerFicha(await enviar("application/json"))
    assert.equal(certo.titulo, "A terceira margem")
    console.log("404 405 406 415 conferidos, contrato recuperado")
}
prova().catch(e => { console.error(e); process.exitCode = 1 })
