from collections import Counter
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from threading import Lock
from urllib.error import HTTPError
from urllib.request import Request, urlopen
import json
import time

counts, lock = Counter(), Lock()


class Relay(BaseHTTPRequestHandler):
    def reply(self, data, status=200):
        self.send_response(status)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        self.wfile.write(data)

    def do_GET(self):
        with lock:
            report = json.dumps(counts).encode()
        self.reply(report)

    def do_POST(self):
        body = self.rfile.read(int(self.headers["Content-Length"]))
        grams = json.loads(body)["grams"]
        req = Request("http://api:8080/etiquetas", body, {"Content-Type": "application/json"})
        try:
            with urlopen(req, timeout=3) as response:
                result = response.read()
        except HTTPError as error:
            self.reply(error.read(), error.code)
            return
        with lock:
            counts[grams] += 1
            first = counts[grams] == 1
        if grams == 801 and first:
            return
        if grams == 802:
            self.reply(b"{")
            return
        if grams == 805:
            wrong = dict(json.loads(result), grams=806)
            self.reply(json.dumps(wrong).encode())
            return
        if grams == 803:
            time.sleep(10)
        if grams == 804 and first:
            time.sleep(120)
            return
        self.reply(result)


ThreadingHTTPServer(("0.0.0.0", 8090), Relay).serve_forever()
