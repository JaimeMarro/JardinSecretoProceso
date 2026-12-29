// Prueba local sobre una instancia de demostración aislada en el puerto 5185.
const assert = require("node:assert/strict");
const { chromium } = require("playwright");

async function probar(browser) {
    const baseURL = "http://localhost:5185";
    const cliente = await browser.newPage({ baseURL, viewport: { width: 390, height: 844 } });
    const equipo = await browser.newPage({ baseURL });
    const errores = [];
    for (const web of [cliente, equipo]) {
        web.setDefaultTimeout(6000);
        web.on("pageerror", e => errores.push(e.message));
        web.on("response", r => { if (r.status() >= 500) errores.push(r.url()); });
        await web.route("**/*", route => new URL(route.request().url()).origin === baseURL
            ? route.continue() : route.abort());
    }
    await equipo.goto("/admin");
    assert.match(equipo.url(), /acceso/);
    await equipo.fill("[name=usuario]", "admin");
    await equipo.fill("[name=clave]", process.env.MIGA_PRUEBA_CLAVE);
    await equipo.click("form.acceso button");
    await equipo.waitForURL(baseURL + "/admin");

    await cliente.goto("/");
    assert.match(await cliente.locator("footer").innerText(), /Demostración/);
    for (const width of [320, 390, 768, 1024, 1440, 390]) {
        await cliente.setViewportSize({ width, height: 844 });
        assert(await cliente.evaluate(() => document.documentElement.scrollWidth <= innerWidth));
    }
    await cliente.getByRole("button", { name: "Bebidas" }).click();
    assert.equal(await cliente.locator("article:visible").count(), 2);
    await cliente.fill("#buscar", "citrica");
    assert.equal(await cliente.locator("article:visible").count(), 1);
    await cliente.fill("#buscar", "sin resultados");
    await cliente.click("#limpiar");
    await cliente.getByRole("button", { name: "Personalizar Pollo Crujiente" }).click();
    const modal = cliente.locator("dialog[open]");
    await modal.getByRole("checkbox", { name: /Pepinillos/ }).check();
    await modal.getByRole("button", { name: "Sumar una unidad" }).click();
    assert.equal(await modal.locator("output").innerText(), "$13.20");
    await modal.getByRole("button", { name: /Agregar/ }).click();
    await modal.waitFor({ state: "hidden" });
    await cliente.click(".bolsa");
    await cliente.getByRole("button", { name: /Restar Pollo/ }).click();
    assert.equal(await cliente.locator(".total strong").innerText(), "$6.60");
    await cliente.click('a[href="/confirmar"]');
    await cliente.selectOption("#Entrega", "Domicilio");
    await cliente.fill("#Direccion", "Calle de prueba 00");
    await cliente.fill("#Nombre", "Prueba automatizada");
    await cliente.fill("#Telefono", "00000000");
    await cliente.click('button:has-text("Confirmar pedido")');
    await cliente.waitForURL(baseURL + "/mi-pedido");
    const numero = (await cliente.locator("h1").innerText()).match(/#\d+/)[0];
    assert.equal(await cliente.locator(".bolsa b").textContent(), "0");
    assert.equal(await cliente.locator(".estado").innerText(), "Pendiente");
    await equipo.reload();
    const ficha = equipo.locator("article").filter({ hasText: numero + " ·" });
    for (const texto of ["Aceptar y preparar", "Marcar listo", "Entregado"])
        await ficha.getByRole("button", { name: texto }).click();
    await cliente.reload();
    assert.equal(await cliente.locator(".estado").innerText(), "Entregado");
    assert.deepEqual(errores, []);
    console.log("Pedido y seguimiento verificados", numero);
}

(async () => {
    assert(process.env.MIGA_PRUEBA_CLAVE, "Falta MIGA_PRUEBA_CLAVE");
    const browser = await chromium.launch({ channel: "chrome", headless: true });
    try { await probar(browser); }
    finally { await browser.close(); }
})().catch(error => { console.error(error); process.exitCode = 1; });
