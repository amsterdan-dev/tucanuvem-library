const http = require("node:http")
const { once } = require("node:events")

async function abrir(atender) {
    const servidor = http.createServer((req, res) => {
        Promise.resolve().then(() => atender(req, res)).catch(() => {
            if (res.headersSent) res.destroy()
            else res.writeHead(500).end()
        })
    })
    servidor.listen(0, "127.0.0.1")
    await once(servidor, "listening")
    return {
        url: "http://127.0.0.1:" + servidor.address().port,
        fechar() { servidor.close(); servidor.closeAllConnections() }
    }
}

async function encaminhar(req, res) {
    const visita = crypto.randomUUID()
    res.setHeader("X-Visita", visita)
    const modo = req.url.slice(1)
    if (req.method !== "GET" || !["ok", "ausente", "corte", "espera"].includes(modo))
        return res.writeHead(404).end()

    const prazo = AbortSignal.timeout(2000)
    try {
        const r = await fetch("http://feira:8080/origem/" + modo, {
            headers: { "X-Visita": visita }, signal: prazo, redirect: "error"
        })
        const corpo = Buffer.from(await r.arrayBuffer())
        for (const nome of ["content-type", "x-origem"]) {
            const valor = r.headers.get(nome)
            if (valor) res.setHeader(nome, valor)
        }
        res.writeHead(r.status).end(corpo)
    } catch (e) {
        if (e.name === "TimeoutError" || e.name === "AbortError")
            res.writeHead(504).end()
        else if (e instanceof TypeError)
            res.writeHead(502).end()
        else throw e
    }
}
module.exports = { abrir, encaminhar }
