"""Reconstrói apenas os arquivos e substituições identificados no livro."""
from pathlib import Path
import re
import sys

root = Path(__file__).resolve().parents[1]
book = Path("/pt-br")
allowed = {
    "01r": ".gitattributes .gitignore Tarifa.slnx compose.yaml dev/Dockerfile global.json m src/Tarifa/Meter.cs src/Tarifa/Tarifa.csproj tests/Checks/Checks.csproj tests/Checks/MeterTests.cs",
    "01g": "",
    "02r": "",
    "02g": "",
    "02f": "",
    "03r": "",
    "03g": "",
    "03f": "",
    "04r": "",
    "04g": "",
    "04b": "",
    "04h": "",
    "04f": "",
    "05r": "",
    "05g": "",
    "05b": "",
    "05f": "",
    "06r": "",
    "06g": "",
    "06f": "",
    "07r": "tests/Checks/CalendarTests.cs",
    "07g": "",
    "07b": "tests/Checks/WindowTests.cs",
    "07h": "",
    "07e": "",
    "07f": "",
    "08r": "src/Tarifa/Desk.cs tests/Checks/DeskTests.cs",
    "08g": "",
    "09r": "src/Booth/Booth.csproj src/Booth/Program.cs tests/Checks/ApiTests.cs",
    "09g": "",
    "09b": "",
    "09h": "",
    "09f": "",
    "10x": "",
    "10r": "tests/Checks/VoucherTests.cs",
    "10g": "",
    "10b": "",
    "10h": "",
    "10f": "",
    "11c": "src/Tarifa/LegacyPrinter.cs tests/Checks/PrinterTests.cs",
    "11r": "",
    "11g": "",
    "11f": "",
    "12r": "",
    "12g": "",
    "12b": "",
    "12h": "",
    "12n": "",
    "12f": "",
    "12t": "tests/Checks/EdgeTests.cs",
    "12u": "",
    "12i": "",
    "12j": "",
    "12k": "",
    "12l": "",
    "12p": ".dockerignore Dockerfile compose.rede.yaml scripts/rede.sh",
}
files = re.compile(r"^\*\*Arquivo `([^`]+)`\*\*\n\n```\w+\n(.+?)^```$", re.M | re.S)
edits = re.compile(r"^\*\*Em `([^`]+)`, substitua\*\*\n\n```\w+\n(.+?)^```\n\n"
                   r"\*\*Por\*\*\n\n```\w+\n(.+?)^```$", re.M | re.S)
marker = re.compile(r"^\*\*Etapa `(\d\d[a-z])` · [^*\n]+\*\*$", re.M)


def reconstruct():
    current = {}
    for chapter in range(1, 13):
        page, = book.glob(f"{chapter:02} - *.md")
        text = page.read_text(encoding="utf-8")
        marks = list(marker.finditer(text))
        if [m[1] for m in marks] != [k for k in allowed if k.startswith(f"{chapter:02}")]:
            raise ValueError("Confira a sequência em " + page.name)
        start = 0
        for mark in marks:
            key = mark[1]
            chunk = text[start:mark.start()]
            start = mark.end()
            # O atalho é apresentado depois dos comandos completos no capítulo 1.
            if key == "01r":
                chunk += "\n" + text[marks[-1].end():]
            new = files.findall(chunk)
            expected = set(allowed[key].split())
            if len(new) != len(expected) or set(dict(new)) != expected:
                raise ValueError("Arquivos inesperados em " + key)
            stage = current.copy()
            stage.update(new)
            patches = edits.findall(chunk)
            if len(patches) != chunk.count("`, substitua**"):
                raise ValueError("Confira os blocos de substituição em " + key)
            for name, old, replacement in patches:
                if name not in stage or stage[name].count(old) != 1:
                    raise ValueError(f"Trecho ausente ou ambíguo em {key} / {name}")
                stage[name] = stage[name].replace(old, replacement)
            yield key, stage
            # O caminho A é uma experiência que parte de 09f e volta a ele.
            if key != "10x":
                current = stage


def write(path, data):
    path.mkdir(parents=True, exist_ok=False)
    for name, body in data.items():
        dest = path / name
        dest.parent.mkdir(exist_ok=True, parents=True)
        dest.write_text(body, encoding="utf-8")
        if name == "m":
            dest.chmod(0o755)


if __name__ == "__main__":
    stages = dict(reconstruct())
    final = stages["12p"]
    for name, data in final.items():
        if (root / name).read_bytes() != data.encode("utf-8"):
            raise ValueError("Referência diferente do livro em " + name)
    for folder in ("src/Tarifa", "src/Booth", "tests/Checks"):
        for source in (root / folder).glob("*.cs"):
            if folder + "/" + source.name not in final:
                raise ValueError("Fonte sem capítulo em " + source.name)
    print(len(final), "arquivos conferidos com a referência.")
    if len(sys.argv) == 2:
        for key, data in stages.items():
            write(Path(sys.argv[1]) / key, data)
    else:
        raise SystemExit("Informe um diretório novo para as etapas.")
