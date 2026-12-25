# 39. O plantão da distribuidora

Agora você está de plantão. Faça duas colunas na folha. À esquerda, o turno com data controlada. À direita, a implantação com o relógio real. Nunca use a data do seu computador para justificar um resultado da coluna esquerda.

## O pedido que abriu o livro

Leia tudo antes de digitar. “Na semana passada foram 9 caixas. Hoje quero 3 resmas de A4 75g. Aproveita e põe duas caixas de canetas azuis. Chega sexta?” Clara atende na Aurora e a Escola Ipê ainda não disse o bairro. Bia usa o mesmo número na Maré.

Na bancada, entre como Clara, guarde as linhas e mantenha a conferência desmarcada. Peça a sugestão se o modelo estiver presente. Registre o que ele perdeu. Peça o bairro e acrescente Centro à conversa. Preencha também o campo **Bairro** com Centro. A conversa é evidência, o campo alimenta a regra. Escolha Ipê, 3 de P75-R e 2 de AZ-C. Salve sem confirmar e leia a previsão. Simule o retorno da escola e acrescente à conversa “Aceitamos a previsão de sexta, 12 de março, e confirmamos as quantidades e embalagens”. Marque a conferência, salve e use **Revisar proposta**. No turno das 11h49, espere 13800. Na prova de integração, o relógio anda enquanto a proposta está aberta. Rode `./m integrar` e localize os testes do documento antigo, do novo, da interrupção e do duplo envio. A diferença de R$ 3 precisa ser aceita. Confira o único recibo de 14100. Nem o saldo de quinze resmas nem o de oito caixas de canetas mudou.

## Três envelopes

Escolha um e esconda a seção de respostas. Para cada diagnóstico anote uma observação que exclua pelo menos uma causa concorrente.

1. **O preço não para de mudar.** A revisão da ficha continua igual. A aprovação foi recusada e a resposta traz outro total. Investigue quais versões entraram no retrato antes de repetir.
2. **A IA ficou muda.** Vida e prontidão estão verdes. Clara consegue salvar mas a leitura assistida dá 503. Descubra se o modo é manual ou por regras, se o servidor está fora ou se só o modelo está ausente. Teste o caminho que não depende de IA.
3. **A confirmação sumiu.** Clara não sabe se houve aprovação. O pedido anterior aparece no histórico. Decida o que consultar e qual identificador conservar antes de clicar.

## Prova terminal da imagem de entrega

Na entrega local use o turno real e a rotina de plantão do capítulo 38. Execute `./m entregar` e `./m destino run --rm -T --no-deps plantao`. Guarde o número impresso. Em `./m destino exec db psql -U postgres -d resma` consulte a tabela abaixo, substituindo 123 pelo número impresso. Saia com `\q`.

```sql
SELECT "Empresa","Ficha","Total",count(*) FROM "Recibo"
WHERE "Empresa"='Aurora' AND "Ficha"=123 GROUP BY "Empresa","Ficha","Total";
```

Espere uma linha da Aurora e contagem um. Antes da virada de preço, 13800. Depois, 14100. Repita a cópia e restauração do capítulo anterior em outro volume e procure o mesmo registro. O documento aprovado é um teste mais forte que a contagem de tabelas.

## Abra só depois da tentativa

1. Compare tabela, comprador e corte. A versão da edição não detecta sozinha uma mudança externa. Reabra e confira a diferença antes de emitir outra revisão.
2. Nos modos `manual` e `regras` a recusa é intencional. Só o segundo mostra a primeira leitura textual. Para separar os motivos com o coletor local, repita a consulta com `./m observar manual` e `./m observar regras`, um de cada vez, como no capítulo 35. No assistido confira serviço, lista de modelos e tentativa real nessa ordem. A mesa manual tem prioridade. Evite uma sequência de cliques que agrave a saturação.
3. Se a sessão mudou antes do envio, volte à conta original e confira o histórico. Se a confirmação se perdeu depois de enviar e o diálogo continua aberto, use **Repetir confirmação** ali mesmo. A aba conserva o documento e a chave. Se fechou o diálogo ou perdeu a aba, reabra a ficha e consulte **Histórico** para conferir o recibo antes de decidir. Abrir o histórico descarta a intenção anterior. Uma chave nova representa outra ação.

**Feche o turno.** Guarde separadamente o resultado da integração controlada, da tela e da imagem. Pare a entrega e o estudo preservando os volumes. O último exercício troca o setor da empresa e mantém a pergunta central, quem pode transformar uma frase em valor comercial?

[Sumário](Sum%C3%A1rio.md) · [Três aparelhos na recepção](40%20-%20Tr%C3%AAs%20aparelhos%20na%20recep%C3%A7%C3%A3o.md)
