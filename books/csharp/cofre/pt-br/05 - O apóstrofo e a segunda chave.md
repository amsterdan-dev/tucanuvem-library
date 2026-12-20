# 5. O apóstrofo e a segunda chave

O recibo traz o título D'Ávila. Uma primeira sugestão é proibir apóstrofos. Outra é remover letras especiais e guardar só o restante. Antes de decidir, escreva num papel o que Ana espera encontrar quando vier buscar o recibo. A ortografia faz parte do dado.

Agora acrescente um detalhe. A cooperativa numera documentos e informa esse número a quem os entrega. Bia conhece o número de Ana. Conseguir armazenar o título literalmente resolve a segunda questão?

## Uma frase com lugares reservados

Abra `aulas/05/Banco.cs`. A classe usa Npgsql, o provedor de PostgreSQL. `NpgsqlDataSource` mantém a configuração e o conjunto de conexões disponíveis. Cada prova cria um esquema com nome interno aleatório. Isso evita que outro ensaio complete uma contagem por acidente. A senha local vem do volume criado por `preparar`. O laboratório reúne criação e descarte do esquema numa conta administrativa. Em produção separe o papel de migração e conceda à aplicação apenas operações necessárias nas tabelas.

Em `Registrar`, observe como a frase SQL fica completa antes de o título chegar ao banco.

```csharp
await using var cmd = new NpgsqlCommand(
    "INSERT INTO documentos(id,dona,titulo) VALUES ($1,$2,$3)", c);
cmd.Parameters.AddWithValue(id);
cmd.Parameters.AddWithValue(dona);
cmd.Parameters.AddWithValue(titulo);
await cmd.ExecuteNonQueryAsync();
```

As posições importam. A terceira recebe uma cadeia. O provedor envia o valor separado da instrução. O apóstrofo pertence ao dado. Aplicar a mesma lógica a um identificador de tabela não funciona. O banco precisa conhecer aquela parte da estrutura ao interpretar a instrução. Por isso o nome do esquema nasce de um prefixo fixo e de um GUID interno em formato hexadecimal, sem escolha do cliente. Para ordenar por colunas selecionáveis, mapeie opções conhecidas para identificadores definidos no código. Consulte o [guia de parâmetros do Npgsql](https://www.npgsql.org/doc/basic-usage.html).

## O instante em que a outra conexão enxerga

Localize `BeginTransactionAsync` no programa desta etapa. A transação agrupa mudanças que serão confirmadas juntas. Uma conexão grava. Antes de confirmar, outra, obtida pela fonte de dados, tenta ler com as credenciais lógicas de Ana. Faça uma linha do tempo.

| Instante | Aula na conexão de escrita | Leitura por outra conexão |
| --- | --- | --- |
| 1 | Inicia e insere a linha | Nada confirmado |
| 2 | Mantém a transação aberta | A busca da dona não encontra |
| 3 | Confirma | Nova busca da dona encontra D'Ávila |
| 4 | Não altera mais nada | A busca de Bia continua vazia |

Se o teste lesse usando a conexão da própria escrita, poderia enxergar sua mudança pendente. O controle depende de duas conexões físicas disponíveis. Com um conjunto limitado a uma conexão, investigue a espera por conexão antes de diagnosticar um problema de isolamento.

## Por que o segundo predicado importa

Em `Titulo`, a consulta é `SELECT titulo FROM documentos WHERE id=$1 AND dona=$2`. Um parâmetro escolhe o objeto e outro restringe a pessoa. O código de produção dessa decisão precisa tirar a dona da identidade confiável. Hoje o ensaio fornece os nomes explicitamente para testar a consulta. No capítulo 7, a rota fará a ligação.

Poderíamos trazer a linha e compará-la depois na memória. Isso expõe o título a mais pontos do código antes da decisão e exige lembrar da comparação em todos eles. Filtrar na consulta concentra a decisão neste acesso. Se vários serviços independentes usarem a tabela, considere políticas de segurança por linha no PostgreSQL, com cuidado para transportar a identidade por conexões reaproveitadas.

```bash
docker compose run --rm -T dev bash montar 05 aula
```

Pelo atalho, `./m aula 05` executa a mesma prova. Procure `OK 05 · transação, título literal e escopo SQL` e saída zero.

`./m erro 05` muda o argumento da leitura que deveria representar Bia. O teste agora pede a linha como Ana e encontra o título. Procure `regra escopo SQL`. Volte a `./m aula 05`. A prova evidencia que o predicado depende de uma origem confiável para o segundo valor. O cadastro usa parâmetros corretos em ambos os casos.

## Oficina de persistência

Refaça a leitura bem-sucedida de Ana depois da confirmação. Mantenha Ana como dona e troque apenas o identificador por outro, recém-criado. O que deveria voltar no lugar do título? Em `Program.cs`, coloque esta asserção logo após “uma linha”. Ela complementa a leitura de Bia.

```csharp
Exigir(await banco.Titulo(Guid.NewGuid(), "ana") == null, "outro numero");
```

Um erro que consultasse só a primeira linha da dona passaria pelo teste de Bia. O novo número torna esse erro visível. O cliente do banco desta bancada usa senha e dispensa a negociação de Kerberos, ausente nas imagens, com [GSS Encryption Mode](https://www.npgsql.org/doc/connection-string-parameters.html) definido em `Disable`. A rede privada do laboratório não oferece uma prova de TLS entre API e banco. Para um destino externo valide transporte e identidade do servidor separadamente.

## Mude o balcão

Uma supervisora precisa atender ausências. Você incluiria um campo `supervisora` no JSON do pedido? Dê uma alternativa que expire automaticamente e escolha uma prova para o dia seguinte.

**Comentário.** Registre uma delegação com pessoa, escopo, período e responsável pela concessão. Compare a leitura dentro do período com a leitura do mesmo objeto depois do fim. Preserve o histórico da delegação. Quem envia o pedido não deveria poder criar a própria permissão. Ainda falta uma parte do recibo. Gravamos o título no banco, mas o texto vai para outro serviço.

---

[Um recibo de mil e vinte e quatro bytes](04%20-%20Um%20recibo%20de%20mil%20e%20vinte%20e%20quatro%20bytes.md) · [Sumário](Sum%C3%A1rio.md) · [A caixa longe do banco](06%20-%20A%20caixa%20longe%20do%20banco.md)
