# 9. O endereço do último registro

Nara anotou o número da página de cada viagem. O funcionário substituiu o caderno por um arquivo. O que ele guarda para voltar direto à última notícia de A?

Uma posição em bytes permite abrir o arquivo perto do registro certo. O dicionário troca espaço em memória por uma leitura direta. Usamos um fluxo em memória para tornar os deslocamentos visíveis. Em disco haveria também custo de acesso, cache do sistema e páginas.

A primeira linha contém cinco caracteres e LF, todos de um byte, e ocupa as posições de 0 até 5. A segunda ocupa quatro bytes. Antes de escrever `A:9`, o fluxo aponta para 10. O índice deve substituir o endereço anterior de A. O fluxo usa UTF-8 e a leitura começa na posição registrada antes da escrita.

### Arquivo `aulas/09Atalho.cs`

```csharp
public sealed class Atalho() : Etapa(9, "10:A:9", "0:A:123")
{
    public override Task<string> Medir(Mesa mesa, bool risco)
    {
        var posicoes=new Dictionary<string,long>();
        using var arq=new MemoryStream();
        foreach (var par in new[]{"A:123","B:7","A:9"})
        {
            if (!risco || !posicoes.ContainsKey(par[..1])) posicoes[par[..1]]=arq.Position;
            arq.Write(System.Text.Encoding.UTF8.GetBytes(par+"\n"));
        }
        arq.Position=posicoes["A"];
        using var leitor=new StreamReader(arq);
        var valor=leitor.ReadLine();
        return Task.FromResult($"{posicoes["A"]}:{valor}");
    }
}
```

## Antes de conferir

Quando o índice guarda apenas a primeira versão, a consulta vai ao endereço zero e encontra um valor perfeitamente válido, porém desatualizado. Esse defeito é perigoso porque uma verificação superficial de arquivo legível passaria. Compare a leitura por índice a uma leitura completa numa amostra de chaves.

```bash
docker compose run --rm -T dev bash montar aula 09
docker compose run --rm -T dev bash montar erro 09
docker compose run --rm -T dev bash montar aula 09
```

```text
09 OK | 10:A:9 | alvo 10:A:9
09 DIVERGIU | 0:A:123 | alvo 10:A:9
09 OK | 10:A:9 | alvo 10:A:9
```

Com o atalho, rode `./m aula 09`, depois `./m erro 09` (saída 42) e novamente `./m aula 09`.

## Agora é com você

Troque o B da segunda linha por Á. O que muda no endereço? Como restaurar a versão após a experiência?

## Uma forma de conferir

Á em UTF-8 ocupa dois bytes em sua forma precomposta. O endereço cresce para 11. O número de letras continua o mesmo. Na variação manual, rode `./m aula 09` e procure a posição 11 antes do código de saída 1. A asserção original detecta a mudança. Volte a usar B e confirme a posição 10. Em um índice durável, aprenda o endereço com o fluxo, sem calculá-lo pelo tamanho da string.

[Arquivos e compactação no LevelDB](https://github.com/google/leveldb/blob/main/doc/impl.md)

---

[Uma estrada de linhas](08%20-%20Uma%20estrada%20de%20linhas.md) · [Sumário](Sum%C3%A1rio.md) · [Uma árvore de duas alturas](10%20-%20Uma%20%C3%A1rvore%20de%20duas%20alturas.md)
