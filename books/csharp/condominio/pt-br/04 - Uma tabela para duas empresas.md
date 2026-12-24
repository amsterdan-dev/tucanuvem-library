# 4. Uma tabela para duas empresas

Rui abre a ficha 7 pela busca rápida e recebe Revisão. Depois baixa a lista de serviços do dia. Na segunda linha aparece Pintura. A tela dessa ficha estava correta. Por que confiar nela foi insuficiente?

Cada caminho até a tabela ganhou sua própria consulta. A equipe escreveu a restrição da empresa na busca e esqueceu de repeti-la na lista. Vamos fazer a consulta nascer com essa condição e depois medir exatamente onde a proteção termina.

## Desenhe primeiro a chave no papel

Para duas linhas com o número 7, uma chave primária apenas em `numero` recusaria o segundo cadastro. Um número gerado para o sistema inteiro evitaria a colisão física, mas ainda precisaríamos preservar o número reconhecido pela oficina. A dupla `(empresa, numero)` resolve as duas necessidades aqui. Se criarmos uma tabela de serviços relacionados, uma chave estrangeira com os dois campos também impedirá que uma relação atravesse oficinas.

No arquivo `aulas/04.cs`, leia primeiro a classe `Oficina`. O [provedor Npgsql](https://www.npgsql.org/efcore/) traduz a consulta do Entity Framework Core para PostgreSQL. `HasKey` diz ao EF o que identifica uma ficha. `HasQueryFilter` acrescenta uma condição para as consultas dessa entidade. A referência a `Empresa` aponta para a instância de contexto que está executando a consulta. O modelo pode ser reutilizado com outras instâncias.

```csharp
static partial class Condominio
{
    static async Task Preparar()
    {
        await using var admin = await Abrir("postgres");
        await Alterar(admin, """
            DO $$
            BEGIN
                IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = 'atendente') THEN
                    CREATE ROLE atendente LOGIN NOSUPERUSER NOBYPASSRLS;
                END IF;
            END $$;
            CREATE TABLE IF NOT EXISTS fichas(
                empresa text NOT NULL, numero int NOT NULL, servico text NOT NULL,
                PRIMARY KEY (empresa,numero)
            );
            ALTER TABLE fichas ENABLE ROW LEVEL SECURITY;
            ALTER TABLE fichas FORCE ROW LEVEL SECURITY;
            DROP POLICY IF EXISTS fronteira ON fichas;
            CREATE POLICY fronteira ON fichas TO atendente
                USING (empresa = nullif(current_setting('app.empresa',true),''))
                WITH CHECK (empresa = nullif(current_setting('app.empresa',true),''));
            GRANT USAGE ON SCHEMA public TO atendente;
            GRANT SELECT, INSERT, UPDATE, DELETE ON fichas TO atendente;
            TRUNCATE fichas;
            INSERT INTO fichas VALUES ('ipe',7,'Pintura'),('mare',7,'Revisão');
            """);
    }

    sealed class Oficina(NpgsqlConnection db, string empresa) : DbContext
    {
        public string Empresa { get; } = empresa;
        public DbSet<Ficha> Fichas => Set<Ficha>();
        protected override void OnConfiguring(DbContextOptionsBuilder op) => op.UseNpgsql(db);
        protected override void OnModelCreating(ModelBuilder m)
        {
            var f = m.Entity<Ficha>();
            f.ToTable("fichas");
            f.HasKey(x => new { x.Empresa, x.Numero });
            f.Property(x => x.Empresa).HasColumnName("empresa");
            f.Property(x => x.Numero).HasColumnName("numero");
            f.Property(x => x.Servico).HasColumnName("servico");
            f.HasQueryFilter(x => x.Empresa == Empresa);
        }
    }

    public static async Task Aula04(bool erro, string[] args)
    {
        await Preparar();
        // Conta administrativa só para isolar a ação do filtro nesta prova.
        await using var testemunha = await Abrir("postgres");
        foreach (var esperado in Iniciais)
        {
            await using var ctx = new Oficina(testemunha, esperado.Empresa);
            var consulta = ctx.Fichas.AsNoTracking();
            if (erro) consulta = consulta.IgnoreQueryFilters();
            var fichas = await consulta.Where(f => f.Numero == 7).ToListAsync();
            Console.WriteLine($"{esperado.Empresa} linhas={fichas.Count}");
            if (erro && !fichas.OrderBy(f => f.Empresa).SequenceEqual(Iniciais))
                throw new Exception("controle das duas oficinas");
            Exigir(fichas.SequenceEqual([esperado]), "filtro removido");
        }
    }
}
```

Agora volte a `Preparar`. É a montagem repetível da bancada. Ela cria uma conta de serviço, recria a regra de acesso e repõe os dois registros. `TRUNCATE` apaga todas as fichas desse laboratório. Execute o exemplo somente no banco descartável do projeto. No capítulo seguinte você vai abrir a regra do banco em partes.

## Separe as causas

Temos dois mecanismos capazes de produzir uma linha. Para medir o primeiro, passamos deliberadamente ao contexto uma conexão de superusuário que enxerga as duas. Esse privilégio fica restrito ao ensaio. Se testássemos os dois mecanismos juntos e retirássemos um, o outro poderia esconder o defeito.

```bash
docker compose run --rm -T dev bash montar 04 aula
docker compose run --rm -T dev bash montar 04 erro

./m aula 04
./m erro 04
docker compose run --rm -T dev bash validar 04
```

Procure `ipe linhas=1` e `mare linhas=1`. Os dois contextos consultam o mesmo número e a mesma conexão. Cada vez uma oficina diferente aparece. Com `IgnoreQueryFilters` a primeira contagem já é 2. O método de teste para ali. Para ver a condição que foi retirada, insira `Console.WriteLine(consulta.Where(f => f.Numero == 7).ToQueryString());` antes de executar a consulta. Compare os predicados nas duas execuções. Evite registrar identificadores de clientes em logs compartilhados.

## O que a consulta ainda deixa aberto

Um filtro automático poupa repetição ao consultar. Inserir uma entidade com a empresa errada é outro problema. Um programa separado também pode acessar a tabela sem passar pelo EF. As [limitações dos filtros globais](https://learn.microsoft.com/en-us/ef/core/querying/filters) ajudam a investigar outras surpresas, entre elas a perda de linhas quando uma relação obrigatória introduz uma junção interna.

Em uma agenda, a recepção deseja ocultar horários cancelados e continuar vendo só sua clínica. Se o supervisor pedir os cancelados, o que pode sair? Apenas a condição sobre cancelamento. No EF Core 10 dê nomes distintos aos filtros e desabilite seletivamente o de cancelamento. Escreva o caso com duas clínicas que cancelaram horários no mesmo dia. Uma lista vazia na outra clínica esconderia uma remoção ampla demais.

---

[A permissão que vale só em uma loja](03%20-%20A%20permiss%C3%A3o%20que%20vale%20s%C3%B3%20em%20uma%20loja.md) · [Sumário](Sum%C3%A1rio.md) · [Quando alguém esquece o filtro](05%20-%20Quando%20algu%C3%A9m%20esquece%20o%20filtro.md)
