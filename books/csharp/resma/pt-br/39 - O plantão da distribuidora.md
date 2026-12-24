# 39. O plantão da distribuidora

Agora você está de plantão. Faça duas colunas na folha. À esquerda, o turno com data controlada. À direita, a implantação com o relógio real. Nunca use a data do seu computador para justificar um resultado da coluna esquerda.

## O pedido que abriu o livro

Leia tudo antes de digitar. “Na semana passada foram 9 caixas. Hoje quero 3 resmas de A4 75g. Aproveita e põe duas caixas de canetas azuis. Chega sexta?” Clara atende na Aurora e a Escola Ipê ainda não disse o bairro. Bia usa o mesmo número na Maré.

Na bancada, entre como Clara, guarde as linhas e mantenha a conferência desmarcada. Peça a sugestão se o modelo estiver presente. Registre o que ele perdeu. Peça o bairro e acrescente Centro à conversa. Confirme, calcule e revise. No turno das 11h49, espere 13800. Na prova de integração, o relógio anda enquanto a proposta está aberta. Rode `./m integrar` e localize os testes do documento antigo, do novo, da interrupção e do duplo envio. A diferença de R$ 3 precisa ser aceita. Confira o único recibo de 14100. Nem o saldo de quinze resmas nem o de oito caixas de canetas mudou.

## Três envelopes

Escolha um e esconda a seção de respostas. Para cada diagnóstico anote uma observação que exclua pelo menos uma causa concorrente.

1. **O preço não para de mudar.** A revisão da ficha continua igual. A aprovação foi recusada e a resposta traz outro total. Investigue quais versões entraram no retrato antes de repetir.
2. **A IA ficou muda.** Vida e prontidão estão verdes. Clara consegue salvar mas a leitura assistida dá 503. Descubra se o modo é manual, se o servidor está fora ou se só o modelo está ausente. Teste o caminho que não depende de IA.
3. **A confirmação sumiu.** Clara não sabe se houve aprovação. O pedido anterior aparece no histórico. Decida o que consultar e qual identificador conservar antes de clicar.

## Prova terminal da imagem de entrega

Na entrega local use o turno real, sem depender do modelo. A rotina seguinte também permite fazer a experiência sem instalar o certificado no navegador. Ela usa duas contas de ensaio, nunca mostra senhas ou cookies, cria um número novo, lê a revisão, aprova, descarta o primeiro corpo e recupera o recibo. Os dados de sessão morrem com o contêiner. Execute somente no destino fictício do livro.

**Arquivo `entrega/plantao.sh`**

```bash
#!/bin/bash
set -euo pipefail
umask 077
url=https://localhost:8443
ficha=$((RANDOM * 10000 + RANDOM + 100))
rota=/orcamentos/$ficha
http() {
  curl -sS --cacert /run/secrets/certificado --connect-to localhost:8443:proxy:8443 \
    -b "$jar" -c "$jar" "$@"
}
entrar() {
  jar="/tmp/$1"
  touch "$jar"
  local oculto
  oculto=$(http -f "$url/entrar" | sed -n 's/.*__RequestVerificationToken" type="hidden" value="\([^"]*\)".*/\1/p')
  test -n "$oculto"
  printf %s "$(cat "/run/secrets/$1")" | http -f -o /dev/null \
    --data-urlencode senha@- --data-urlencode "__RequestVerificationToken=$oculto" \
    -d "nome=$1" "$url/entrar"
  token=$(http -f "$url/sessao" | sed -n 's/.*"token":"\([^"]*\)".*/\1/p')
  test -n "$token"
}
post() {
  http -f -H "X-CSRF: $token" -H 'Content-Type: application/json' \
    -d "$2" "$url$1"
}
entrar Clara
post "/orcamentos?numero=$ficha" '{"comprador":"Ipê","mensagens":["Três resmas e duas caixas de canetas","Centro"],"itens":[{"numero":1,"codigo":"P75-R","quantidade":3},{"numero":2,"codigo":"AZ-C","quantidade":2}],"bairro":"Centro","completo":true}'
foto=$(post "$rota/revisoes?revisao=1" '{}')
id=$(sed -n 's/^{"id":"\([^"]*\)".*/\1/p' <<< "$foto")
chave=$(sed -n 's/.*"chave":"\([^"]*\)".*/\1/p' <<< "$foto")
test -n "$id" && test -n "$chave"
corpo="{\"documento\":\"$id\",\"chave\":\"$chave\"}"
post "$rota/aprovacoes" "$corpo" > /dev/null
post "$rota/aprovacoes" "$corpo" | grep -q "\"documento\":\"$id\""
http -f "$url$rota/historico" | grep -q "\"documento\":\"$id\""
entrar Bia
test "$(http -o /dev/null -w '%{http_code}' "$url$rota")" = 404
echo "Ficha $ficha · aprovação recuperada e acesso isolado"
```

Usamos a forma exata de JSON desta edição no leitor de terminal para que a prova caiba no SDK. Um cliente que sobreviva a versões diferentes deve desserializar os objetos como fizemos na integração. O serviço não precisa das senhas do banco ou de Davi e Nara.

**Em `compose.entrega.yaml`, substitua**

```yaml
  modelo:
```

**Por**

```yaml
  plantao:
    image: mcr.microsoft.com/dotnet/sdk:10.0.405
    profiles: [prova]
    secrets: [certificado, Clara, Bia]
    volumes: ["./entrega/plantao.sh:/prova.sh:ro"]
    entrypoint: ["bash","/prova.sh"]
  modelo:
```

Use `chmod +x entrega/plantao.sh`. Execute `./m entregar` e `./m destino run --rm -T --no-deps plantao`. Guarde o número impresso. Em `./m destino exec db psql -U postgres -d resma` consulte a tabela abaixo, substituindo 123 pelo número impresso. Saia com `\q`.

```sql
SELECT "Empresa","Ficha","Total",count(*) FROM "Recibo"
WHERE "Ficha"=123 GROUP BY "Empresa","Ficha","Total";
```

Espere uma linha da Aurora e contagem um. Antes da virada de preço, 13800. Depois, 14100. Repita a cópia e restauração do capítulo anterior em outro volume e procure o mesmo registro. O documento aprovado é um teste mais forte que a contagem de tabelas.

## Abra só depois da tentativa

1. Compare tabela, comprador e corte. A versão da edição não detecta sozinha uma mudança externa. Reabra e confira a diferença antes de emitir outra revisão.
2. No modo manual a recusa é intencional. No assistido confira serviço, lista de modelos e tentativa real nessa ordem. A mesa manual tem prioridade. Evite uma sequência de cliques que agrave a saturação.
3. Consulte o histórico autorizado. Se ainda tiver a intenção na aba, repita a mesma chave com o mesmo documento. Uma chave nova seria outra ação. Se perdeu a aba, confira o recibo e reconcilie o estado.

**Feche o turno.** Guarde separadamente o resultado da integração controlada, da tela e da imagem. Pare a entrega e o estudo preservando os volumes. O último exercício troca o setor da empresa e mantém a pergunta central, quem pode transformar uma frase em valor comercial?

[Sumário](Sum%C3%A1rio.md) · [Três aparelhos na recepção](40%20-%20Tr%C3%AAs%20aparelhos%20na%20recep%C3%A7%C3%A3o.md)
