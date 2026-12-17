from concurrent.futures import ThreadPoolExecutor
from threading import Barrier
from urllib.request import Request, urlopen
import json
import uuid

gate = Barrier(2, timeout=10)
parcel = dict(shipment=str(uuid.uuid4()), grams=750)


def send():
    req = Request("http://api:8080/etiquetas", json.dumps(parcel).encode(),
                  {"Content-Type": "application/json"})
    gate.wait()
    with urlopen(req, timeout=10) as response:
        label = json.load(response)
    if label != dict(parcel, number=label["number"]) or label["number"] <= 0:
        raise ValueError(label)
    return label["number"]


with ThreadPoolExecutor(2) as pool:
    a, b = [pool.submit(send) for _ in range(2)]
    numbers = [a.result(), b.result()]
    if numbers[0] != numbers[1]:
        raise ValueError(numbers)
    print("Etiquetas recebidas", numbers)
