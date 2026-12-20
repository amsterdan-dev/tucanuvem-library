# 1. Duas fichas com o mesmo número

Na oficina Ipê, o cartão número 7 diz “Pintura”. Na Maré, o cartão número 7 diz “Revisão”. A pessoa que atende ao telefone ouve “pode me dizer o que está escrito na ficha 7?”. Há algum erro nos cartões?

Durante anos, as duas oficinas numeraram seus serviços sem consultar uma à outra. Ao reuni-las no mesmo programa, poderíamos mandar uma delas recomeçar a numeração. Isso exigiria corrigir etiquetas, recibos e referências em mensagens antigas. Mais simples é conservar o número local e ensinar o programa a fazer a pergunta que a atendente faria. De qual oficina estamos falando?

## Dê um endereço a cada cartão

| Oficina | Número impresso | Serviço | Endereço completo |
| --- | ---: | --- | --- |
| Ipê | 7 | Pintura | ipe, 7 |
| Maré | 7 | Revisão | mare, 7 |

Os nomes visíveis podem mudar. Usaremos `ipe` e `mare` como identificadores estáveis da bancada. Em um cadastro que permite reutilizar nomes públicos, use identificadores internos que não sejam reciclados. A combinação dos dois campos é uma **chave composta**. O número sozinho tem significado apenas dentro da oficina.

A empresa que fornece o programa cuida das instalações e das atualizações. As oficinas usam o serviço. É uma forma de oferecer software como serviço, ou SaaS. Quando uma mesma solução serve várias organizações e precisa respeitar os limites de cada uma, encontramos o problema de *multi-tenancy*. Chamaremos cada organização atendida de empresa ou oficina. Nas referências em inglês você encontrará a palavra *tenant*. As pessoas que trabalham na oficina são outra coisa. Uma mesma pessoa poderá trabalhar para duas empresas.

## Prepare o ambiente de estudo

Quer escrever também a infraestrutura? Siga a [montagem a partir de uma pasta vazia](Montagem%20A%20-%20O%20apartamento%20que%20aparece%20duas%20vezes.md). Ao voltar, mantenha a pasta que criou e comece no bloco do `export`. O download e a extração a seguir são a alternativa pronta.

Baixe o [projeto de Condomínio](arquivos/condominio.tar.gz) como `condominio.tar.gz` numa pasta vazia e abra o Bash nela. No Windows use o Bash do WSL integrado ao Docker. Precisamos apenas de editor, terminal e Docker com Compose. A construção inicial usa internet para baixar as imagens e as bibliotecas.

```bash
docker version
docker compose version
docker run --rm --network none --user "$(id -u):$(id -g)" \
  -v "$PWD:/oficina" -w /oficina mcr.microsoft.com/dotnet/sdk:10.0.405 \
  tar xzf condominio.tar.gz
```

Com a pasta pronta por qualquer dos dois caminhos, dê um nome à instalação.

```bash
export COMPOSE_PROJECT_NAME=condominio_estudo
docker compose build dev
docker compose up -d --wait db
docker compose ps
docker compose run --rm -T dev dotnet --version
```

O Docker obtém a imagem antes de extrair. `--network none` isola o processo de extração. `-v` mostra ao contêiner a pasta em que você está e `-w` inicia o comando dentro dela. `--user` preserva sua possibilidade de editar os arquivos. Se baixou o pacote, extraia uma cópia de consulta em outra pasta. Se começou do zero, a referência é o bloco C# da própria aula. Volte à pasta de estudo para os próximos comandos. Ao reabrir o terminal, repita a definição de `COMPOSE_PROJECT_NAME`. Para usar outra bancada simultânea, dê a ela outro nome.

A imagem `dev` traz o SDK 10.0.405. Consulte o `Dockerfile`. A restauração com versões travadas deixa as dependências no ambiente de trabalho. A pasta do livro é montada para leitura em `/livro`. A compilação usa uma cópia temporária. O PostgreSQL 18 recebe um volume próprio. `--wait` aguarda o teste de saúde do banco. Se o serviço não ficar pronto, consulte `docker compose logs db`.

**Use só a bancada de treino.** A rede interna não publica a porta do PostgreSQL. A confiança entre os contêineres permite testar papéis diferentes sem distribuir senhas. Qualquer cliente nessa rede pode se apresentar como administrador. As rotinas de preparação reiniciam tabelas, criam papéis e bases e usam somente nomes e serviços fictícios. Não aponte a ligação para um banco real.

## Faça uma busca que parece certa

Em `aulas/01.cs`, deixe apenas os dois registros e a assinatura de `Aula01` na sua cópia. Escreva uma função que procure o primeiro registro de número 7. Antes de conferir a resposta abaixo, mude a ordem dos registros e peça o serviço da Ipê. Se a resposta mudou, a ordem da lista está tomando uma decisão que cabia à empresa.

