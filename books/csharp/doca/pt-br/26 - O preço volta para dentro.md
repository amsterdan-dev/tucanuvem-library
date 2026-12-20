# 26. O preço volta para dentro

A equipe do caixa quer saber se pode retirar o processo filho. A tela já parece mais rápida com a fórmula local. Isso basta para assinar a troca?

A ordem da comparação importa. Primeiro exija equivalência para as entradas em que uma diferença teria consequência. Depois examine custo. Por fim, inclua o motivo original para a separação. Uma chamada interna pode ser rápida e ainda impor uma implantação conjunta que o financeiro não aceita.

Medimos cada caminho com um cronômetro. O braço externo inclui abrir o processo, iniciar o runtime, converter argumentos e aguardar a saída. O local compartilha o programa e devolve um inteiro. Testamos a política candidata em paralelo lógico com a antiga, sem emitir duas faturas. A rota de simulação permanece como laboratório. A emissão continua usando a regra local.

### Arquivo `aulas/26Retorno.cs`

```csharp
public sealed class Retorno() : Etapa(26, "3 iguais", "2 iguais")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var acertos=0;
        var regra = new BlocoIniciado();
        foreach (var m in new[]{30,31,60})
        {
            var tempo = Stopwatch.StartNew();
            var externo = await Servico.Consultar(m)
                ?? throw new InvalidOperationException($"preço indisponível em {m} min");
            var remoto = tempo.Elapsed.TotalMilliseconds;
            tempo.Restart();
            var local = risco ? new Piso().Centavos(m) : regra.Centavos(m);
            var interno = tempo.Elapsed.TotalMilliseconds;
            Console.WriteLine($"min={m} processo={externo} local={local} processo_ms={remoto:F3} local_ms={interno:F4}");
            var correto = m == 30 ? 0 : 1250;
            Mesa.Exigir(externo == correto && local == (risco && m == 31 ? 0 : correto),
                $"preço inesperado em {m} min");
            if (local == externo) acertos++;
        }
        return $"{acertos} iguais";
    }
}
```

## Faça a prova

Leia primeiro os preços em centavos. A coluna `processo` representa o cálculo no processo filho. A coluna `local` vem da política candidata.

| Minutos | Processo | Local no controle | Local com a divisão incorreta |
| --- | --- | --- | --- |
| 30 | 0 | 0 | 0 |
| 31 | 1250 | 1250 | 0 |
| 60 | 1250 | 1250 | 1250 |

Aos 31 minutos sobra um minuto pago. A divisão inteira usada por `Piso` joga esse resto fora. Aos 60, o bloco está completo e as duas formas concordam. É por isso que o nome do minuto divergente vale mais que a contagem de acertos.

E se o processo filho cair justamente aos 31? Para descobrir, numa cópia, altere a chamada para `Servico.Consultar(m, m == 31)` e rode `./m erro 26`. Procure `preço indisponível em 31 min`. O comando deve falhar antes de anunciar dois preços iguais. O código 42 só faz sentido quando recebemos todos os valores e a única diferença está onde a previmos. Restaure a chamada e confira a sequência abaixo.

Anote os tempos de três execuções. Abertura do processo, compilação e agendamento estão misturados. Para estimar o custo de um serviço remoto precisaríamos também de um processo persistente, uma rede e uma carga controlada.

```bash
docker compose run --rm -T dev bash montar aula 26
docker compose run --rm -T dev bash montar erro 26
docker compose run --rm -T dev bash montar aula 26
```

```text
26 OK | 3 iguais | alvo 3 iguais
26 DIVERGIU | 2 iguais | alvo 3 iguais
26 OK | 3 iguais | alvo 3 iguais
```

Com o atalho, rode `./m aula 26`, depois `./m erro 26` (saída 42) e novamente `./m aula 26`.

## Agora é com você

Registre uma decisão com contexto, alternativas, consequência e gatilho para revisão. Em que condição você reabriria a escolha?

## Uma forma de conferir

Escolheria a função interna enquanto os responsáveis aceitarem a entrega conjunta, com uma política versionada e provas nos limites. O custo de falha externa desaparece desse caminho. Reavaliaria se outro consumidor exigisse atualização independente com uma equipe capaz de operar o serviço. Preservaria este experimento como evidência restrita ao cenário medido.

[O que preservar num registro de decisão](https://learn.microsoft.com/pt-br/azure/well-architected/architect-role/architecture-decision-record) · [Como a Microsoft separa núcleo e infraestrutura](https://learn.microsoft.com/pt-br/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures)

---

[Um intervalo antes de bater outra vez](25%20-%20Um%20intervalo%20antes%20de%20bater%20outra%20vez.md) · [Sumário](Sum%C3%A1rio.md) · [Cancelar sem apagar a história](27%20-%20Cancelar%20sem%20apagar%20a%20hist%C3%B3ria.md)
