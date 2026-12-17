import json
import sys
from urllib.request import urlopen

with urlopen(sys.argv[1] + "/chamados/42", timeout=5) as response:
    item = json.load(response)
assert item["id"] == 42 and isinstance(item["title"], str)
assert item["priority"] in ("normal", "urgente")
print(item["title"], item["priority"])
