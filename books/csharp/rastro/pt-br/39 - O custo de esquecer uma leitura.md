# 39. O custo de esquecer uma leitura

A equipe de armazenamento quer apagar registros antigos para ganhar espaço. Uma dessas leituras ainda não foi processada. Se ela sair agora, o analista conseguirá saber o que deixou de verificar?

A retenção define quanto do passado permanece disponível e com qual finalidade. Um diário longo facilita investigar, mas também aumenta o custo e a quantidade de informação sensível guardada. A bancada usa minutos artificiais. O prazo real dependeria do uso, dos compromissos e dos requisitos aplicáveis ao operador.

Na última limpeza do turno, uma leitura atrasada ainda aguarda processamento. Ordene as notícias pelo instante medido, mesmo que a central tenha recebido a primeira por último.

| Minuto | Notícia da carga T39 | O que preservar na limpeza |
| --- | --- | --- |
| 1 | `tr41`, fila, 92 décimos | A tarefa que o analista ainda precisa processar |
| 2 | O portão confirmou a saída | O registro do portão mora em outra tabela |
| 3 | `tr39`, fila, já processada | A identidade reservada e o resultado processado |
| 4 | `tr40`, via, já processada | A leitura que determina a posição mais recente |

O corte é o minuto 6. Se preservássemos só as pendências, o sensor voltaria a mostrar a fila do minuto 1. No mapa combinado, a notícia do minuto 2 voltaria a vencer. O caminhão teria mudado de lugar só porque limpamos a tabela.

Por isso a exclusão protege dois conjuntos. Conservamos os ids que estão na fila e o id escolhido pela visão `atual`, que já conhece o desempate. Aqui sobrevivem duas linhas distintas. Quando a leitura atual ainda aguarda processamento, uma única linha pode atender às duas condições. O programa mede o mapa antes e depois do corte e tenta reutilizar a identidade de `tr39`.

### Arquivo `aulas/39Retencao.cs`

```csharp
public sealed class Retencao() : Etapa(39, "2,1,410", "0,0,410")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await Diario.Gravar(db,Relogio.Marco("tr39","T39",3,"fila"));
        await Diario.Gravar(db,Relogio.Marco("tr40","T39",4,"via"));
        await Consumidor.Avancar(db,"T39");
        var saida=Relogio.Marco("x","T39",2,"x").Instante;
        Mesa.Exigir(await Cais.Importar(db,new Portao("T39:3","T39","saida.v1",saida))==201,
            "faltou a saída do portão");
        Mesa.Exigir(await Diario.Gravar(db,Relogio.Marco("tr41","T39",1,"fila",92))==201,
            "faltou a leitura atrasada");
        Mesa.Exigir(await Conferencia.Mapa(db,"T39")=="via","mapa antes da limpeza");
        var limite=Relogio.Marco("x","T39",6,"x").Instante.UtcDateTime;
        await db.Mudar("""
            delete from diario d where carga='T39' and instante<$1
            and ($2 or (
                not exists(select from pendente p where p.id=d.id)
                and not exists(select from atual a where a.carga=d.carga and a.id=d.id)
            ))
            """,limite,risco);
        var mapa=await mesa.Http.GetStringAsync("/mapa/T39");
        Console.WriteLine($"mapa após a limpeza: {mapa}");
        Mesa.Exigir(mapa==(risco?"saiu":"via"),"a limpeza mudou a posição");
        var codigo=await mesa.Post("/leituras",Relogio.Marco("tr39","T39",3,"fila",95));
        Mesa.Exigir(codigo==410,"id encerrado voltou ao diário");
        Mesa.Exigir(await db.Ler("select decimos from processado where id='tr39'")=="45",
            "a projeção antiga foi reescrita");
        try
        {
            await Reconstrucao.Reconstruir(db,"T39");
            throw new InvalidOperationException("reparo aceitou fonte incompleta");
        }
        catch (InvalidOperationException e) when (e.Message=="fonte incompleta") { }
        Mesa.Exigir(await db.Ler("select count(*) from processado where carga='T39'")=="2",
            "o reparo apagou a cópia restante");
        var contagens=await db.Ler("""
            select count(*) || ',' || count(p.id) from diario d left join pendente p using(id)
            where d.carga='T39'
            """);
        return $"{contagens},{codigo}";
    }
}
```

