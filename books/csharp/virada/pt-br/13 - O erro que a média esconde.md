# 13. O erro que a média esconde

Uma de cada cem pessoas usa o recurso novo. O painel geral mostra 99% de sucesso. Bia está no grupo novo e não consegue reservar de jeito nenhum. Como o painel pode estar certo e, ainda assim, esconder uma falha total?

Se 990 pedidos seguem o caminho antigo e passam, enquanto os dez restantes falham, a média geral realmente é 99%. O grupo exposto teve zero sucesso. Para saber se vale ampliar a exposição, precisamos enxergar o grupo e um controle que tenha passado pelas mesmas condições de horário e infraestrutura.

## Separe versão e comportamento

Na estratégia de **canário**, uma população limitada recebe a candidata enquanto outra continua na versão de referência. Uma **feature flag** é uma escolha em tempo de execução que liga ou desliga um comportamento. Posso ter a mesma imagem verde com a falha ligada ou desligada. Assim conseguimos isolar o efeito de uma decisão sem reconstruir a aplicação entre as medições.

Vamos simular dois grupos estáveis. O cliente de teste envia `X-Grupo: piloto` para representar a população exposta. Todos os outros caem no controle. Isso é útil para repetição na bancada. Pessoas reais poderiam alterar esse cabeçalho. Em produção eu calcularia a atribuição em um componente confiável, por exemplo usando uma função estável do identificador de conta e de uma chave da experiência. Não autorizaria acesso a dados com base no grupo.

## Faça o defeito passar pelas verificações verdes

Parta da etapa 12 com azul atendendo. O bloco a seguir habilita uma falha deliberada apenas no serviço de laboratório configurado para simulação. As leituras de prontidão e versão continuam normais.

**Em `Virada/Agenda.cs`, substitua**

```csharp
        app.MapPost("/agendamentos", Reservar);
```

**Por**

```csharp
        if (builder.Configuration["SIMULAR"] == "1")
            app.Use(async (ctx, next) =>
            {
                if (HttpMethods.IsPost(ctx.Request.Method) && ctx.Request.Headers["X-Avaria"] == "1")
                {
                    ctx.Response.StatusCode = 503;
                    return;
                }
                await next(ctx);
            });
        app.MapPost("/agendamentos", Reservar);
```

**Em `compose.palco.yaml`, substitua**

```yaml
  fiscal:
```

**Por**

```yaml
      SIMULAR: "1"
  fiscal:
```

O caminho externo precisa controlar os dois valores. O primeiro mapa decide o destino. O segundo produz o sinal de falha para esse destino. A barra antes de certos cifrões faz o shell deixar as variáveis do NGINX no arquivo final. Os demais cifrões são expandidos pelo próprio shell.

**Em `infra/rota.sh`, substitua**

```bash
case "$alvo" in
  azul|verde) ;;
  *) exit 2 ;;
esac
if [ "$#" -gt 0 ]; then
  wget -q -T 3 -O /dev/null "http://$alvo:8080/pronta" || exit 20
  versao=$(wget -q -T 3 -O - "http://$alvo:8080/versao") || exit 20
  [ "$versao" = "$alvo" ] || exit 20
fi
printf 'map $host $destino { default %s; }\n' "$alvo" > /tmp/proxima
```

**Por**

```bash
padrao=azul
piloto=azul
falha=0
case "$alvo" in
  azul) ;;
  verde) padrao=verde; piloto=verde ;;
  canario) piloto=verde ;;
  defeito) piloto=verde; falha=1 ;;
  *) exit 2 ;;
esac
if [ "$#" -gt 0 ]; then
  for cor in "$padrao" "$piloto"; do
    wget -q -T 3 -O /dev/null "http://$cor:8080/pronta" || exit 20
    versao=$(wget -q -T 3 -O - "http://$cor:8080/versao") || exit 20
    [ "$versao" = "$cor" ] || exit 20
  done
fi
cat > /tmp/proxima <<FIM
map \$http_x_grupo \$destino { default $padrao; piloto $piloto; }
map \$destino \$avaria { default 0; verde $falha; }
FIM
```

