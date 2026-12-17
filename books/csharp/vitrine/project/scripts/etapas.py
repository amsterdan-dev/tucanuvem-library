"""Reconstrói os arquivos ensinados sem executar o texto livre nem os terminais."""
from pathlib import Path
import re
import shlex
import sys

root = Path(__file__).resolve().parents[1]
book = Path("/pt-br")
allowed = [
    '.gitattributes .gitignore Vitrine.slnx compose.yaml dev/Dockerfile global.json m src/Api/Api.csproj src/Api/Busca.cs src/Api/Program.cs tests/Checks/BuscaTests.cs tests/Checks/Checks.csproj',
    'src/Api/Janela.cs tests/Checks/JanelaTests.cs',
    'src/Api/Sinais.cs tests/Checks/SinaisTests.cs',
    'db/inicio.sql src/Api/Catalogo.cs tests/Checks/BancoTests.cs',
    'carga/busca.js src/Api/Estoque.cs tests/Checks/OfertaTests.cs',
    'tests/Checks/LoteTests.cs',
    'tests/Checks/RecursosTests.cs',
    'src/Api/Guardada.cs tests/Checks/CacheTests.cs',
    'src/Api/Compartilhar.cs tests/Checks/RedisTests.cs',
    'src/Api/Prontidao.cs tests/Checks/OperacaoTests.cs',
    '.dockerignore Dockerfile compose.rede.yaml scripts/rede.sh tests/Checks/PerfilTests.cs',
    'db/expandir.sql tests/Checks/EdicaoTests.cs',
    'src/Api/Conferencia.cs tests/Checks/ConferenciaTests.cs',
]
files = re.compile(r'^\*\*Arquivo `([^`]+)`\*\*\n\n```\w+\n(.+?)^```$', re.M | re.S)
patches = re.compile(r'^\*\*Em `([^`]+)`, substitua\*\*\n\n```\w+\n(.+?)^```\n\n'
                     r'\*\*Por\*\*\n\n```\w+\n(.+?)^```$', re.M | re.S)


def reconstruct():
    current = {}
    for i, names in enumerate(allowed, 1):
        key = f'{i:02}'
        page, = book.glob(key + ' - *.md')
        text = page.read_text(encoding='utf-8')
        expected = set(shlex.split(names))
        blocks = files.findall(text)
        if len(blocks) != len(expected) or set(dict(blocks)) != expected:
            raise ValueError(f'Arquivos inesperados no capítulo {key}')
        current.update(blocks)
        edits = patches.findall(text)
        if len(edits) != text.count('`, substitua**'):
            raise ValueError(f'Confira as substituições do capítulo {key}')
        for name, old, new in edits:
            if name not in current or current[name].count(old) != 1:
                raise ValueError(f'Trecho ausente ou ambíguo em {key} / {name}')
            current[name] = current[name].replace(old, new)
        yield key, current.copy()


def write(path, data):
    path.mkdir(parents=True, exist_ok=False)
    for name, body in data.items():
        dest = path / name
        dest.parent.mkdir(exist_ok=True, parents=True)
        dest.write_text(body, encoding='utf-8')
        if name == 'm':
            dest.chmod(0o755)


if __name__ == '__main__':
    stages = dict(reconstruct())
    for name, data in stages['13'].items():
        if (root / name).read_text(encoding='utf-8') != data:
            raise ValueError('Referência diferente do livro em ' + name)
    for folder in ['src','tests']:
        for source in (root / folder).rglob('*.cs'):
            name = source.relative_to(root)
            if not {'bin', 'obj'}.intersection(name.parts) and name.as_posix() not in stages['13']:
                raise ValueError('Fonte sem capítulo em ' + str(name))
    print(len(stages['13']), 'arquivos conferidos com a referência.')
    if len(sys.argv) == 2:
        for key, data in stages.items():
            write(Path(sys.argv[1]) / key, data)
    else:
        raise SystemExit('Informe um diretório novo para as etapas.')
