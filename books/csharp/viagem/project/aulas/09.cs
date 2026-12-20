static partial class Viagem
{
    static async Task ReservarEAnunciar()
    {
        await using var db = await Abrir("hotel");
        await Alterar(db, "CREATE TABLE IF NOT EXISTS saida(id text PRIMARY KEY, enviado bool); TRUNCATE saida");
        await using var tx = await db.BeginTransactionAsync();
        await Alterar(db, "INSERT INTO mov VALUES ('V7','reservado')");
        await Alterar(db, "INSERT INTO saida VALUES ('V7',false)");
        await tx.CommitAsync();
    }

    public static async Task Aula09(bool erro, string[] args)
    {
        await Preparar();
        await ReservarEAnunciar();
        const string fila = "viagem.saida";
        await Trocar(fila, async c =>
        {
            await using var db = await Abrir("hotel");
            await using var observador = await Abrir("hotel");
            async Task Conferir(bool enviado)
            {
                if (await Valor(observador, "SELECT estado FROM mov WHERE id='V7'") is not "reservado")
                    throw new Exception("aviso sem reserva");
                var marca = await Valor(observador, "SELECT enviado FROM saida WHERE id='V7'");
                var pendentes = await Valor(observador, "SELECT count(*) FROM saida WHERE NOT enviado");
                if (marca is not bool atual || atual != enviado || (long)pendentes! != (enviado ? 0L : 1L))
                    throw new Exception("saída inconsistente");
            }
            await Conferir(false);
            for (int turno = 1; turno <= 2; turno++)
            {
                var id = (string)(await Valor(db, "SELECT id FROM saida WHERE NOT enviado"))!;
                await Enviar(c, fila, id);
                if (turno == 1) { await Conferir(false); continue; }
                if (await Alterar(db, "UPDATE saida SET enviado=true WHERE id=$1 AND NOT enviado", id) != 1)
                    throw new Exception("sem baixa");
                await Conferir(true);
            }
            int efeitos = 0;
            for (int n = 0; n < 2; n++)
            {
                var aviso = await c.BasicGetAsync(fila, false) ?? throw new Exception("sem aviso");
                string id = Encoding.UTF8.GetString(aviso.Body.Span);
                if (await Iniciar("onibus", erro ? id + n : id, "emitida")) efeitos++;
                await c.BasicAckAsync(aviso.DeliveryTag, false);
            }
            Console.WriteLine($"avisos=2 efeitos={efeitos}");
            Exigir(efeitos == 1 && await Estado("onibus", "V7") == "emitida", "duas emissões");
        });
    }
}
