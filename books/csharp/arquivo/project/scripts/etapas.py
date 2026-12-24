"""Reconstrói os arquivos ensinados sem executar o texto livre nem os terminais."""
from pathlib import Path
import re
import sys

root = Path(__file__).resolve().parents[1]
book = root.parent / 'pt-br'
allowed = [
    '.gitattributes .gitignore Arquivo.slnx compose.yaml dev/Dockerfile global.json m src/Arquivo/Arquivo.csproj src/Arquivo/Program.cs tests/Checks/BoundaryTests.cs tests/Checks/Checks.csproj',
    'src/Arquivo/Accounts.cs src/Arquivo/Registry.cs tests/Checks/Lab.cs tests/Checks/SessionTests.cs',
    'src/Arquivo/Cabinet.cs src/Arquivo/Permissions.cs tests/Checks/ReadingTests.cs',
    'src/Arquivo/Changes.cs tests/Checks/SharingTests.cs',
    'src/Arquivo/Recovery.cs tests/Checks/RecoveryTests.cs',
    'tests/Checks/FactorTests.cs',
    'tests/Checks/OriginTests.cs',
    '.dockerignore Dockerfile compose.lab.yaml scripts/cluster.sh scripts/init.sh scripts/visit.sh',
    'src/Arquivo/Tokens.cs tests/Checks/SchemeTests.cs',
    'compose.id.yaml scripts/federation.sh scripts/provider.sh scripts/realm.py scripts/service.sh',
    'browser/Dockerfile browser/login.mjs browser/matrix.mjs',
    'src/Arquivo/Trail.cs tests/Checks/TrailTests.cs',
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
        expected = set(names.split())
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
    if len(sys.argv) == 4 and sys.argv[2] == '--etapa':
        for key, data in reconstruct():
            if key == sys.argv[3]:
                dest = Path(sys.argv[1]) / key
                if dest.exists():
                    raise SystemExit(f'Destino já existe: {dest}')
                write(dest, data)
                print(f'Etapa {key} em {dest}')
                raise SystemExit(0)
        raise SystemExit('Informe uma etapa de 01 a 12.')
    stages = dict(reconstruct())
    for name, data in stages['12'].items():
        if (root / name).read_text(encoding='utf-8') != data:
            raise ValueError('Referência diferente do livro em ' + name)
    for folder in ['src/Arquivo', 'tests/Checks']:
        base = root / folder
        for source in base.rglob('*.cs'):
            if source.relative_to(base).parts[0] in ('bin', 'obj'):
                continue
            name = source.relative_to(root).as_posix()
            if name not in stages['12']:
                raise ValueError('Fonte sem capítulo em ' + name)
    print(len(stages['12']), 'arquivos conferidos com a referência.')
    if len(sys.argv) == 2:
        for key, data in stages.items():
            write(Path(sys.argv[1]) / key, data)
    else:
        raise SystemExit('Informe um diretório novo para as etapas.')
