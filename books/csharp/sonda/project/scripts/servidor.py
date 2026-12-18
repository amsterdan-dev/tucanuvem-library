"""A origem do ensaio serve apenas o binário montado no volume temporário."""
import subprocess
import time
from pathlib import Path

pedido = Path('/tmp/iniciar')
ativo = Path('/tmp/ativo')
while True:
    if not pedido.exists():
        time.sleep(.1)
        continue
    with open('/tmp/feira.log', 'w') as log:
        processo = subprocess.Popen(
            ['dotnet', 'Feira.dll', '--urls', 'http://0.0.0.0:8080'],
            cwd='/tmp/binario', stdout=log, stderr=subprocess.STDOUT)
        ativo.touch()
        try:
            while pedido.exists():
                time.sleep(.1)
        finally:
            processo.terminate()
            processo.wait(timeout=15)
            ativo.unlink()