**Em `infra/nginx.conf`, substitua**

```text
            proxy_pass http://$destino:8080;
```

**Por**

```text
            proxy_set_header X-Avaria $avaria;
            add_header X-Balcao $destino always;
            proxy_pass http://$destino:8080;
```

O proxy substitui o sinal de avaria enviado pelo cliente e devolve `X-Balcao` até nas respostas de erro. Esse campo informa o destino selecionado pelo proxy. Cruzaremos a seleção com a identificação da versão em uma consulta separada. As interfaces internas de simulação devem ficar restritas ao laboratório. Retire-as de um ambiente que receba tráfego real.

## Estabeleça a regra antes de olhar os números

No cenário sintético, cada pedido usa uma vaga diferente e válida. Esperamos 201 com recibo idêntico. Um 409 aqui é defeito, embora seja uma resposta correta na disputa do capítulo 3. Só alteramos um fator por vez e executamos os dois pedidos de cada par em paralelo.

**Arquivo `Virada/Amostra.cs`**

```csharp
static class Amostra
{
    public const string Entrada = "https://oficina.test:8443";

    public static async Task<(string Cor, int Status)> Enviar(HttpClient http, Pedido p, string grupo)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, Entrada + "/agendamentos")
        {
            Content = JsonContent.Create(p)
        };
        req.Headers.Add("X-Grupo", grupo);
        using var r = await http.SendAsync(req);
        string cor = r.Headers.GetValues("X-Balcao").Single();
        if (r.IsSuccessStatusCode && await r.Content.ReadFromJsonAsync<Pedido>() != p)
            throw new InvalidOperationException("Recibo divergente");
        Console.WriteLine($"PEDIDO {p.Id} {p.Cliente} {p.Horario:O} {cor} {(int)r.StatusCode}");
        return (cor, (int)r.StatusCode);
    }

    public static async Task<int> Medir(int n, Guid oficina)
    {
        if (n is < 10 or > 100) return 22;
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(6) };
        int controle = 0, piloto = 0;
        var inicio = new DateTimeOffset(2030, 1, 5, 12, 0, 0, TimeSpan.Zero);
        Console.WriteLine($"oficina={oficina}");
        for (int i = 0; i < n; i++)
        {
            var a = new Pedido(oficina, Guid.NewGuid(), "Bia", inicio.AddMinutes(2 * i));
            var b = new Pedido(oficina, Guid.NewGuid(), "Caio", a.Horario.AddMinutes(1));
            var par = await Task.WhenAll(Enviar(http, a, "controle"), Enviar(http, b, "piloto"));
            if (par[0].Cor != "azul" || par[1].Cor != "verde") return 22;
            if (par[0].Status != 201) controle++;
            if (par[1].Status != 201) piloto++;
        }
        Console.WriteLine($"controle={controle}/{n} piloto={piloto}/{n}");
        if (controle != 0) return 22;
        return piloto > 0 ? 23 : 0;
    }
}
```

Cada linha `PEDIDO` guarda a identidade, o nome fictício, a hora, o destino e o status. Essa trilha vai permitir reconciliar os efeitos no banco. Em um sistema real, minimize os dados pessoais do registro. Um identificador técnico pode ser suficiente.

**Em `Virada/Program.cs`, substitua**

```csharp
if (args is ["ponte", var de, var para]) return await Ponte.Verificar(de, para);
```

**Por**

```csharp
if (args is ["amostra", var tamanho] && int.TryParse(tamanho, out int n))
    return await Amostra.Medir(n, Guid.NewGuid());
if (args is ["ponte", var de, var para]) return await Ponte.Verificar(de, para);
```

| Resultado | Interpretação operacional |
| --- | --- |
| 0 | Controle e piloto sem falhas nas amostras pedidas |
| 22 | Amostra fora do intervalo, grupos misturados ou controle com erro |
| 23 | Controle limpo e pelo menos uma falha no piloto |
| Exceção de transporte ou recibo | Ensaio incompleto, bloquear a promoção e investigar |

