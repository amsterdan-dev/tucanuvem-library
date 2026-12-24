static partial class Viagem
{
    static async Task ReservarEAnunciar(bool parar = false)
    {
        await using var db = await Abrir("hotel");
        await using var tx = await db.BeginTransactionAsync();
        await Alterar(db, "INSERT INTO mov VALUES ('V7','reservado')");
        await Alterar(db, "INSERT INTO saida VALUES ('V7',false)");
        if (parar) return;
        await tx.CommitAsync();
    }

    public static async Task Aula09(bool erro, string[] args)
    {
        await Preparar();
        await using (var teste = await Abrir("hotel"))
        {
            await Alterar(teste, "CREATE TABLE IF NOT EXISTS saida(id text PRIMARY KEY, enviado bool); TRUNCATE saida");
            await ReservarEAnunciar(parar: true);
            if (await Estado("hotel","V7") != "ausente" ||
                await Valor(teste,"SELECT count(*) FROM saida") is not 0L)
                throw new Exception("interrupção deixou parte da reserva");
        }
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
            uint avisos = await c.MessageCountAsync(fila);
            if (avisos != 2) throw new Exception("quantidade de avisos antes do consumo");
            int efeitos = 0;
            for (int n = 0; n < 2; n++)
            {
                var aviso = await c.BasicGetAsync(fila, false) ?? throw new Exception("sem aviso");
                string id = Encoding.UTF8.GetString(aviso.Body.Span);
                if (id != "V7") throw new Exception("aviso de outra viagem");
                if (await Iniciar("onibus", erro ? id + n : id, "emitida")) efeitos++;
                await c.BasicAckAsync(aviso.DeliveryTag, false);
            }
            if (await c.MessageCountAsync(fila) != 0) throw new Exception("aviso ainda na fila");
            Console.WriteLine($"avisos={avisos} efeitos={efeitos}");
            if (erro && (efeitos != 2 || await Estado("onibus","V7") != "ausente" ||
                         await Estado("onibus","V70") != "emitida" || await Estado("onibus","V71") != "emitida"))
                throw new Exception("controle das emissões");
            Exigir(efeitos == 1 && await Estado("onibus", "V7") == "emitida", "duas emissões");
        });
    }
}
