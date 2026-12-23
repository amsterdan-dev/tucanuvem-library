# 15. O plantão de abertura

São 8h02. Lia vê o nome da feira e a frase “Sem ficha”. O painel de disponibilidade está verde. A editora precisa decidir se suspende a distribuição dos cartazes. Você tem tempo para uma investigação curta e uma mudança reversível.

Abra uma folha de plantão no editor. Antes de executar qualquer comando, escreva duas explicações para o sintoma que exijam correções diferentes. Ao lado de cada uma, deixe um espaço para o fato que a descartaria. **Só encerre a investigação quando conseguir mostrar o título na mesma URL que falhou.**

## Prepare o cenário e depois separe os papéis

Retome o capítulo 14. Na primeira leitura você vai montar um simulador. Na segunda, assuma o plantão sem consultar o código da falha. Se estiver em dupla, uma pessoa prepara a bancada e entrega à outra apenas a reclamação e o endereço. Sozinho, sorteie o incidente depois de salvar os arquivos. A URL terá um identificador aleatório e não entregará a causa.

O servidor guarda três decisões de configuração para cada caso. Qual livro buscar, qual rota usar e em qual porta encontrar os dados. Uma delas começa errada. O documento sempre carrega. A mensagem visível é deliberadamente igual para falhas que ocorrem em pontos diferentes. O identificador mantém o caso reproduzível até sua remoção ou até o reinício da feira. A prova automática pode escolher o defeito para repetir um caso específico.

**Arquivo `Feira/Plantao.cs`**

```csharp
using System.Collections.Concurrent;

static class Plantao
{
    private record Painel(int Livro, bool Atalho, int Porta);

    public static void Mapear(WebApplication app)
    {
        var ativos = new ConcurrentDictionary<Guid, Painel>();
        string[] causas = ["livro", "rota", "porta"];
        app.MapPost("/turnos", (string? caso) =>
        {
            caso ??= causas[Random.Shared.Next(causas.Length)];
            if (!causas.Contains(caso)) return Results.BadRequest();
            var id = Guid.NewGuid();
            ativos[id] = new(caso == "livro" ? 43 : 42, caso == "rota",
                caso == "porta" ? 8082 : 8080);
            return Results.Created($"/turnos/{id}", new { id });
        });

        app.MapGet("/turnos/{id:guid}", (Guid id) =>
        {
            if (!ativos.TryGetValue(id, out var p)) return Results.NotFound();
            string caminho = p.Atalho ? "/atalho" : $"/api/livros/{p.Livro}";
            string url = $"http://feira:{p.Porta}{caminho}";
            return Results.Content($$"""
                <!doctype html><html lang="pt-BR"><meta charset="utf-8">
                <title>Plantão</title><h1>Feira de livros</h1>
                <p id="estado">Buscando</p>
                <script>
                const estado = document.querySelector("#estado")
                fetch("{{url}}").then(async r => {
                    if (!r.ok) throw Error()
                    const livro = await r.json()
                    if (livro.id !== 42) throw Error()
                    estado.textContent = livro.titulo
                }).catch(() => estado.textContent = "Sem ficha")
                </script></html>
                """, "text/html");
        });

        app.MapPut("/turnos/{id:guid}/{campo}", (Guid id, string campo) =>
        {
            if (!ativos.TryGetValue(id, out var p)) return Results.NotFound();
            var outro = campo switch
            {
                "livro" => p with { Livro = 42 },
                "rota" => p with { Atalho = false },
                "porta" => p with { Porta = 8080 },
                _ => null
            };
            if (outro == null) return Results.BadRequest();
            return ativos.TryUpdate(id, outro, p) ? Results.NoContent() : Results.Conflict();
        });
        app.MapDelete("/turnos/{id:guid}", (Guid id) =>
            ativos.TryRemove(id, out _) ? Results.NoContent() : Results.NotFound());
    }
}
```

