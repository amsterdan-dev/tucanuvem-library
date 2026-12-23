# 7. O turno que já fechou

Bia conseguiu o último crachá do turno da noite. A coordenadora encerrou as inscrições às seis. Às seis e um o importador de planilhas acrescentou Joana. A tela tinha desabilitado o botão corretamente. Como uma inscrição atravessou a porta fechada?

Imagine a correção mais rápida. Antes de inserir, a API consulta se o turno está aberto. O importador precisaria lembrar de fazer a mesma consulta. Mesmo que lembre, a coordenadora pode fechar o turno entre o `SELECT` e o `INSERT`. Temos dois problemas diferentes, o alcance da regra e a janela em que a resposta perde a validade.

Continue na pasta dos capítulos anteriores. Se parou os serviços, use `./m up`. Com banco novo, faça primeiro `./m inscricao nova` para instalar `presenca` e `recibo`. Os dados são os da bancada da feira.

## Descreva a mudança permitida

Considere duas listas idênticas com o turno fechado e Bia inscrita. Na primeira, Bia entrou às 17h59. Na segunda, às 18h01. A imagem final basta para julgar as duas?

| Garantia | Quando conferir | Instrumento |
| --- | --- | --- |
| Cada turno tem identidade | Ao criar o turno | Chave primária |
| Toda presença aponta para um turno existente | Ao associar os registros | Chave estrangeira |
| Ninguém entra depois do encerramento | Na tentativa de inscrever ou mudar a identificação | Gatilho que consulta o turno |
| Quem entrou a tempo pode sair | Ao dar baixa | Atualização de `ativa` sem refazer a inscrição |

