# 14. Uma volta sem perder as correções

À tarde a atendente completa o nome do mercado. Pouco depois, o responsável pela coleção pede a volta da busca anterior para investigar uma reclamação. Joana já saiu com a foto. Quem entra agora precisa ver “Mercado Municipal”, mesmo que a equipe mude a busca de volta.

## Decida antes de mexer na placa

Desenhe quatro colunas com a fonte, a antiga, a nova e o endereço ativo. Depois da troca, as primeiras três estão na revisão 5 e o endereço aponta para a nova. Chega a revisão 6. A fonte e a nova avançam. Qual operação ainda é proibida?

![Depois da revisão 6 a volta depende da conferência da antiga. Se estiver atrasada, a nova segue ativa e a antiga recebe a correção antes de nova tentativa.](imagens/retorno.png)

Em `aulas/14.cs` acrescente o nome na origem e replique a mudança. Na variante defeituosa, interrompa uma das entregas. Programe a recusa do retorno quando faltar a atualização. Queremos que o exercício acuse a operação incompleta preservando o endereço saudável.

```csharp
static partial class Acervo
{
    static async Task<bool> Voltar(NpgsqlConnection db)
    {
        await using var tx = await db.BeginTransactionAsync();
        await Alterar(db, "LOCK TABLE diario IN SHARE MODE");
        await using (var sonda = await Abrir())
        await using (var tentativa = await sonda.BeginTransactionAsync())
        {
            try
            {
                await Alterar(sonda, "LOCK TABLE diario IN ROW EXCLUSIVE MODE NOWAIT");
                throw new Exception("diário livre durante a troca");
            }
            catch (PostgresException e) when (e.SqlState == "55P03")
            {
                await tentativa.RollbackAsync();
            }
        }
        if (!await Igual(db, "antiga")) return false;
        await Trocar(Soltar("nova"), Ligar("antiga"));
        await tx.CommitAsync();
        return true;
    }

    public static async Task Aula14(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        await Trocar(Ligar("antiga"));
        Exigir(await Igual(db, "nova"), "cópia divergente");
        await Trocar(Soltar("antiga"), Ligar("nova"));
        await Registrar(db, 6, bairro[1] with { titulo = "Mercado Municipal" });
        await Copiar(db, "nova", 5, 6);
        if (!erro) await Copiar(db, "antiga", 5, 6);
        bool pronta = await Igual(db, "antiga");
        if (erro)
        {
            var anterior = await Enviar("GET", "antiga/_doc/F-02");
            if (pronta || (long)anterior["_version"]! != 2 || !MesmoConteudo(anterior["_source"], bairro[1]))
                throw new Exception("controle da edição da tarde");
        }
        if (pronta)
        {
            await Registrar(db, 7, bairro[0] with { descricao = "Feira no domingo" });
            await Copiar(db, "nova", 6, 7);
            if (await Voltar(db) || await Consultar() != "nova")
                throw new Exception("trocou com revisão pendente");
            await Copiar(db, "antiga", 6, 7);
            pronta = await Voltar(db);
        }
        var rota = await Consultar();
        var ok = await Igual(db, "consulta") && await Igual(db, "nova");
        Console.WriteLine($"retorno autorizado={pronta} aponta={rota} confere={ok}");
        if (!pronta && (rota != "nova" || !ok))
            throw new Exception("retorno indevido");
        Exigir(pronta && rota == "antiga" && ok, "reverter com a edição da tarde");
        async Task<int[]> Posicoes(string nome)
        {
            var resultado = new List<int>();
            foreach (var (termo, alvo) in new[] { ("pracas","F-01"), ("mercado","F-02"), ("ponte","M-03") })
            {
                var lista = await Buscar(nome, new { query = Publicas(Pedido(termo)),
                    size = 3, sort = new[] { "_score", "codigo" } });
                resultado.Add(lista.Select(Id).ToList().IndexOf(alvo) + 1);
            }
            return resultado.ToArray();
        }
        var volta = await Posicoes("consulta");
        var nova = await Posicoes("nova");
        Console.WriteLine($"consulta={string.Join(",", volta)} nova={string.Join(",", nova)}");
        if (!volta.SequenceEqual([0,1,1]) || !nova.SequenceEqual([1,1,1]))
            throw new Exception("efeito da volta");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 14 aula
docker compose run --rm -T dev bash montar 14 erro

./m aula 14
./m erro 14
docker compose run --rm -T dev bash validar 14
```

O defeito planejado termina em 42 porque faltou uma revisão para voltar. Isso só é aceitável se a edição nova continuar atendendo com o conteúdo conferido. Desviar a consulta para uma cópia atrasada é outra falha e interrompe a prova antes da comparação esperada. Confira também o destino do retorno. Em `antiga`, F-02 ainda deve ter o título “Mercado” e a versão 2.

Aqui há duas recusas diferentes. Em `./m erro 14` falta a revisão 6 em `antiga`. A primeira comparação falha e nem chegamos a `Voltar`. Em `./m aula 14` a revisão 6 chega, mas a revisão 7 entra antes da troca. Só nessa execução correta testamos a recusa dentro de `Voltar` e a recuperação. Como saber se havia um bloqueio durante a decisão?

