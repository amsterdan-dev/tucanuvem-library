# 40. O último telefonema de Nara

Nara quer duas respostas antes de desligar. O caminhão ainda está esperando na entrada? E a caixa ficou quente durante a viagem? A notícia atrasada participa das duas decisões de maneiras diferentes.

A entrada no pátio ocorreu às 14h e a saída às 15h. A notícia da fila, medida às 13h30, traz 9,2 graus. A posição usa a ordem dos fatos. O alerta procura qualquer excesso processado. A auditoria compara o que chegou com o que virou evidência. Uma única palavra na tela não resume essas três garantias.

![O mapa compara duas fontes. O alerta depende do processamento das leituras mesmo quando elas não mudam o mapa.](imagens/aula40.png)

O mapa compara duas fontes. O alerta depende do processamento das leituras mesmo quando elas não mudam o mapa.

O teste envia a leitura inicial e a saída. Repete a saída e exige reconhecimento. Faz uma primeira passagem pelo consumidor. Só depois envia duas vezes a leitura antiga. Disparamos duas chamadas para o processamento final. O escalonamento pode deixá-las executar em sequência. A prova de sobreposição controlada ficou na aula 27. A soma de registros inseridos por eles precisa ser 1. Conferimos o mapa, o alarme e as diferenças nas duas direções.

### Arquivo `aulas/40Plantao.cs`

```csharp
public sealed class Plantao() : Etapa(40, "saiu,alarme,0,0", "saiu,pendente,1,0")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        var carga="ROTA40";
        var entrada=Relogio.Marco("z1",carga,840,"patio");
        var fim=new Portao("ROTA40:3",carga,"saida.v1",entrada.Instante.AddHours(1));
        Mesa.Exigir(await mesa.Post("/leituras",entrada)==201,"chegada");
        Mesa.Exigir(await mesa.Post("/doca",fim)==201,"saída");
        Mesa.Exigir(await mesa.Post("/doca",fim)==200,"repetição");
        async Task<int> RodarLote()
        {
            using var r=await mesa.Http.PostAsJsonAsync("/processar/"+carga,new {});
            r.EnsureSuccessStatusCode();
            return await r.Content.ReadFromJsonAsync<int>();
        }
        Mesa.Exigir(await RodarLote()==1,"primeiro processamento");
        Mesa.Exigir(await mesa.Http.GetStringAsync("/alertas/"+carga)=="normal","controle inicial");
        var antiga=Relogio.Marco("z0",carga,810,"fila",92);
        Mesa.Exigir(await mesa.Post("/leituras",antiga)==201,"atraso");
        Mesa.Exigir(await mesa.Post("/leituras",antiga)==200,"reenvio");
        Mesa.Exigir(await mesa.Http.GetStringAsync("/alertas/"+carga)=="pendente",
            "o alerta ignorou a fila");
        if(!risco)
        {
            var lotes=await Task.WhenAll(RodarLote(),RodarLote());
            Mesa.Exigir(lotes.Order().SequenceEqual(new[]{0,1}),"um efeito entre os dois trabalhadores");
        }
        Mesa.Exigir(await db.Ler("""
            select count(*) from pendente join diario using(id) where carga=$1
            """,carga)==(risco?"1":"0"),"confira a fila real");
        var mapa=await mesa.Http.GetStringAsync("/mapa/"+carga);
        var alerta=await mesa.Http.GetStringAsync("/alertas/"+carga);
        return $"{mapa},{alerta},{await Reconstrucao.Diferencas(db,carga)}";
    }
}
```

## Na bancada

O caminhão já saiu, mas a central ainda deve uma resposta sobre a temperatura. Antes da notícia atrasada, a primeira medição já passou pela análise e o alerta diz `normal`. Assim que a segunda chega, o resultado muda para `pendente`. Que decisão Nara tomaria se visse a palavra anterior nesse intervalo?

