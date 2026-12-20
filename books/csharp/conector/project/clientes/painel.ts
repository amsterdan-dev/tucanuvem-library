import {Configuration, DefaultApi} from "./sdk/index"
declare const process: {argv: string[]}

async function fechar() {
    const cliente = new DefaultApi(new Configuration({basePath:process.argv[2]}))
    const dados = await cliente.consultarExtrato({id:7}, {signal:AbortSignal.timeout(5000)})
    if (dados.id !== 7 || dados.valor.moeda !== "BRL" ||
        typeof dados.valor.unidadesMenores !== "string" || !/^[0-9]+$/.test(dados.valor.unidadesMenores))
        throw new Error("extrato inválido")
    console.log(dados.valor.moeda + " " + BigInt(dados.valor.unidadesMenores))
}
fechar().catch(erro => { throw erro })
