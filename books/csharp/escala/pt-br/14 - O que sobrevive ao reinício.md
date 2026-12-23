# 14. O que sobrevive ao reinício

A feira abre no domingo. O banco foi reiniciado durante a madrugada e o atendente quer reimprimir o recibo de Lia. Antes de falar em durabilidade, faça uma aposta verificável. Se consultarmos o recibo e ele aparecer, como provar que o servidor realmente passou por um reinício?

Vamos guardar um marco com a hora em que o servidor iniciou. Depois confirmaremos a saída de Lia e desfaremos explicitamente a de Rui. Só aceitaremos como evidência a combinação de um início de servidor diferente com o estado esperado das duas pessoas. Faremos a primeira conferência cedo demais de propósito.

Use **apenas a bancada de estudo**. O comando de reinício interrompe as conexões desse serviço. Feche outros cenários, confirme o projeto Compose e mantenha seu `.env` e o volume. Prepare o banco com `./m inscricao nova` e `./m turno aberto` se estiver recomeçando sem tabelas.

## Do recibo ao armazenamento

Pense em duas tarefas. A primeira registra as mudanças de modo que possam ser refeitas. A segunda atualiza as páginas dos arquivos das tabelas e índices. Obrigar cada confirmação pequena a gravar imediatamente todas as páginas tocadas seria caro.

O PostgreSQL usa o *write-ahead log*, ou WAL. A regra central é tornar persistente o registro necessário à recuperação antes de gravar a página de dados correspondente. Com as configurações locais desta experiência, o servidor espera a persistência local do registro de confirmação antes de comunicar sucesso. As páginas de dados podem ser escritas mais tarde. Depois de uma interrupção inesperada, o servidor pode refazer mudanças a partir dos registros apropriados. Um checkpoint estabelece uma referência para a recuperação e limita o trabalho de refazer o passado.

