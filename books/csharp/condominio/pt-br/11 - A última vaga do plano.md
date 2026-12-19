# 11. A última vaga do plano

O plano da Ipê inclui três pessoas. Duas já usam o sistema. Em balcões diferentes, Lia e outra gerente tentam convidar mais uma pessoa cada uma. As duas telas dizem que há uma vaga. Qual informação está errada?

Nenhuma, no momento da consulta. O erro seria transformar a informação da tela em uma promessa de reserva. Vamos colocar as duas operações exatamente entre ler a quantidade e ocupar a vaga.

## Separe contrato, vigência e consumo

O plano descreve o produto oferecido. A assinatura registra a relação daquela empresa com o plano e se ela pode usar o serviço agora. A cota é o limite que a operação consome. Vamos guardar uma fotografia do limite contratado na assinatura. Uma alteração futura no catálogo pode exigir que contratos antigos continuem com a condição original.

A Maré tem oito vagas e nenhuma utilizada. Sua assinatura está suspensa. Mesmo uma solução que nunca exceda o limite pode permitir um convite indevido se olhar apenas para a quantidade.

![Dois balcões leem duas vagas utilizadas. O primeiro confirma a terceira. O banco reavalia a condição da segunda mudança e não altera nenhuma linha.](imagens/vagas.png)

## Dê a última palavra à gravação

Abra `aulas/11.cs`. A conta recebe permissão para atualizar apenas a coluna de uso. A política limita as linhas. Cada operação abre uma conexão, lê a situação e espera as outras duas chegarem à barreira. A espera bloqueante serve para organizar um teste curto. Não coloque essa espera no caminho de atendimento de uma API.

```csharp
static partial class Condominio
{
    static async Task Planos()
    {
        await using var db = await Abrir("postgres");
        await Alterar(db, """
            CREATE TABLE IF NOT EXISTS assinaturas(
                empresa text PRIMARY KEY, plano text, ativa bool, limite int, usadas int);
            TRUNCATE assinaturas;
            INSERT INTO assinaturas VALUES ('ipe','Básico',true,3,2),('mare','Equipe',false,8,0);
            ALTER TABLE assinaturas ENABLE ROW LEVEL SECURITY;
            DROP POLICY IF EXISTS titular ON assinaturas;
            CREATE POLICY titular ON assinaturas TO atendente
                USING (empresa = current_setting('app.empresa',true));
            GRANT SELECT,UPDATE(usadas) ON assinaturas TO atendente
            """);
    }

    static async Task<bool> Reservar(string empresa, Barrier ponto, bool erro)
    {
        await using var db = await Abrir();
        await using var tx = await db.BeginTransactionAsync();
        await Definir(db, empresa);
        bool cabe = (bool)(await Valor(db, "SELECT ativa AND usadas < limite FROM assinaturas"))!;
        if (!ponto.SignalAndWait(TimeSpan.FromSeconds(10))) throw new TimeoutException();
        int linhas = cabe ? await Alterar(db, erro
            ? "UPDATE assinaturas SET usadas=usadas+1"
            : "UPDATE assinaturas SET usadas=usadas+1 WHERE ativa AND usadas < limite") : 0;
        await tx.CommitAsync();
        return linhas == 1;
    }

    public static async Task Aula11(bool erro, string[] args)
    {
        await Preparar();
        await Planos();
        using var ponto = new Barrier(3);
        var resultados = await Task.WhenAll(new[] { "ipe", "ipe", "mare" }
            .Select(e => Task.Run(() => Reservar(e, ponto, erro))));
        await using var admin = await Abrir("postgres");
        var uso = (int)(await Valor(admin, "SELECT usadas FROM assinaturas WHERE empresa='ipe'"))!;
        Console.WriteLine($"aceitas={resultados.Count(x => x)} usadas={uso} suspensa={resultados[2]}");
        Exigir(resultados.Count(x => x) == 1 && !resultados[2] && uso == 3, "cota excedida");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 11 aula
docker compose run --rm -T dev bash montar 11 erro

./m aula 11
./m erro 11
docker compose run --rm -T dev bash validar 11
```

Na execução correta, `aceitas=1 usadas=3 suspensa=False`. A posição final em `resultados` corresponde ao terceiro pedido, mesmo que termine primeiro. Na versão defeituosa, as duas operações da Ipê incrementam o valor atual. O total chega a quatro. Somar no próprio banco evita perder um incremento, mas ainda precisamos testar se esse incremento é permitido.

Com [Read Committed no PostgreSQL](https://www.postgresql.org/docs/18/transaction-iso.html), se outra transação tiver modificado a linha, a segunda atualização pode esperar a primeira terminar. Depois de uma confirmação, a condição é reavaliada sobre a versão atualizada. Quando `usadas` chega a 3, a segunda operação afeta zero linhas. A leitura anterior só ajudou a construir a disputa. O caminho simples pode tentar diretamente a atualização condicionada.

## A vaga e a pessoa precisam andar juntas

O exemplo termina na reserva. Em um fluxo real, grave a inclusão do membro na mesma transação. Se houver um convite repetido, use uma identidade estável para a solicitação e uma restrição de unicidade adequada. A reserva de uma pessoa que já entrou não deveria consumir uma vaga adicional. Uma restrição de integridade para limites válidos também reduz o dano de operações administrativas erradas.

Como trataria a mudança de um plano de oito para três com quatro pessoas ativas? Bloquear novas entradas preserva o histórico e permite negociar a redução. Rejeitar a troca até que o administrador escolha quem sai é outra política. Anote a decisão antes de escrever a restrição. Uma condição que proíbe qualquer excesso impediria a primeira política de representar o período de ajuste.

---

[Um trabalho para depois do expediente](10%20-%20Um%20trabalho%20para%20depois%20do%20expediente.md) · [Sumário](Sum%C3%A1rio.md) · [Uma nova empresa e duas versões do banco](12%20-%20Uma%20nova%20empresa%20e%20duas%20vers%C3%B5es%20do%20banco.md)
