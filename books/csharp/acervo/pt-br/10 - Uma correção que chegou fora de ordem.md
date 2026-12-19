# 10. Uma correção que chegou fora de ordem

Às cinco a praça ganha o nome corrigido, “Praça Nova”. Às seis chega o mensageiro com uma ficha que estava na mochila desde cedo. Ele é o último a chegar. Isso lhe dá o direito de apagar a correção?

## Escolha um relógio que pertença à origem

Escreva duas setas para F-01. A primeira carrega a versão 5, a segunda a versão 3. Aqui cada revisão guarda a ficha inteira. A origem atribui números crescentes e nunca reaproveita uma revisão com outro conteúdo. Sob essas condições uma imagem completa mais nova pode substituir uma mais velha sem aplicar as intermediárias.

O contrato seria outro se os envelopes trouxessem instruções como “acrescente duas fotos”. Ignorar uma instrução antiga poderia perder uma quantidade. Decida primeiro se o dado representa estado ou mudança.

## Proteja a gravação em aulas/10.cs

Na [indexação com versão externa](https://docs.opensearch.org/latest/api-reference/document-apis/index-document/), passe o número fornecido pela origem. O motor compara esse número com o da versão gravada para aquele identificador. Só o maior entra. A segunda entrega do exercício poderá seguir essa regra ou usar a política interna comum, que desconhece a idade da ficha da mochila.

```csharp
static partial class Acervo
{
    static Task<JsonNode> Projetar(string nome, Ficha f, long versao, bool proteger = true) =>
        Enviar("PUT", $"{nome}/_doc/{f.codigo}" +
            (proteger ? $"?version_type=external&version={versao}" : ""), f, 409);

    public static async Task Aula10(bool erro, string[] args)
    {
        await Novo("tempo", Modelo());
        var atual = bairro[0] with { titulo = "Praça Nova" };
        await Projetar("tempo", atual, 5);
        var antigo = await Projetar("tempo", bairro[0], 3, !erro);
        var lido = await Enviar("GET", "tempo/_doc/F-01");
        Console.WriteLine($"atraso={antigo["status"]} título={lido["_source"]!["titulo"]}");
        Exigir((int?)antigo["status"] == 409 && (long)lido["_version"]! == 5 &&
            lido["_source"]!.Deserialize<Ficha>() == atual, "conservar a versão mais nova");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 10 aula
docker compose run --rm -T dev bash montar 10 erro

./m aula 10
./m erro 10
docker compose run --rm -T dev bash validar 10
```

O ensaio protegido imprime `atraso=409 título=Praça Nova`. A execução sem a condição termina com “Praça das Artes”. A consulta usa o identificador para inspecionar o documento armazenado. O teste de visibilidade na pesquisa é outra verificação.

## Um conflito é informação

`Projetar` devolve o corpo do conflito para o chamador decidir. É por isso que a rotina de cópia dos capítulos finais verifica explicitamente se há erro na resposta. O fato de o cliente ter recebido um objeto JSON não encerra a operação.

Substitua o 3 por 5. A igualdade também conflita. Seria seguro ignorar? Peça a versão atual e compare o conteúdo com a mensagem. Se forem iguais, pode ter ocorrido repetição de uma entrega cuja confirmação se perdeu. Se a mesma versão contiver valores diferentes, interrompa o processamento e investigue a origem.

Pense na exclusão de uma imagem. Se apagarmos também toda memória de sua versão, uma mensagem velha pode tentar recriá-la. Em um arquivo que recebe entregas tardias, planeje o registro de remoção e sua retenção. A experiência deste capítulo só cobre inclusões e substituições.

Já conseguimos manter o texto correto na ficha. Agora precisamos saber se a mudança linguística de fato ajudou as pessoas a encontrá-la.

---

[O erro escondido dentro do lote](09%20-%20O%20erro%20escondido%20dentro%20do%20lote.md) · [Sumário](Sum%C3%A1rio.md) · [Três buscas para julgar uma mudança](11%20-%20Tr%C3%AAs%20buscas%20para%20julgar%20uma%20mudan%C3%A7a.md)
