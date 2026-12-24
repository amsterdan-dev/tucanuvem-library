# 15. A despedida sem apagar a vizinha

A Ipê decide sair do serviço. A tela mostra “nenhum registro encontrado”. Rui liga da Maré perguntando se pode continuar trabalhando. Ao mesmo tempo, uma tarefa da semana passada acorda para separar o recibo da Ipê.

Em vez de começar pelo comando de exclusão, desenhe o caminho de volta de uma ficha. Quais lugares poderiam fazê-la aparecer novamente?

## Reconstrua o mapa da saída

| Local | Ação na bancada | Como detectar uma sobra |
| --- | --- | --- |
| Equipe e fila | Remover os vínculos e avançar a geração | Tentar executar o bilhete antigo |
| Banco | Encerrar as fichas com a conta limitada | Consultar as duas oficinas |
| Memória | Retirar a entrada da versão conhecida | Buscar diretamente pela chave |
| Volume local | Retirar o recibo e a cópia de trabalho | Conferir os caminhos das duas empresas |

Nosso caso controla uma entrada, um recibo e uma cópia de trabalho possível por oficina. Em um sistema com várias versões, o inventário teria de enumerar as referências mantidas. Uma geração nova invalida leituras futuras. Isso, sozinho, não remove os bytes existentes.

## Torne a falha visível fora do banco

Em `aulas/15.cs` recrie a bancada, aqueça a memória para ambas e guarde um bilhete autorizado antes da saída. Desative a equipe no cenário e só depois apague os dados. A ordem importa. Se o acesso continuasse aberto, uma nova solicitação poderia preencher a memória enquanto a limpeza está em andamento.

```csharp
using Microsoft.Extensions.Caching.Memory;

static partial class Condominio
{
    public static async Task Aula15(bool erro, string[] args)
    {
        await Bancada();
        await Exportar("ipe");
        await Exportar("mare");
        var vizinha = Path.Combine(Pasta("mare"), "copia.json");
        var bytes = await File.ReadAllBytesAsync(vizinha);
        using var memoria = new MemoryCache(new MemoryCacheOptions());
        foreach (var f in Iniciais) Ler(memoria, f, 1);
        var pendente = new Ordem("ipe", "lia", 7, 1);
        var ativos = Equipe.ToList();
        ativos.RemoveAll(v => v.Empresa == "ipe");
        var pasta = Pasta("ipe");
        await using var db = await Abrir();
        await using (var tx = await db.BeginTransactionAsync())
        {
            await Travar(db, "ipe");
            await Alterar(db, "DELETE FROM fichas WHERE empresa=$1", "ipe");
            await tx.CommitAsync();
        }
        if (!erro)
        {
            memoria.Remove(new Chave("ipe", 7, 1));
            File.Delete(Path.Combine(pasta, "recibo.txt"));
            File.Delete(Path.Combine(pasta, "copia.json"));
        }
        bool cache = memoria.TryGetValue(new Chave("ipe", 7, 1), out _);
        bool recibo = File.Exists(Path.Combine(pasta, "recibo.txt"));
        bool arquivo = File.Exists(Path.Combine(pasta, "copia.json"));
        bool restou = cache || recibo || arquivo;
        if (erro && !(cache && recibo && arquivo)) throw new Exception("controle dos resíduos");
        Console.WriteLine($"resíduo={restou} ordem antiga={Vigente(pendente, ativos, 2)}");
        Exigir(Vigente(pendente, Equipe, 1) && !Vigente(pendente, ativos, 1) && !Vigente(pendente, Equipe, 2) &&
               await Consultar("ipe") is null && (await Consultar("mare"))?.Ficha == Iniciais[1] &&
               memoria.TryGetValue(new Chave("mare", 7, 1), out Ficha? guardada) && guardada == Iniciais[1] &&
               File.Exists(vizinha) && Enumerable.SequenceEqual(bytes, await File.ReadAllBytesAsync(vizinha)) &&
               Enumerable.SequenceEqual(Recibo(Iniciais[1]),
                   await File.ReadAllBytesAsync(Path.Combine(Pasta("mare"), "recibo.txt"))),
               "estado após desligamento");
        Exigir(!restou, "resíduo após saída");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 15 aula
docker compose run --rm -T dev bash montar 15 erro

./m aula 15
./m erro 15
docker compose run --rm -T dev bash validar 15
```

`resíduo=False ordem antiga=False` é o resultado esperado. Na contraprova, o banco já não contém a ficha, mas a entrada e o recibo continuam acessíveis ao processo. A asserção consulta inclusive a situação em que Lia volta a integrar a equipe em outra geração. O pedido antigo continua inválido. Localize no teste a leitura positiva da Maré. Uma limpeza que atingisse o volume de ambas estaria errada mesmo que o primeiro indicador parecesse ótimo.

Primeiro mantenha a geração 1 e retire só o vínculo. Depois devolva o vínculo e avance a geração. Se variar os dois ao mesmo tempo, uma única barreira funcionando esconde a outra com defeito. Faça também a prova inversa na Maré. Um recibo vazio ainda existe, por isso lemos seus bytes.

## Dê um estado à limpeza interrompida

Para ensaiar também em volume novo, abra outro Bash na pasta de estudo. Preserve o terminal anterior. No novo, repita o bloco que começa em `sufixo=` da aula 1 para gerar outro nome, construir e subir a bancada. Execute aqui `docker compose run --rm -T dev bash validar 15`. Ao terminar confira o nome com `echo "$COMPOSE_PROJECT_NAME"`, use `./m down` e retome o primeiro terminal. Os volumes são conservados. Se nunca criamos `copia.json`, encontrar a pasta sem esse arquivo provaria a limpeza? Exportamos as duas oficinas no início. No final, a cópia da Ipê deve ter desaparecido e a da Maré precisa manter todos os bytes. Como desafio, retire só o `File.Delete` da cópia, deixe as outras remoções no lugar e rode `./m aula 15`. Espere `resíduo=True` e `FALHA 15 resíduo após saída`. Restaure a linha e repita o comando. Confira primeiro as ordens, o banco, a ficha em memória e os arquivos da Maré. Uma divergência aqui provoca “estado após desligamento”. Apenas a permanência dos três resíduos da Ipê satisfaz o defeito planejado.

A demonstração simula desativação na memória e executa a limpeza sequencialmente. Uma operação durável precisa registrar que a empresa está em saída, retirar a autorização para novos trabalhos, aguardar ou cancelar os que estão executando e guardar o resultado de cada etapa. Se o processo cair depois do banco e antes do arquivo, a próxima execução precisa reencontrar a tarefa. Registre os endereços necessários antes de apagar a própria fonte desse inventário.

Uma cópia de segurança compartilhada, mantida fora deste volume, exige tratamento próprio. Documente prazos, responsabilidades e restrições de acesso. Ao recuperar uma cópia anterior à saída, reaplique os desligamentos antes de reabrir o sistema. Uma exportação que já foi entregue a outra organização não desaparece quando retiramos nossa cópia de trabalho.

Imagine um aluno que sai de um curso mas permanece em outro da mesma escola. Apagar a conta global seria correto? Comece pelo vínculo encerrado. Descubra quais dados pertencem ao curso, quais são compartilhados e quais operações permanecem legítimas. A pergunta do primeiro capítulo continua útil até a despedida.

---

[Devolver os dados à loja certa](14%20-%20Devolver%20os%20dados%20%C3%A0%20loja%20certa.md) · [Sumário](Sum%C3%A1rio.md) · [Um plantão com as duas portas abertas](16%20-%20Um%20plant%C3%A3o%20com%20as%20duas%20portas%20abertas.md)
