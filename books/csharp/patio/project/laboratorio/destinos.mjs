import { createServer } from 'node:http'

// Sondas locais. Nunca devolva o valor de uma credencial, nem no log.
for (const [porta, servico] of [[8081,'api-tarefas'],[8082,'api-catalogo'],[3001,'web-tarefas'],[3002,'web-catalogo']]) {
  createServer((req, res) => {
    const temCredencial = req.headers.authorization !== undefined
    const rota = req.url
    const conhecida = servico.startsWith('web') || ['/api/viva','/api/pronta','/api/itens?lote=7'].includes(rota)
    res.writeHead(conhecida ? 200 : 404, {'Content-Type':'text/plain'})
    res.end([servico,rota,req.headers['x-forwarded-proto'] ?? '-',temCredencial?'recebida':'ausente'].join(' ')+'\n')
  }).listen(porta,'127.0.0.1')
}
