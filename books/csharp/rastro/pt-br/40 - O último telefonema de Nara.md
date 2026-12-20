# 40. O último telefonema de Nara

Nara quer duas respostas antes de desligar. O caminhão ainda está esperando na entrada? E a caixa ficou quente durante a viagem? A notícia atrasada participa das duas decisões de maneiras diferentes.

A entrada no pátio ocorreu às 14h e a saída às 15h. A notícia da fila, medida às 13h30, traz 9,2 graus. A posição usa a ordem dos fatos. O alerta procura qualquer excesso processado. A auditoria compara o que chegou com o que virou evidência. Uma única palavra na tela não resume essas três garantias.

![O mapa compara duas fontes. O alerta depende do processamento das leituras mesmo quando elas não mudam o mapa.](imagens/aula40.png)

O mapa compara duas fontes. O alerta depende do processamento das leituras mesmo quando elas não mudam o mapa.

O teste envia a leitura inicial e a saída. Repete a saída e exige reconhecimento. Faz uma primeira passagem pelo consumidor. Só depois envia duas vezes a leitura antiga. Disparamos duas chamadas para o processamento final. O escalonamento pode deixá-las executar em sequência. A prova de sobreposição controlada ficou na aula 27. A soma de registros inseridos por eles precisa ser 1. Conferimos o mapa, o alarme e as diferenças nas duas direções.

### Arquivo `aulas/40Plantao.cs`

```csharp
public sealed class Plantao() : Etapa(40, "saiu,alarme,0,0", "saiu,normal,1,0")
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
        Mesa.Exigir(await mesa.Post("/processar/"+carga,new {})==200,"processamento");
        var antiga=Relogio.Marco("z0",carga,810,"fila",92);
        Mesa.Exigir(await mesa.Post("/leituras",antiga)==201,"atraso");
        Mesa.Exigir(await mesa.Post("/leituras",antiga)==200,"reenvio");
        if(!risco)
        {
            async Task<int> RodarLote()
            {
                using var r=await mesa.Http.PostAsJsonAsync("/processar/"+carga,new {});
                r.EnsureSuccessStatusCode();
                return await r.Content.ReadFromJsonAsync<int>();
            }
            var lotes=await Task.WhenAll(RodarLote(),RodarLote());
            Mesa.Exigir(lotes.Sum()==1,"um efeito entre os dois trabalhadores");
        }
        var mapa=await mesa.Http.GetStringAsync("/mapa/"+carga);
        var alerta=await mesa.Http.GetStringAsync("/alertas/"+carga);
        return $"{mapa},{alerta},{await Reconstrucao.Diferencas(db,carga)}";
    }
}
```

## Na bancada

O mapa informa saiu nas duas execuções. Sem a segunda rodada do consumidor, a tela analítica ainda mostra normal e falta uma leitura na cópia. Quando o processamento termina, o alarme aparece e as diferenças zeram. O mesmo atraso é irrelevante para a posição atual e decisivo para investigar a viagem.

```bash
docker compose run --rm -T dev bash montar aula 40
docker compose run --rm -T dev bash montar erro 40
docker compose run --rm -T dev bash montar aula 40
```

```text
40 OK | saiu,alarme,0,0 | alvo saiu,alarme,0,0
40 DIVERGIU | saiu,normal,1,0 | alvo saiu,alarme,0,0
40 OK | saiu,alarme,0,0 | alvo saiu,alarme,0,0
```

Com o atalho, rode `./m aula 40`, depois `./m erro 40` (saída 42) e novamente `./m aula 40`.

## Agora é com você

Transfira o projeto para uma rede de estações que mede chuva. Uma estação reenviou quarenta minutos de medições após uma interrupção. Que dados podem mudar sem deslocar indevidamente o marcador atual?

## Uma forma de conferir

A leitura atual deve usar o instante observado com uma política para empates e relógios defeituosos. Totais acumulados podem exigir revisão. Antes de somar, identifique se cada valor representa chuva desde a última medição ou um contador acumulado. Preserve a identidade dos envios e a versão da publicação corrigida. Compare a projeção com os fatos guardados e sinalize cobertura incompleta enquanto houver trabalho pendente.

[Tempo do evento e tolerância a atraso](https://learn.microsoft.com/pt-br/azure/stream-analytics/stream-analytics-time-handling) · [O que preservar num registro de decisão](https://learn.microsoft.com/pt-br/azure/well-architected/architect-role/architecture-decision-record)

## Do outro lado do portão

O ensaio da aula funciona somente com Docker. Se quiser conversar manualmente com o programa, rode `./m api`. A porta 5080 é compartilhada com a prática do Doca. Encerre a outra API primeiro. Use o banco de estudo vazio para esta conferência. Os testes anteriores usaram esquemas separados.

Se tiver um cliente HTTP como curl, abra um segundo terminal na pasta de trabalho. Salve só a resposta JSON de uma saída do Doca em `saida.json` ou use o exemplo a seguir. O arquivo é uma entrada opcional de experiência e fica fora da montagem do projeto. Se optar pela saída real, ajuste a carga e os instantes da leitura seguinte para que a medição aconteça antes da passagem e use a mesma carga nos caminhos. Confira se a empresa atribui o mesmo significado a esses códigos nos dois lados.

```json
{"id":"CX9:3","carga":"CX9","tipo":"saida.v1","instante":"2026-12-20T15:00:00Z"}
```

```bash
curl -i -H 'Content-Type: application/json' --data-binary @saida.json http://127.0.0.1:5080/doca
curl -i -H 'Content-Type: application/json' --data-binary @saida.json http://127.0.0.1:5080/doca
curl -i -H 'Content-Type: application/json' -d '{"id":"anterior","carga":"CX9","instante":"2026-12-20T13:30:00Z","ponto":"fila","decimos":92}' http://127.0.0.1:5080/leituras
curl -i http://127.0.0.1:5080/mapa/CX9
curl -i -X POST http://127.0.0.1:5080/processar/CX9
curl -i http://127.0.0.1:5080/alertas/CX9
curl -i http://127.0.0.1:5080/horas/CX9
```

Espere 201, 200 e 201 nos três envios. O mapa informa saiu. O processamento devolve 1, o alerta informa alarme e o resumo mostra uma amostra com soma 92. Execute de novo. As escritas idênticas retornam 200 e o lote vazio retorna zero. Saia do servidor com Ctrl+C e rode `./m down`. O volume permanece. Para repetir a primeira rodada sem apagar seus dados, altere o nome de projeto do Compose em ambos os terminais.

## O parecer do plantão

A central pode afirmar que o último sinal de autoridade coloca o caminhão fora do cais. Pode mostrar a medição acima do limite com sua origem. Antes de dizer que não houve incidentes, ainda precisa demonstrar que recebeu a cobertura esperada e que os aparelhos funcionavam. O programa provou a concordância entre o que guardou e o que processou. Nenhum relatório consegue recuperar uma notícia que o sensor nunca chegou a medir.

---

[O custo de esquecer uma leitura](39%20-%20O%20custo%20de%20esquecer%20uma%20leitura.md) · [Sumário](Sum%C3%A1rio.md) · [Conferência e retomada](Montagem%20A%20-%20Confer%C3%AAncia%20e%20retomada.md)
