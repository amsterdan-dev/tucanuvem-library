# 8. Duas entregas para a última vaga

Ana já tem um recibo. O plano permite dois. Ela confirma outro envio no balcão e quase ao mesmo tempo confirma pelo celular. Cada pedido carrega texto válido, sessão válida e ficha válida. Se cada um ler o número um, qual deles sabe que deve recuar?

## Distinguir três orçamentos

O tamanho do corpo limita uma unidade de trabalho. A taxa de entrada limita quantas vezes pagamos um custo por período. A cota de documentos limita o que fica depois de atender. Um pedido pequeno em baixa frequência ainda pode consumir toda uma prateleira. Um login inválido pode gastar CPU mesmo sem guardar nada.

Em `aulas/08/Program.cs` ligue `AddRateLimiter` ao serviço e `RequireRateLimiting` ao endpoint de entrada. A janela fixa admite quatro pedidos em cinco minutos, com fila zero e rejeição 429. O tamanho foi escolhido para enxergarmos a borda em poucos passos. A janela é compartilhada nesta instância. Um cliente pode esgotar o orçamento dos outros e duas réplicas podem admitir mais que uma. Compare com uma política particionada, limites na borda e um orçamento coordenado. Cuidado para não criar uma partição sem limite para cada valor arbitrário recebido.

Recupere a contagem desde o início do programa. Bia errou uma vez. Ana entrou. Bia entrou. São três pedidos. O próximo login errado chega ao verificador e recebe 401. O quinto é recusado com 429. Alterar os casos iniciais exige rever a preparação. A [documentação do limitador](https://learn.microsoft.com/en-us/aspnet/core/performance/rate-limit?view=aspnetcore-10.0) permite comparar janela fixa, deslizante e limites de concorrência. Para reduzir picos na virada, uma janela deslizante pode valer o custo de acompanhar segmentos.

## O intervalo perigoso

Escreva duas colunas em papel. Em ambas, faça “contar, decidir, inserir”. Primeiro intercale as duas contagens antes das inserções. Mesmo colocando cada sequência numa transação, em leitura confirmada as duas podem passar pela decisão com a mesma fotografia. A operação precisa de uma fronteira que cubra a leitura decisiva e a confirmação.

Abra `aulas/08/Deposito.cs`. `Enviar` valida o conteúdo de novo, escolhe a dona pela sessão e abre uma transação em `ReadCommitted`. Em seguida aparece esta instrução.

```csharp
await using (var trava = new NpgsqlCommand("SELECT pg_advisory_xact_lock(hashtext($1))", c))
{
    trava.Parameters.AddWithValue(dona);
    await trava.ExecuteNonQueryAsync();
}
```

O [bloqueio consultivo transacional](https://www.postgresql.org/docs/18/explicit-locking.html) é um acordo entre os escritores. A primeira transação ocupa a chave derivada do nome e a segunda espera. O `SELECT count(*)` vem em uma instrução **separada**. Nesse isolamento, a instrução que começa depois da espera pode ver a confirmação anterior. A segunda contagem encontra dois e devolve 409. O descarte da transação libera a trava também no caminho da recusa.

`hashtext` só distribui nomes em chaves de coordenação. Uma colisão pode fazer pessoas distintas esperarem uma pela outra. O predicado da consulta ainda compara o nome completo. Se houver uma linha de conta estável para cada pessoa, bloquear a própria linha ou decrementar um saldo com condição pode tornar a regra mais explícita. Um escritor que ignorar a convenção atual pode violar a cota.

## Quanto tempo seguramos a chave?

Leia o restante de `Enviar`. A operação cria um identificador, registra o título, prepara um evento de aceite, grava o objeto e confirma o banco. Enquanto espera pela rede, ocupa a conexão e a trava. Para recibos pequenos na bancada o caminho é fácil de acompanhar. Para arquivos grandes, considere reservar espaço, expor um estado pendente, enviar o conteúdo fora da transação e finalizar depois. O preço inclui expirar reservas e tratar repetição.

O ensaio primeiro tenta gravar um campo protegido, um pedido sem ficha e um texto grande. Devem continuar um documento de preparação, um objeto e nenhum aceite da API. Em seguida `Task.WhenAll` reúne duas tarefas de envio iniciadas antes da espera conjunta. Não preveja qual será mais rápida.

```bash
docker compose run --rm -T dev bash montar 08 aula
```

Pelo atalho, `./m aula 08` executa a mesma prova. Procure `OK 08 · cota 201 e 409, janela 429, estado 2/2/1` e saída zero.

A comparação ordena os status. O par esperado é 201 e 409. Um terceiro envio recebe 409. Restam dois documentos, dois objetos e um evento porque a primeira linha veio da preparação direta. O ensaio permite sobreposição, mas o escalonador pode executar parte do trabalho em série. Os resultados não demonstram sozinhos que houve espera no banco em toda execução.

Execute `./m erro 08`. Na cópia, o limite subiu para três. Duas respostas de sucesso agora violam `regra ultima vaga` de maneira observável mesmo que os pedidos corram em série. Volte com `./m aula 08`. Esse defeito testa a cota. Para medir contenção de verdade, instrumente o instante da trava e segure a primeira transação em um ambiente separado.

## Oficina de contabilidade

Na aula 08, verifique se um envio de Ana criou um documento em nome de Bia. Consulte a coluna `dona` de `documentos`. Por enquanto, deixe a autoria dos eventos de `trilha` para a conciliação da aula 10. Antes de abrir a ficha `passe`, faça uma consulta independente usando o mesmo estilo de parâmetros do capítulo 5.

```csharp
await using var contaBia = banco.Fonte.CreateCommand(
    "SELECT count(*) FROM documentos WHERE dona=$1");
contaBia.Parameters.AddWithValue("bia");
Exigir((long)(await contaBia.ExecuteScalarAsync())! == 0, "cota de bia");
```

O total global de dois continuaria correto se o segundo documento fosse associado à pessoa errada. Agora sua auditoria consegue distinguir quantidade de atribuição.

## A cota atravessa uma transferência?

Ana vai doar uma de suas vagas a Bia. A atualização precisa mexer em duas contas. Escreva a ordem de aquisição se Bia puder simultaneamente fazer o percurso inverso.

**Comentário.** Ordene as chaves de maneira estável, adquira na mesma ordem em todos os fluxos, confira os dois saldos sob proteção e confirme a transferência como unidade. Preveja como repetir uma operação interrompida sem doar duas vezes. A regra central continua a mesma. A observação que autoriza uma mudança precisa valer até a gravação.

---

[Duas pessoas e um endereço](07%20-%20Duas%20pessoas%20e%20um%20endere%C3%A7o.md) · [Sumário](Sum%C3%A1rio.md) · [O plantão em que trocamos as chaves](09%20-%20O%20plant%C3%A3o%20em%20que%20trocamos%20as%20chaves.md)