O mínimo de dez é um critério pedagógico, suficiente para reproduzir esta falha determinística. Não fornece confiança para estimar uma taxa rara. Mesmo se cada pedido tivesse 1% de chance independente de falhar, a chance de ver dez sucessos seria aproximadamente 90,4%. Em uma entrega real, defina os sinais, a duração e o tamanho da amostra com base no risco, no tráfego e na variação de fundo. Compare erros e latências por operação. Veja o [capítulo sobre canários do Google SRE](https://sre.google/workbook/canarying-releases/).

## Meça antes e depois

A reconstrução abaixo prepara o laboratório. Depois dela as mudanças de grupo e de flag usam recarga, sem nova compilação.

```bash
# Máquina A
docker build --build-arg REVISAO=verde -t "$VERDE" .
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml up -d --force-recreate --no-deps --wait --wait-timeout 75 verde porta
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml exec -T porta sh /rota.sh canario
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T cliente curl -fsS --cacert /publica/raiz.crt https://oficina.test:8443/versao
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T cliente curl -fsS --cacert /publica/raiz.crt -H 'X-Grupo: piloto' https://oficina.test:8443/versao
docker compose -p "${COMPOSE_PROJECT_NAME:-virada}-palco" -f compose.palco.yaml run --rm --no-deps -T fiscal amostra 10
```

As versões devem ser azul no controle e verde no piloto. Confirme `controle=0/10 piloto=0/10`. Se aparecer 22 por roteamento, confirme as duas versões novamente em conexões novas e confira o mapa carregado. Uma resposta antiga logo após a recarga não é autorização para continuar.

**Em `m`, substitua**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | imagem | inspecionar | conferir-imagem | ci | palco | https | registrar | ambiente | fiscal | trocar | dotnet | shell | down" ;;
```

**Por**

```bash
  help) echo "versao | servir | publicar | subir | conferir | pronta | provar | sql | restaurar | auditar | imagem | inspecionar | conferir-imagem | ci | palco | https | registrar | ambiente | fiscal | trocar | medir | dotnet | shell | down" ;;
  medir) exec ./m fiscal amostra "$@" ;;
```

```bash
# Máquina A
./m medir 2
echo "$?"
./m trocar azul &&
  ./m palco exec -T porta sh /rota.sh defeito &&
  ./m medir 10
echo "$?"
./m trocar azul &&
  ./m palco exec -T porta sh /rota.sh canario &&
  ./m medir 10
echo "$?"
./m trocar azul
```

Por que voltar à azul entre ensaios? O canário limpo e a falha simulada distribuem as mesmas cores. Se medíssemos durante a troca direta, poderíamos confundir a configuração anterior com a nova. Ao passar primeiro pela azul nos dois grupos, uma medição adiantada encontra o piloto na cor errada e devolve 22. Nesse caso, confira a conclusão da recarga e repita a amostra de dez pares. O `&&` interrompe cada sequência se a troca falhar.

A primeira tentativa, com apenas dois pares, deve recusar a amostra com 22. Na segunda, observamos `controle=0/10 piloto=10/10` e retorno 23. Os dez pedidos da verde receberam 503 antes da inserção. A recarga limpa voltou a produzir zero erros nos dois grupos. A última troca deixa a porta apontada para a azul.

## Sua vez

A candidata falhou em dois de vinte pedidos. No mesmo intervalo a azul falhou em três de vinte. Você aprova a candidata por ter menos erros? O que mediria em seguida?

### Depois da tentativa

Eu interromperia a promoção com resultado inconclusivo. O controle também perdeu sua condição de referência. Investigaria dependências compartilhadas, tipo de pedido, saturação do banco e como os grupos foram selecionados. Uma divisão desigual de operações caras pode explicar parte da diferença. Mesmo que a candidata fosse melhor, ainda seria preciso cumprir o objetivo de serviço. O próximo teste investiga outro erro que uma média esconde, perder a resposta durante o encerramento de um servidor.

[Voltar ao sumário](Sum%C3%A1rio.md)
