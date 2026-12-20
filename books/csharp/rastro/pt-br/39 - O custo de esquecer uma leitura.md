# 39. O custo de esquecer uma leitura

A equipe de armazenamento quer apagar registros antigos para ganhar espaço. Uma dessas leituras ainda não foi processada. Se ela sair agora, o analista conseguirá saber o que deixou de verificar?

A retenção define quanto do passado permanece disponível e com qual finalidade. Um diário longo facilita investigar, mas também aumenta o custo e a quantidade de informação sensível guardada. A bancada usa minutos artificiais. O prazo real dependeria do uso, dos compromissos e dos requisitos aplicáveis ao operador.

Duas leituras já foram processadas. Uma terceira chegou e ficou na fila. O teste elimina da carga T39 os registros anteriores ao corte, preservando os que ainda têm pendência. Depois da remoção, tentamos reutilizar tr39 com 95 décimos em lugar dos 45 originais. O teste exige a rejeição e confere também o valor preservado na análise. A consulta final observa o diário e seu vínculo com a fila. O filtro está confinado a uma carga fictícia em um esquema descartável.

### Arquivo `aulas/39Retencao.cs`

```csharp
public sealed class Retencao() : Etapa(39, "1,1,410", "0,0,410")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await Diario.Gravar(db,Relogio.Marco("tr39","T39",3,"fila"));
        await Diario.Gravar(db,Relogio.Marco("tr40","T39",4,"via"));
        await Consumidor.Avancar(db,"T39");
        await Diario.Gravar(db,Relogio.Marco("tr41","T39",5,"via"));
        var limite=Relogio.Marco("x","T39",6,"x").Instante.UtcDateTime;
        await db.Mudar("""
            delete from diario d where carga='T39' and instante<$1
            and ($2 or not exists(select from pendente p where p.id=d.id))
            """,limite,risco);
        var codigo=await mesa.Post("/leituras",Relogio.Marco("tr39","T39",3,"fila",95));
        Mesa.Exigir(codigo==410,"id encerrado voltou ao diário");
        Mesa.Exigir(await db.Ler("select decimos from processado where id='tr39'")=="45",
            "a projeção antiga foi reescrita");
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

Se o fluxo seguisse sem essa proteção, o consumidor retiraria a nova tarefa e o conflito da projeção manteria os 45 décimos antigos. Um painel poderia afirmar que a temperatura foi normal e não havia trabalho pendente. Restaure o arquivo, rode `./m aula 39` e confirme o 410. Em um produto que aceite retificações, registre um novo fato ligado ao anterior. Reserve identificadores opacos, estabeleça por quanto tempo impedirá seu reuso e inclua o registro nessa decisão de retenção.

## O que observar

A versão sem proteção apaga os três registros. A exclusão em cascata remove também a pendência. A fila parece saudável justamente quando perdemos trabalho. O ensaio certo preserva um registro e uma obrigação. O 410 nos dois cenários demonstra uma propriedade independente da limpeza de pendências. A reserva da identidade permanece ativa depois da retirada da leitura. Mesmo esse resultado deixa as duas medições antigas na projeção, o que exige uma regra própria para derivados.

```bash
docker compose run --rm -T dev bash montar aula 39
docker compose run --rm -T dev bash montar erro 39
docker compose run --rm -T dev bash montar aula 39
```

```text
39 OK | 1,1,410 | alvo 1,1,410
39 DIVERGIU | 0,0,410 | alvo 1,1,410
39 OK | 1,1,410 | alvo 1,1,410
```

Com o atalho, rode `./m aula 39`, depois `./m erro 39` (saída 42) e novamente `./m aula 39`.

## Agora é com você

O que aconteceria se aplicássemos a reconstrução da aula 36 depois dessa limpeza?

## Uma forma de conferir

A projeção antiga perderia medições que já saíram do diário. Limite o reparo ao intervalo de cobertura conhecida ou recupere o arquivo histórico autorizado. Inventarie também alertas, cache, réplicas, destinos e cópias de segurança. Limpar a origem não demonstra exclusão de todas as cópias.

[Partições por faixa e eliminação de partições](https://www.postgresql.org/docs/18/ddl-partitioning.html) · [Quando vale a pena guardar fatos para reconstruir o estado](https://learn.microsoft.com/pt-br/azure/architecture/patterns/event-sourcing) · [O significado do status 410](https://www.rfc-editor.org/rfc/rfc9110.html#name-410-gone)

---

[Duas fontes para um mapa](38%20-%20Duas%20fontes%20para%20um%20mapa.md) · [Sumário](Sum%C3%A1rio.md) · [O último telefonema de Nara](40%20-%20O%20%C3%BAltimo%20telefonema%20de%20Nara.md)
