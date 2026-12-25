# 5. Uma resposta que veio de outro processo

O primeiro teste vai caber em um papel. Escreva “uma caixa com dez resmas”. Dobre a folha logo depois de “caixa”. O que a segunda metade muda na quantidade de caixas? Guarde sua previsão.

## Como um modelo entra em um aplicativo comum

Pense na função que vimos no capítulo anterior. Existe um conjunto de instruções que você escreveu e pode percorrer no depurador. Em um grande modelo de linguagem, ou LLM, muitos padrões de linguagem foram aprendidos durante o treinamento. Na hora do uso, a inferência, o modelo recebe uma sequência de unidades de texto e calcula opções para continuar. Escolher a próxima unidade, anexá-la à sequência e repetir produz uma resposta. Uma frase plausível pode terminar com uma quantidade que ninguém pediu.

Faça um exercício de continuação. Complete “A escola comprou uma caixa com dez…”. Agora tente completar “A escola comprou dez caixas com uma…”. Quase todas as palavras coincidem. As multiplicações de preço só coincidem se você perder a relação entre elas. É essa relação que vamos cobrar do leitor de mensagens.

O contexto de uma chamada é o que você consegue apresentar naquele pedido, dentro do limite do modelo. Reiniciar um atendimento amanhã pede que a aplicação guarde e selecione as informações relevantes. O banco fará isso por nós. Nosso trabalho como desenvolvedores é decidir quais dados entram, o que fazer com a resposta e como continuar quando ela não serve. Vamos consumir modelos já treinados.

## Servidor, pesos e cliente

O Ollama recebe HTTP e executa modelos. Os pesos são os arquivos numéricos de um modelo já treinado. O cliente escolhe um modelo e envia uma conversa. Só o servidor precisa montar o volume de pesos. Mantenha essa porta na rede interna. Use a [documentação do Ollama](https://docs.ollama.com/docker) para conferir suporte ao seu ambiente e consulte os termos do [Qwen3](https://ollama.com/library/qwen3:0.6b) antes de distribuir qualquer imagem com pesos.

**Em `compose.yaml`, substitua**

```yaml
    command: dotnet watch --non-interactive --project src/Resma.Web run --urls http://0.0.0.0:8080
```

**Por**

```yaml
    command: dotnet watch --non-interactive --project src/Resma.Web run --urls http://0.0.0.0:8080
  modelo:
    image: ollama/ollama:0.40.22
    profiles: [ia]
    environment:
      OLLAMA_NO_CLOUD: "1"
      OLLAMA_MAX_LOADED_MODELS: "1"
      OLLAMA_NUM_PARALLEL: "1"
    volumes: [pesos:/root/.ollama]
    healthcheck:
      test: ["CMD", "ollama", "list"]
      interval: 3s
      retries: 30
  obter:
    image: ollama/ollama:0.40.22
    profiles: [ia]
    environment:
      OLLAMA_HOST: http://modelo:11434
volumes:
  pesos:
```

```bash
docker compose --profile ia up -d --wait modelo
docker compose run --rm -T obter pull qwen3:0.6b
docker compose run --rm -T obter list
```

`--wait` espera a saúde do serviço. Uma lista vazia ainda é uma lista válida. Procure o nome e o identificador **depois** da transferência. Na bancada da edição o arquivo de texto ocupou cerca de 523 MB. Memória em uso inclui também o contexto da conversa. Se o processo morrer, confira `docker compose ps -a`, `docker compose logs modelo` e a memória disponível no Docker. Se o download parar, confira espaço em disco e repita o pull. Evite excluir volumes para diagnosticar uma falha de rede.

**Em `m`, substitua**

```bash
  turno) dev curl -fsS http://web:8080/turno ;;
```

**Por**

```bash
  turno) dev curl -fsS http://web:8080/turno ;;
  modelo)
    [[ "$1" == texto ]] || exit 2
    dc --profile ia up -d --wait modelo
    dc run --rm -T obter pull qwen3:0.6b
    dc run --rm -T obter list ;;
```

## O primeiro pedido

```bash
docker compose run --rm -T dev curl -sS -i http://modelo:11434/api/chat \
  -d '{"model":"qwen3:0.6b","think":false,"stream":false,"messages":[
  {"role":"user","content":"Quantas embalagens quero hoje? Na semana passada foram 9 caixas. Hoje quero 3 resmas de A4 75g."}]}'
```

`stream:false` pede um único resultado. `think:false` desliga a fase de raciocínio do modelo usado. Leia `message.content` e depois `done_reason`. Repita com “Quantas embalagens quero hoje? Uma caixa com dez resmas de A4. Não sei a gramatura.” Compare com sua folha.

Na nossa execução, a primeira saída falou em três embalagens. A segunda chegou a dizer dez. O carregamento caiu de cerca de 1,29 s para menos de 1 ms e **a resposta demorou mais**. Converta `total_duration` de nanossegundos dividindo por um bilhão. Obtivemos 2,66 e 4,91 segundos. O modelo produziu 39 e 156 tokens. Um token é uma unidade da sequência processada, que pode ser só uma parte de palavra. Separe o custo de carregar do custo de produzir. Mudamos duas variáveis no primeiro ensaio. Para comparar a mesma pergunta com o modelo fora e dentro da memória, pare as consultas de outras abas no seu laboratório e execute os comandos abaixo. Não faça isso num servidor de uso compartilhado.

```bash
docker compose exec -T modelo ollama ps
docker compose exec -T modelo ollama stop qwen3:0.6b
docker compose exec -T modelo ollama ps
```

Espere o nome sumir da última lista. Se já estiver ausente no primeiro comando, pule a parada. Rode de novo o mesmo `curl` sobre as três resmas, confira que o modelo aparece em `ollama ps` dentro do serviço e repita o `curl` imediatamente. Compare `load_duration` e `total_duration` separadamente. Parar a execução em memória preserva os pesos no volume. Se o servidor já descarregou o modelo entre pedidos, descarte a comparação e recomece. A leitura em disco ainda pode se beneficiar do cache do sistema operacional.

**Uma falha diferente.** Troque apenas o identificador no corpo por `resma-ausente`. O 404 aparece antes de qualquer interpretação. Restaure o nome da lista. Pergunte pelo saldo da distribuidora. Que parte da resposta merece entrar no orçamento?

**Conferência.** O servidor não recebeu o estoque. Uma quantidade, mesmo por coincidência correta, carece de fonte e instante. Volte ao cálculo manual. Encerre com `./m parar`. Na retomada, `./m modelo texto` reaproveita os arquivos, `./m web` abre a aplicação e `./m turno` confere a versão. A ficha da tela ainda se perde quando abrimos um formulário novo.

[Sumário](Sum%C3%A1rio.md) · [O mesmo botão, dois clientes](06%20-%20O%20mesmo%20bot%C3%A3o%2C%20dois%20clientes.md)