Uma chave estrangeira para o par “nome, aberto” com o valor verdadeiro fixo na presença impediria o encerramento enquanto houvesse alguém inscrito. Seria outra regra. E um `CHECK` não é o lugar para uma consulta a outra tabela. O PostgreSQL espera que a condição da linha permaneça válida sem reavaliá-la a cada mudança externa. Compare as [restrições do PostgreSQL 18](https://www.postgresql.org/docs/18/ddl-constraints.html).

## Migre os dados que já existem

Na feira real, conferiríamos a lista de turnos com a coordenação. Aqui confiamos nos identificadores produzidos pelos capítulos anteriores. Importamos os distintos e cadastramos também os turnos reservados para os próximos exercícios. Um erro de digitação nos dados antigos viraria um turno oficial, um bom motivo para revisar a origem antes de usar a estratégia fora da bancada.

**Arquivo `db/turnos.sql`**

```sql
CREATE TABLE IF NOT EXISTS turno (
    nome text PRIMARY KEY,
    aberto boolean NOT NULL DEFAULT true
);

INSERT INTO turno (nome)
SELECT DISTINCT turno FROM presenca
ON CONFLICT DO NOTHING;
INSERT INTO turno (nome) VALUES
    ('manha'), ('tarde'), ('oficina'), ('leitura'), ('portao'), ('entrada'),
    ('noite'), ('sala'), ('mesa'), ('norte'), ('sul'), ('lote'), ('caixa'),
    ('memoria'), ('final')
ON CONFLICT DO NOTHING;

DO $$
BEGIN
    IF NOT EXISTS (SELECT FROM pg_constraint
                   WHERE conrelid = 'presenca'::regclass AND conname = 'fk_turno') THEN
        ALTER TABLE presenca ADD CONSTRAINT fk_turno
            FOREIGN KEY (turno) REFERENCES turno (nome);
    END IF;
END $$;

CREATE OR REPLACE FUNCTION conferir_turno() RETURNS trigger
LANGUAGE plpgsql AS $$
DECLARE aceita boolean;
BEGIN
    SELECT aberto INTO aceita FROM turno WHERE nome = NEW.turno FOR SHARE;
    IF NOT FOUND THEN
        RAISE EXCEPTION 'Turno não encontrado para a inscrição'
            USING ERRCODE = '23503', CONSTRAINT = 'turno_ausente';
    END IF;
    IF aceita IS FALSE THEN
        RAISE EXCEPTION 'Inscrições encerradas'
            USING ERRCODE = '23514', CONSTRAINT = 'turno_aberto';
    END IF;
    RETURN NEW;
END $$;

CREATE OR REPLACE TRIGGER inscricao_aberta
BEFORE INSERT OR UPDATE OF turno, pessoa ON presenca
FOR EACH ROW EXECUTE FUNCTION conferir_turno();
```

`ON CONFLICT DO NOTHING` conserva uma linha existente, inclusive se estiver fechada. O bloco `DO` verifica se a restrição já existe nessa tabela. Criar a chave estrangeira depois de preencher o cadastro permite validar as linhas antigas. Esta migração é repetível para este esquema conhecido e um executor por vez. Em um serviço, versionaríamos o script, avaliaríamos o bloqueio em tabelas grandes e o aplicaríamos separadamente da rotina de inscrição.

O [gatilho](https://www.postgresql.org/docs/18/sql-createtrigger.html) roda antes de cada linha. `NEW` traz o par proposto. O `SELECT` ajusta `FOUND` conforme encontra ou não a linha. Quando o turno ainda não está visível, o gatilho já devolve `23503` com o nome `turno_ausente`. A chave estrangeira `fk_turno` continua protegendo a referência. Sozinha ela só exige que exista um turno quando conferir a relação. Entre a leitura e essa conferência outra sessão pode confirmar a criação de um turno fechado. No capítulo 10 vamos manter a criação aberta e conferir se o gatilho já impede a primeira inscrição, sem aguardar a confirmação do turno. Um turno fechado gera `23514` com um nome que escolhemos para diferenciar a causa do motivo vazio do recibo.

Por que `FOR SHARE`? Duas inscrições podem ler o mesmo turno juntas. Fechá-lo exige uma atualização incompatível com a trava compartilhada, mantida até o fim da transação. Se o fechamento já estiver em curso, em `Read Committed` a consulta espera e verifica a versão que prevaleceu. Quem adquire a trava primeiro importa. O simples horário em que o usuário clicou não estabelece a ordem no banco.

## Faça uma alteração pequena no projeto

**Em `Escala/Escala.csproj`, substitua**

```xml
    <None Include="../db/tabelas.sql" Link="tabelas.sql" CopyToOutputDirectory="PreserveNewest" />
```

**Por**

```xml
    <None Include="../db/*.sql" Link="%(Filename)%(Extension)" CopyToOutputDirectory="PreserveNewest" />
```

O curinga copia os scripts da pasta com seus nomes e extensões. Copiar um arquivo não o executa. `inicio.sql` continua sendo tarefa de inicialização do servidor. Vamos passar a `Migrar` apenas nomes constantes do programa. Não deixe um pedido HTTP escolher um caminho em disco.

**Arquivo `Escala/Turnos.cs`**

```csharp
using Npgsql;

static class Turnos
{
    public static async Task Migrar(NpgsqlConnection c, string arquivo)
    {
        string sql = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, arquivo));
        await using var tx = await c.BeginTransactionAsync();
        await Dados.Gravar(c, sql);
        await tx.CommitAsync();
    }

    public static async Task<int> Inscrever(NpgsqlDataSource fonte, string modo)
    {
        await using var c = await fonte.OpenConnectionAsync();
        await Migrar(c, "turnos.sql");
        await Dados.Gravar(c, "DELETE FROM presenca WHERE turno='noite' AND pessoa='Bia'");
        await Dados.Gravar(c, "UPDATE turno SET aberto = ($1 = 'aberto') WHERE nome='noite'", modo);
        string turno = modo == "ausente" ? "fantasma" : "noite";
        string? estado = null, regra = null;
        try
        {
            await Dados.Gravar(c, "INSERT INTO presenca (turno,pessoa) VALUES ($1,'Bia')", turno);
        }
        catch (PostgresException e) when (e.SqlState is "23503" or "23514")
        {
            estado = e.SqlState;
            regra = e.ConstraintName;
            Console.WriteLine($"recusa={e.SqlState} regra={regra}");
        }
        await Dados.Gravar(c, "UPDATE turno SET aberto=false WHERE nome='noite'");
        int total = await Dados.Contar(c, "noite");
        Console.WriteLine($"noite={total}");
        return (modo, estado, regra, total) switch
        {
            ("ausente", "23503", "turno_ausente", 0) => 21,
            ("fechado", "23514", "turno_aberto", 0) => 22,
            ("aberto", null, null, 1) => 0,
            _ => 23
        };
    }
}
```

Observe as fronteiras. A migração inteira pode ser desfeita se um passo falhar. Em seguida, o cenário limpa a inscrição de teste, posiciona a chave de abertura e dispara um comando isolado. Assim podemos inspecionar a recusa e seguir com a auditoria. Em uma transação explícita abortada seria preciso desfazer antes de prosseguir. O capítulo 12 vai explorar justamente essa diferença.

**Em `Escala/Program.cs`, substitua**

```csharp
Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila | repetir gravacao|decisao");
```

**Por**

```csharp
if (args is ["turno", "ausente" or "fechado" or "aberto"])
    return await Turnos.Inscrever(fonte, args[1]);

Console.Error.WriteLine("Uso: acesso papel | inscricao repetir|nova | saida solta|atomica|valida | janelas prever|confirmar|desfazer | cobertura juntas|fila | repetir gravacao|decisao | turno ausente|fechado|aberto");
```

## Experimente as três portas

Anote qual mecanismo deve responder em cada caso. O último teste encerra o turno **depois** do cadastro. Quantas pessoas devem ficar?

```bash
# Máquina A
docker compose run --rm -T dev dotnet run --project Escala -c Release -- turno ausente
echo "$?"
docker compose run --rm -T dev dotnet run --project Escala -c Release -- turno fechado
echo "$?"
docker compose run --rm -T dev dotnet run --project Escala -c Release -- turno aberto
echo "$?"
```

```text
recusa=23503 regra=turno_ausente
noite=0
21
recusa=23514 regra=turno_aberto
noite=0
22
noite=1
0
```

Os dois primeiros retornos registram recusas previstas. Para aceitar uma recusa, precisamos reconhecer o código SQL e o nome da regra juntos. Imagine receber `23514` com `turno_ausente`. Bia ficou de fora, mas o gatilho indicou outro tipo de erro. O 23 denuncia essa combinação inesperada. Se os três aceitarem o cadastro, confira o banco e se a migração chegou a ser executada. A compilação só transporta os scripts.

## Acrescente o atalho e tente pela planilha

**Em `m`, substitua**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | cobertura | repetir | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "init | up | sql | acesso | inscricao | saida | janelas | cobertura | repetir | turno | dotnet | shell | down" ;;
  turno) escala turno "$@" ;;
```

```bash
# Máquina A
./m turno ausente
echo "$?"
./m turno fechado
echo "$?"
./m turno aberto
echo "$?"
```

Cada execução prepara de novo a inscrição de Bia. Deixe `aberto` por último. Agora simule o importador com a mesma conta do programa e sem executar nenhuma condição C#.

```bash
# Máquina A
./m sql -c "SELECT t.nome,t.aberto,p.pessoa FROM turno t LEFT JOIN presenca p ON p.turno=t.nome WHERE t.nome='noite';"
./m sql -c "INSERT INTO presenca(turno,pessoa) VALUES ('noite','Joana Lima');"
echo "$?"
```

A consulta mostra `noite`, `f` e `Bia`. O cliente devolve `Inscrições encerradas` e código 1. Repita a consulta. Joana continua de fora. O 22 era um código da nossa demonstração. O 1 veio do cliente SQL. O banco comunicou a mesma regra aos dois.

## Sua vez

A escola quer corrigir o sobrenome de uma pessoa já inscrita. O gatilho bloqueia essa correção? E se alguém mudar apenas `ativa` de falso para verdadeiro?

### Depois da tentativa

O laboratório usa `pessoa` como identidade. Alterá-la em um turno fechado aciona o gatilho, inclusive quando o valor atribuído é igual ao antigo. Separe o nome de exibição da identidade se quiser autorizar correções cadastrais. Atualizar apenas `ativa` passa por outro caminho. Se reativar for uma nova entrada, será preciso proteger também essa transição. O incidente do importador ficou coberto para novas linhas. Essa prova ainda não descreve todas as mudanças de estado possíveis.

[Voltar ao sumário](Sum%C3%A1rio.md)