Observe a separação entre a configuração e a leitura. A consulta da página apenas representa o estado do caso. Um PUT troca **um campo** por seu valor conhecido de referência. O servidor pode confirmar um ajuste válido que não muda a causa do erro. Receber 204 ainda não encerra o chamado. Um DELETE descarta o caso.

**Em `Feira/Program.cs`, substitua**

```csharp
app.Run();
```

**Por**

```csharp
Plantao.Mapear(app);

app.Run();
```

Atualize também a orientação de uso para quem chama o console com argumentos incorretos. A Sonda em C# mede o destino de referência. O navegador vai investigar o caminho percorrido pelo usuário, inclusive os pedidos que a página dispara por conta própria.

**Em `Sonda/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: pontas | eco tcp | eco curto | eco udp");
Console.Error.WriteLine("     tcp feira | tcp recusada | tcp silencio | tcp fim | tcp pronta");
Console.Error.WriteLine("     tls cadeia | tls nome | tls ok");
Console.Error.WriteLine("     bytes corte | bytes ok");
Console.Error.WriteLine("     versoes");
Console.Error.WriteLine("     probe https://feira:8443/api/livros/42 (ou 43)");
return 2;
```

**Por**

```csharp
Console.Error.WriteLine("Uso: pontas | eco tcp|curto|udp | tcp feira|recusada|silencio|fim|pronta");
Console.Error.WriteLine("     tls cadeia|nome|ok | bytes corte|ok | versoes");
Console.Error.WriteLine("     probe https://feira:8443/api/livros/42 (ou 43)");
return 2;
```

## Inspecione a visita, inclusive o que falha

