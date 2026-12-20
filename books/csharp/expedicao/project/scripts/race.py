from concurrent.futures import ThreadPoolExecutor
from threading import Barrier
from urllib.request import Request, urlopen
import json
import uuid

gate = Barrier(2, timeout=10)
parcel = dict(shipment=str(uuid.uuid4()), grams=750)


def send(parcel, wait=False):
    req = Request("http://api:8080/etiquetas", json.dumps(parcel).encode(),
                  {"Content-Type": "application/json"})
    if wait:
        gate.wait()
    with urlopen(req, timeout=10) as response:
        label = json.load(response)
    if (type(label["number"]) is not int or label["number"] <= 0
            or label != dict(parcel, number=label["number"])):
        raise ValueError(label)
    return label["number"]


with ThreadPoolExecutor(2) as pool:
    a, b = [pool.submit(send, parcel, True) for _ in range(2)]
    numbers = [a.result(), b.result()]
    if numbers[0] != numbers[1]:
        raise ValueError(numbers)

other = dict(shipment=str(uuid.uuid4()), grams=750)
another = send(other)
if another == numbers[0]:
    raise ValueError("Duas remessas diferentes receberam a mesma etiqueta.")
for item, number in sorted([(parcel["shipment"], numbers[0]), (other["shipment"], another)]):
    print(item, item, 750, number, sep="|")
