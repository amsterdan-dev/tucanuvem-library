# 21. A confirmação que nunca voltou

O destino já anotou a saída quando a conexão cai. Na tela de quem enviou, a obrigação continua pendente. Apagar a pendência agora parece uma limpeza tentadora.

Há dois compromissos em momentos diferentes. Primeiro o destino torna seu efeito durável. Depois a origem marca a entrega. Se invertermos a ordem para evitar repetições, uma interrupção pode produzir uma mensagem encerrada que ninguém recebeu. Escolhemos tolerar a repetição porque o capítulo anterior tornou o efeito seguro.

![Leia de cima para baixo. A perda acontece depois da gravação do destinatário.](imagens/aula21.png)

Leia de cima para baixo. A perda acontece depois da gravação do destinatário.

`Enviar` busca apenas pendências. A opção de interrupção abandona o fluxo logo depois do recebimento, antes do último comando. As tabelas estão no mesmo PostgreSQL por economia de laboratório, mas as escritas usam confirmações separadas. Estamos isolando a fronteira de falha, sem simular todos os problemas de uma rede.

Antes de entregar, confira o envelope. Procuramos `TR19:3` na caixa. Se o corpo dissesse `TR18:3`, o receptor poderia aceitar uma saída perfeitamente válida e o remetente encerraria a obrigação errada. O identificador da ficha precisa coincidir com o do corpo. O filtro de três tentativas prepara a regra de tratamento de falhas que vamos construir no capítulo 23.

### Arquivo `aulas/21Entrega.cs`

```csharp
public sealed class Entrega() : Etapa(21, "1,True", "1,False")
{
    public static async Task Enviar(Banco db,string id,bool interromper)
    {
        var json = await db.Ler("select corpo::text from caixa where id=$1 and not entregue and tentativas<3",id);
        if (json == "-") return;
        var s = Ponte.Ler(json) ?? throw new InvalidDataException();
        if (s.Id != id) throw new InvalidDataException("id da ficha diferente do corpo");
        await Destino.Receber(db,s);
        if (interromper) return;
        await db.Mudar("update caixa set entregue=true where id=$1",id);
    }

    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        await Ponte.Sair(db,19,"TR19");
        await Enviar(db,"TR19:3",true);
        Mesa.Exigir(await db.Ler("""
            select count(*) from caixa join destino using(id)
            where id='TR19:3' and not entregue
            """)=="1","faltou perder a confirmação depois do recebimento");
        if (!risco) await Enviar(db,"TR19:3",false);
        var n = await db.Ler("select count(*) from destino where id='TR19:3'");
        var ok = await db.Ler("select entregue from caixa where id='TR19:3'");
        return $"{n},{ok}";
    }
}
```

## Antes de conferir

Por que interromper e consultar antes de repetir? Uma única linha no fim também seria compatível com perder a primeira mensagem antes da entrega. A junção logo após a interrupção exige que o destinatário já tenha a linha e que a origem ainda deva a confirmação. Agora sabemos em qual intervalo a falha aconteceu.

A linha de destino existe nos dois casos. No cenário saudável, o novo envio encontra uma duplicata e ainda assim marca a confirmação. Sem ele, a obrigação segue aberta. A palavra True se refere à origem. O número 1 vem do destinatário.

```bash
docker compose run --rm -T dev bash montar aula 21
docker compose run --rm -T dev bash montar erro 21
docker compose run --rm -T dev bash montar aula 21
```

```text
21 OK | 1,True | alvo 1,True
21 DIVERGIU | 1,False | alvo 1,True
21 OK | 1,True | alvo 1,True
```

Com o atalho, rode `./m aula 21`, depois `./m erro 21` (saída 42) e novamente `./m aula 21`.

## Agora é com você

Quantas linhas pode haver no destino depois de dez interrupções no mesmo ponto? Em que momento a origem termina?

## Uma forma de conferir

Com uma identidade estável haverá uma linha, mesmo após dez tentativas. A origem termina na primeira execução que alcançar a marcação. A existência do efeito não garante que o remetente saiba disso. Acompanhe separadamente a idade das pendências e o número de efeitos.

[Como evitar o efeito duplicado de uma mensagem](https://learn.microsoft.com/pt-br/dotnet/architecture/microservices/multi-container-microservice-net-applications/subscribe-events)

---

[Receber outra vez sem dobrar o efeito](20%20-%20Receber%20outra%20vez%20sem%20dobrar%20o%20efeito.md) · [Sumário](Sum%C3%A1rio.md) · [Duas mãos na mesma fila](22%20-%20Duas%20m%C3%A3os%20na%20mesma%20fila.md)
