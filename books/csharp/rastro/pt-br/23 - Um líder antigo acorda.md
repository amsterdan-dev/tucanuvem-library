# 23. Um líder antigo acorda

A recebeu uma autorização, parou por alguns segundos e retomou o trabalho. Enquanto estava parado, outro processo recebeu o comando. A primeira coisa que A faz é enviar uma gravação que já estava pronta.

Eleger alguém não recolhe as mensagens antigas em trânsito. Uma barreira de versão, também chamada de fencing, leva um número de autoridade até o recurso que executa a mudança. A proteção precisa existir no ponto da escrita. Confiar apenas em quem envia deixa uma janela durante a pausa.

A tabela conserva a época 8 e o novo responsável. Um pedido atrasado carrega 7. A comparação faz parte do próprio `update`. O cenário de erro libera o filtro de propósito. O resultado é o nome do responsável que sobrou no banco. Esse ensaio modela uma troca de dono. Operações sucessivas do mesmo dono exigiriam outra política para a igualdade.

### Arquivo `aulas/23Barreira.cs`

```csharp
public sealed class Barreira() : Etapa(23, "novo", "velho")
{
    public override string Sql => """
        create table if not exists mandato(chave text primary key,epoca bigint not null,lider text not null)
        """;

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db=mesa.Db;
        await db.Mudar("insert into mandato values('rota',8,'novo')");
        await db.Mudar("""
            update mandato set lider='velho',epoca=7 where chave='rota' and ($1 or epoca<7)
            """,risco);
        return await db.Ler("select lider from mandato where chave='rota'");
    }
}
```

## O que observar

A versão antiga não pode substituir a atual. Se o sistema distribuir números por um relógio local sujeito a ajustes, o maior número pode não representar a eleição mais recente. A origem das épocas precisa garantir sua ordem e o servidor deve poder confiar na procedência da autorização.

```bash
docker compose run --rm -T dev bash montar aula 23
docker compose run --rm -T dev bash montar erro 23
docker compose run --rm -T dev bash montar aula 23
```

```text
23 OK | novo | alvo novo
23 DIVERGIU | velho | alvo novo
23 OK | novo | alvo novo
```

Com o atalho, rode `./m aula 23`, depois `./m erro 23` (saída 42) e novamente `./m aula 23`.

## Agora é com você

Um trabalhador confere a sua época, espera um minuto e depois grava sem condição. O que a espera muda?

## Uma forma de conferir

A eleição pode avançar depois da consulta e antes da gravação. Inclua a verificação no mesmo compromisso do recurso. Se o recurso for externo e não entender versões, avalie uma fila coordenada, uma operação idempotente e uma rotina de reconciliação para o efeito que escapar.

[O papel do coordenador](https://learn.microsoft.com/pt-br/azure/architecture/patterns/leader-election) · [Bloqueios de linha e isolamento](https://www.postgresql.org/docs/18/explicit-locking.html)

---

[Dois candidatos ao mesmo plantão](22%20-%20Dois%20candidatos%20ao%20mesmo%20plant%C3%A3o.md) · [Sumário](Sum%C3%A1rio.md) · [O número dois chegou primeiro](24%20-%20O%20n%C3%BAmero%20dois%20chegou%20primeiro.md)