```csharp
static partial class Condominio
{
    record Ficha(string Empresa, int Numero, string Servico);
    static readonly Ficha[] Iniciais = [
        new("ipe", 7, "Pintura"), new("mare", 7, "Revisão")
    ];

    public static Task Aula01(bool erro, string[] args)
    {
        Ficha? Obter(string empresa, int numero) =>
            Iniciais.FirstOrDefault(f => f.Numero == numero && (erro || f.Empresa == empresa));
        var a = Obter("ipe", 7);
        var b = Obter("mare", 7);
        Console.WriteLine($"Ipê={a?.Servico} Maré={b?.Servico}");
        Exigir(a == new Ficha("ipe", 7, "Pintura") && b == new Ficha("mare", 7, "Revisão")
               && Obter("ipe", 8) is null, "ficha da vizinha");
        return Task.CompletedTask;
    }
}
```

`record` permite comparar o conjunto dos dados por valor. `FirstOrDefault` devolve a primeira correspondência ou, para esta classe, uma referência nula quando não encontra. O sinal de interrogação em `Ficha?` expressa essa possibilidade. O parâmetro `erro` deixa desligar a parte da comparação que protege a empresa. O teste pede os dois cartões e um número ausente. Cada pedido impede uma solução fácil demais, como sempre recusar a leitura.

```bash
docker compose run --rm -T dev bash montar 01 erro
echo "$?"
docker compose run --rm -T dev bash montar 01 aula
docker compose run --rm -T dev bash validar 01
```

O primeiro modo mostra pintura também para a Maré e termina com `FALHA 01 ficha da vizinha`, código 42. O caminho correto precisa mostrar revisão para a Maré. `validar` exige sucesso, falha pelo motivo previsto e nova execução correta. Um erro de compilação não conta como reprodução do problema.

O script `montar` junta `Base.cs` e os arquivos de `aulas` até o número escolhido. `partial` permite distribuir as partes da classe `Condominio` por esses arquivos. `Entrada.txt` fornece o modelo do `Program.cs` que chama a etapa. `Exigir` informa a quebra de um compromisso da aula. A cada capítulo, refaça somente a próxima parte na sua cópia. A versão integral no pacote permite voltar a uma passagem sem desfazer outras.

## Dê nomes curtos aos comandos

`run` cria uma execução nova e `--rm` recolhe seu contêiner no fim. `-T` dispensa um terminal para chamadas sem interação. Coloque essa parte repetida no arquivo `m` e escolha a ação com o primeiro argumento. A ação `sql` será usada quando conhecermos a chamada completa do banco.

```bash
#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
modo=${1:-help}
if (($#)); then shift;fi
dev(){ docker compose run --rm -T dev "$@"; }
case "$modo" in
  aula|erro) dev bash montar "${1:?informe o capítulo com dois dígitos}" "$modo" "${@:2}" ;;
  dotnet) dev dotnet "$@" ;;
  shell) docker compose run --rm dev bash "$@" ;;
  up) docker compose up -d --wait db ;;
  down) docker compose down ;;
  sql) docker compose exec -T db psql -U postgres -d oficinas -v ON_ERROR_STOP=1 "$@" ;;
  help) echo './m up | aula NN [argumentos] | erro NN | shell | dotnet [argumentos] | sql [argumentos] | down' ;;
  *) echo 'Use ./m help' >&2;exit 2;;
esac
```

`shift` faz os argumentos seguintes começarem na posição um. `"$@"` conserva as fronteiras entre eles. Podemos usar a ferramenta do .NET livremente. Compare as duas primeiras consultas à lista de SDKs.

```bash
chmod +x m
docker compose run --rm -T dev dotnet --list-sdks
./m dotnet --list-sdks
./m up
./m erro 01
./m aula 01
docker compose run --rm dev bash
```

Dentro da bancada, execute `DESTINO=/tmp/cartoes bash montar 01 preparar`, `cd /tmp/cartoes` e `dotnet run --no-build -c Release -- aula`. Experimente `dotnet build --help` e saia com `exit`. A próxima entrada pode ser feita com `./m shell`. Alterações em `/tmp` desaparecem ao sair. Use o editor na pasta inicial para as permanentes. Para parar os serviços, `docker compose down` ou `./m down` conserva os volumes.

## Outra fila de atendimento

Duas escolas têm uma turma A. Basta pedir à família que digite o nome da escola e da turma?

**Comentário.** A combinação pode encontrar a lista correta. Falta provar que aquela pessoa pode consultá-la. Nossa primeira função acredita em quem informa o nome da oficina. A segunda etapa vai descobrir de onde essa informação pode vir e em quais casos precisamos interromper a consulta.

---

[Sumário](Sum%C3%A1rio.md) · [O endereço e a chave da porta](02%20-%20O%20endere%C3%A7o%20e%20a%20chave%20da%20porta.md)