Na primeira aula contamos pedidos e respostas. Agora registraremos também o evento `requestfailed`. Pelo [modelo de rede do Playwright](https://playwright.dev/docs/network), um 404 ainda é uma resposta. Já uma falha de transporte ou um impedimento do navegador pode interromper a operação sem expor uma resposta ao script. Não conclua que um evento de falha significa automaticamente uma porta fechada.

Um 302 seguido de uma página HTML prova que a primeira resposta levou à segunda? Imagine que `/atalho` termine em `/outro` com 404 e uma visita independente abra `/livros/42` com 200. Procure essa trilha em `alheia`. A ordem sozinha incriminaria a rota errada.

O Playwright liga cada pedido ao que causou seu redirecionamento por [`redirectedFrom()`](https://playwright.dev/docs/api/class-request#request-redirected-from). Em `posicoes` guardamos o índice da resposta de cada pedido. A quarta coluna registra de qual linha veio o redirecionamento. Sem vínculo, ela fica vazia. O zero é uma referência válida à primeira linha.

Leia `ver` antes de `prova`. Ela abre um navegador novo, observa os pedidos, aguarda o estado da tela e registra o texto que Lia recebeu. O resultado depende do texto e dos pedidos, sem disputar milissegundos. Cada nova visita precisa buscar a página outra vez.

**Arquivo `testes/plantao.cjs`**

```js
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
```

`novo` cria o caso e escreve a URL na saída padrão. Se o parágrafo estiver visível, `ver` registra a trilha e devolve 25 quando o título estiver incorreto ou faltar a resposta 200 em JSON no endereço esperado. Se o parágrafo estiver oculto, a asserção de visibilidade interrompe a visita antes dessa comparação. Nesse caso, procure `o parágrafo está oculto` e a saída 1. A função `tipoDe` desconsidera parâmetros como `charset`, mas distingue `application/json` de `application/jsonp`. A prova usa os mesmos critérios. `ajustar` solicita a mudança de um campo. `encerrar` remove o caso. A prova em lote escolhe os três casos, registra o defeito, aplica uma intervenção que não deveria resolver e só então aplica a intervenção correta. O segundo passo serve para descobrir uma solução que, por engano, simplesmente restaure todas as configurações.

## Antes de confiar no teste

Experimente contar qualquer 404 como falha na busca do livro. O exemplo `ruido` de `prova` inventa uma visita em que falta apenas o ícone da aba. Se essa visita condenar o endereço do livro, a regra ficou ampla demais. Restaure a condição que exige o caminho do 43.

A resposta guardada em `respostaFicha` é a mesma que o navegador recebeu. Leia o JSON antes de fechar o navegador. Se ele for inválido, `catch` devolve `null` e a prova recusa a recuperação. Um título escrito diretamente no HTML também poderia parecer correto. Por isso conferimos o número 42, o título recebido e o texto visível, junto de uma única resposta da URL esperada.

Nas três investigações, registre **a frase visível e a sequência de pedidos**. A tentativa de controle mexe num campo que já estava correto. Se a tela continuar vazia e a causa mudar, precisamos recomeçar. Por isso `explica` examina também a segunda visita. Na terceira, exigimos que o sinal anterior desapareça, a ficha 42 venha como JSON e o título apareça. No caso da porta, o evento de falha também apareceria se a 8082 estivesse fora do ar. A função `conferirPorta` pede a mesma ficha pelo Node com a origem da página. Exigimos 200, JSON, identificador 42 e ausência do cabeçalho de permissão. Assim distinguimos um servidor acessível sem permissão de leitura no navegador de um servidor indisponível.

## Assuma o plantão

No Bash da máquina, mantenha o mesmo terminal. `$(...)` captura a saída de texto de `novo` na variável `turno`. As mensagens de progresso do Compose podem continuar no terminal. As aspas em `"$turno"` preservam o endereço como um argumento. Não rode `./m up` entre a criação e a correção. Precisamos preservar o mesmo processo.

```bash
# Máquina A
./m up
turno=$(docker compose run --rm -T dev node testes/plantao.cjs novo)
echo "$turno"
docker compose run --rm -T dev node testes/plantao.cjs ver "$turno"
echo "$?"
```

Espere uma URL de `http://feira:8080/turnos/`, o documento com 200 e `Tela: Sem ficha`. O código 25 representa o defeito do caso. Uma exceção do programa com saída 1 não vale como reprodução. Se o documento tiver desaparecido, confira a variável, o nome do projeto e se houve reinício.

### Primeiro, escreva o que sabe

1. Registre a URL e copie apenas as linhas que indicam pedidos, códigos e tipos. Separe o documento do pedido de dados e de eventuais redirecionamentos.
2. Diga até onde os bytes chegaram. Qual era o caminho esperado da ficha 42? Compare-o com o caminho que a página usou. Mesmo que coincidam, compare também o esquema, o nome do servidor e a porta da página com os do pedido de dados. As origens coincidem?
3. Escolha um controle. Pode ser repetir a visita em uma ferramenta com outro comportamento ou consultar a origem diretamente. Declare de antemão que hipótese o resultado poderia descartar.

Se estiver travado, use uma pista por vez. O primeiro pedido abaixo lê o HTML que produziu a trilha. O segundo lê a ficha esperada sem depender da página. O terceiro mede um caminho HTTPS separado e só serve de referência para aquele destino. O último consulta a perspectiva do servidor.

```bash
# Máquina A
./m curl -si "$turno"
./m curl -si http://feira:8080/api/livros/42
./m probe https://feira:8443/api/livros/42
./m logs
```

Para um endereço inesperado da própria bancada, compare o caminho observado com a rota correta. No caso de uma falha sem status no navegador, examine o que o servidor devolve ao declarar a origem da página.

```bash
# Máquina A
./m curl -si -H 'Origin: http://feira:8080' http://feira:8082/api/livros/42
./m curl -si http://feira:8080/atalho
```

### Escolha uma intervenção e preveja seu efeito

Escreva a mudança antes de executá-la. Preencha `campo` com **uma** das opções `livro`, `rota` ou `porta`. O exemplo mostra a sintaxe com `livro`. Decida se ele se aplica ao seu caso. Anote como voltaria à configuração anterior em um sistema real e o que observaria depois da correção.

```bash
# Máquina A
campo=livro
docker compose run --rm -T dev node testes/plantao.cjs ajustar "$turno" "$campo"
docker compose run --rm -T dev node testes/plantao.cjs ver "$turno"
echo "$?"
```

Retome os relógios do capítulo 14. Uma página HTML pode chegar inteira com 200 e em poucos milissegundos. A Sonda confere a ficha no corpo depois de medir a transferência. Que evidência ainda falta? Só o navegador confirma se o título recebido ficou visível para Lia.

Exija quatro sinais juntos. O documento original continua com 200. A chamada de dados aponta para `http://feira:8080/api/livros/42`. A resposta é JSON com 200. O título aparece na tela e o processo termina com zero. Se continuar em 25, registre a hipótese refutada. Volte à evidência antes de trocar outro campo.

Após registrar o resultado, encerre a sua ficha de plantão e rode a prova dos três defeitos em casos novos. A saída de `prova` contém falhas deliberadas. O que importa é a sequência de cada caso e o retorno final.

```bash
# Máquina A
docker compose run --rm -T dev node testes/plantao.cjs encerrar "$turno"
docker compose run --rm -T dev node testes/plantao.cjs prova
echo "$?"
```

Espere `Recuperado: livro`, `Recuperado: rota` e `Recuperado: porta`, com retorno zero. Agora ensine o atalho ao script.

**Em `m`, substitua**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco | tcp | tls | bytes | metodos | contrato | proxy | cache | versoes | http3 | cors | probe" ;;
```

**Por**

```bash
  help) echo "build | up | logs | tela | curl | dotnet | shell | down | pontas | dns | eco | tcp | tls | bytes | metodos | contrato | proxy | cache | versoes | http3 | cors | probe | plantao" ;;
  plantao) dev node testes/plantao.cjs "$@" ;;
