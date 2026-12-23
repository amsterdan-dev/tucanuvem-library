# Identidade e autorização com ASP.NET Core

- **Autora:** Tucanuvem
- **Edição:** 1ª edição, 17 de dezembro de 2026
- **Idioma:** Português do Brasil

> **Como esta edição foi feita.** Tucanuvem é a assinatura editorial. Usamos inteligência artificial na escrita e na revisão do texto, nos exemplos de código e na criação da capa. Os exercícios do projeto foram testados em Docker.
>
> Esta é uma publicação independente, sem vínculo, autorização, patrocínio ou aprovação da Microsoft ou dos demais titulares das marcas citadas.
>
> **Licenças.** Texto original de Amsterdan Vasconcelos, publicado pela Tucanuvem sob [CC BY-NC-ND 4.0](https://creativecommons.org/licenses/by-nc-nd/4.0/deed.pt-br). Código próprio dos exemplos e do projeto sob [licença MIT](https://tucanuvem.up.railway.app/codigo-mit.txt). Capas e ilustrações próprias têm direitos reservados. Materiais de terceiros seguem seus próprios termos. Veja [como compartilhar](https://tucanuvem.up.railway.app/termos).

O **Arquivo** é o programa que vamos construir para guardar documentos de uma escola e de uma oficina. Ana cuida da ata da escola. Bia administra a oficina. As duas usam o mesmo programa, cada uma com a própria conta.

Ana mandou a Bia, por engano, o endereço da ata. Bia abriu o endereço e conseguiu ler o documento. Ninguém usou uma senha alheia. O que o programa precisava conferir antes de mostrar a ata?

Primeiro vamos ensinar o programa a reconhecer a pessoa que chegou. Depois vamos decidir o que ela pode fazer com cada documento. Quando Ana convidar Leo para revisar o título, você vai conferir a última edição aceita e descobrir o que deve acontecer se o convite terminar enquanto ele escreve.

## Antes da primeira entrada

Traga familiaridade com C#, rotas HTTP e testes. Pauta, Almoxarifado e Expedição ajudam se precisar revisar esses assuntos. Para começar bastam um editor, um terminal Bash e Docker com Compose para containers Linux. O SDK, o banco, os clientes e o navegador das provas rodam nos containers. Reserve acesso à internet para baixar imagens e dependências. Use somente dados fictícios.

Crie uma pasta vazia. **Arquivo** apresenta um arquivo completo. **Em ... substitua** identifica o trecho que dará lugar ao bloco **Por**. Os caminhos partem da raiz dessa pasta. **Máquina** é o terminal que controla o Docker. **dev** já está dentro do container. Quando houver terminais A e B, deixe o servidor no primeiro e use o segundo para as chamadas. O comando completo e o atalho equivalente são alternativas. Os exemplos de integração criam laboratórios novos a cada execução.

## Parte 1 · De quem é o documento

1. [A porta e o armário](01%20-%20A%20porta%20e%20o%20arm%C3%A1rio.md). Prepare o ambiente Docker e defina o que acontece quando uma rota nova não declara sua política.
2. [A primeira sessão de Ana](02%20-%20A%20primeira%20sess%C3%A3o%20de%20Ana.md). Confirme a conta, entre com um cookie e investigue a primeira recusa.
3. [Administradora de qual organização](03%20-%20Administradora%20de%20qual%20organiza%C3%A7%C3%A3o.md). Proteja a lista, a consulta individual e a exportação de cada organização.
4. [A última edição de Leo](04%20-%20A%20%C3%BAltima%20edi%C3%A7%C3%A3o%20de%20Leo.md). Conceda acesso temporário e reproduza uma edição concorrente com a revogação.

## Parte 2 · O que mantém uma sessão

5. [Uma sessão que ficou no outro computador](05%20-%20Uma%20sess%C3%A3o%20que%20ficou%20no%20outro%20computador.md). Redefina uma senha e confira a sessão que ficou aberta em outro lugar.
6. [A senha acertou e a porta ficou fechada](06%20-%20A%20senha%20acertou%20e%20a%20porta%20ficou%20fechada.md). Interrompa a entrada entre a senha e o código temporário do autenticador.
7. [Três perguntas antes de gravar](07%20-%20Tr%C3%AAs%20perguntas%20antes%20de%20gravar.md). Teste as regras de origem do navegador e a proteção antifalsificação.
8. [O servidor que esqueceu Ana](08%20-%20O%20servidor%20que%20esqueceu%20Ana.md). Observe uma sessão real em três instâncias HTTPS com diferentes configurações de chaves.

## Parte 3 · Uma autoridade externa

9. [Para quem foi emitido o token](09%20-%20Para%20quem%20foi%20emitido%20o%20token.md). Separe os esquemas, valide o destinatário e exija os escopos de acesso.
10. [Quem assina o relatório da madrugada](10%20-%20Quem%20assina%20o%20relat%C3%B3rio%20da%20madrugada.md). Execute uma integração de serviço com o Keycloak e credenciais descartáveis.
11. [Quatro pessoas e um cliente público](11%20-%20Quatro%20pessoas%20e%20um%20cliente%20p%C3%BAblico.md). Percorra a entrada no navegador e repita a matriz com OpenID Connect e PKCE.

## Parte 4 · Evidências para a equipe

12. [Uma resposta que podemos investigar](12%20-%20Uma%20resposta%20que%20podemos%20investigar.md). Revise os registros, reproduza falhas e decida quais riscos ainda impediriam uma entrega.

## Caderno de decisões

Em cada prova, anote a identidade, a organização, a operação, o recurso, a credencial e o resultado. Na última coluna registre o efeito observado depois da resposta. Mantenha senhas, códigos, cookies, cabeçalhos de autorização e conteúdos privados fora desse caderno.
