"""Reconstrói os arquivos ensinados sem executar o texto livre nem os terminais."""
from pathlib import Path
import re
import sys

root = Path(__file__).resolve().parents[1]
book = root.parent / 'pt-br'
allowed = [
    '.gitignore .gitattributes global.json dev/Dockerfile compose.yaml m '
    'src/Shipping/Shipping.csproj src/Shipping/Dispatch.cs src/Shipping/Depot.cs '
    'src/Shipping/Program.cs tests/Checks/Checks.csproj tests/Checks/DispatchTests.cs',
    'tests/Checks/RetryTests.cs',
    'src/Shipping/Postage.cs tests/Checks/PostageTests.cs',
    'src/Shipping/Quotes.cs tests/Checks/CarrierTests.cs tests/Checks/QuoteTests.cs',
    'tests/Checks/PostageProperties.cs',
    'Shipping.slnx tests/Checks/HttpTests.cs',
    '.dockerignore Dockerfile compose.prova.yaml scripts/rede.sh',
    'tests/Checks/SnapshotTests.cs',
    'labs/Contract/Contract.csproj labs/Contract/Program.cs labs/Contract/approved.json scripts/contract.sh',
    'compose.lab.yaml scripts/db.sh scripts/race.py sql/001-up.sql src/Shipping/PgCarrier.cs',
    'scripts/faults.sh scripts/partner.py src/Shipping/Partner.cs',
    'src/Shipping/Reviews.cs tests/Checks/AccessTests.cs',
    'scripts/messages.sh',
    'tests/Checks/ArchitectureTests.cs',
    'compose.browser.yaml labs/Browser/Dockerfile labs/Browser/journey.mjs scripts/browser.sh src/Shipping/Counter.cs',
    'labs/Metrics/Ms/Cost.cs labs/Metrics/Ms/Ms.csproj labs/Metrics/Nu/Nu.csproj labs/Metrics/Nu/Tariff.cs labs/Metrics/Rate/Rate.csproj scripts/metrics.sh',
    'compose.load.yaml scripts/load.js scripts/load.sh',
    'scripts/rehearse.sh sql/002-down.sql sql/002-up.sql',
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
    for name, data in stages['18'].items():
        if (root / name).read_text(encoding='utf-8') != data:
            raise ValueError('Referência diferente do livro em ' + name)
    for folder in ['src/Shipping', 'tests/Checks']:
        for source in (root / folder).glob('*.cs'):
            if folder + '/' + source.name not in stages['18']:
                raise ValueError('Fonte sem capítulo em ' + source.name)
    print(len(stages['18']), 'arquivos conferidos com a referência.')
    if len(sys.argv) == 2:
        for key, data in stages.items():
            write(Path(sys.argv[1]) / key, data)
    else:
        raise SystemExit('Informe um diretório novo para as dezoito etapas.')
