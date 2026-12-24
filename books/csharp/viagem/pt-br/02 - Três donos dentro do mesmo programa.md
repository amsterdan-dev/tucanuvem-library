# 2. Três donos dentro do mesmo programa

Um funcionário do caixa percebe que Nina não conseguiu viajar. Para ajudá-la, entra no cadastro da pousada e altera o quarto para livre. O recepcionista já havia transferido a reserva para a noite seguinte. Quem agora deve uma explicação à hóspede?

A proximidade entre as equipes ajuda a decidir o que fazer. A liberdade de uma delas reescrever o trabalho da outra torna difícil até descobrir o que aconteceu. Antes de ligar os programas pela rede, vamos separar o direito de decidir.

## Onde termina cada frase?

Complete “está confirmado” com quatro sujeitos diferentes. Quarto confirmado quer dizer que a pousada assumiu um compromisso de hospedagem. Lugar confirmado cabe à viação. O caixa pode dizer que o pagamento ocorreu. Só a agência pode afirmar que o pacote está confirmado. O [princípio de propriedade dos dados por serviço](https://learn.microsoft.com/en-us/dotnet/architecture/microservices/architect-microservice-container-applications/data-sovereignty-per-microservice) aproxima a decisão de quem conhece as regras para mudá-la.

![Nina consulta a agência. No desenho que vamos atingir, a agência usa HTTP com o hotel, gRPC com a viação e um módulo local para o caixa.](imagens/fronteiras.png)

Para a primeira versão use quatro espaços de nomes no mesmo PostgreSQL. Cada esquema tem uma tabela `mov` com o identificador da viagem e um estado local. A mesma chave permite relacionar os fatos sem que a agência decida diretamente o estado do quarto.

## Tente escrever no lugar errado

Em `aulas/02.cs`, `Preparar` é uma rotina administrativa de teste. Só interpola quatro identificadores internos constantes e limpa as tabelas da bancada. `Iniciar` e `Estado` usam conexões do papel correspondente. O PostgreSQL encontra a tabela sem prefixo porque o caminho padrão procura o esquema com o nome do usuário. Confira essa premissa se portar o exemplo para outra instalação.

```csharp
static partial class Viagem
{
    static readonly string[] Donos = ["hotel", "onibus", "caixa", "central"];

    static async Task Preparar()
    {
        await using var db = await Abrir("postgres");
        foreach (string nome in Donos)
        {
            if (await Valor(db, "SELECT 1 FROM pg_roles WHERE rolname=$1", nome) is null)
                await Alterar(db, $"CREATE ROLE {nome} LOGIN");
            await Alterar(db, $"""
                CREATE SCHEMA IF NOT EXISTS {nome} AUTHORIZATION {nome};
                CREATE TABLE IF NOT EXISTS {nome}.mov(id text PRIMARY KEY, estado text NOT NULL);
                GRANT SELECT,INSERT,UPDATE ON {nome}.mov TO {nome};
                TRUNCATE {nome}.mov;
                """);
        }
    }

    static async Task<string> Estado(string dono, string id)
    {
        await using var db = await Abrir(dono);
        return await Valor(db, "SELECT estado FROM mov WHERE id=$1", id) as string ?? "ausente";
    }

    static async Task<bool> Iniciar(string dono, string id, string estado)
    {
        await using var db = await Abrir(dono);
        return await Alterar(db, "INSERT INTO mov VALUES($1,$2) ON CONFLICT DO NOTHING", id, estado) == 1;
    }

    public static async Task Aula02(bool erro, string[] args)
    {
        await Preparar();
        await Iniciar("hotel", "V7", "reservado");
        await using var db = await Abrir(erro ? "postgres" : "caixa");
        bool negada = false;
        try { await Alterar(db, "UPDATE hotel.mov SET estado='livre' WHERE id='V7'"); }
        catch (PostgresException ex) when (ex.SqlState == "42501") { negada = true; }
        Console.WriteLine($"acesso cruzado negado={negada}");
        if (erro && (negada || await Estado("hotel","V7") != "livre" ||
                     await Estado("caixa","V7") != "ausente"))
            throw new Exception("controle da fronteira");
        Exigir(negada && await Estado("hotel", "V7") == "reservado"
               && await Estado("caixa", "V7") == "ausente", "fronteira aberta");
    }
}
```

Use um dos dois pares de comandos, o de `montar` ou o de `./m`. O segundo de cada par deve encerrar com 42. Para conferir tudo de uma vez, use só a última linha com `validar`. Ela termina na recuperação. Essa escolha vale também nos próximos capítulos.

```bash
docker compose run --rm -T dev bash montar 02 aula
docker compose run --rm -T dev bash montar 02 erro

./m aula 02
./m erro 02
docker compose run --rm -T dev bash validar 02
```

`acesso cruzado negado=True` mostra que o caixa recebeu uma rejeição do banco. A contraprova entrega a mesma tarefa ao administrador e permite a alteração. Observe a diferença entre duas afirmações. O caixa ainda não recebeu pagamento para V7 e a pousada já reservou V7. As duas podem ser verdadeiras no mesmo instante.

Confira a separação com uma sessão administrativa de inspeção. Depois de `./m erro 02`, o administrador já deixou o quarto `livre`. Consulte agora e repita as consultas depois de `./m aula 02`. Na execução correta o hotel mostra `reservado`. Quem escolheu `validar 02` já está nesse ponto. O caixa fica sem registro nos dois casos.

```bash
docker compose exec -T db psql -U postgres -d viagens -v ON_ERROR_STOP=1 -c 'SELECT * FROM hotel.mov'
./m sql -c 'SELECT * FROM hotel.mov'
./m sql -c 'SELECT * FROM caixa.mov'
```

## Por que manter um programa só por enquanto?

Um esquema separado no mesmo servidor permite testar privilégios sem adquirir os problemas de uma comunicação remota. Ainda dividimos manutenção, armazenamento e processo da aplicação. Na rede de treino, a autenticação de confiança permite abrir conexões com qualquer papel. Em produção restrinja credenciais, separe interfaces de cada módulo e mantenha a conta de preparação fora do caminho de atendimento. Um nome de papel recebido do cliente jamais deve escolher a conexão.

Uma loja quer liberar estoque quando uma compra vence. O caixa pode simplesmente somar uma unidade no saldo? Peça ao estoque para liberar a reserva identificada. O estoque sabe se a unidade já foi expedida ou se aquele pedido já foi atendido. No próximo exercício a pousada passará a oferecer uma porta própria para esse tipo de decisão.

---

[O pacote que faltou no balcão](01%20-%20O%20pacote%20que%20faltou%20no%20balc%C3%A3o.md) · [Sumário](Sum%C3%A1rio.md) · [A primeira porta para fora](03%20-%20A%20primeira%20porta%20para%20fora.md)
