# 8. Uma estrada de linhas

Se o banco deixasse de existir e tivéssemos apenas um arquivo, como guardar que a carga A passou primeiro pelo pátio e depois pela estrada?

Acrescentar linhas no fim preserva versões anteriores e evita procurar onde está a linha velha para sobrescrevê-la. Em troca, descobrir o valor corrente pode exigir ler todo o histórico. Vamos investigar uma decisão física por vez. Neste laboratório só há um escritor e as versões de cada chave chegam em ordem.

O primeiro lote contém A no pátio e B na fila. A gravação seguinte acrescenta A na estrada. A busca percorre os registros de A e escolhe o último. Isso seria incorreto para o diário de observações atrasadas. Aqui a ordem do arquivo é a ordem das decisões já resolvidas. O laboratório usa apenas valores que não contêm o separador.

### Arquivo `aulas/08Caderno.cs`

```csharp
public sealed class Caderno() : Etapa(8, "3,estrada", "2,patio")
{
    public override async Task<string> Medir(Mesa mesa, bool risco)
    {
        var arquivo = Path.GetTempFileName();
        try
        {
            await File.AppendAllLinesAsync(arquivo,["A|patio","B|fila"]);
            if (!risco) await File.AppendAllLinesAsync(arquivo,["A|estrada"]);
            var linhas=await File.ReadAllLinesAsync(arquivo);
            return $"{linhas.Length},{linhas.Last(x => x.StartsWith("A|",StringComparison.Ordinal))[2..]}";
        }
        finally { File.Delete(arquivo); }
    }
}
```

## Na bancada

O arquivo com três linhas termina em estrada. Omitir a última escrita conserva um arquivo legível, com duas linhas e estado anterior. O ensaio detecta a perda porque sabe previamente qual decisão deveria existir. Um leitor isolado não descobriria a notícia ausente apenas abrindo o arquivo.

```bash
docker compose run --rm -T dev bash montar aula 08
docker compose run --rm -T dev bash montar erro 08
docker compose run --rm -T dev bash montar aula 08
```

```text
08 OK | 3,estrada | alvo 3,estrada
08 DIVERGIU | 2,patio | alvo 3,estrada
08 OK | 3,estrada | alvo 3,estrada
```

Com o atalho, rode `./m aula 08`, depois `./m erro 08` (saída 42) e novamente `./m aula 08`.

## Agora é com você

Se o arquivo atingir 80 GB, qual linha do programa falha como estratégia mesmo que ainda haja espaço no disco?

## Uma forma de conferir

`ReadAllLinesAsync` tenta trazer todo o conjunto para memória. Um leitor progressivo limita a memória e continua pagando o percurso. Se a pergunta é frequente, podemos manter a localização da última versão de cada chave. Esse próximo custo será proporcional ao número de chaves.

[Arquivos e compactação no LevelDB](https://github.com/google/leveldb/blob/main/doc/impl.md)

---

[O caminho que o banco escolheu](07%20-%20O%20caminho%20que%20o%20banco%20escolheu.md) · [Sumário](Sum%C3%A1rio.md) · [O endereço do último registro](09%20-%20O%20endere%C3%A7o%20do%20%C3%BAltimo%20registro.md)
