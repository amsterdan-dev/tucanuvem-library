"""Reconstrói os arquivos ensinados sem executar o texto livre nem os terminais."""
from pathlib import Path
import re
import sys

root = Path(__file__).resolve().parents[1]
book = Path("/pt-br")
allowed = [
    '.gitattributes .gitignore Cotador.slnx compose.yaml dev/Dockerfile global.json m src/Freight/Freight.csproj src/Freight/Tariff.cs tests/Checks/Checks.csproj tests/Checks/TariffTests.cs',
    'src/Freight/Parcel.cs tests/Checks/RuleTests.cs',
    'src/Freight/Rates.cs tests/Checks/StrategyTests.cs',
    'src/Freight/Adapters.cs tests/Checks/AdapterTests.cs',
    'src/Freight/Extras.cs tests/Checks/DecoratorTests.cs',
    'src/Freight/Route.cs tests/Checks/RouteTests.cs',
    'src/Freight/Quote.cs tests/Checks/StateTests.cs',
    'src/Freight/Ledger.cs tests/Checks/Lab.cs tests/Checks/StorageTests.cs',
    'src/Freight/Queries.cs tests/Checks/QueryTests.cs',
    'src/Freight/Booking.cs tests/Checks/TransactionTests.cs',
    'src/Freight/Ridge.cs tests/Checks/ExtensionTests.cs',
    'src/Desk/Desk.csproj src/Desk/Program.cs tests/Checks/ApiTests.cs',
    '.dockerignore Dockerfile compose.rede.yaml scripts/rede.sh',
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
    stages = dict(reconstruct())
    for name, data in stages['13'].items():
        if (root / name).read_text(encoding='utf-8') != data:
            raise ValueError('Referência diferente do livro em ' + name)
    for folder in ['src/Freight', 'src/Desk', 'tests/Checks']:
        project = root / folder
        for source in project.rglob('*.cs'):
            if source.relative_to(project).parts[0] in ('bin', 'obj'):
                continue
            name = source.relative_to(root).as_posix()
            if name not in stages['13']:
                raise ValueError('Fonte sem capítulo em ' + name)
    print(len(stages['13']), 'arquivos conferidos com a referência.')
    if len(sys.argv) == 2:
        for key, data in stages.items():
            write(Path(sys.argv[1]) / key, data)
    else:
        raise SystemExit('Informe um diretório novo para as etapas.')
