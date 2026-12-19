"""Compare cada pacote com o trabalho do aluno na mesma aula, sem extrair o tar."""
from pathlib import Path
import re
import tarfile


def incluir(arquivos, nome, dados):
    if '/Persistence/Migrations/' in nome:
        # EF Core usa o instante da geração no nome e em [Migration("…")].
        nome = re.sub(r'/\d{14}_', '/DATA_', nome)
        dados = re.sub(rb'\[Migration\("\d{14}_', b'[Migration("DATA_', dados)
    if nome in arquivos:
        raise ValueError(f'Arquivo duplicado em {nome}')
    arquivos[nome] = dados


for n in ('08', '14', '20'):
    pasta = Path('/provas') / n
    esperado, recebido = {}, {}
    for arquivo in pasta.rglob('*'):
        if arquivo.is_file():
            incluir(esperado, str(arquivo.relative_to(pasta)), arquivo.read_bytes())
    pacote = Path('/arquivos') / f'balcao-retomada-{n}.tar.gz'
    with tarfile.open(pacote) as tar:
        tamanho = 0
        for item in tar:
            tamanho += item.size
            if not item.isfile() or item.linkname or tamanho > 16_000_000:
                raise ValueError(f'Entrada inválida em {pacote.name}')
            incluir(recebido, item.name, tar.extractfile(item).read())
    diferentes = [k for k in esperado.keys() | recebido.keys() if esperado.get(k) != recebido.get(k)]
    if diferentes:
        raise ValueError(f'Retomada {n} diverge da montagem em {sorted(diferentes)}')
    print(f'Retomada {n} confere com a aula, {len(esperado)} arquivos.')
