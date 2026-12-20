# Galeria

Reconstruí os 14 arquivos C# dos capítulos e comparei os bytes com os do material do estudante antes de alterar a referência. A aula 04 usava uma Minimal API com leitura manual. A rota ausente e o JSON inválido já tinham cobertura, mas bytes válidos apresentados como texto chegavam ao leitor. Acrescentei uma prova de 415, outra de 400 e o pedido correto. A retirada da guarda deve falhar exatamente no primeiro teste. O adaptador segue sendo um subconjunto de GraphQL sobre HTTP. A validação não cobre todas as combinações de Accept e charset.

Também conferimos sucesso com sufixo estruturado e o campo exato do título, sem erro de consulta.