## A falha que atravessa três componentes

Em uma pasta de experiência, faça uma cópia de segurança de `aulas/02Diario.cs` fora das fontes. Retire as duas linhas que instalam `create or replace trigger lembrar` e sua continuação. Rode `./m aula 39`. O banco aceita a nova temperatura para tr39 e a verificação interrompe o ensaio com `id encerrado voltou ao diário`. Esse defeito proposital não é a variação controlada de `./m erro 39`.

Sem o gatilho, a leitura de 95 décimos ocuparia o lugar de `tr39` no diário. O consumidor da aula 27 ainda barraria a colisão na projeção e conservaria a tarefa. É tarde demais para prometer ao emissor que o dado foi aceito corretamente. Restaure o arquivo, rode `./m aula 39` e confirme o 410. Em um produto que aceite retificações, registre um novo fato ligado ao anterior. Inclua também o registro de identidades na política de retenção.

## O que observar

Com a proteção, o primeiro número é 2 e o segundo é 1. O mapa continua em `via`. Na variação, a limpeza apaga as três observações e a exclusão em cascata elimina a tarefa. O mapa recua para `saiu`, pois o registro do portão permanece. O 410 nos dois cenários demonstra uma propriedade diferente. Apagar o conteúdo não libera a identidade para outro envio.

Mesmo o caminho correto guarda a última posição por mais tempo que o corte. Isso tem custo e precisa de uma finalidade e de um prazo próprios. Se o contrato exigir esquecer a carga por completo, encerre a consulta e devolva uma indicação de indisponibilidade. Escolher uma notícia anterior como se ainda fosse atual induziria o operador ao erro.

```bash
docker compose run --rm -T dev bash montar aula 39
docker compose run --rm -T dev bash montar erro 39
docker compose run --rm -T dev bash montar aula 39
```

```text
39 OK | 2,1,410 | alvo 2,1,410
39 DIVERGIU | 0,0,410 | alvo 2,1,410
39 OK | 2,1,410 | alvo 2,1,410
```

Com o atalho, rode `./m aula 39`, depois `./m erro 39` (saída 42) e novamente `./m aula 39`.

## Agora é com você

Se `tr41` tivesse sido medida no minuto 5, qual leitura sobreviveria pelas duas regras? De volta aos instantes originais, o que aconteceria se aplicássemos a reconstrução da aula 36 depois dessa limpeza?

## Uma forma de conferir

No minuto 5, `tr41` seria a mais recente e ainda estaria na fila. Bastaria conservar essa linha no diário para atender às duas condições. Com os horários originais, precisamos de `tr40` para o mapa e de `tr41` para a análise.

O teste pede esse reparo e exige `fonte incompleta`. O diário já perdeu `tr39`, mas a análise ainda conserva seus 45 décimos. A rotina verifica essa ausência antes de verificar pendências e preserva as duas linhas processadas. Para recuperar a série inteira, obtenha o arquivo histórico autorizado ou restrinja a conferência a um intervalo de cobertura conhecida. Inventarie também alertas, caches, réplicas, destinos e cópias de segurança.

[Partições por faixa e eliminação de partições](https://www.postgresql.org/docs/18/ddl-partitioning.html) · [Quando vale a pena guardar fatos para reconstruir o estado](https://learn.microsoft.com/pt-br/azure/architecture/patterns/event-sourcing) · [O significado do status 410](https://www.rfc-editor.org/rfc/rfc9110.html#name-410-gone)

---

[Duas fontes para um mapa](38%20-%20Duas%20fontes%20para%20um%20mapa.md) · [Sumário](Sum%C3%A1rio.md) · [O último telefonema de Nara](40%20-%20O%20%C3%BAltimo%20telefonema%20de%20Nara.md)
