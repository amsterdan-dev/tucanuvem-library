const { chromium } = require("playwright")
const assert = require("node:assert/strict")
const raiz = "http://feira:8080/turnos"
const campos = ["livro", "rota", "porta"]

function validar(url) {
    if (!url?.startsWith(raiz + "/") ||
        !/^[a-f0-9-]{36}$/.test(url.slice(raiz.length + 1)))
        throw Error("Use a URL local emitida por novo")
}
async function operar(url, method, status) {
    const r = await fetch(url, { method, redirect: "error", signal: AbortSignal.timeout(5000) })
    assert.equal(r.status, status, method)
    return r
}
async function novo(caso) {
    const r = await operar(raiz + (caso ? "?caso=" + caso : ""), "POST", 201)
    return raiz + "/" + (await r.json()).id
}

async function ver(url) {
    validar(url)
    const navegador = await chromium.launch()
    try {
        const aba = await navegador.newPage()
        const trilha = []
        aba.on("response", r => trilha.push([r.status(), r.url(), r.headers()["content-type"]]))
        aba.on("requestfailed", r => trilha.push(["bloqueio ou falha", r.url()]))
        const doc = await aba.goto(url)
        assert.equal(doc.status(), 200)
        await aba.waitForFunction(() =>
            document.querySelector("#estado").textContent !== "Buscando",
            null, { timeout: 5000 })
        const texto = await aba.locator("#estado").innerText()
        console.table(trilha)
        console.log("Tela:", texto)
        return { texto, trilha }
    } finally { await navegador.close() }
}

async function prova() {
    for (const [i, campo] of campos.entries()) {
        const url = await novo(campo)
        try {
            const antes = await ver(url)
            assert.equal(antes.texto, "Sem ficha")
            if (campo === "livro")
                assert.ok(antes.trilha.some(([s]) => s === 404))
            if (campo === "rota")
                assert.ok(antes.trilha.some(([s]) => s === 302))
            if (campo === "porta")
                assert.ok(antes.trilha.some(([, u]) => u.includes(":8082/")))
            await operar(url + "/" + campos[(i + 1) % 3], "PUT", 204)
            assert.equal((await ver(url)).texto, "Sem ficha")
            await operar(url + "/" + campo, "PUT", 204)
            const depois = await ver(url)
            assert.equal(depois.texto, "A terceira margem")
            assert.ok(depois.trilha.some(([s, u, t]) =>
                s === 200 && u.endsWith(":8080/api/livros/42") && t?.startsWith("application/json")))
            console.log("Recuperado:", campo)
        } finally { await operar(url, "DELETE", 204) }
    }
}

async function main([acao, url, campo]) {
    if (acao === "novo") return console.log(await novo())
    if (acao === "prova") return prova()
    validar(url)
    if (acao === "ver") {
        if ((await ver(url)).texto !== "A terceira margem") process.exitCode = 25
    } else if (acao === "ajustar" && campos.includes(campo)) {
        await operar(url + "/" + campo, "PUT", 204)
    } else if (acao === "encerrar") await operar(url, "DELETE", 204)
    else throw Error("Use novo, ver, ajustar, encerrar ou prova")
}
main(process.argv.slice(2)).catch(e => { console.error(e); process.exitCode = 1 })