A segunda conexão pede a permissão de escrita que um `INSERT` precisaria. Usamos `NOWAIT` para saber na hora se teria de esperar. Só aceitamos a recusa `55P03` e desfazemos a tentativa antes de prosseguir. É uma medição de laboratório. O programa em serviço pode dispensar a conexão de teste.

Retire só a linha que pede `SHARE MODE` e rode `./m aula 14`. Mesmo sem outro cadastro, a sonda agora acusa `diário livre durante a troca`. Restaure a linha e repita. Sem a sonda, o resultado da consulta poderia permanecer certo por acaso, porque ninguém gravou naquele intervalo.

## Investigue o bloqueio

O comando `validar 14` já terminou com a recuperação. Execute novamente `./m erro 14` e, depois da falha 42, consulte pelos dois caminhos. Use o endereço interno do próprio serviço.

```bash
docker compose exec -T busca curl -fsS http://127.0.0.1:9200/antiga/_doc/F-02
docker compose exec -T busca curl -fsS http://127.0.0.1:9200/consulta/_doc/F-02
./m aula 14
docker compose exec -T busca curl -fsS http://127.0.0.1:9200/_alias/consulta
docker compose exec -T busca curl -fsS http://127.0.0.1:9200/consulta/_doc/F-02
```

Na falha, `aponta=nova confere=True` significa que o público continua vendo a correção. Faltou preparar o retorno. A aula normal reconstitui o cenário, inclui a entrega que faltava e termina com `aponta=antiga confere=True`. Confira o título “Mercado Municipal” e a versão 6 pelo endereço interno `consulta/_doc/F-02`. Esse acesso direto por identificador verifica o conteúdo pelo alias. A permissão de leitura é aplicada em outro ponto, com `Publicas` na consulta de pesquisa.

## Planeje um incidente fora da bancada

A ficha do mercado chegou aos dois índices. Parece seguro voltar. Antes da troca, porém, entra a revisão 7 sobre a feira de domingo. Atualizamos só o índice novo. Se confiássemos na primeira comparação, publicaríamos o índice atrasado. `Voltar` lê outra vez, recusa a troca e conserva o endereço na geração nova. Só depois de entregar a revisão que faltava repetimos a operação.

Na bancada, `LOCK TABLE diario IN SHARE MODE` impede novas escritas nessa tabela durante a comparação decisiva e a mudança do endereço. Isso pode fazer um escritor esperar inclusive pela rede. Este exercício tem um operador de publicação e controla a origem das atualizações. O bloqueio não impede que outro processo altere diretamente o motor de busca. Também não torna a operação do motor reversível com um rollback do PostgreSQL. Diante de uma resposta perdida, consulte o endereço efetivo antes de tentar outra troca. Em serviço, coordene os publicadores e meça quanto tempo aceita bloquear a escrita. Registre a última revisão confirmada por destino. Se o formato antigo não puder representar uma correção nova, suspenda a volta até resolver a incompatibilidade. Uma segunda cópia desatualizada oferece uma falsa sensação de proteção.

Para concluir, anote a diferença entre duas promessas. Preservamos o conteúdo das fichas. Ao voltar, também recuperamos as limitações linguísticas da versão anterior. No fim da execução correta, `Posicoes` já repetiu as três buscas sem recriar as fichas e sem mudar os pesos da consulta. Localize a linha `consulta=0,1,1 nova=1,1,1`. Rodar a aula toda de novo recriaria a bancada. A posição zero indica ausência entre as três primeiras respostas. A edição anterior dá `0,1,1` e a nova `1,1,1`. Joana deixa de encontrar a fotografia ao digitar `pracas`. A aula 11 recria outra amostra e varia também os pesos. Usá-la aqui apagaria a diferença entre os dados de então e os da tarde. O relato do incidente precisa mencionar ambos os efeitos.

Guarde o resultado antes de repetir o curso. A sequência completa reinicia as tabelas. Confira o nome com `echo "$COMPOSE_PROJECT_NAME"`.

```bash
docker compose run --rm -T dev bash validar
```

Confirme a saída com código zero e `RECUPERADA 14`. Se a sequência parar, mantenha a bancada aberta para investigar a primeira divergência. Antes de encerrar os serviços, confira os contêineres em `docker compose ps -a` e compare `echo "$COMPOSE_PROJECT_NAME"` com o nome anotado na aula 1. Se for a sua bancada, encerre os serviços mantendo os volumes.

```bash
docker compose down
```

Depois de `down`, os contêineres já foram retirados. Para localizar os volumes, use `docker volume ls --filter "label=com.docker.compose.project=$COMPOSE_PROJECT_NAME"`. Guarde suas alterações na pasta do editor. Somente se decidiu descartar também os dados da bancada identificada, use `docker compose down --volumes` com o mesmo nome de projeto.

---

[Trocar o índice de portas abertas](13%20-%20Trocar%20o%20%C3%ADndice%20de%20portas%20abertas.md) · [Sumário](Sum%C3%A1rio.md)
