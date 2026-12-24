# 7. O custo de um banco por empresa

A dona da Maré quer poder levar o cadastro inteiro para uma instalação própria. O que seria mais fácil de mover, um banco que contém só os dados dela ou uma seleção de linhas em dezenas de tabelas compartilhadas? Agora troque de cadeira. Você mantém cem oficinas e precisa acrescentar uma coluna em todas elas. Qual desenho prefere?

## Mude a posição da escolha

Vamos usar dois bancos reais no mesmo servidor. Cada um terá sua tabela `ordens`. A chave local volta a ser apenas o número da ficha. A pergunta “de que oficina?” migra do predicado da consulta para a escolha da conexão.

Em `aulas/07.cs` faça o catálogo aceitar apenas as duas chaves conhecidas. O nome físico vem de uma tabela fixa controlada pelo programa. Parâmetros SQL representam valores, como o nome procurado em `pg_database`. O identificador em `CREATE DATABASE` pertence à estrutura do comando. Por isso a interpolação fica limitada às duas constantes privadas do catálogo. Nunca monte esse comando com a rota recebida.

```csharp
static partial class Condominio
{
    static readonly Dictionary<string, string> Bases = new()
        { ["ipe"] = "oficina_ipe", ["mare"] = "oficina_mare" };

    static async Task CriarBanco(string empresa)
    {
        if (!Bases.TryGetValue(empresa, out var nome)) throw new ArgumentException("empresa");
        await using var admin = await Abrir("postgres");
        if (await Valor(admin, "SELECT 1 FROM pg_database WHERE datname=$1", nome) is null)
            await Alterar(admin, $"CREATE DATABASE {nome}");
        await using var separado = await Abrir("postgres", nome);
        await Alterar(separado, """
            CREATE TABLE IF NOT EXISTS ordens (numero int PRIMARY KEY, servico text NOT NULL);
            GRANT SELECT ON ordens TO atendente
            """);
        await Alterar(separado, """
            INSERT INTO ordens VALUES(7,$1)
            ON CONFLICT(numero) DO UPDATE SET servico=excluded.servico
            """, Iniciais.Single(x => x.Empresa == empresa).Servico);
    }

    public static async Task Aula07(bool erro, string[] args)
    {
        await Preparar();
        foreach (var empresa in Bases.Keys) await CriarBanco(empresa);
        foreach (var f in Iniciais)
        {
            string destino = Bases[erro ? "ipe" : f.Empresa];
            await using var db = await Abrir("atendente", destino);
            var servico = (string)(await Valor(db, "SELECT servico FROM ordens WHERE numero=7"))!;
            Console.WriteLine($"{f.Empresa} banco={db.Database} serviço={servico}");
            if (erro && (servico != Iniciais[0].Servico || db.Database != Bases["ipe"]))
                throw new Exception("controle do destino");
            Exigir(servico == f.Servico && db.Database == Bases[f.Empresa], "catálogo trocado");
        }
    }
}
```

A [criação de um banco](https://www.postgresql.org/docs/18/sql-createdatabase.html) ocorre fora de um bloco de transação. A preparação aqui é sequencial. Duas máquinas podem observar a ausência do mesmo banco ao mesmo tempo. Um provisionador concorrente precisaria coordenar essa escolha, verificar a propriedade do destino e retomar o trabalho interrompido.

```bash
docker compose run --rm -T dev bash montar 07 aula
docker compose run --rm -T dev bash montar 07 erro

./m aula 07
./m erro 07
docker compose run --rm -T dev bash validar 07
```

Veja `oficina_ipe` e `oficina_mare`. A contraprova retorna Pintura para Maré. Nem a separação física das tabelas nem um número único dentro de cada banco impediram o erro de roteamento. A mesma conta recebeu leitura em ambos para que o engano fique observável. Credenciais distintas com acesso restrito a cada destino acrescentariam uma barreira. Ainda seria preciso vincular a credencial certa à oficina autorizada.

## Compare decisões que vão além da consulta

| Operação | Banco compartilhado | Um banco por oficina |
| --- | --- | --- |
| Acrescentar uma coluna | Uma alteração alcança todas | Controlar a versão de cada banco |
| Trocar uma oficina de servidor | Selecionar dados relacionados | Mover o banco e ajustar o catálogo |
| Ver um total geral | Exigir acesso agregado deliberado | Reunir resultados de muitas conexões |
| Restaurar uma ficha | Recortar a empresa e suas relações | Ainda selecionar a ficha dentro da cópia |

O [guia de armazenamento para múltiplas organizações](https://learn.microsoft.com/en-us/azure/architecture/guide/multitenant/approaches/storage-data) discute soluções mistas. Uma oficina grande pode justificar um banco dedicado e as demais ficar em um conjunto compartilhado. Mesmo dois bancos deste laboratório dividem CPU, disco e o processo de manutenção do servidor. Uma parada da instância alcança os dois.

`pg_dump` produz uma [cópia lógica de um banco](https://www.postgresql.org/docs/18/app-pgdump.html). `pg_restore` pode [restaurar itens de um arquivo](https://www.postgresql.org/docs/18/app-pgrestore.html). Uma linha com o nome de uma oficina dentro de uma tabela compartilhada exige uma seleção mais fina. Seguiremos com o banco compartilhado justamente para aprender a fazê-la.

Uma rede exige guardar fotos e cópias em determinada região. Basta mudar o nome do banco? Confira a localização real do servidor, das réplicas, dos anexos, das cópias e dos registros operacionais. O catálogo só descreve um destino. O próximo capítulo vai mostrar um lugar que pode responder antes mesmo de consultá-lo.

---

[A conexão que mudou de mãos](06%20-%20A%20conex%C3%A3o%20que%20mudou%20de%20m%C3%A3os.md) · [Sumário](Sum%C3%A1rio.md) · [A ficha que ficou na memória](08%20-%20A%20ficha%20que%20ficou%20na%20mem%C3%B3ria.md)