Essa explicação depende das condições. Confira a [introdução ao WAL](https://www.postgresql.org/docs/18/wal-intro.html) e os [parâmetros de gravação](https://www.postgresql.org/docs/18/runtime-config-wal.html) ao discutir os dois controles abaixo.

| Verificação | O que procuramos | O que ficaria em aberto |
| --- | --- | --- |
| `fsync=on` | O servidor solicita a sincronização necessária para recuperação confiável | O dispositivo cumpre a promessa de persistência? |
| `synchronous_commit=on` | A confirmação aguarda a gravação local do WAL na configuração desta bancada | Há outra máquina com cópia atual? |
| `relpersistence=p` | A tabela de pedidos é permanente | Existe um backup restaurável? |

O servidor da feira não tem réplica configurada. Um volume Docker conserva arquivos entre execuções de contêineres. A falha do disco da máquina pode levar o volume junto. Observe também que `synchronous_commit` pode variar por sessão ou transação. Medir o padrão na conexão de auditoria faz sentido aqui porque controlamos o cliente e ele não altera essa opção. Em outro sistema, verifique a configuração no próprio caminho da escrita.

## Grave duas histórias com destinos diferentes

**Arquivo `Escala/Memoria.cs`**

```csharp
using Npgsql;

static class Memoria
{
    public static async Task<int> Medir(NpgsqlDataSource fonte, bool marcar)
    {
        const string turno = "memoria";
        await using var c = await fonte.OpenConnectionAsync();
        if (marcar)
        {
            await Pedidos.Preparar(fonte, turno);
            await Dados.Gravar(c, """
                CREATE TABLE IF NOT EXISTS marco (
                    nome text PRIMARY KEY, inicio timestamptz NOT NULL
                );
                INSERT INTO marco VALUES ('ensaio',pg_postmaster_start_time())
                ON CONFLICT (nome) DO UPDATE SET inicio=excluded.inicio;
                """);
            var primeira = await Pedidos.Sair(fonte, turno, "Lia", "m1");
            if (primeira != new Resposta("liberada", false)) return 38;
            await using var tx = await c.BeginTransactionAsync();
            await Saida.Registrar(c, turno, "Rui");
            await tx.RollbackAsync();
        }

        await using var cmd = new NpgsqlCommand("""
            SELECT inicio <> pg_postmaster_start_time(),
                   current_setting('fsync'), current_setting('synchronous_commit'),
                   (SELECT relpersistence FROM pg_class WHERE oid='pedido'::regclass)::text
            FROM marco WHERE nome='ensaio'
            """, c);
        bool mudou;
        await using (var r = await cmd.ExecuteReaderAsync())
        {
            if (!await r.ReadAsync()) return 38;
            mudou = r.GetBoolean(0);
            Console.WriteLine($"reiniciou={mudou} fsync={r[1]} synchronous_commit={r[2]} tipo={r[3]}");
            if (r.GetString(1) != "on" || r.GetString(2) != "on" ||
                r.GetString(3) != "p") return 38;
        }
        async Task<bool> Integro()
        {
            await using var totalPedidos = new NpgsqlCommand("""
                SELECT count(*) = 1 AND count(*) FILTER (
                    WHERE p.chave='m1' AND p.pessoa='Lia' AND p.resultado='liberada'
                      AND r.pessoa IS NOT NULL) = 1
                FROM pedido p LEFT JOIN recibo r USING (turno,pessoa)
                WHERE p.turno='memoria'
                """, c);
            return await totalPedidos.ExecuteScalarAsync() is true &&
                await Relatorio.Lista(c, turno) == "Rui" && await Cobertura.Auditar(fonte, turno) == 0;
        }

        if (!await Integro()) return 38;
        if (marcar) return 0;
        if (!mudou) return 37;
        var resposta = await Pedidos.Sair(fonte, turno, "Lia", "m1");
        Console.WriteLine($"depois={resposta.Resultado} repetida={resposta.Repetida}");
        return resposta == new Resposta("liberada", true) && await Integro() ? 0 : 38;
    }
}
```

`pg_postmaster_start_time()` devolve o instante em que o servidor iniciou. Uma conexão nova, por si só, não altera esse valor. Usamos a comparação inteira de instantes do PostgreSQL, sem converter para uma data local resumida. A consulta a `pg_class` identifica o tipo da relação pelo nome resolvido no esquema da aplicação.

O caminho `marcar` prepara o cenário e registra o início. Depois usa a decisão do capítulo 13. Para Rui, desce ao método de gravação diretamente, dentro de uma transação que sempre será desfeita. Esse desvio é deliberado para criar um controle. Ele não representa uma segunda autorização válida.

O caminho `conferir` começa pelas leituras. Por que contar duas vezes em `Integro`? Se existir um pedido extra, contar só a chave `m1` não o denuncia. Se o recibo passar para Bia junto com a presença inativa, os totais também podem continuar certos. O `LEFT JOIN` mantém inclusive os pedidos sem recibo. A primeira contagem exige um único pedido no turno. A segunda exige que esse pedido seja a liberação de Lia com o recibo dela. Conferimos ainda se Rui permanece ativo e se os recibos correspondem às presenças. Repetimos as verificações depois do reenvio para detectar uma nova gravação. Se executássemos a preparação primeiro, poderíamos apagar o objeto do teste. Se tentássemos reenviar o pedido logo de saída, poderíamos recriar evidência em um banco vazio. Só depois das verificações pedimos de novo a resposta de `m1`.

**Em `Escala/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila | repetir gravacao|decisao | turno ausente|fechado|aberto | relatorio movel|fixo | editar cega|versao | fila errada|turno | troca inversa|ordenada | lote ignorar|ponto | retorno nova|troca|mesma");
```

**Por**

```csharp
if (args is ["memoria", "marcar" or "conferir"])
    return await Memoria.Medir(fonte, args[1] == "marcar");

Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila | repetir gravacao|decisao | turno ausente|fechado|aberto | relatorio movel|fixo | editar cega|versao | fila errada|turno | troca inversa|ordenada | lote ignorar|ponto | retorno nova|troca|mesma | memoria marcar|conferir");
```

## Faça o teste falhar enquanto tudo parece bem

```bash
# Máquina A
docker compose ps
docker compose run --rm -T dev dotnet run --project Escala -c Release -- memoria marcar
echo "$?"
docker compose run --rm -T dev dotnet run --project Escala -c Release -- memoria conferir
echo "$?"
```

As duas execuções devem imprimir `reiniciou=False fsync=on synchronous_commit=on tipo=p` e `cobertura=1 recibos=1`. A marcação retorna 0. A conferência retorna 37. Temos a lista certa, mas ainda não fizemos o ensaio que queríamos demonstrar.

Agora [reinicie o serviço](https://docs.docker.com/reference/cli/docker/compose/restart/) do banco e espere a verificação de saúde definida no Compose. `restart db` atua no serviço escolhido. `up -d --wait db` devolve o terminal depois de o banco ficar disponível. Mantenha o arquivo de configuração inalterado durante a experiência.

```bash
# Máquina A
docker compose restart db
docker compose up -d --wait db
docker compose run --rm -T dev dotnet run --project Escala -c Release -- memoria conferir
echo "$?"
```

```text
reiniciou=True fsync=on synchronous_commit=on tipo=p
cobertura=1 recibos=1
depois=liberada repetida=True
cobertura=1 recibos=1
0
```

Um 38 denuncia uma condição divergente, como uma configuração diferente ou um registro que não corresponde a Lia. Se faltar a própria tabela, espere um erro do servidor. Antes de rodar `marcar` de novo, confira o nome do projeto e a montagem do volume. Uma nova marcação sobrescreve o ponto de comparação.

## Transforme a sequência em uma rotina de ensaio

**Em `m`, substitua**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | cobertura | repetir | turno | relatorio | editar | fila | troca | lote | retorno | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | cobertura | repetir | turno | relatorio | editar | fila | troca | lote | retorno | memoria | reiniciar | dotnet | shell | down" ;;
  memoria) escala memoria "$@" ;;
  reiniciar) docker compose restart db; exec docker compose up -d --wait db ;;
