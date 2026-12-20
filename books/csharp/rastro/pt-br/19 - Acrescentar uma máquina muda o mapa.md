# 19. Acrescentar uma máquina muda o mapa

A frota comprou um quarto servidor. A equipe esperava mover um quarto dos dados. Ao trocar um único número da fórmula, percebeu que quase todas as rotas mudariam.

Atribuição de chave a uma partição lógica e atribuição de partição a uma máquina são decisões distintas. Manter compartimentos estáveis permite mover só os necessários, ao custo de manter e distribuir um mapa de donos com sua versão.

Há doze compartimentos numerados de zero a onze. Antes, o resto da divisão por três escolhe o dono. No plano estável, transferimos apenas 3, 7 e 11 para o quarto servidor. Na alternativa recalculamos o resto por quatro para todos. Faça a tabela em papel para enxergar quem troca de destino.

### Arquivo `aulas/19Viagem.cs`

```csharp
public sealed class Viagem() : Etapa(19, "3", "9")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        int movimentos=0;
        for(var i=0;i<12;i++)
        {
            int antes=i%3;
            int depois=risco?i%4:i%4==3?3:antes;
            if(antes!=depois) movimentos++;
        }
        return Task.FromResult(movimentos.ToString());
    }
}
```

## O que observar

O plano estável altera três donos. Recalcular altera nove. Esses números são deste conjunto de chaves, sem promessa sobre o volume de bytes que cada mudança transporta. Três compartimentos grandes podem custar mais que nove pequenos. O programa calcula o plano, sem copiar dados por rede.

```bash
docker compose run --rm -T dev bash montar aula 19
docker compose run --rm -T dev bash montar erro 19
docker compose run --rm -T dev bash montar aula 19
```

```text
19 OK | 3 | alvo 3
19 DIVERGIU | 9 | alvo 3
19 OK | 3 | alvo 3
```

Com o atalho, rode `./m aula 19`, depois `./m erro 19` (saída 42) e novamente `./m aula 19`.

## Agora é com você

Como mudar o dono de 7 enquanto ele ainda recebe notícias?

## Uma forma de conferir

Registre uma versão de roteamento, copie uma fotografia, acompanhe as mudanças posteriores e confira a posição aplicada no novo dono. Faça a virada e recuse escritas com a permissão antiga. Mantenha uma estratégia de retorno enquanto puder reconciliar as alterações. O preço maior está na convivência dos dois mapas.

[Como avaliar uma chave de distribuição](https://learn.microsoft.com/pt-br/azure/architecture/patterns/sharding)

---

[A transportadora que ocupa um servidor inteiro](18%20-%20A%20transportadora%20que%20ocupa%20um%20servidor%20inteiro.md) · [Sumário](Sum%C3%A1rio.md) · [A cópia que ainda vê o pátio](20%20-%20A%20c%C3%B3pia%20que%20ainda%20v%C3%AA%20o%20p%C3%A1tio.md)
