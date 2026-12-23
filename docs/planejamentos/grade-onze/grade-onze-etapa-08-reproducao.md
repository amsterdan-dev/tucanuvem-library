# Grade Onze · reprodução da simulação por perfil

**23/12/2026 · Etapa 08 · v021.** Use o arquivo Markdown original. O anexo contém os testes complementares do [relatório](grade-onze-etapa-08-simulacao.md). Cada perfil tem um banco descartável. As ações de um perfil não dão continuidade aos pedidos de outro. Para acompanhar uma encomenda única do início à reposição, use `./dev acceptance` no projeto.

## Preparar

Salve este arquivo com o nome original numa pasta de trabalho. Abra um shell compatível com Git e Docker Compose nessa pasta. Confira os arquivos da seção final antes de aplicá-los. O comando de extração copia apenas o bloco marcado como diff.

```sh
set -e
git clone https://github.com/caranguejo-mg/grade-onze.git grade-onze-ensaio
cd grade-onze-ensaio
git switch --detach 9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8
mkdir -p .local
sed -n '/^```diff$/,/^```$/p' ../grade-onze-etapa-08-reproducao.md | sed '1d;$d' > .local/perfis.patch
git apply --check .local/perfis.patch
git apply .local/perfis.patch
git diff --exit-code
git status --short
```

O diff acrescenta arquivos ao clone descartável e preserva os arquivos rastreados. A cópia temporária de `scripts/integration.sh` troca a seleção do Playwright e preserva a preparação e o descarte da base. Os dados e pagamentos são fictícios. As credenciais de laboratório são geradas durante o ensaio. Mantenha os logs em privado.

## Executar uma rodada por vez

```sh
sh .local/simular.sh compradora
sh .local/simular.sh capita
sh .local/simular.sh operadora
```

O perfil `compradora` começa com a prova pública de Coleções que já existe no repositório. Ela verifica a renderização inicial das duas ofertas com o servidor de desenvolvimento ainda frio, antes de abrir os cinco contextos móveis. A primeira sessão de 320 px usa azul M. O banco desta reprodução deve conter cinco compras com uma captura por compra. A venda adicional do ensaio anterior pertence à tentativa interrompida e não é criada aqui.