O mapa continua mostrando `saiu`. Os dois últimos números contam o que falta na análise e o que há de sobra nela, nessa ordem. Se interrompermos o trabalho, sobra uma tarefa na fila e falta uma linha na análise. Quando o processamento termina, a tela mostra `alarme` e as diferenças zeram. O mesmo atraso é irrelevante para a posição atual e decisivo para investigar a viagem.

```bash
docker compose run --rm -T dev bash montar aula 40
docker compose run --rm -T dev bash montar erro 40
docker compose run --rm -T dev bash montar aula 40
```

```text
40 OK | saiu,alarme,0,0 | alvo saiu,alarme,0,0
40 DIVERGIU | saiu,pendente,1,0 | alvo saiu,alarme,0,0
40 OK | saiu,alarme,0,0 | alvo saiu,alarme,0,0
```

Com o atalho, rode `./m aula 40`, depois `./m erro 40` (saída 42) e novamente `./m aula 40`.

## Agora é com você

Transfira o projeto para uma rede de estações que mede chuva. Uma estação reenviou quarenta minutos de medições após uma interrupção. Que dados podem mudar sem deslocar indevidamente o marcador atual?

## Uma forma de conferir

A leitura atual deve usar o instante observado com uma política para empates e relógios defeituosos. Totais acumulados podem exigir revisão. Antes de somar, identifique se cada valor representa chuva desde a última medição ou um contador acumulado. Preserve a identidade dos envios e a versão da publicação corrigida. Compare a projeção com os fatos guardados e sinalize cobertura incompleta enquanto houver trabalho pendente.

