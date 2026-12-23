namespace Shipping;

public static class Counter
{
    public const string Html = """
        <!doctype html>
        <html lang="pt-BR">
        <meta charset="utf-8">
        <meta name="viewport" content="width=device-width, initial-scale=1">
        <title>Expedição</title>
        <h1>Emitir etiqueta</h1>
        <form>
          <label>Remessa <input name="shipment" required></label>
          <label>Gramas <input type="number" name="grams" min="1" max="30000" required></label>
          <button>Emitir</button>
        </form>
        <p role="status"></p>
        <script>
        const form = document.querySelector('form');
        const statusLine = document.querySelector('[role=status]');
        const controls = form.querySelectorAll('input, button');
        form.oninput = () => { statusLine.textContent = ''; };
        form.onsubmit = async event => {
          event.preventDefault();
          const parcel = { shipment: form.elements.shipment.value,
                           grams: form.elements.grams.valueAsNumber };
          controls.forEach(control => { control.disabled = true; });
          statusLine.textContent = 'Enviando';
          try {
            const response = await fetch('/etiquetas', {
              method: 'POST', headers: { 'Content-Type': 'application/json' },
              body: JSON.stringify(parcel)
            });
            if (response.status === 409) {
              statusLine.textContent = 'Confira o peso da remessa';
            } else if (response.status === 400) {
              statusLine.textContent = 'Confira os dados';
            } else {
              if (response.status !== 200) throw new Error();
              const data = await response.json();
              if (data.shipment !== parcel.shipment.toLowerCase() || data.grams !== parcel.grams ||
                  !Number.isInteger(data.number) || data.number <= 0) throw new Error();
              statusLine.textContent = 'Etiqueta #' + data.number + ' · ' + data.grams + ' g';
            }
          } catch {
            statusLine.textContent = 'Sem confirmação. Preserve a remessa.';
          } finally {
            controls.forEach(control => { control.disabled = false; });
          }
        };
        </script>
        </html>
        """;
}