Em caso de falha, preserve o primeiro resultado, confira as condições iniciais e repita o comando do perfil numa base nova. Caso o Docker esgote as redes automáticas, defina `TEST_SUBNET` com uma faixa privada livre. Consulte o [guia do ambiente](https://github.com/caranguejo-mg/grade-onze/blob/9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8/docs/desenvolvimento.md). A prova com agentes não fornece medidas de autonomia humana nem autorização para operar.

## Arquivos adicionais

```diff
diff --git a/scripts/compradora.sql b/scripts/compradora.sql
new file mode 100644
--- /dev/null
+++ b/scripts/compradora.sql
@@ -0,0 +1,37 @@
+\set ON_ERROR_STOP on
+BEGIN READ ONLY;
+SET LOCAL ROLE grade_schema;
+DO $check$
+DECLARE
+    shop integer;
+    expected integer;
+    title text;
+    unit integer;
+    totals bigint[];
+BEGIN
+    FOR shop,title,expected,unit IN VALUES (2,'Maré',2,15990),(1,'Aurora',3,14990) LOOP
+        PERFORM set_config('app.store_id',lpad(shop::text,32,'0')::uuid::text,true);
+        SELECT array[(SELECT count(*) FROM direct_orders),
+              (SELECT count(DISTINCT intent) FROM direct_orders),
+              (SELECT count(*) FROM payment_orders),
+              (SELECT count(*) FROM payment_attempts),
+              (SELECT count(*) FROM stock_allocations),
+              (SELECT count(*) FROM direct_operations WHERE verb='checkout'),
+              (SELECT count(*) FROM payment_movements),
+              (SELECT count(DISTINCT d.id) FROM direct_orders d
+                  JOIN payment_orders p ON d.store_id=p.store_id AND d.id=p.order_id AND d.actor=p.actor
+                  JOIN payment_attempts t ON t.store_id=p.store_id AND t.order_id=p.order_id
+                  JOIN payment_movements m ON m.store_id=t.store_id AND m.order_id=t.order_id AND m.attempt_id=t.id
+                  JOIN stock_allocations a ON a.store_id=p.store_id AND a.order_id=p.order_id
+                  WHERE p.total_cents=(d.details->>'total_cents')::bigint AND a.quantity=1
+                  AND a.state='committed' AND a.cancelled=0 AND m.action='capture'
+                  AND m.amount=p.total_cents AND m.amount=unit)]
+        INTO totals;
+        IF NOT (expected=ALL(totals)) THEN
+            RAISE EXCEPTION 'Divergência entre pedidos, movimentos e estoque em %',title;
+        END IF;
+        RAISE NOTICE 'AUDITORIA % | % pedidos e capturas únicas | % centavos',title,expected,expected*unit;
+    END LOOP;
+END
+$check$;
+ROLLBACK;
diff --git a/web/e2e/movel.d.mts b/web/e2e/movel.d.mts
new file mode 100644
--- /dev/null
+++ b/web/e2e/movel.d.mts
@@ -0,0 +1,15 @@
+import type { OrderReceipt } from "../src/api/generated/models";
+
+export declare function verify(
+  items: OrderReceipt[],
+  expected: {
+    host: string;
+    id: string;
+    intent: string;
+    attempt: string;
+    sku: string;
+    size: string;
+    print: string;
+    cents: number;
+  },
+): boolean;
diff --git a/web/e2e/movel.mjs b/web/e2e/movel.mjs
new file mode 100644
--- /dev/null
+++ b/web/e2e/movel.mjs
@@ -0,0 +1,27 @@
+export function verify(items, e) {
+  if (items.length !== 1) return false;
+  const [sale] = items,
+    [piece] = sale.lines,
+    payment = sale.payment;
+  return Boolean(
+    sale.id &&
+    sale.id === e.id &&
+    sale.host === e.host &&
+    sale.intent === e.intent &&
+    sale.delivery === "pickup" &&
+    sale.lines.length === 1 &&
+    piece.sku === e.sku &&
+    piece.quantity === 1 &&
+    piece.size === e.size &&
+    piece.print === e.print &&
+    sale.total_cents === e.cents &&
+    payment.total_cents === e.cents &&
+    payment.order_id === e.id &&
+    payment.attempt_id === e.attempt &&
+    payment.currency === "BRL" &&
+    payment.status === "paid" &&
+    payment.captured_cents === e.cents &&
+    payment.excess_cents === 0 &&
+    payment.refunded_cents === 0,
+  );
+}
diff --git a/web/e2e/movel.spec.ts b/web/e2e/movel.spec.ts
new file mode 100644
--- /dev/null
+++ b/web/e2e/movel.spec.ts
@@ -0,0 +1,234 @@
+import { expect, test, type Page } from "@playwright/test";
+import type { OrderReceipt, OrderPage } from "../src/api/generated/models";
+import { verify } from "./movel.mjs";
+import { checkLayout } from "./team-support";
+
+const matrix = [
+  ["aurora", 320, "Azul", "AZ", "M", "LUA 10"],
+  ["mare", 360, "Verde", "VD", "G", "SOL 11"],
+  ["aurora", 375, "Branca", "BR", "P", "LUZ 12"],
+  ["mare", 390, "Azul", "AZ", "GG", "MAR 13"],
+  ["aurora", 430, "Verde", "VD", "G", "ECO 14"],
+] as const;
+
+const central = "http://central.localhost:5173/colecoes";
+const btn = (p: Page, name: string) => p.getByRole("button", { name, exact: true });
+async function choose(p: Page, name: string) {
+  const input = p.getByRole("radio", { name, exact: true });
+  await expect(input).toBeEnabled();
+  await input.locator("..").tap();
+  await expect(input).toBeChecked();
+}
+async function browse(p: Page, host: string) {
+  const stats = { failedScripts: 0, badScripts: 0, errors: 0 };
+  p.on("pageerror", () => {
+    stats.errors++;
+  });
+  p.on("requestfailed", (r) => {
+    if (r.resourceType() === "script") stats.failedScripts++;
+  });
+  p.on("response", (r) => {
+    if (r.request().resourceType() === "script" && r.status() >= 400) stats.badScripts++;
+  });
+  const started = Date.now();
+  const home = await p.goto(central);
+  expect(home?.status()).toBe(200);
+  const loaded = Date.now();
+  const box = p.getByRole("searchbox", { name: "Buscar camisas" });
+  try {
+    await expect(box).toBeEnabled();
+  } finally {
+    console.log("BUSCA", host, loaded - started, Date.now() - loaded, JSON.stringify(stats));
+  }
+  await box.fill("ORLA-27");
+  const [market] = await Promise.all([
+    p.waitForResponse((r) => r.url().endsWith("/api/marketplace?q=ORLA-27")),
+    btn(p, "Buscar").tap(),
+  ]);
+  expect(market.status()).toBe(200);
+  const offers = p.locator(".market-offer");
+  await expect(offers).toHaveCount(2);
+  for (const store of ["mare", "aurora"])
+    await expect(offers.filter({ hasText: store + ".localhost" })).toHaveAttribute(
+      "href",
+      "//" + store + ".localhost:5173/loja?camisa=ORLA-27",
+    );
+  const [state] = await Promise.all([
+    p.waitForResponse(
+      (r) => r.url() === "http://" + host + ":5173/api/session" && r.request().method() === "GET",
+    ),
+    offers.filter({ hasText: host }).tap(),
+  ]);
+  await expect(p).toHaveURL("http://" + host + ":5173/loja?camisa=ORLA-27");
+  await expect(p.locator(".shop-account")).toContainText(host);
+  return state.status();
+}
+for (const [store, width, color, code, size, print] of matrix)
+  test.describe(store + " " + width, () => {
+    test.use({
+      viewport: { width, height: 840 },
+      hasTouch: true,
+      isMobile: true,
+      deviceScaleFactor: 2,
+      reducedMotion: width < 370 ? "reduce" : "no-preference",
+    });
+    test("toque · pedido, recuperação, pagamento e recibo", async ({ page, context }) => {
+      const secret = process.env.DEMO_PASSWORD;
+      if (!secret) throw new Error("Dados de teste ausentes");
+      const host = store + ".localhost",
+        origin = "http://" + host + ":5173",
+        sku = "ORLA-27-" + code,
+        cents = store === "mare" ? 15990 : 14990;
+      const total = (cents / 100).toFixed(2).replace(".", ",");
+      const url = origin + "/api/orders";
+      const elapsed = Date.now();
+      expect((await context.cookies()).length).toBe(0);
+      expect(await browse(page, host)).toBe(401);
+      expect(await page.evaluate(() => navigator.maxTouchPoints > 0 && innerWidth)).toBe(width);
+      await expect(page.locator(".shop-selection .shop-price")).toContainText(total);
+      await choose(page, color);
+      await page.getByText("Guia de medidas", { exact: true }).tap();
+      await expect(
+        page.getByRole("table", { name: "Medidas da camisa em centímetros" }),
+      ).toBeVisible();
+      await choose(page, size);
+      await btn(page, "Entrar para comprar").tap();
+      await page.getByLabel("E-mail").fill("lia@example.test");
+      await page.getByLabel("Senha", { exact: true }).fill(secret);
+      await btn(page, "Entrar na loja").tap();
+      await expect(btn(page, "Adicionar ao carrinho")).toBeEnabled();
+      await expect(page.getByRole("radio", { name: color, exact: true })).toBeChecked();
+      await expect(page.getByRole("radio", { name: size, exact: true })).toBeChecked();
+      await page.getByLabel("Estampa", { exact: true }).fill(print);
+      await expect(page.locator(".shop-current")).toContainText(
+        color + " · " + sku + " · " + size + " · " + print,
+      );
+      await expect(
+        page.locator(".shop-stage .shop-print text").filter({ hasText: print.slice(-2) }),
+      ).toBeVisible();
+      await btn(page, "Adicionar ao carrinho").tap();
+      await expect(page.locator(".cart-line")).toHaveCount(1);
+      await choose(page, "Retirada grátis");
+      await btn(page, "Revisar pedido").tap();
+      await expect(page.getByRole("heading", { name: "Revisar pedido" })).toBeVisible();
+      await expect(page.locator(".sale-pieces")).toContainText(print);
+      await expect(page.locator(".sale-total")).toContainText(total);
+      await checkLayout(page);
+      const writes: OrderReceipt[] = [];
+      await page.route(url, async (route) => {
+        if (route.request().method() !== "POST") return route.continue();
+        const res = await route.fetch();
+        expect(res.status()).toBe(200);
+        writes.push(await res.json());
+        await route.abort();
+      });
+      await btn(page, "Confirmar pedido").tap();
+      await expect(page.getByText(/Confirmação pendente/).first()).toBeVisible();
+      const sale = writes[0];
+      if (!sale) throw new Error("Pedido ausente");
+      expect(
+        sale.host === host &&
+          sale.total_cents === cents &&
+          sale.delivery === "pickup" &&
+          sale.payment.status === "queued",
+      ).toBe(true);
+      await page.reload();
+      await expect(btn(page, "Revisar pedido")).toHaveCount(0);
+      await btn(page, "Consultar pedido").tap();
+      await btn(page, "Abrir pedido " + sale.id).tap();
+      await expect(page.getByRole("heading", { name: "Pedido registrado" })).toBeVisible();
+      const actions: string[] = [];
+      page.on("request", (req) => {
+        if (req.method() === "POST" && req.url() === url + "/" + sale.id + "/events")
+          actions.push(req.postDataJSON().action);
+      });
+      const event = async (label: string, status: string) => {
+        const [response] = await Promise.all([
+          page.waitForResponse(
+            (r) => r.url() === url + "/" + sale.id + "/events" && r.request().method() === "POST",
+          ),
+          btn(page, label).tap(),
+        ]);
+        expect(response.status()).toBe(200);
+        const result: OrderReceipt = await response.json();
+        expect(result.payment.status).toBe(status);
+        expect(result.payment.attempt_id === sale.payment.attempt_id && result.id === sale.id).toBe(
+          true,
+        );
+        return result;
+      };
+      if (store === "mare") {
+        await event("Simular falha na resposta", "uncertain");
+        await expect(btn(page, "Simular pagamento")).toHaveCount(0);
+        await event("Conciliar cobrança", "pending");
+      } else await event("Emitir cobrança de teste", "pending");
+      const paid = await event("Simular pagamento", "paid");
+      await expect(page.getByText(/Pagamento confirmado/).first()).toBeVisible();
+      expect(actions).toEqual(
+        store === "mare" ? ["timeout", "reconcile", "capture"] : ["issue", "capture"],
+      );
+      expect(writes.length).toBe(1);
+      const e = {
+        host,
+        id: sale.id,
+        intent: sale.intent,
+        attempt: sale.payment.attempt_id,
+        sku,
+        size,
+        print,
+        cents,
+      };
+      expect(verify([paid], e)).toBe(true);
+      const returning = await context.newPage();
+      await page.close();
+      expect(await browse(returning, host)).toBe(200);
+      const [history] = await Promise.all([
+        returning.waitForResponse((r) => r.url() === url + "?scope=personal"),
+        btn(returning, "Meus pedidos").tap(),
+      ]);
+      expect(history.status()).toBe(200);
+      const items = ((await history.json()) as OrderPage).items;
+      expect(items.every((item) => item.host === host)).toBe(true);
+      expect(
+        verify(
+          items.filter((item) => item.intent === sale.intent),
+          e,
+        ),
+      ).toBe(true);
+      await btn(returning, "Abrir pedido " + sale.id).tap();
+      await expect(returning.locator(".sale-pieces")).toContainText(print);
+      await expect(returning.locator(".sale-pieces")).toContainText(
+        sku + " · " + color + " · " + size,
+      );
+      await expect(
+        returning.locator(".sale-total").filter({ hasText: "Total do pedido" }),
+      ).toContainText(total);
+      await expect(
+        returning.locator(".sale-total").filter({ hasText: "Pago após estornos" }),
+      ).toContainText(total);
+      await expect(returning.getByText(/Pagamento confirmado/).first()).toBeVisible();
+      await expect(btn(returning, "Simular pagamento")).toHaveCount(0);
+      await checkLayout(returning);
+      const [exit] = await Promise.all([
+        returning.waitForResponse(
+          (r) => r.url() === origin + "/api/session" && r.request().method() === "DELETE",
+        ),
+        btn(returning, "Sair").tap(),
+      ]);
+      expect(exit.status()).toBe(204);
+      expect((await returning.request.get(origin + "/api/session")).status()).toBe(401);
+      await expect(btn(returning, "Entrar para comprar")).toBeVisible();
+      expect((await returning.locator("body").innerText()).includes(sale.id)).toBe(false);
+      console.log(
+        "COMPRADORA",
+        store,
+        width,
+        color,
+        size,
+        cents,
+        actions.length,
+        Date.now() - elapsed,
+        "ok",
+      );
+    });
+  });
diff --git a/web/e2e/campanha-simulada.ts b/web/e2e/campanha-simulada.ts
new file mode 100644
--- /dev/null
+++ b/web/e2e/campanha-simulada.ts
@@ -0,0 +1,222 @@
+import { expect, type APIRequestContext, type Browser, type Page } from "@playwright/test";
+import type { CampaignView } from "../src/api/generated/models";
+import { checkLayout } from "./team-support";
+
+function demo() {
+  if (!process.env.DEMO_PASSWORD) throw Error("Falta a conta de teste");
+  return process.env.DEMO_PASSWORD;
+}
+function button(page: Page, name: string) {
+  return page.getByRole("button", { name, exact: true });
+}
+async function press(page: Page, name: string) {
+  const b = button(page, name);
+  await expect(b).toBeEnabled();
+  await b.tap();
+}
+async function login(page: Page, url: string, who: "ana" | "bia", team: string) {
+  const first = await page.goto(url);
+  expect(first?.status()).toBe(200);
+  expect((await first?.text())?.includes(team)).toBe(false);
+  await expect(page.locator(".roster")).toHaveCount(0);
+  await press(page, "Entrar");
+  const modal = page.getByRole("dialog", { name: "Sua conta" });
+  await modal.getByLabel("E-mail", { exact: true }).fill(who + "@example.test");
+  await modal.getByLabel("Senha", { exact: true }).fill(demo());
+  await press(page, "Entrar na loja");
+  await expect(button(page, team)).toBeVisible();
+  if (!url.includes("?")) {
+    await page.getByRole("searchbox", { name: "Filtrar campanhas" }).fill(team);
+    await press(page, team);
+  }
+  await expect(page.locator(".roster-banner h2")).toHaveText(team);
+}
+async function post(page: Page, url: string, key: string) {
+  const [response] = await Promise.all([
+    page.waitForResponse((r) => r.url() === url && r.request().method() === "POST"),
+    press(page, key),
+  ]);
+  expect(response.status()).toBe(200);
+  return (await response.json()) as CampaignView;
+}
+function fields(page: Page) {
+  const form = page.locator(".roster-form");
+  return {
+    form,
+    name: form.getByLabel("Nome na camisa", { exact: true }),
+    number: form.getByRole("textbox", { name: "Número da camisa" }),
+    size: (label: string) => form.getByRole("combobox", { name: label, exact: true }),
+  };
+}
+async function fill(page: Page, kit: boolean, cap: boolean) {
+  const { form, name, number, size } = fields(page);
+  await name.fill(cap ? "Ana" : "Bia");
+  await number.fill("10");
+  if (kit) {
+    if (!cap) {
+      await size("Função").selectOption("keeper");
+      await expect(form).toContainText("Camisa verde de goleira");
+    }
+    await size("Camisa do kit").selectOption(cap ? "M" : "G");
+    await size("Calção").selectOption(cap ? "G" : "GG");
+    await expect(button(page, "Salvar uniforme")).toBeDisabled();
+    await size("Meião").selectOption("P");
+  } else {
+    await size("Camisa azul").selectOption(cap ? "M" : "G");
+    await size("Camisa branca").selectOption(cap ? "P" : "M");
+  }
+}
+export async function campanha(
+  cap: Page,
+  browser: Browser,
+  request: APIRequestContext,
+  loja: "aurora" | "mare",
+) {
+  const kit = loja === "mare";
+  const origin = "http://" + loja + ".localhost:5173";
+  const team = kit ? "Maré de Prata" : "Aurora do Farol";
+  const loginEditor = await request.post(origin + "/api/session", {
+    headers: { Origin: origin },
+    data: { email: (kit ? "rita" : "lia") + "@example.test", password: demo() },
+  });
+  expect(loginEditor.status()).toBe(200);
+  const { csrf } = await loginEditor.json();
+  const resp = await request.post(origin + "/api/campaigns", {
+    headers: { Origin: origin, "X-CSRF-Token": csrf, "Idempotency-Key": crypto.randomUUID() },
+    data: {
+      team,
+      captain_email: "ana@example.test",
+      closes_at: new Date(Date.now() + 86400000).toISOString(),
+      model: "Onda 2027",
+      profile: kit ? "kit" : "shirts",
+      exclusive: true,
+      minimum: 1,
+      prices: kit ? { kit: 19990 } : { blue: 10000, white: 11000 },
+      art: kit ? { kit: "Espuma do mar" } : { blue: "Listrada", white: "Clara" },
+      art_policy: kit ? "group" : "joint",
+    },
+  });
+  expect(resp.status()).toBe(200);
+  const created = (await resp.json()) as CampaignView;
+  expect(created.art_policy).toBe(kit ? "group" : "joint");
+  const api = origin + "/api/campaigns/" + created.id;
+  const act = api + "/actions";
+  const uniform = api + "/uniform";
+  const dir = origin + "/time";
+  const link = dir + "?campanha=" + created.id;
+  const mobile = await browser.newContext({
+    locale: "pt-BR",
+    isMobile: true,
+    hasTouch: true,
+    viewport: { width: kit ? 320 : 390, height: 850 },
+    reducedMotion: "reduce",
+  });
+  try {
+    const player = await mobile.newPage();
+    await login(cap, link, "ana", team);
+    await post(cap, act, "Aceitar proposta 1");
+    await cap.getByLabel("E-mail da atleta", { exact: true }).fill("bia@example.test");
+    await post(cap, act, "Convidar atleta");
+    await fill(cap, kit, true);
+    await login(player, link, "bia", team);
+    await post(player, act, "Entrar no time");
+    await fill(player, kit, false);
+    const own = await post(player, uniform, "Salvar uniforme");
+    await expect(fields(player).form.getByRole("status")).toContainText("Camisa 10 confirmada");
+    const [conflict] = await Promise.all([
+      cap.waitForResponse((r) => r.url() === uniform && r.request().method() === "POST"),
+      press(cap, "Salvar uniforme"),
+    ]);
+    const conflito = [conflict.status(), (await conflict.json()).code];
+    expect(conflito).toEqual([409, "number_taken"]);
+    const { form, name, number, size } = fields(cap);
+    await expect(form.getByRole("alert")).toContainText(/camisa 10 já foi escolhida.*Experimente/);
+    await expect(number).toBeFocused();
+    await expect(name).toHaveValue("Ana");
+    await expect(size(kit ? "Camisa do kit" : "Camisa azul")).toHaveValue("M");
+    await expect(size(kit ? "Meião" : "Camisa branca")).toHaveValue("P");
+    if (kit) await expect(size("Calção")).toHaveValue("G");
+    await number.fill("11");
+    const second = await post(cap, uniform, "Salvar uniforme");
+    expect(second.choice).toMatchObject({
+      name: "ANA",
+      number: 11,
+      role: "player",
+      sizes: kit ? { kit: "M", shorts: "G", socks: "P" } : { blue: "M", white: "P" },
+    });
+    await expect(form.getByRole("status")).toContainText("Camisa 11 confirmada");
+    const board = cap.locator(".roster-board");
+    await expect(board).not.toContainText("BIA");
+    await press(cap, "Lista");
+    await expect(cap.locator(".roster-list li")).toHaveCount(2);
+    const numeros = second.roster.map((s) => s.number).sort((x, y) => x - y);
+    await checkLayout(cap);
+
+    let capturas = 0;
+    player.on("request", (req) => {
+      if (req.url() === act && req.method() === "POST" && req.postDataJSON()?.event === "capture")
+        capturas++;
+    });
+    await press(player, "Revisar pedido do time");
+    const dialog = player.getByRole("dialog");
+    await expect(dialog).toContainText("BIA");
+    await expect(dialog).toContainText(kit ? "199,90" : "210,00");
+    const order = await post(player, act, "Confirmar pedido do time");
+    expect(order.receipts).toHaveLength(1);
+    const id = order.receipts[0]!.payment.order_id;
+    const issue = await post(player, act, "Emitir cobrança de teste");
+    expect(issue.receipts[0]!.payment.status).toBe("pending");
+    await press(player, "Simular pagamento");
+    const paid = await post(player, act, "Confirmar pagamento simulado");
+    expect(paid.receipts[0]!.payment).toMatchObject({
+      status: "paid",
+      total_cents: kit ? 19990 : 21000,
+      excess_cents: 0,
+    });
+    const ticket = player.locator(".team-ticket");
+    await expect(ticket).toContainText("Pagamento confirmado");
+    await expect(ticket).toContainText("Camisa 10");
+    await expect(button(player, "Simular pagamento")).toHaveCount(0);
+    const [res] = await Promise.all([
+      cap.waitForResponse((r) => r.url() === api && r.request().method() === "GET"),
+      press(cap, "Atualizar elenco"),
+    ]);
+    expect(res.status()).toBe(200);
+    const latest = (await res.json()) as CampaignView;
+    expect(latest.sizes).toMatchObject(
+      kit
+        ? { green: { G: 1 }, shorts: { GG: 1 }, socks: { P: 1 } }
+        : { blue: { G: 1 }, white: { M: 1 } },
+    );
+    const pending = cap.locator(".roster-tasks");
+    await expect(pending.locator("summary")).toContainText("Pendências do time (1)");
+    await pending.locator("summary").tap();
+    await expect(pending).toContainText("camisa 11");
+    await expect(pending).not.toContainText(/BIA|R\$|recibo|pagamento|@example/i);
+    await expect(cap.locator(".team-ticket")).toHaveCount(0);
+    await expect(cap.locator(".roster-minimum")).toContainText("Mínimo atingido");
+    await press(player, "Sair");
+    await expect(button(player, "Entrar")).toBeEnabled();
+    await expect(ticket).toHaveCount(0);
+    await login(player, dir, "bia", team);
+    await expect(ticket).toContainText("Pagamento confirmado");
+    await expect(ticket).toContainText(kit ? "199,90" : "210,00");
+    await expect(ticket).toContainText("Camisa 10");
+    await expect(ticket.locator(".team-lines li")).toHaveCount(kit ? 1 : 2);
+    await expect(button(player, "Simular pagamento")).toHaveCount(0);
+    await checkLayout(player);
+    const reencontrado = (await ticket.locator(".team-reference").textContent()) === id;
+    return {
+      conflito,
+      numeros,
+      escolha: own.choice,
+      capturas,
+      pago: paid.receipts[0]!.payment.captured_cents,
+      atendimento: latest.counts,
+      recibosDaCapita: latest.receipts.length,
+      reencontrado,
+    };
+  } finally {
+    await mobile.close();
+  }
+}
diff --git a/web/e2e/simulacao-capita.spec.ts b/web/e2e/simulacao-capita.spec.ts
new file mode 100644
--- /dev/null
+++ b/web/e2e/simulacao-capita.spec.ts
@@ -0,0 +1,29 @@
+import { expect, test } from "@playwright/test";
+import { campanha } from "./campanha-simulada";
+
+test.use({
+  viewport: { width: 360, height: 850 },
+  isMobile: true,
+  hasTouch: true,
+  reducedMotion: "reduce",
+});
+
+for (const loja of ["aurora", "mare"] as const) {
+  test("Capitã e atleta · " + loja, async ({ page, browser, request }) => {
+    const kit = loja === "mare";
+    const observacao = await campanha(page, browser, request, loja);
+    expect(observacao.conflito).toEqual([409, "number_taken"]);
+    expect(observacao.numeros).toEqual([10, 11]);
+    expect(observacao.escolha).toEqual(
+      kit
+        ? { name: "BIA", number: 10, role: "keeper", sizes: { kit: "G", shorts: "GG", socks: "P" } }
+        : { name: "BIA", number: 10, role: "player", sizes: { blue: "G", white: "M" } },
+    );
+    expect(observacao.capturas).toEqual(1);
+    expect(observacao.pago).toEqual(kit ? 19990 : 21000);
+    expect(observacao.atendimento).toEqual(kit ? { kit: 1 } : { blue: 1, white: 1 });
+    expect(observacao.recibosDaCapita).toEqual(0);
+    expect(observacao.reencontrado).toBe(true);
+    console.log("PILOTO", loja, JSON.stringify(observacao));
+  });
+}
diff --git a/web/e2e/sim-kit.spec.ts b/web/e2e/sim-kit.spec.ts
new file mode 100644
--- /dev/null
+++ b/web/e2e/sim-kit.spec.ts
@@ -0,0 +1,365 @@
+import { expect, test, type APIRequestContext, type Page, type Response } from "@playwright/test";
+import type {
+  CampaignView,
+  FactoryBoard,
+  FactoryCommand,
+  DispatchBoard,
+} from "../src/api/generated/models";
+import { checkLayout } from "./team-support";
+
+const origin = "http://mare.localhost:5173";
+const campaigns = origin + "/api/campaigns";
+const day = 86400000;
+
+async function openBench(page: Page, address: string, base: string) {
+  const routes = new Map([
+    [origin + "/api/session", "sessão"],
+    [campaigns, "times"],
+    [campaigns + base, "campanha"],
+    [campaigns + base + "/artwork", "arte"],
+    [campaigns + base + "/factory", "bancada"],
+  ]);
+  const statuses: string[] = [];
+  const record = (response: Response) => {
+    const route = routes.get(response.url());
+    if (route && response.request().method() === "GET")
+      statuses.push(route + " " + response.status());
+  };
+  page.on("response", record);
+  const panel = page.getByRole("region", { name: "Bancada de produção" });
+  const start = panel.getByLabel("Início em São Paulo", { exact: true });
+  try {
+    await page.goto(address);
+    await expect(start).toBeVisible();
+    return start;
+  } catch {
+    // Only public labels are safe for CI. Never log response bodies, URLs or the page text.
+    const messages = [
+      "Não foi possível consultar os times desta conta.",
+      "Não foi possível consultar esta campanha. Confira seu acesso na loja.",
+      "Não há campanhas disponíveis para esta conta.",
+      "Escolha uma campanha para conferir o elenco.",
+      "Fila indisponível. Não corte.",
+    ];
+    const visible: string[] = [];
+    for (const message of messages)
+      if (await page.getByText(message, { exact: true }).first().isVisible()) visible.push(message);
+    throw new Error(
+      [
+        "Preparação da bancada incompleta.",
+        "Consultas " + (statuses.join(", ") || "ausentes"),
+        "Painéis " + (await panel.count()),
+        "Campos de início " + (await start.count()),
+        ...visible,
+      ].join(" · "),
+    );
+  } finally {
+    page.off("response", record);
+  }
+}
+
+async function login(request: APIRequestContext, email: string) {
+  const password = process.env.DEMO_PASSWORD;
+  if (!password) throw new Error("Falta a conta de ensaio");
+  const session = await request.post(origin + "/api/session", {
+    headers: { Origin: origin },
+    data: { email, password },
+  });
+  expect(session.status()).toBe(200);
+  const { csrf } = (await session.json()) as { csrf: string };
+  const headers = { Origin: origin, "X-CSRF-Token": csrf };
+  return {
+    read: (path: string) => request.get(campaigns + path, { headers }),
+    async tracking(id: string) {
+      const response = await request.get(origin + "/api/fulfillment/campaign/" + id, { headers });
+      expect(response.status()).toBe(200);
+      return (await response.json()) as DispatchBoard;
+    },
+    async post(path: string, data: object, tag?: string) {
+      const result = await request.post(campaigns + path, {
+        data,
+        headers: {
+          ...headers,
+          "Idempotency-Key": crypto.randomUUID(),
+          ...(tag && { "If-Match": tag }),
+        },
+      });
+      expect(result.status()).toBe(200);
+      return (await result.json()) as CampaignView;
+    },
+  };
+}
+
+async function prepare(page: Page, request: APIRequestContext, hour: number) {
+  const editor = await login(page.request, "rita@example.test");
+  const captain = await login(request, "ana@example.test");
+  const team = await editor.post("", {
+    team: "Linha de Fundo " + hour,
+    captain_email: "ana@example.test",
+    closes_at: new Date(Date.now() + day).toISOString(),
+    model: "Orla 2027",
+    profile: "kit",
+    art_policy: "group",
+    exclusive: true,
+    minimum: 1,
+    prices: { kit: 19990 },
+    art: { kit: "Orla do Mar" },
+  });
+  const base = "/" + team.id;
+  const actions = base + "/actions";
+  const accepted = await captain.post(actions, { action: "accept", revision: team.revision });
+  const registration_id = accepted.registration_id;
+  const saved = await captain.post(base + "/uniform", {
+    registration_id,
+    revision: accepted.member_revision,
+    choice: {
+      name: "ANA",
+      number: 10,
+      role: "keeper",
+      sizes: { kit: "G", shorts: "GG", socks: "P" },
+    },
+  });
+  await captain.post(actions, {
+    registration_id,
+    action: "order",
+    revision: saved.member_revision,
+  });
+  for (const event of ["issue", "capture"])
+    await captain.post(actions, { registration_id, action: "event", event });
+  const closed = await editor.post(actions, { action: "close" });
+  expect(closed.phase).toBe("review");
+  const proof = await captain.read(base + "/artwork");
+  expect(proof.status()).toBe(200);
+  const tag = proof.headers().etag;
+  if (!tag) throw new Error("A prova precisa de revisão");
+  const board = (await proof.json()) as {
+    grid_revision: number;
+    proofs: { id: string; group: string; revision: number }[];
+    counts: Record<string, number>;
+  };
+  await captain.post(
+    base + "/artwork",
+    {
+      action: "approve",
+      grid_revision: board.grid_revision,
+      proofs: board.proofs.map(({ id, group, revision }) => ({
+        id,
+        group,
+        revision,
+        quantity: board.counts[group],
+      })),
+    },
+    tag,
+  );
+  const address = origin + "/time?campanha=" + team.id;
+  const endpoint = campaigns + base + "/factory";
+  const start = await openBench(page, address, base);
+  await start.fill(new Date(Date.now() + 14 * day).toISOString().slice(0, 10) + "T" + hour + ":00");
+  await page.getByLabel("Horas de bancada", { exact: true }).fill("1");
+  await press(page, "Liberar ordem");
+  await submit(page, endpoint, "Confirmar liberação", 201);
+  await expect(queue(page)).toHaveCount(3);
+  const read = async () => {
+    const result = await editor.read(base + "/factory");
+    expect(result.status()).toBe(200);
+    return (await result.json()) as FactoryBoard;
+  };
+  return { address, endpoint, read, editor, actions, closed, base, captain };
+}
+
+const queue = (page: Page) => page.locator(".factory-queue [data-piece]");
+
+async function press(page: Page, name: string) {
+  const button = page.getByRole("button", { name, exact: true });
+  await expect(button).toBeEnabled();
+  await button.press("Enter");
+}
+
+async function submit(page: Page, endpoint: string, name: string, status = 200) {
+  const [result] = await Promise.all([
+    page.waitForResponse((r) => r.url() === endpoint && r.request().method() === "POST"),
+    press(page, name),
+  ]);
+  expect(result.status()).toBe(status);
+  return result.request().postDataJSON() as FactoryCommand;
+}
+
+async function confirm(page: Page, button: string, notice: string) {
+  await press(page, button);
+  await expect(page.locator(".dispatch-notice")).toContainText(notice);
+}
+test("Piloto · a entrega do kit termina com o calção substituído uma só vez", async ({
+  page,
+  request,
+}) => {
+  await page.setViewportSize({ width: 360, height: 850 });
+  await page.emulateMedia({ reducedMotion: "reduce" });
+  const { editor, captain, read, base, closed } = await prepare(page, request, 16);
+  const order = await read();
+  expect(order.pieces).toHaveLength(3);
+  expect(
+    order.pieces
+      .toSorted((a, b) => a.component.localeCompare(b.component))
+      .map((p) => [p.component, p.size]),
+  ).toEqual([
+    ["green", "G"],
+    ["shorts", "GG"],
+    ["socks", "P"],
+  ]);
+  expect(closed.receipts).toHaveLength(1);
+  expect(closed.receipts[0]?.payment).toMatchObject({ total_cents: 19990, captured_cents: 19990 });
+  const ids = order.pieces.map((p) => p.id);
+  for (const action of ["start", "finish"])
+    await editor.post(base + "/factory", {
+      action,
+      pieces: ids,
+      revision: order.revision,
+      grid_revision: order.grid_revision,
+      order_id: order.order_id,
+    });
+  const id = base.slice(1);
+  const api = origin + "/api/fulfillment/campaign/" + id;
+  const address = origin + "/expedicao?kind=campaign&id=" + id;
+  const inspect = () => captain.tracking(id);
+  await page.goto(address);
+  const rows = page.locator(".dispatch [data-unit]");
+  await expect(rows).toHaveCount(3);
+  const row = (unit: string) => page.locator('[data-unit="' + unit + '"]');
+  const select = async (...units: string[]) => {
+    for (const unit of units) await row(unit).getByRole("checkbox").press("Space");
+  };
+  const proof = () =>
+    page
+      .getByLabel("Protocolo do comprovante")
+      .fill("SIM-" + crypto.randomUUID().slice(0, 8).toUpperCase());
+  await select(...ids);
+  await press(page, "Conferir peças");
+  await confirm(page, "Confirmar conferência", "Conferência registrada");
+  await select(...ids);
+  await press(page, "Registrar despacho");
+  await proof();
+  await confirm(page, "Confirmar despacho", "Despacho registrado");
+  const sent = await inspect();
+  const shorts = sent.pieces.find((p) => p.component === "shorts");
+  if (!shorts || !shorts.shipment) throw Error("Calção ausente da expedição");
+  await select(...ids.filter((unit) => unit !== shorts.id));
+  await press(page, "Registrar recebimento");
+  await confirm(page, "Confirmar recebimento", "Recebimento registrado");
+  const progress = page.locator(".dispatch-focus");
+  await expect(progress).toContainText("2 de 3 peças recebidas");
+  await select(shorts.id);
+  await press(page, "Informar peça ausente");
+  await page.getByLabel("Motivo").fill("Faltou o calção no pacote");
+  await confirm(page, "Confirmar ausência", "Ausência registrada");
+  await expect(progress).toContainText("2 de 3 peças recebidas");
+  await select(shorts.id);
+  await press(page, "Registrar recebimento");
+  await expect(page.getByRole("dialog")).toContainText(shorts.shipment);
+  await confirm(page, "Confirmar recebimento", "Recebimento registrado");
+  await expect(progress).toContainText("3 de 3 peças recebidas");
+  await select(shorts.id);
+  await press(page, "Informar defeito");
+  await page.getByLabel("Motivo").fill("Costura aberta");
+  await confirm(page, "Confirmar defeito", "Defeito registrado");
+  await expect(progress).toContainText("2 de 3 peças recebidas");
+  await select(shorts.id);
+  await press(page, "Conferir devolução");
+  await proof();
+  await confirm(page, "Confirmar devolução", "Devolução conferida");
+  await select(shorts.id);
+  await press(page, "Abrir reposição");
+  await page.getByLabel("Motivo").fill("Repor só o calção");
+  await page.getByLabel("Custo em reais").fill("12,35");
+  let requests = 0;
+  page.context().on("request", (r) => {
+    if (r.method() === "POST" && r.url() === api) requests++;
+  });
+  const context = page.context();
+  const committed = Promise.withResolvers<number>();
+  const paused = Promise.withResolvers<void>();
+  await page.route(
+    api,
+    async (route) => {
+      const result = await route.fetch();
+      committed.resolve(result.status());
+      await paused.promise;
+      await route.abort().catch(() => {});
+    },
+    { times: 1 },
+  );
+  try {
+    await press(page, "Confirmar reposição");
+    expect(await committed.promise).toBe(200);
+    await page.close();
+  } finally {
+    paused.resolve();
+  }
+  const back = await context.newPage();
+  await back.setViewportSize({ width: 360, height: 850 });
+  await back.emulateMedia({ reducedMotion: "reduce" });
+  await back.goto(address);
+  await expect(back.locator(".dispatch [data-unit]")).toHaveCount(4);
+  await confirm(back, "Atualizar rastreio", "Histórico atualizado");
+  expect(requests).toBe(1);
+  const current = await inspect();
+  const replacements = current.pieces.filter((p) => p.source === shorts.id);
+  expect(replacements).toHaveLength(1);
+  const replacement = replacements[0];
+  if (!replacement) throw Error("Reposição ausente na consulta");
+  expect(replacement).toMatchObject({
+    component: "shorts",
+    size: "GG",
+    line: shorts.line,
+    order_id: shorts.order_id,
+    factory_id: shorts.factory_id,
+    art_revision: shorts.art_revision,
+    proof_id: shorts.proof_id,
+    state: "ready",
+  });
+  await expect(back.locator('[data-unit="' + shorts.id + '"] input')).toBeDisabled();
+  const sameUnit = back.locator('[data-unit="' + replacement.id + '"]');
+  await sameUnit.locator("summary").press("Enter");
+  await expect(sameUnit.getByText("Substitui · " + shorts.id, { exact: true })).toBeVisible();
+  await expect(sameUnit).toContainText("Calção · GG");
+  const events = back.locator(".dispatch-history li").filter({ hasText: "Reposição vinculada" });
+  await expect(events).toHaveCount(1);
+  await events.locator("summary").press("Enter");
+  await expect(events).toContainText(/Custo · R\$\s*12,35/);
+  await expect(back.locator(".dispatch-focus")).toContainText("2 de 3 peças recebidas");
+  const selectReplacement = () => sameUnit.getByRole("checkbox").press("Space");
+  await selectReplacement();
+  await press(back, "Conferir peças");
+  await confirm(back, "Confirmar conferência", "Conferência registrada");
+  await selectReplacement();
+  await press(back, "Registrar despacho");
+  await back
+    .getByLabel("Protocolo do comprovante")
+    .fill("REP-" + crypto.randomUUID().slice(0, 8).toUpperCase());
+  await confirm(back, "Confirmar despacho", "Despacho registrado");
+  await selectReplacement();
+  await press(back, "Registrar recebimento");
+  await confirm(back, "Confirmar recebimento", "Recebimento registrado");
+  expect(requests).toBe(4);
+  const final = await inspect();
+  expect(final.pieces.filter((p) => p.state === "received")).toHaveLength(3);
+  expect(final.pieces.filter((p) => p.state === "superseded")).toHaveLength(1);
+  expect(final.events.filter((e) => e.action === "replace")).toHaveLength(1);
+  expect(final.events.filter((e) => e.action === "ship")).toHaveLength(2);
+  expect(final.events.filter((e) => e.action === "ship").at(-1)?.pieces).toEqual([replacement.id]);
+  expect(final.pieces.find((p) => p.id === replacement.id)?.shipment).not.toBe(shorts.shipment);
+  await expect(back.locator(".dispatch-focus")).toContainText("3 de 3 peças recebidas");
+  const settled = await editor.read(base);
+  expect(settled.status()).toBe(200);
+  const campaign = (await settled.json()) as CampaignView;
+  expect(campaign.receipts).toHaveLength(1);
+  expect(campaign.receipts[0]?.payment).toMatchObject({
+    order_id: shorts.order_id,
+    total_cents: 19990,
+    captured_cents: 19990,
+    pending_cents: 0,
+    refunded_cents: 0,
+    excess_cents: 0,
+  });
+  await checkLayout(back);
+  await back.close();
+});
diff --git a/web/e2e/sim-retomada.spec.ts b/web/e2e/sim-retomada.spec.ts
new file mode 100644
--- /dev/null
+++ b/web/e2e/sim-retomada.spec.ts
@@ -0,0 +1,223 @@
+import { expect, test, type APIRequestContext, type Page } from "@playwright/test";
+import type { CartState, ShopPage, OrderReceipt, DispatchBoard } from "../src/api/generated/models";
+import { checkLayout } from "./team-support";
+
+const store = "http://aurora.localhost:5173";
+async function account(api: APIRequestContext, email: string) {
+  const password = process.env.DEMO_PASSWORD;
+  if (!password) throw new Error("Falta a conta de teste");
+  const session = await api.post(store + "/api/session", {
+    headers: { Origin: store },
+    data: { email, password },
+  });
+  expect(session.status()).toBe(200);
+  const { csrf } = (await session.json()) as { csrf: string };
+  const headers = { Origin: store, "X-CSRF-Token": csrf };
+  return async <T>(path: string, body?: object): Promise<T> => {
+    const result = body
+      ? await api.post(store + "/api/" + path, {
+          headers: { ...headers, "Idempotency-Key": crypto.randomUUID() },
+          data: body,
+        })
+      : await api.get(store + "/api/" + path, { headers });
+    expect(result.status()).toBe(200);
+    return result.json() as Promise<T>;
+  };
+}
+async function press(page: Page, label: string) {
+  const button = page.getByRole("button", { name: label, exact: true });
+  await expect(button).toBeEnabled();
+  await button.press("Enter");
+}
+async function submit(page: Page, button: string, notice: string) {
+  await press(page, button);
+  await expect(page.locator(".dispatch-notice")).toContainText(notice);
+}
+test("Piloto · retomada da reposição após perda da resposta e da consulta", async ({
+  page,
+  request,
+}) => {
+  await page.setViewportSize({ width: 320, height: 850 });
+  await page.emulateMedia({ reducedMotion: "reduce" });
+  const buyer = await account(request, "bia@example.test");
+  await account(page.request, "lia@example.test");
+  let cart = await buyer<CartState>("cart");
+  expect(cart.lines).toHaveLength(0);
+  const item = (await buyer<ShopPage>("shop?q=ORLA-27")).items.find(
+    (product) => product.sku === "ORLA-27",
+  );
+  if (!item) throw new Error("Produto de teste indisponível");
+  cart = await buyer<CartState>("cart", {
+    intent: cart.intent,
+    revision: cart.revision,
+    action: "add",
+    line_id: null,
+    selection: {
+      offer_id: item.offer_id,
+      revision: item.revision,
+      sku: "ORLA-27-AZ",
+      size: "G",
+      quantity: 2,
+      print: "BIA 7",
+    },
+    delivery: null,
+    coupon: null,
+  });
+  cart = await buyer<CartState>("cart", {
+    intent: cart.intent,
+    revision: cart.revision,
+    action: "terms",
+    line_id: null,
+    selection: null,
+    delivery: "shipping",
+    coupon: null,
+  });
+  const sale = await buyer<OrderReceipt>("orders", {
+    intent: cart.intent,
+    revision: cart.revision,
+    total_cents: cart.total_cents,
+    destination: "centro",
+  });
+  for (const action of ["issue", "capture"])
+    await buyer("orders/" + sale.id + "/events", { action, adjustment_id: null });
+  const path = "fulfillment/order/" + sale.id;
+  const address = store + "/expedicao?kind=order&id=" + sale.id;
+  const started = Date.now();
+  const responses: string[] = [];
+  const urls = new Map([
+    [address, "documento"],
+    [store + "/api/session", "sessao"],
+    [store + "/api/" + path, "pecas"],
+  ]);
+  page.on("response", (res) => {
+    const kind = urls.get(res.url());
+    if (kind && res.request().method() === "GET")
+      responses.push(kind + " " + res.status() + " +" + (Date.now() - started) + "ms");
+  });
+  const rows = page.locator(".dispatch [data-unit]");
+  try {
+    await page.goto(address);
+    responses.push("carga +" + (Date.now() - started) + "ms");
+    await expect(rows).toHaveCount(2);
+    responses.push("visita +" + (Date.now() - started) + "ms");
+  } finally {
+    console.log("MEDIDAS", responses.join(" / "));
+  }
+  await checkLayout(page);
+  for (const row of await rows.all()) await row.getByRole("checkbox").press("Space");
+  await press(page, "Conferir peças");
+  await submit(page, "Confirmar conferência", "Conferência registrada");
+  for (const row of await rows.all()) await row.getByRole("checkbox").press("Space");
+  await press(page, "Registrar despacho");
+  const proof = "D8-" + crypto.randomUUID().slice(0, 8).toUpperCase();
+  await page.getByLabel("Protocolo do comprovante").fill(proof);
+  await submit(page, "Confirmar despacho", "Despacho registrado");
+  const sent = await buyer<DispatchBoard>(path);
+  const [first, second] = sent.pieces;
+  if (!first || !second || !first.shipment) throw new Error("Remessa ausente");
+  expect(first.id).not.toBe(second.id);
+  expect(first.line).toBe(second.line);
+  expect(first.shipment).toBe(second.shipment);
+  await page.evaluate(() => {
+    window.print = () => {
+      const paper = document.querySelector(".dispatch-paper");
+      document.body.dataset.inspected = paper?.textContent ?? "";
+    };
+  });
+  await press(page, "Imprimir comprovante " + proof);
+  const copy = await page.locator("body").getAttribute("data-inspected");
+  for (const id of [first.id, second.id, first.shipment, proof, sale.id])
+    expect(copy).toContain(id);
+  expect(copy).toContain("Não autoriza outro envio");
+  await buyer(path, {
+    action: "missing",
+    revision: sent.revision,
+    pieces: [first.id],
+    reason: "Primeiro pacote vazio",
+  });
+  await buyer(path, {
+    action: "missing",
+    revision: sent.revision + 1,
+    pieces: [second.id],
+    reason: "Pacote incompleto",
+  });
+  await submit(page, "Atualizar rastreio", "Histórico atualizado");
+  await expect(page.locator(".dispatch-focus")).toContainText("0 de 2 peças recebidas");
+  await rows.first().getByRole("checkbox").press("Space");
+  await press(page, "Registrar recebimento");
+  await expect(page.getByRole("dialog")).toContainText(first.shipment);
+  await submit(page, "Confirmar recebimento", "Recebimento registrado");
+  const late = await buyer<DispatchBoard>(path);
+  expect(late.events.at(-1)).toMatchObject({
+    action: "receive",
+    pieces: [first.id],
+    shipment: first.shipment,
+  });
+  await expect(page.locator(".dispatch-focus")).toContainText("1 de 2 peças recebidas");
+  await rows.last().getByRole("checkbox").press("Space");
+  await press(page, "Abrir reposição");
+  await page.getByLabel("Motivo").fill("Extravio confirmado");
+  await page.getByLabel("Custo em reais").fill("12,35");
+  const api = store + "/api/" + path;
+  let writes = 0;
+  let blockedReads = 0;
+  page.on("request", (req) => {
+    if (req.url() === api && req.method() === "POST") writes++;
+  });
+  await page.route(api, async (route) => {
+    if (route.request().method() === "POST") {
+      const saved = await route.fetch();
+      expect(saved.status()).toBe(200);
+    } else {
+      blockedReads++;
+    }
+    await route.abort();
+  });
+  await submit(page, "Confirmar reposição", "Não foi possível consultar o histórico. Não repita");
+  expect(writes).toBe(1);
+  expect(blockedReads).toBe(1);
+  await expect(rows).toHaveCount(0);
+  await page.unroute(api);
+  await page.reload();
+  await submit(page, "Atualizar rastreio", "Histórico atualizado");
+  expect(writes).toBe(1);
+  await expect(rows).toHaveCount(3);
+  const current = await buyer<DispatchBoard>(path);
+  expect(current.pieces.at(-1)).toMatchObject({ source: second.id, state: "ready" });
+  expect(current.events.at(-1)?.cents).toBeNull();
+  await expect(page.locator(".dispatch-focus")).toContainText("1 de 2 peças recebidas");
+  const replacement = current.pieces.at(-1);
+  if (!replacement) throw new Error("Reposição ausente");
+  expect(current.pieces.filter((piece) => piece.source === second.id)).toHaveLength(1);
+  expect(current.events.filter((event) => event.action === "replace")).toHaveLength(1);
+  await expect(page.locator('[data-unit="' + second.id + '"] input')).toBeDisabled();
+  const sameUnit = page.locator('[data-unit="' + replacement.id + '"]');
+  await expect(sameUnit).toContainText("Substitui · " + second.id);
+  await expect(sameUnit).toContainText("A conferir");
+  expect(current.pieces.filter((piece) => piece.state === "received").length).toBe(1);
+  expect(current.events.filter((event) => event.action === "ship")).toHaveLength(1);
+  const selectReplacement = () => sameUnit.getByRole("checkbox").press("Space");
+  await selectReplacement();
+  await press(page, "Conferir peças");
+  await submit(page, "Confirmar conferência", "Conferência registrada");
+  await selectReplacement();
+  await press(page, "Registrar despacho");
+  await page
+    .getByLabel("Protocolo do comprovante")
+    .fill("REP-" + crypto.randomUUID().slice(0, 8).toUpperCase());
+  await submit(page, "Confirmar despacho", "Despacho registrado");
+  await selectReplacement();
+  await press(page, "Registrar recebimento");
+  await submit(page, "Confirmar recebimento", "Recebimento registrado");
+  expect(writes).toBe(4);
+  const resolved = await buyer<DispatchBoard>(path);
+  expect(resolved.pieces.filter((piece) => piece.state === "received").length).toBe(2);
+  expect(resolved.pieces.filter((piece) => piece.state === "superseded").length).toBe(1);
+  expect(resolved.events.filter((event) => event.action === "replace")).toHaveLength(1);
+  expect(resolved.events.filter((event) => event.action === "ship")).toHaveLength(2);
+  expect(resolved.pieces.find((piece) => piece.id === replacement.id)?.shipment).not.toBe(
+    first.shipment,
+  );
+  await expect(page.locator(".dispatch-focus")).toContainText("2 de 2 peças recebidas");
+  await checkLayout(page);
+});
diff --git a/.local/simular.sh b/.local/simular.sh
new file mode 100644
--- /dev/null
+++ b/.local/simular.sh
@@ -0,0 +1,36 @@
+#!/bin/sh
+set -eu
+[ "$(git rev-parse HEAD)" = "9ff512a842744a0bcca88b24c60aeb8f6cf5d7b8" ] || { echo 'Verifique a revisão do laboratório.' >&2; exit 2; }
+unset GRADE_CI_PARTITION
+case "${1:-}" in
+ compradora|capita|operadora) export PERFIL_GRADE="$1" ;;
+ *) echo 'Use compradora, capita ou operadora.' >&2; exit 2 ;;
+esac
+test -f scripts/integration.sh
+test "$(grep -cx '    ci run --rm -T --no-deps browser' scripts/integration.sh)" -eq 1
+file=$(mktemp .local/rodada-XXXXXX)
+trap 'rm -f "$file"' EXIT
+while IFS= read -r line; do
+ if [ "$line" = '    ci run --rm -T --no-deps browser' ]; then
+  cat <<'COMANDOS'
+    case "$PERFIL_GRADE" in
+      compradora)
+        ci run --rm -T --no-deps browser playwright test e2e/marketplace.spec.ts --grep 'SSR público, duas lojas'
+        ci run --rm -T --no-deps browser playwright test e2e/movel.spec.ts --max-failures=1
+        ci exec -T db psql -Xq -v ON_ERROR_STOP=1 -U setup -d grade -f - < scripts/compradora.sql
+        ;;
+      capita)
+        ci run --rm -T --no-deps browser playwright test e2e/simulacao-capita.spec.ts
+        ;;
+      operadora)
+        ci run --rm -T --no-deps browser playwright test e2e/art-authors.spec.ts e2e/artwork.spec.ts e2e/catalog.spec.ts e2e/factory.spec.ts e2e/fulfillment.spec.ts e2e/settlements-reports.spec.ts e2e/sim-kit.spec.ts e2e/sim-retomada.spec.ts
+        ;;
+      *) exit 2 ;;
+    esac
+COMANDOS
+ else
+   printf '%s\n' "$line"
+ fi
+done < scripts/integration.sh > "$file"
+sh -n "$file"
+sh "$file" e2e
```
