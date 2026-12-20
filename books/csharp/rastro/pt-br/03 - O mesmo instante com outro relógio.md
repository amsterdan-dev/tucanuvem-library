# 3. O mesmo instante com outro relógio

O motorista envia uma ficha às 14h10 UTC e repete o envio marcando 11h10 no horário três horas atrás do UTC. O fiscal vê dois horários escritos. Quantas medições há ali?

Os dois relógios descrevem o mesmo instante. A forma escrita difere do significado. A comparação considera o instante convertido para UTC e os demais campos do contrato. Se a origem precisa preservar a representação recebida, guarde a indicação de fuso separadamente. O banco com `timestamptz` não devolve o deslocamento original como prova.

Chamamos a rota três vezes. A criação recebe 201. A repetição tem o mesmo id e um deslocamento diferente, mas os mesmos fatos, então recebe 200. A terceira tentativa muda a temperatura de uma mensagem já conhecida. É um conflito de identidade e recebe 409. Contamos também as linhas da carga.

### Arquivo `aulas/03Repeticao.cs`

```csharp
public sealed class Repeticao() : Etapa(3, "201,200,409,1", "201,200,201,2")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var l=Relogio.Marco("m3","R3",850,"balanca");
        var a=await mesa.Post("/leituras",l);
        var b=await mesa.Post("/leituras",l with { Instante=l.Instante.ToOffset(TimeSpan.FromHours(-3)) });
        var c=await mesa.Post("/leituras",l with { Id=risco?"outro3":l.Id,Decimos=80 });
        return $"{a},{b},{c},{await mesa.Db.Ler("select count(*) from diario where carga='R3'")}";
    }
}
```

## O que observar

Na experiência alternativa a mudança de temperatura ganha outro identificador e a API a aceita como uma observação nova. Uma nova chave pode contornar uma deduplicação perfeitamente implementada. Combine o alcance da identidade entre produtores e teste reinícios dos aparelhos. O PostgreSQL guarda precisão de microssegundos. Se a origem distinguir frações menores, defina a conversão ou preserve a precisão fora dessa coluna.

```bash
docker compose run --rm -T dev bash montar aula 03
docker compose run --rm -T dev bash montar erro 03
docker compose run --rm -T dev bash montar aula 03
```

```text
03 OK | 201,200,409,1 | alvo 201,200,409,1
03 DIVERGIU | 201,200,201,2 | alvo 201,200,409,1
03 OK | 201,200,409,1 | alvo 201,200,409,1
```

Com o atalho, rode `./m aula 03`, depois `./m erro 03` (saída 42) e novamente `./m aula 03`.

## Agora é com você

Duas leituras distintas com mesma carga, posição, instante e temperatura precisam virar uma linha só?

## Uma forma de conferir

Depende de como são produzidas. Dois sensores independentes podem corroborar a medição. Uma tentativa repetida pelo mesmo sensor deve conservar o identificador inicial. Uma chave estável que inclua dispositivo, sessão e número da amostra pode distinguir essas origens.

[Conflitos de inserção no PostgreSQL](https://www.postgresql.org/docs/18/sql-insert.html) · [Instantes, datas e fusos no PostgreSQL](https://www.postgresql.org/docs/18/datatype-datetime.html)

---

[Uma linha para cada notícia](02%20-%20Uma%20linha%20para%20cada%20not%C3%ADcia.md) · [Sumário](Sum%C3%A1rio.md) · [A posição que resiste ao atraso](04%20-%20A%20posi%C3%A7%C3%A3o%20que%20resiste%20ao%20atraso.md)
