(() => {
    const formateadorMoneda = new Intl.NumberFormat("en-US", {
        minimumFractionDigits: 2,
        maximumFractionDigits: 2
    });

    function formatearLempiras(valor) {
        return `L ${formateadorMoneda.format(Number.isFinite(valor) ? valor : 0)}`;
    }

    function redondearDos(valor) {
        return Math.round((valor + Number.EPSILON) * 100) / 100;
    }

    // 1. Autocompletado de precio de referencia en OrdenesTrabajo/Detalles
    const selectorServicio = document.querySelector("[data-selector-servicio]");
    const campoCostoServicio = document.querySelector("[data-costo-servicio]");
    if (selectorServicio && campoCostoServicio) {
        selectorServicio.addEventListener("change", () => {
            const opcion = selectorServicio.selectedOptions[0];
            const precio = opcion?.dataset.precio;
            if (precio !== undefined && precio !== "") {
                campoCostoServicio.value = precio;
            }
        });
    }

    // 2. Botón de impresión limpia en Facturas/Detalles
    document.addEventListener("click", evento => {
        const botonImprimir = evento.target.closest("[data-imprimir-factura]");
        if (!botonImprimir) return;
        evento.preventDefault();
        window.print();
    });

    // 3. Constructor interactivo de comprobante en Facturas/Crear
    const formularioFactura = document.querySelector("[data-formulario-factura]");
    if (!formularioFactura) return;

    const cuerpoLineas = formularioFactura.querySelector("[data-lineas-factura]");
    const botonAgregar = formularioFactura.querySelector("[data-agregar-linea]");
    const selectorCai = formularioFactura.querySelector("[data-selector-cai]");
    const etiquetaProximoCai = formularioFactura.querySelector("[data-cai-proximo]");
    const etiquetaMetaCai = formularioFactura.querySelector("[data-cai-meta]");

    const resumenSubtotal = formularioFactura.querySelector("[data-resumen-subtotal]");
    const resumenDescuento = formularioFactura.querySelector("[data-resumen-descuento]");
    const resumenImpuesto = formularioFactura.querySelector("[data-resumen-impuesto]");
    const resumenTotal = formularioFactura.querySelector("[data-resumen-total]");

    if (selectorCai) {
        selectorCai.addEventListener("change", () => {
            const opcion = selectorCai.selectedOptions[0];
            if (!opcion) return;
            if (etiquetaProximoCai) etiquetaProximoCai.textContent = opcion.dataset.proximo || "—";
            if (etiquetaMetaCai) {
                etiquetaMetaCai.textContent = `Hasta ${opcion.dataset.vence || "—"} · ${opcion.dataset.disponibles || "0"} disponibles`;
            }
        });
    }

    function reindexarYRecalcular() {
        if (!cuerpoLineas) return;

        const filas = Array.from(cuerpoLineas.querySelectorAll("[data-linea-item]"));
        let subtotalBruto = 0;
        let descuentoTotal = 0;
        let impuestoTotal = 0;

        filas.forEach((fila, indice) => {
            for (const campo of fila.querySelectorAll("[data-campo]")) {
                campo.name = `Detalles[${indice}].${campo.dataset.campo}`;
            }

            const botonQuitar = fila.querySelector("[data-quitar-linea]");
            if (botonQuitar) {
                botonQuitar.disabled = filas.length <= 1;
            }

            const cantidad = Math.max(0, Number.parseFloat(fila.querySelector('[data-campo="Cantidad"]')?.value || "0") || 0);
            const precio = Math.max(0, Number.parseFloat(fila.querySelector('[data-campo="PrecioUnitario"]')?.value || "0") || 0);
            const descuento = Math.max(0, Number.parseFloat(fila.querySelector('[data-campo="Descuento"]')?.value || "0") || 0);
            const porcentaje = Math.max(0, Number.parseFloat(fila.querySelector('[data-campo="PorcentajeImpuesto"]')?.value || "0") || 0);

            const bruto = redondearDos(cantidad * precio);
            const descuentoAplicado = Math.min(descuento, bruto);
            const baseGravable = redondearDos(bruto - descuentoAplicado);
            const impuesto = redondearDos(baseGravable * (porcentaje / 100));
            const totalLinea = redondearDos(baseGravable + impuesto);

            const celdaTotal = fila.querySelector("[data-total-linea]");
            if (celdaTotal) {
                celdaTotal.textContent = formatearLempiras(totalLinea);
            }

            subtotalBruto = redondearDos(subtotalBruto + bruto);
            descuentoTotal = redondearDos(descuentoTotal + descuentoAplicado);
            impuestoTotal = redondearDos(impuestoTotal + impuesto);
        });

        const totalGeneral = redondearDos(subtotalBruto - descuentoTotal + impuestoTotal);

        if (resumenSubtotal) resumenSubtotal.textContent = formatearLempiras(subtotalBruto);
        if (resumenDescuento) resumenDescuento.textContent = `- ${formatearLempiras(descuentoTotal)}`;
        if (resumenImpuesto) resumenImpuesto.textContent = formatearLempiras(impuestoTotal);
        if (resumenTotal) resumenTotal.textContent = formatearLempiras(totalGeneral);
    }

    function crearFilaVacia() {
        const tr = document.createElement("tr");
        tr.setAttribute("data-linea-item", "");
        tr.innerHTML = `
            <td>
                <input data-campo="Descripcion" class="form-control form-control-sm" maxlength="250" placeholder="Descripción del trabajo o servicio" required />
            </td>
            <td>
                <input value="1.00" data-campo="Cantidad" type="number" step="0.01" min="0.01" class="form-control form-control-sm atl-tabular" required />
            </td>
            <td>
                <input value="0.00" data-campo="PrecioUnitario" type="number" step="0.01" min="0" class="form-control form-control-sm atl-tabular" required />
            </td>
            <td>
                <input value="0.00" data-campo="Descuento" type="number" step="0.01" min="0" class="form-control form-control-sm atl-tabular" required />
            </td>
            <td>
                <select data-campo="PorcentajeImpuesto" class="form-select form-select-sm atl-tabular">
                    <option value="15" selected>15% ISV</option>
                    <option value="0">0% Exento</option>
                    <option value="18">18% ISV</option>
                </select>
            </td>
            <td class="text-end atl-tabular" data-total-linea>L 0.00</td>
            <td class="text-end">
                <button type="button" class="btn btn-sm btn-outline-danger" data-quitar-linea title="Quitar concepto">&times;</button>
            </td>`;
        return tr;
    }

    botonAgregar?.addEventListener("click", () => {
        if (!cuerpoLineas) return;
        const fila = crearFilaVacia();
        cuerpoLineas.appendChild(fila);
        reindexarYRecalcular();
        fila.querySelector('[data-campo="Descripcion"]')?.focus();
    });

    cuerpoLineas?.addEventListener("click", evento => {
        const botonQuitar = evento.target.closest("[data-quitar-linea]");
        if (!botonQuitar) return;

        const filas = cuerpoLineas.querySelectorAll("[data-linea-item]");
        if (filas.length <= 1) return;

        botonQuitar.closest("[data-linea-item]")?.remove();
        reindexarYRecalcular();
    });

    cuerpoLineas?.addEventListener("input", reindexarYRecalcular);
    cuerpoLineas?.addEventListener("change", reindexarYRecalcular);

    reindexarYRecalcular();
})();

