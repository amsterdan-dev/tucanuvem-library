# 12. O valor apagado que volta

Um operador retirou a etiqueta errada de uma carga. A etiqueta antiga continua num segmento que ninguém modifica. Como informar a consulta de que não deve procurar mais fundo?

Ausência de uma chave na camada recente significa que o próximo arquivo ainda pode ajudar. Uma exclusão registrada significa que a busca deve parar. Esse marcador de exclusão costuma ser chamado de tombstone. Ele ocupa espaço enquanto ainda puder esconder uma versão antiga.

Uma entrada com valor nulo representa a remoção. `TryGetValue` diferencia a existência do par da ausência de registro. A união começa pelos dados mais novos. Ao encontrar o marcador de caixa, a compactação impede que o 8 antigo tome seu lugar, mesmo sendo um valor não nulo.

### Arquivo `aulas/12Tumba.cs`

```csharp
public sealed class Tumba() : Etapa(12, "ausente", "8")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var m=new Camadas();
        m.Por("caixa",8);
        m.Descarregar();
        if (!risco) m.Por("caixa",null);
        m.Descarregar();
        m.Juntar();
        return Task.FromResult(m.Buscar("caixa")?.ToString() ?? "ausente");
    }
}
```

## Na bancada

Enviamos um segmento vazio na contraprova. Não há evidência de que a exclusão aconteceu. O 8 reaparece. A demonstração reserva nulo para remoções. Se a aplicação aceitar nulos como dados, precisamos de um tipo que represente separadamente valor e ação de remover.

```bash
docker compose run --rm -T dev bash montar aula 12
docker compose run --rm -T dev bash montar erro 12
docker compose run --rm -T dev bash montar aula 12
```

```text
12 OK | ausente | alvo ausente
12 DIVERGIU | 8 | alvo ausente
12 OK | ausente | alvo ausente
```

Com o atalho, rode `./m aula 12`, depois `./m erro 12` (saída 42) e novamente `./m aula 12`.

## Agora é com você

Quando poderíamos descartar o marcador sem risco de trazer o valor antigo de volta?

## Uma forma de conferir

É preciso provar que todas as versões mais antigas que ele esconde foram removidas ou tornadas inacessíveis. Considere também leitores de versões anteriores e cópias que possam voltar à circulação. Uma compactação parcial não estabelece essa garantia sozinha.

[Arquivos e compactação no LevelDB](https://github.com/google/leveldb/blob/main/doc/impl.md)

---

[A escrita muda de direção](11%20-%20A%20escrita%20muda%20de%20dire%C3%A7%C3%A3o.md) · [Sumário](Sum%C3%A1rio.md) · [O arquivo termina no meio de um número](13%20-%20O%20arquivo%20termina%20no%20meio%20de%20um%20n%C3%BAmero.md)
