# 14. Uma volta sem perder as correções

À tarde a atendente completa o nome do mercado. Pouco depois, o responsável pela coleção pede a volta da busca anterior para investigar uma reclamação. Joana já saiu com a foto. Quem entra agora precisa ver “Mercado Municipal”, mesmo que a equipe mude a busca de volta.

## Decida antes de mexer na placa

Desenhe quatro colunas com a fonte, a antiga, a nova e o endereço ativo. Depois da troca, as primeiras três estão na revisão 5 e o endereço aponta para a nova. Chega a revisão 6. A fonte e a nova avançam. Qual operação ainda é proibida?

![Depois da revisão 6 a volta depende da conferência da antiga. Se estiver atrasada, a nova segue ativa e a antiga recebe a correção antes de nova tentativa.](imagens/retorno.png)

Em `aulas/14.cs` acrescente o nome na origem e replique a mudança. Na variante defeituosa, interrompa uma das entregas. Programe a recusa do retorno quando faltar a atualização. Queremos que o exercício acuse a operação incompleta preservando o endereço saudável.

```csharp
static partial class Acervo
{
    public static async Task Aula14(bool erro, string[] args)
    {
        await using var db = await Abrir();
        await Preparar(db);
        await Trocar(Ligar("antiga"));
        Exigir(await Igual(db, "nova"), "cópia divergente");
        await Trocar(Soltar("antiga"), Ligar("nova"));
        await Registrar(db, 6, bairro[1] with { titulo = "Mercado Municipal" });
        await Copiar(db, "nova", 5, 6);
        if (!erro) await Copiar(db, "antiga", 5, 6);
        bool pronta = await Igual(db, "antiga");
        if (pronta) await Trocar(Soltar("nova"), Ligar("antiga"));
        var rota = await Consultar();
        var ok = await Igual(db, "consulta") && await Igual(db, "nova");
        Console.WriteLine($"retorno autorizado={pronta} aponta={rota} confere={ok}");
        Exigir(pronta && rota == "antiga" && ok, "reverter com a edição da tarde");
    }
}
```

```bash
docker compose run --rm -T dev bash montar 14 aula
docker compose run --rm -T dev bash montar 14 erro

./m aula 14
./m erro 14
docker compose run --rm -T dev bash validar 14
```

## Investigue o bloqueio

Execute `./m erro 14` e consulte pelos dois caminhos. Use o endereço interno do próprio serviço.

```bash
docker compose exec -T busca curl -fsS http://127.0.0.1:9200/antiga/_doc/F-02
docker compose exec -T busca curl -fsS http://127.0.0.1:9200/consulta/_doc/F-02
./m aula 14
docker compose exec -T busca curl -fsS http://127.0.0.1:9200/_alias/consulta
docker compose exec -T busca curl -fsS http://127.0.0.1:9200/consulta/_doc/F-02
```

Na falha, `aponta=nova confere=True` significa que o público continua vendo a correção. Faltou preparar o retorno. A aula normal reconstitui o cenário, inclui a entrega que faltava e termina com `aponta=antiga confere=True`. Confira o título e a versão 6 na rota pública da bancada.

## Planeje um incidente fora da bancada

Nosso escritor não grava entre a comparação e a troca. Em serviço, coordene essa janela com os escritores ou mantenha a alimentação das duas gerações e uma barreira verificável. Registre a última revisão confirmada por destino. Se o formato antigo não puder representar uma correção nova, suspenda a volta até resolver a incompatibilidade. Uma segunda cópia desatualizada oferece uma falsa sensação de proteção.

Para concluir, anote a diferença entre duas promessas. Preservamos o conteúdo das fichas. Ao voltar, também recuperamos as limitações linguísticas da versão anterior. Repita a avaliação do capítulo 11 se quiser mostrar à atendente exatamente qual pedido volta a ser difícil. O relato do incidente precisa mencionar ambos os efeitos.

```bash
docker compose run --rm -T dev bash validar
docker compose down
```

A validação completa recria os cenários. Para retirar também os volumes da sua bancada descartável, confira o projeto escolhido com `docker compose ps -a` antes de usar `docker compose down --volumes`. Guarde suas alterações na pasta do editor.

---

[Trocar o índice de portas abertas](13%20-%20Trocar%20o%20%C3%ADndice%20de%20portas%20abertas.md) · [Sumário](Sum%C3%A1rio.md)
