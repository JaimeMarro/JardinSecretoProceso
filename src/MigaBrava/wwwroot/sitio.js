"use strict";

const uno = (selector, raiz = document) => raiz.querySelector(selector);
const todos = (selector, raiz = document) => [...raiz.querySelectorAll(selector)];
const dinero = centavos => "$" + (centavos / 100).toFixed(2);
const navegacion = uno("#navegacion");
function alternar(abierto) {
    navegacion.setAttribute("aria-expanded", String(abierto));
    uno("nav").classList.toggle("visible", abierto);
}
navegacion.addEventListener("click", () => alternar(navegacion.getAttribute("aria-expanded") === "false"));
document.addEventListener("keydown", e => { if (e.key === "Escape") alternar(false); });
document.addEventListener("click", e => {
    if (!e.target.closest("#navegacion")) alternar(false);
    const abrir = e.target.closest("[data-abrir]");
    if (abrir) {
        const modal = document.getElementById(abrir.dataset.abrir);
        modal.showModal();
        modal.scrollTop = 0;
    }
    if (e.target.closest("[data-cerrar]")) e.target.closest("dialog").close();
    if (e.target.matches("dialog")) {
        const r = e.target.getBoundingClientRect();
        if (e.clientX < r.left || e.clientX > r.right || e.clientY < r.top || e.clientY > r.bottom)
            e.target.close();
    }
});

const buscar = uno("#buscar");
if (buscar) {
    let categoria = "";
    const normalizar = s => s.toLowerCase().normalize("NFD").replace(/[\u0300-\u036f]/g, "").trim();
    const tarjetas = todos(".tarjeta");
    function filtrar() {
        let visibles = 0;
        for (const tarjeta of tarjetas) {
            tarjeta.hidden = Boolean((categoria && tarjeta.dataset.grupo !== categoria)
                || !normalizar(tarjeta.textContent).includes(normalizar(buscar.value)));
            if (!tarjeta.hidden) visibles++;
        }
        uno("#sin-resultados").hidden = visibles > 0 || tarjetas.length === 0;
    }
    buscar.addEventListener("input", filtrar);
    const filtros = todos("[data-categoria]");
    for (const boton of filtros) boton.addEventListener("click", () => {
        categoria = boton.dataset.categoria;
        for (const otro of filtros) otro.setAttribute("aria-pressed", String(otro === boton));
        filtrar();
    });
    uno("#limpiar").addEventListener("click", () => {
        buscar.value = "";
        filtros[0].click();
        buscar.focus();
    });
}

function mostrarCantidad(cantidad) {
    todos("[data-unidades]").forEach(el => el.textContent = cantidad);
    const barra = uno(".flotante");
    if (barra) barra.hidden = !Number(cantidad);
}
mostrarCantidad(uno(".bolsa b").textContent);

let temporizador;
function notificar() {
    const aviso = uno("#notificacion");
    aviso.textContent = "Agregado a tu pedido. ";
    const link = document.createElement("a");
    link.href = "/carrito";
    link.textContent = "Ver pedido →";
    aviso.append(link);
    aviso.hidden = false;
    clearTimeout(temporizador);
    temporizador = setTimeout(() => aviso.hidden = true, 3500);
}

for (const form of todos("form[data-base]")) {
    const cantidad = form.elements.cantidad;
    const error = uno(".error", form);
    function calcular() {
        const extras = todos("[data-precio]:checked", form).reduce((s, o) => s + Number(o.dataset.precio), 0);
        uno("output", form).textContent = dinero((Number(form.dataset.base) + extras) * Number(cantidad.value));
        for (const b of todos("[data-paso]", form)) {
            const valor = Number(cantidad.value) + Number(b.dataset.paso);
            b.disabled = valor < 1 || valor > 20;
        }
    }
    for (const b of todos("[data-paso]", form)) b.addEventListener("click", () => {
        cantidad.value = Number(cantidad.value) + Number(b.dataset.paso);
        calcular();
    });
    form.addEventListener("change", calcular);
    calcular();
    form.addEventListener("submit", async e => {
        e.preventDefault();
        const enviar = uno("[type=submit]", form);
        if (enviar.disabled) return;
        enviar.disabled = true;
        error.textContent = "";
        try {
            const respuesta = await fetch(form.action, {
                method: "POST", body: new FormData(form), headers: { Accept: "application/json" }
            });
            const datos = await respuesta.json();
            if (!respuesta.ok) {
                error.textContent = datos.error || "Revisa tu selección.";
                return;
            }
            mostrarCantidad(datos.cantidad);
            form.closest("dialog").close();
            form.reset();
            cantidad.value = 1;
            calcular();
            notificar();
        } catch {
            error.textContent = "No pudimos comprobar el pedido. Revisa tu bolsa y recarga la página.";
        } finally {
            enviar.disabled = false;
        }
    });
}

const entrega = uno("#Entrega");
if (entrega) {
    function direccion() {
        const domicilio = entrega.value === "Domicilio";
        uno("#domicilio").hidden = !domicilio;
        uno("#Direccion").required = domicilio;
        uno("#Direccion").disabled = !domicilio;
    }
    entrega.addEventListener("change", direccion);
    direccion();
}
for (const form of todos("form[data-confirmar]")) form.addEventListener("submit", e => {
    if (form.dataset.confirmar && !window.confirm(form.dataset.confirmar)) e.preventDefault();
});
window.addEventListener("pageshow", e => { if (e.persisted) location.reload(); });
