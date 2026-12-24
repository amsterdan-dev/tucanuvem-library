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
