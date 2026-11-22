const libroCompra = document.getElementById("LibroId");
const cantidadCompra = document.getElementById("Cantidad");
const resumen = document.getElementById("resumen-compra");
const libros = JSON.parse(document.getElementById("datos-libros").textContent);
const formato = new Intl.NumberFormat(document.documentElement.lang, {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2
});

function actualizarResumen() {
    const libro = libros[libroCompra.value];
    const cantidad = cantidadCompra.valueAsNumber;
    const cantidadValida = Number.isInteger(cantidad) && cantidad > 0;
    resumen.querySelector("[data-precio]").textContent = libro ? formato.format(libro.Precio) : "—";
    resumen.querySelector("[data-stock]").textContent = libro ? libro.Stock : "—";
    resumen.querySelector("[data-total]").textContent =
        libro && cantidadValida ? formato.format(libro.Precio * cantidad) : "—";
    resumen.querySelector("[data-aviso-stock]").hidden = !(libro && cantidadValida && cantidad > libro.Stock);
}

libroCompra.addEventListener("change", actualizarResumen);
cantidadCompra.addEventListener("input", actualizarResumen);
actualizarResumen();
