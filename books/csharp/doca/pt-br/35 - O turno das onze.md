# 35. O turno das onze

Às 23h, a última carga chega. A portaria precisa fechar o turno, o caixa tem 3.601 segundos anotados e o centro de rastreamento está voltando de uma interrupção. O que você consegue declarar concluído?

Avalie três compromissos separadamente. O cais confirmou a movimentação, o financeiro registrou a cobrança e o outro lado recebeu o aviso. Um HTTP de sucesso no primeiro passo não certifica os três. Antes de ler o teste, escreva os códigos esperados e calcule o valor à mão.

![A fatura e o aviso partem da saída. Uma pendência no último ramo não apaga o primeiro.](imagens/aula35.png)

A fatura e o aviso partem da saída. Uma pendência no último ramo não apaga o primeiro.

A prova cria uma reserva com equipamento, emite um crachá efêmero, atravessa a entrada e a saída e retira o crachá do cliente. A fatura recebe a tradução do tempo. O primeiro envio perde a confirmação depois de gravar o efeito. Verificamos a pendência na origem e o registro no destino. Só então repetimos o envio e exigimos a confirmação. Procuramos um efeito único no destino. O dado do relógio é um exercício de cobrança independente da duração real de execução. A agenda modela uma hora de início e trinta minutos de guindaste, sem impor o limite de saída à meia-noite.

### Arquivo `aulas/35Turno.cs`

```csharp
public sealed class Turno() : Etapa(35, "201,204,204,201,2500,1", "201,204,204,201,2500,0")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var db = mesa.Db;
        var p = new Pedido(23,"ULT","Lua");
        var a = await mesa.Post("/combo",p);
        var chave = Guid.NewGuid().ToString("N");
        await db.Mudar("insert into cracha values($1,'portao')",chave);
        mesa.Http.DefaultRequestHeaders.Add("X-Turno",chave);
        var b = await mesa.Post("/operacao",new Movimento(p.Carga,1,"patio"));
        var c = await mesa.Post("/operacao",new Movimento(p.Carga,2,"saiu"));
        mesa.Http.DefaultRequestHeaders.Remove("X-Turno");
        var f = await mesa.Post("/faturas",Traducao.Adaptar(new Recibo("ULT",3601,"s")));
        var valor = await db.Ler("select valor from fatura where carga='ULT'");
        if (!risco)
        {
            await Entrega.Enviar(db,"ULT:3",true);
            Mesa.Exigir(await db.Ler("""
                select count(*) from destino join caixa using(id)
                where id='ULT:3' and not entregue
                """) == "1", "faltou simular perda de confirmação");
            await Quarentena.Tentar(db,"ULT:3");
            Mesa.Exigir(await db.Ler("select entregue from caixa where id='ULT:3'")=="True",
                "faltou confirmar reenvio");
        }
        var recebidas = await db.Ler("select count(*) from destino where carga='ULT'");
        return $"{a},{b},{c},{f},{valor},{recebidas}";
    }
}
```

## O que observar

A sequência é criação, duas mudanças sem corpo, emissão, centavos e quantidade recebida. Ao omitir o trabalhador, só a última coluna muda. Essa é a vantagem e o custo da independência temporal. O cais consegue encerrar seu trabalho enquanto a integração acumula uma dívida observável.

```bash
docker compose run --rm -T dev bash montar aula 35
docker compose run --rm -T dev bash montar erro 35
docker compose run --rm -T dev bash montar aula 35
```

```text
35 OK | 201,204,204,201,2500,1 | alvo 201,204,204,201,2500,1
35 DIVERGIU | 201,204,204,201,2500,0 | alvo 201,204,204,201,2500,1
35 OK | 201,204,204,201,2500,1 | alvo 201,204,204,201,2500,1
```

Com o atalho, rode `./m aula 35`, depois `./m erro 35` (saída 42) e novamente `./m aula 35`.

## Agora é com você

Transfira a solução para um centro cirúrgico que reserva sala e equipamento, cobra períodos e avisa a equipe seguinte. Qual garantia nunca delegaria à entrega posterior?

## Uma forma de conferir

A disponibilidade conjunta das condições obrigatórias para iniciar um procedimento precisa ser confirmada antes de autorizá-lo. Uma notificação administrativa tolerante a atraso pode vir depois. A decisão sobre urgência e segurança cabe aos profissionais responsáveis pelo domínio. Preserve evidência da autorização e estabeleça quem intervém quando um efeito demora.

[O que preservar num registro de decisão](https://learn.microsoft.com/pt-br/azure/well-architected/architect-role/architecture-decision-record) · [Como evitar o efeito duplicado de uma mensagem](https://learn.microsoft.com/pt-br/dotnet/architecture/microservices/multi-container-microservice-net-applications/subscribe-events)

## Abra o portão manualmente

Com os arquivos completos, inicie `./m api`. Em outro terminal da mesma pasta rode os comandos abaixo uma vez. Criamos uma carga fictícia nova, uma credencial aleatória de laboratório e duas passagens para obter um aviso. As chamadas usam somente o computador local. O banco do modo API sobrevive a reinícios. Em caso de conflito de hora, consulte `./m sql -c 'table terminal.agenda'` e escolha outra hora e outra carga. Os caminhos antigos continuam bloqueados.

```bash
curl -i -H 'Content-Type: application/json' -d '{"hora":14,"carga":"CX9","empresa":"Lua"}' http://127.0.0.1:5080/combo
turno=$(./m sql -Atq -c "insert into terminal.cracha values(gen_random_uuid()::text,'portao') returning chave")
curl -i -H "X-Turno: $turno" -H 'Content-Type: application/json' -d '{"carga":"CX9","versao":1,"destino":"patio"}' http://127.0.0.1:5080/operacao
curl -i -H "X-Turno: $turno" -H 'Content-Type: application/json' -d '{"carga":"CX9","versao":2,"destino":"saiu"}' http://127.0.0.1:5080/operacao
unset turno
curl -i http://127.0.0.1:5080/eventos/CX9:3
```

Use curl se já estiver disponível. Para realizar a mesma experiência só com o Docker, o ensaio deste capítulo percorre a operação e a aula 19 lê o aviso. A última resposta manual contém `saida.v1`, `CX9:3`, `CX9` e um instante com deslocamento. Guarde apenas o JSON dessa resposta se quiser cruzar o porto com o projeto Rastro. Em ambiente de estudo, Ctrl+C e `./m down` encerram o turno. Não reutilize a credencial do exercício.

## A decisão que fica

Manteria agenda e equipamento na mesma transação. Separaria a obrigação de avisar da tentativa de entrega. Usaria a política de preço dentro do processo e preservaria a interface de tradução do equipamento. Para rediscutir essas três escolhas, traga uma restrição concreta de outro operador, uma medida de atraso ou um custo de entrega independente. Essa é a defesa do desenho que você acabou de construir.

---

[O quadro desapareceu](34%20-%20O%20quadro%20desapareceu.md) · [Sumário](Sum%C3%A1rio.md) · [Conferência e retomada](Montagem%20A%20-%20Confer%C3%AAncia%20e%20retomada.md)