[Tempo do evento e tolerância a atraso](https://learn.microsoft.com/pt-br/azure/stream-analytics/stream-analytics-time-handling) · [O que preservar num registro de decisão](https://learn.microsoft.com/pt-br/azure/well-architected/architect-role/architecture-decision-record)

## Do outro lado do portão

Agora você faz o papel da central. Só tem a notícia do portão. Ela comprova que o caminhão saiu. Autoriza alguém a afirmar que a caixa viajou na temperatura certa?

Use dois terminais Bash na pasta do projeto. Comece com um banco de estudo vazio. Os ensaios numerados usaram esquemas separados. Para preservar uma sessão manual anterior, gere um nome novo apenas no primeiro terminal, como na aula 1. No segundo, exporte `COMPOSE_PROJECT_NAME` com o nome que anotou. Confira `echo "$COMPOSE_PROJECT_NAME"` em ambos. Se quiser retomar uma sessão já iniciada, use o nome dela e leve em conta as operações já confirmadas. O servidor vai receber as chamadas por dentro do próprio contêiner. Não precisamos publicar uma porta no computador.

No primeiro terminal, dê ao contêiner um nome pelo qual o segundo poderá encontrá-lo. Deixe a execução aberta. A mensagem `API de estudo em 5080` é emitida antes de a aplicação começar a escutar. Confirme a prontidão com a consulta do segundo terminal.

```bash
docker compose run --rm -T --name "$COMPOSE_PROJECT_NAME-api" dev bash montar api
```

No segundo, consulte o alerta antes de enviar qualquer medição. O `curl` está na imagem de desenvolvimento. O endereço local aqui é o do contêiner.

```bash
docker exec "$COMPOSE_PROJECT_NAME-api" curl -i http://127.0.0.1:5080/alertas/CX9
```

Se a conexão for recusada durante a partida, espere alguns segundos e repita a consulta. Se persistir, veja a saída do primeiro terminal e confira o nome nos dois. Em uma bancada nova, espere `200` e `sem_dados`. Se já houver um resultado, confira o nome do projeto antes de seguir. Vamos abreviar a chamada. O `-i` do Docker mantém aberta a entrada do processo para receber um arquivo. O `-i` do curl pede que ele mostre também o status e os cabeçalhos. O Bash preserva cada argumento que você passar à função com `"$@"`.

```bash
rastro_http() { docker exec -i "$COMPOSE_PROJECT_NAME-api" curl "$@"; }
```

Salve apenas o corpo da resposta da aula 35 do Doca em `../saida.json`, fora da pasta do projeto. Se estiver estudando só o Rastro, crie esse arquivo com a linha a seguir.

```json
{"id":"CX9:3","carga":"CX9","tipo":"saida.v1","instante":"2026-12-20T15:00:00Z"}
```

Uma saída real terá outro horário. Escolha para a medição seguinte um horário anterior à saída, por exemplo o dia anterior. Se a carga tiver outro código, substitua `CX9` nos caminhos e na leitura. Não altere a mensagem original para acertar o resultado. Para que dois serviços conversem, as equipes precisam combinar o que identifica uma carga e o que significa a hora da saída.

O Bash lê o arquivo na máquina e o `@-` diz ao curl para receber esses bytes pela entrada padrão. Repita a notícia como faria um emissor que perdeu a confirmação.

```bash
rastro_http -i -H 'Content-Type: application/json' --data-binary @- http://127.0.0.1:5080/doca < ../saida.json
rastro_http -i -H 'Content-Type: application/json' --data-binary @- http://127.0.0.1:5080/doca < ../saida.json
rastro_http -i http://127.0.0.1:5080/alertas/CX9
```

A primeira chamada cria o registro e recebe 201. A segunda reconhece o mesmo fato e recebe 200. O alerta continua em `sem_dados`. A cancela não mede temperatura. Envie a notícia atrasada e pare antes de chamar o processamento.

```bash
rastro_http -i -H 'Content-Type: application/json' -d '{"id":"anterior","carga":"CX9","instante":"2026-12-20T13:30:00Z","ponto":"fila","decimos":92}' http://127.0.0.1:5080/leituras
rastro_http -i http://127.0.0.1:5080/mapa/CX9
rastro_http -i http://127.0.0.1:5080/alertas/CX9
```

Espere 201, `saiu` e `pendente`. Aqui não houve a primeira medição do teste automático. Por isso passamos de `sem_dados` a `pendente` sem ver `normal`. Agora libere o trabalho.

```bash
rastro_http -i -X POST http://127.0.0.1:5080/processar/CX9
rastro_http -i http://127.0.0.1:5080/alertas/CX9
rastro_http -i http://127.0.0.1:5080/horas/CX9
```

O lote devolve 1 e a resposta sobre a viagem muda para `alarme`. O resumo chega como `application/json`. Procure uma hora com `n` igual a 1 e `soma` igual a 92. Reenvie a mesma leitura e processe de novo. Agora a gravação devolve 200, o lote devolve 0 e o alarme permanece. Se a contagem dobrar, a repetição terá alterado a história que a central conta a Nara.

Encerre pelo segundo terminal. A primeira linha para o processo que atende às requisições, a segunda desmonta a bancada sem apagar o volume e a última deve mostrar apenas o cabeçalho.

```bash
docker stop "$COMPOSE_PROJECT_NAME-api"
./m down
docker ps -a --filter name="$COMPOSE_PROJECT_NAME-api"
```

## O parecer do plantão

A central pode afirmar que o último sinal de autoridade coloca o caminhão fora do cais. Pode mostrar a medição acima do limite com sua origem. Antes de dizer que não houve incidentes, ainda precisa demonstrar que recebeu a cobertura esperada e que os aparelhos funcionavam. O programa provou a concordância entre o que guardou e o que processou. Nenhum relatório consegue recuperar uma notícia que o sensor nunca chegou a medir.

---

[O custo de esquecer uma leitura](39%20-%20O%20custo%20de%20esquecer%20uma%20leitura.md) · [Sumário](Sum%C3%A1rio.md) · [Conferência e retomada](Montagem%20A%20-%20Confer%C3%AAncia%20e%20retomada.md)