```

```bash
# Máquina A
./m help
./m plantao prova
```

Para repetir o plantão às cegas, use `turno=$(./m plantao novo)`, `./m plantao ver "$turno"` e `./m plantao ajustar "$turno" "$campo"` com sua decisão. Reveja o mesmo endereço antes de chamar `./m plantao encerrar "$turno"`.

## A pessoa viu a mesma página?

O Chromium pode ler o texto de um parágrafo que a folha de estilos escondeu. Foi assim que uma versão do ensaio anunciou três recuperações enquanto o título continuava invisível. Agora exigimos que o navegador permaneça no endereço sorteado, que o parágrafo esteja visível e que a resposta JSON venha do endereço completo da ficha. Experimente inserir `await estado.evaluate(e => e.hidden = true)` antes de `isVisible()`. Procure a falha “o parágrafo está oculto”. Retire a linha e repita a visita. Esse teste de visibilidade ainda não mede contraste ou legibilidade.

## Depois da tentativa

| Evidência | Hipótese que perde força | Ajuste mínimo |
| --- | --- | --- |
| `/api/livros/43` devolve 404 e a referência 42 funciona | Todo o catálogo caiu | `livro` corrige o identificador |
| `/atalho` redireciona para `/livros/42` e o destino devolve HTML | O status 200 basta para imprimir a ficha | `rota` volta ao endpoint dos dados |
| O navegador acusa falha na porta 8082, que responde ao curl sem permitir a origem | O serviço está fora do ar | `porta` restaura a mesma origem na 8080 |

Na terceira ocorrência, uma alternativa seria compartilhar intencionalmente o recurso entre origens com uma política restrita. Isso exigiria justificar a segunda origem, manter a configuração e testar o acesso negado. Como a ficha correta já existe na mesma origem, corrigir o destino é menor e preserva a política. Abrir todas as origens apenas para fazer o sintoma desaparecer ampliaria o acesso sem necessidade.

Em um plantão real, ajuste pela configuração versionada e preserve a versão anterior para recuo. Nosso PUT é um comando de simulação. As rotas de falha, os registros descartáveis e o ajuste sem autenticação pertencem exclusivamente a este laboratório. O exercício não autoriza concluir que a fila inteira de visitantes se recuperou. Você mostrou a recuperação de um caso controlado.

### Como contar à editora

Um exemplo de relato para o segundo incidente seria o seguinte.

> Reproduzi a falha no link do cartaz. O documento carregou, mas o pedido de dados seguiu um atalho para uma página HTML. A ficha 42 continuava disponível em JSON. Corrigi somente o destino da consulta e confirmei o título na mesma página em uma visita nova. A distribuição pode continuar para esse modelo de cartaz. Ainda precisamos amostrar os outros modelos antes de generalizar.

Observe o que sairia do relato. A versão do TLS e a latência do DNS não explicam esse caso. Mantenha os registros técnicos com a investigação e leve à editora a evidência suficiente para a decisão.

## Prova de transferência · um boletim sem notas

O portal de uma escola recebe visitantes de duas redes. Em uma, o nome da escola aparece, mas faltam as notas. Em outra, as notas de ontem permanecem após a correção. A equipe pode alterar uma configuração por vez. Proponha uma sequência de medições, escolha onde usar uma conta fictícia e diga quando interromperia o ensaio por risco de privacidade. Depois defenda oralmente uma alternativa que decidiu não usar.

### Critérios para revisar sua resposta

- Comece pela visita na rede afetada. Registre o documento e o pedido de notas sem copiar dados pessoais. Se a origem não aparece nos registros, separe falha de nome, conexão, política do navegador e resposta atendida por um intermediário.
- Compare a autoridade e o endereço efetivo da conexão. Uma resolução correta hoje não prova que o canal antigo foi encerrado. Para HTTPS, identifique o nome verificado e a confiança antes de transmitir qualquer dado de sessão.
- Se a origem recebeu o pedido, examine status, redirecionamentos, tipo e identidade da representação. Um curl autenticado em condições diferentes tem poder de comparação limitado.
- Para a cópia antiga, examine a política de armazenamento, a chave de seleção e a mudança de versão. Um 304 pode ser consequência de um validador defeituoso. Se um aluno receber dados de outro, suspenda a reprodução com contas reais e trate a exposição como incidente.
- Defina uma correção pequena, um risco, uma alternativa e a evidência que o faria mudar de hipótese. Repita a visita original e um caso de controle que deveria permanecer inalterado.

### Uma resposta possível com dados fictícios

Num ensaio com a conta de teste, o cabeçalho da escola chegou nas duas redes. Na primeira, o pedido de notas terminou numa página de entrada. Na segunda, o pedido certo trouxe a cópia de ontem. Qual mudança eu faria primeiro? Conferiria a entrada com essa conta na primeira rede. Mexer no tempo de armazenamento ali ainda não explicaria o desvio.

Na outra rede, compararia a versão de uma nota fictícia na origem e na tela, antes e depois de uma única mudança. Manteria uma segunda turma fictícia como controle. Uma divergência de identidade encerra o ensaio. A equipe precisa conter a exposição antes de continuar a medir desempenho. Esse exemplo escolheu duas causas possíveis. O relato inicial, sozinho, não as demonstrava.

Feche o livro explicando o caminho entre apertar Enter e ver o título. Retire do desenho as etapas que uma segunda visita pode dispensar. Depois diga qual observação faria você recolocá-las. Se ainda restar uma caixa chamada apenas “a rede”, escolha uma das provas anteriores e nomeie exatamente o que mediu.

```bash
# Máquina A
./m down
```

A rede e os serviços do projeto são encerrados. Os arquivos de estudo continuam na pasta. Ao retomar, `./m up` gera outra raiz e os casos em memória começam vazios. A primeira pergunta do livro agora cabe em uma resposta precisa. O painel verde comprovou a entrega de um documento. Para dizer que Lia encontrou o livro, foi preciso seguir a segunda requisição até o texto na tela.

[Voltar ao sumário](Sum%C3%A1rio.md)