```

Escolha a forma curta para **um novo ensaio completo**. Se acabou de fazer a conferência e quer examinar os vestígios, pule este bloco e vá direto às consultas.

```bash
# Máquina A
./m memoria marcar
./m memoria conferir
echo "$?"
./m reiniciar
./m memoria conferir
echo "$?"
```

Os dois códigos observados novamente são 37 e 0. Compare os instantes e as duas linhas.

```bash
# Máquina A
./m sql -c "SELECT inicio AS antes, pg_postmaster_start_time() AS agora FROM marco WHERE nome='ensaio';"
./m sql -c "SELECT p.pessoa, p.ativa, r.motivo FROM presenca p LEFT JOIN recibo r USING (turno,pessoa) WHERE turno='memoria' ORDER BY pessoa;"
```

Os horários dependem da sua bancada. Espere instantes diferentes, Lia com `ativa=f` e recibo `fim`, Rui com `ativa=t` e motivo nulo. Um reinício limpo pode concluir a gravação das páginas antes da parada. Nosso teste verificou persistência e repetição nesse cenário. Ele não demonstrou recuperação de queda de energia, execução de um caminho específico de replay do WAL ou restauração em outro disco.

## Sua vez

Um colega sugere desligar `synchronous_commit` para reduzir a latência de gravação de métricas e aplicar a mesma configuração aos recibos de saída. Outro considera dispensável o backup depois desta prova. Escreva uma consequência concreta para cada decisão.

### Depois da tentativa

Com confirmação assíncrona, uma falha pode perder transações recentes já anunciadas como bem-sucedidas. Esse custo pode caber no contrato de algumas métricas. Para Lia, perder a saída e o registro que dava sentido ao reenvio compromete a resposta do balcão. A decisão depende da perda admissível e precisa ser limitada ao fluxo que a tolera.

Um ensaio de restauração exigiria outra instância e um destino de dados vazio, uma cópia recuperável e uma lista de verificações com horário e conteúdo conhecidos. Registre quanto histórico se pode perder e quanto tempo o serviço pode ficar indisponível. A prova da feira não mede esses limites. Chegamos ao último plantão com uma pergunta. As mesmas garantias se mantêm quando Lia e Rui batem em duas APIs diferentes?

[Voltar ao sumário](Sum%C3%A1rio.md)
