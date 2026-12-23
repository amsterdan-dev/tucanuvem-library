const { chromium } = require("playwright")
const assert = require("node:assert/strict")
const raiz = "http://feira:8080/turnos"
const urlFicha = "http://feira:8080/api/livros/42"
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
        let respostaFicha
        const posicoes = new Map()
        aba.on("response", r => {
            if (r.url() === urlFicha) respostaFicha = r
            const pedido = r.request()
            const anterior = posicoes.get(pedido.redirectedFrom())
            posicoes.set(pedido, trilha.length)
            trilha.push([r.status(), r.url(), r.headers()["content-type"], anterior])
        })
        aba.on("requestfailed", r => trilha.push(["bloqueio ou falha", r.url()]))
        const doc = await aba.goto(url)
        assert.equal(doc.status(), 200)
        await aba.waitForFunction(() =>
            document.querySelector("#estado").textContent !== "Buscando",
            null, { timeout: 5000 })
        assert.equal(aba.url(), url)
        const estado = aba.locator("#estado")
        assert.equal(await estado.isVisible(), true, "o parágrafo está oculto")
        const texto = await estado.innerText()
        console.table(trilha)
        console.log("Tela:", texto)
        const ficha = await respostaFicha?.json().catch(() => null)
        return { texto, trilha, ficha }
    } finally { await navegador.close() }
}

function tipoDe(campo) {
    return campo?.split(";")[0].trim().toLowerCase()
}

function recuperada({ texto, trilha, ficha }) {
    const respostas = trilha.filter(([, url]) => url === urlFicha)
    return respostas.length === 1 && respostas[0][0] === 200 &&
        tipoDe(respostas[0][2]) === "application/json" &&
        ficha?.id === 42 && ficha.titulo === texto && texto === "A terceira margem"
}

function explica(campo, trilha) {
    const origem = "http://feira:8080"
    if (campo === "livro")
        return trilha.some(([s, u]) => s === 404 && u === origem + "/api/livros/43")
    if (campo === "rota") {
        return trilha.some(([s, u, t, anterior]) => {
            const partida = trilha[anterior]
            return partida?.[0] === 302 && partida[1] === origem + "/atalho" &&
                s === 200 && u === origem + "/livros/42" && tipoDe(t) === "text/html"
        })
    }
    return campo === "porta" && trilha.some(([s, u]) =>
        s === "bloqueio ou falha" && u === "http://feira:8082/api/livros/42")
}

async function conferirPorta() {
    const r = await fetch("http://feira:8082/api/livros/42", {
        headers: { Origin: "http://feira:8080" },
        redirect: "error", signal: AbortSignal.timeout(5000)
    })
    assert.equal(r.status, 200)
    assert.equal(tipoDe(r.headers.get("content-type")), "application/json")
    assert.equal((await r.json()).id, 42)
    assert.equal(r.headers.get("access-control-allow-origin"), null)
}

async function prova() {
    const texto = "A terceira margem"
    const ficha = { id: 42, titulo: texto }
    const trilha = [[200, urlFicha, "Application/JSON; charset=utf-8"]]
    assert.equal(recuperada({ texto, ficha, trilha: [] }), false)
    assert.equal(recuperada({ texto, ficha, trilha: [[200, urlFicha, "application/jsonp"]] }), false)
    for (const invalida of [null, { id: 43, titulo: texto }, { id: 42, titulo: "Outro" }])
        assert.equal(recuperada({ texto, trilha, ficha: invalida }), false)
    assert.equal(recuperada({ texto, trilha, ficha }), true)
    const ruido = [[404, "http://feira:8080/favicon.ico"]]
    assert.equal(explica("livro", ruido), false)
    assert.equal(explica("rota", [[302, "http://feira:8080/atalho"]]), false)
    const alheia = [
        [302, "http://feira:8080/atalho"],
        [404, "http://feira:8080/outro", "text/html", 0],
        [200, "http://feira:8080/livros/42", "text/html"]
    ]
    assert.equal(explica("rota", alheia), false, "HTML de outro pedido")
    assert.equal(explica("porta", [[200, "http://feira:8082/api/livros/42"]]), false)
    for (const [i, campo] of campos.entries()) {
        const url = await novo(campo)
        try {
            const antes = await ver(url)
            assert.equal(antes.texto, "Sem ficha")
            assert.ok(explica(campo, antes.trilha), campo)
            if (campo === "porta") await conferirPorta()
            await operar(url + "/" + campos[(i + 1) % 3], "PUT", 204)
            const controle = await ver(url)
            assert.equal(controle.texto, "Sem ficha")
            assert.ok(explica(campo, controle.trilha), campo)
            await operar(url + "/" + campo, "PUT", 204)
            const depois = await ver(url)
            assert.ok(recuperada(depois), "Confira o título, o endereço, o status, o tipo e o corpo da ficha")
            assert.equal(explica(campo, depois.trilha), false)
            console.log("Recuperado:", campo)
        } finally { await operar(url, "DELETE", 204) }
    }
}

async function main([acao, url, campo]) {
    if (acao === "novo") return console.log(await novo())
    if (acao === "prova") return prova()
    validar(url)
    if (acao === "ver") {
        if (!recuperada(await ver(url))) process.exitCode = 25
    } else if (acao === "ajustar" && campos.includes(campo)) {
        await operar(url + "/" + campo, "PUT", 204)
    } else if (acao === "encerrar") await operar(url, "DELETE", 204)
    else throw Error("Use novo, ver, ajustar, encerrar ou prova")
}
main(process.argv.slice(2)).catch(e => { console.error(e); process.exitCode = 1 })
