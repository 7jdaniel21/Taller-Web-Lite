/**
 * Patrón Estándar de Consultas y Filtros por AJAX JSON — AutoTaller Lite
 *
 * Cómo integrar un módulo nuevo (ej. Sprint 3: Órdenes, Servicios, Facturas, CAI):
 * 1. API: aceptar [FromQuery] string? q = null (y filtros adicionales) en GET /api/{recurso}.
 * 2. Web Controller: exponer [HttpGet] Consultar(...) usando this.ResponderConsultaAjaxAsync(...).
 * 3. Vista Index.cshtml: colocar data-busqueda data-modulo="clave" data-consulta-url="@Url.Action("Consultar")"
 *    en .atl-toolbar (cualquier <select data-filtro="param"> se incluye automáticamente en el query string).
 * 4. JS: registrar el renderizador de fila con window.AutoTallerAjax.registrar("clave", (item, util) => `<tr>...</tr>`).
 */
(() => {
    const renderizadores = new Map();
    const mapaEscape = {
        "&": "&amp;",
        "<": "&lt;",
        ">": "&gt;",
        '"': "&quot;",
        "'": "&#39;"
    };

    function escapar(valor) {
        if (valor === null || valor === undefined) return "";
        return String(valor).replace(/[&<>"']/g, caracter => mapaEscape[caracter]);
    }

    function registrar(modulo, renderizarFila) {
        if (typeof modulo === "string" && typeof renderizarFila === "function") {
            renderizadores.set(modulo.trim().toLowerCase(), renderizarFila);
        }
    }

    function vincularToolbar(toolbar) {
        if (toolbar.dataset.ajaxInicializado === "true") return;

        const modulo = (toolbar.dataset.modulo || "").trim().toLowerCase();
        const urlConsulta = toolbar.dataset.consultaUrl;
        const renderizarFila = renderizadores.get(modulo);
        const tarjeta = toolbar.closest(".atl-card") || toolbar.parentElement;
        const cuerpo = tarjeta?.querySelector("[data-registros]");

        if (!modulo || !urlConsulta || !renderizarFila || !cuerpo) return;

        toolbar.dataset.ajaxInicializado = "true";
        toolbar.hidden = false;

        const campoBusqueda = toolbar.querySelector('input[type="search"], input[data-campo-busqueda]');
        const filtros = Array.from(toolbar.querySelectorAll("[data-filtro]"));
        const conteo = toolbar.querySelector("[data-conteo]");
        const indicadorEstado = toolbar.querySelector("[data-estado-ajax]");
        const sinResultados = tarjeta.querySelector("[data-sin-resultados]");
        const alertaError = tarjeta.querySelector("[data-error-ajax]");

        let totalBase = Number.parseInt(conteo?.dataset.totalBase ?? "", 10);
        if (Number.isNaN(totalBase)) {
            totalBase = cuerpo.querySelectorAll("tr").length;
        }

        let controladorEnVuelo = null;
        let temporizadorDebounce = null;
        let temporizadorIndicador = null;

        function hayFiltrosActivos() {
            const texto = campoBusqueda?.value.trim() ?? "";
            if (texto.length > 0) return true;
            return filtros.some(f => f.value.trim() !== "");
        }

        function sincronizarEnlacesCrear() {
            const alcance = toolbar.closest("main") || document;
            for (const filtro of filtros) {
                const clave = filtro.dataset.filtro;
                if (!clave) continue;

                const enlaces = alcance.querySelectorAll(`[data-sincronizar-filtro="${clave}"]`);
                for (const enlace of enlaces) {
                    const destino = new URL(enlace.href, window.location.origin);
                    const valor = filtro.value.trim();
                    if (valor) destino.searchParams.set(clave, valor);
                    else destino.searchParams.delete(clave);
                    enlace.href = `${destino.pathname}${destino.search}`;
                }
            }
        }

        function actualizarResumen(visibles, filtradoActivo) {
            if (!conteo) return;

            if (!filtradoActivo) {
                totalBase = visibles;
                conteo.dataset.totalBase = String(visibles);
                conteo.textContent = `Total: ${visibles}`;
                return;
            }

            if (totalBase >= visibles && totalBase > 0) {
                conteo.textContent = `Mostrando ${visibles} de ${totalBase}`;
            } else {
                conteo.textContent = visibles === 1 ? "1 coincidencia" : `${visibles} coincidencias`;
            }
        }

        async function ejecutarConsulta() {
            if (controladorEnVuelo) {
                controladorEnVuelo.abort();
            }

            const controlador = new AbortController();
            controladorEnVuelo = controlador;

            const url = new URL(urlConsulta, window.location.origin);
            const termino = campoBusqueda?.value.trim() ?? "";
            if (termino) {
                url.searchParams.set("q", termino);
            }

            for (const filtro of filtros) {
                const clave = filtro.dataset.filtro;
                const valor = filtro.value.trim();
                if (clave && valor) {
                    url.searchParams.set(clave, valor);
                }
            }

            sincronizarEnlacesCrear();

            if (alertaError) {
                alertaError.hidden = true;
                alertaError.textContent = "";
            }

            cuerpo.setAttribute("aria-busy", "true");
            clearTimeout(temporizadorIndicador);
            temporizadorIndicador = window.setTimeout(() => {
                if (indicadorEstado) indicadorEstado.hidden = false;
            }, 120);

            try {
                const respuesta = await fetch(url.toString(), {
                    method: "GET",
                    headers: {
                        "Accept": "application/json",
                        "X-Requested-With": "XMLHttpRequest"
                    },
                    cache: "no-store",
                    signal: controlador.signal
                });

                if (respuesta.redirected && respuesta.url.includes("/Cuenta/Entrar")) {
                    window.location.assign(respuesta.url);
                    return;
                }

                const tipoContenido = respuesta.headers.get("content-type") || "";
                const datos = tipoContenido.includes("application/json")
                    ? await respuesta.json()
                    : null;

                if (respuesta.status === 401) {
                    window.location.assign(datos?.redireccion || "/Cuenta/Entrar");
                    return;
                }

                if (!respuesta.ok || !datos || datos.ok === false) {
                    throw new Error(datos?.mensaje || "No se pudo completar la consulta con el servidor.");
                }

                const items = Array.isArray(datos.items) ? datos.items : [];
                cuerpo.innerHTML = items.map(item => renderizarFila(item, { escapar })).join("");

                if (sinResultados) {
                    sinResultados.hidden = items.length !== 0;
                }

                actualizarResumen(items.length, hayFiltrosActivos());

                const estadoGlobal = document.querySelector("#estado-modulo");
                if (estadoGlobal) {
                    estadoGlobal.textContent = items.length === 1
                        ? "1 resultado encontrado."
                        : `${items.length} resultados encontrados.`;
                }
            } catch (fallo) {
                if (fallo?.name === "AbortError") return;

                if (alertaError) {
                    alertaError.textContent = fallo instanceof TypeError
                        ? "No se recibió respuesta del servidor al consultar los registros."
                        : fallo.message;
                    alertaError.hidden = false;
                }
            } finally {
                if (controladorEnVuelo === controlador) {
                    clearTimeout(temporizadorIndicador);
                    if (indicadorEstado) indicadorEstado.hidden = true;
                    cuerpo.removeAttribute("aria-busy");
                    controladorEnVuelo = null;
                }
            }
        }

        if (campoBusqueda) {
            campoBusqueda.addEventListener("input", () => {
                clearTimeout(temporizadorDebounce);
                const espera = campoBusqueda.value.trim() === "" ? 60 : 240;
                temporizadorDebounce = window.setTimeout(() => {
                    void ejecutarConsulta();
                }, espera);
            });

            campoBusqueda.addEventListener("keydown", evento => {
                if (evento.key === "Enter") {
                    evento.preventDefault();
                    clearTimeout(temporizadorDebounce);
                    void ejecutarConsulta();
                }
            });
        }

        for (const filtro of filtros) {
            filtro.addEventListener("change", () => {
                clearTimeout(temporizadorDebounce);
                void ejecutarConsulta();
            });
        }
    }

    function activar(raiz = document) {
        const barras = raiz.querySelectorAll("[data-busqueda][data-consulta-url]");
        for (const barra of barras) {
            vincularToolbar(barra);
        }
    }

    // =========================================================================
    // Registro de módulos actuales (Sprint 2)
    // =========================================================================

    registrar("clientes", (item, { escapar: esc }) => {
        const dni = item.dni ? `<div class="small text-secondary atl-tabular">DNI: ${esc(item.dni)}</div>` : "";
        const correo = item.correo ? `<div class="small text-secondary">${esc(item.correo)}</div>` : "";
        const direccion = item.direccion ? esc(item.direccion) : "—";
        const ciudad = item.ciudad ? `<div class="small">${esc(item.ciudad)}</div>` : "";
        const cantidad = Number(item.cantidadVehiculos ?? 0);
        const claseBadge = cantidad > 0 ? "atl-badge-order" : "bg-light text-secondary border";
        const unidad = cantidad === 1 ? "unidad" : "unidades";

        return `<tr>
            <td><div>${esc(item.nombre)}</div>${dni}</td>
            <td><span class="atl-tabular">${esc(item.telefono)}</span>${correo}</td>
            <td class="text-secondary">${direccion}${ciudad}</td>
            <td><span class="atl-badge ${claseBadge}">${cantidad} ${unidad}</span></td>
            <td>
                <div class="atl-table-actions">
                    <a href="${esc(item.detallesUrl)}" class="btn btn-sm btn-outline-secondary">Detalles</a>
                    <a href="${esc(item.editarUrl)}" class="btn btn-sm btn-outline-primary">Editar</a>
                    <a href="${esc(item.eliminarUrl)}" class="btn btn-sm btn-outline-danger">Eliminar</a>
                </div>
            </td>
        </tr>`;
    });

    registrar("vehiculos", (item, { escapar: esc }) => `<tr>
        <td><span class="atl-plate">${esc(item.placa)}</span></td>
        <td>${esc(item.marca)}</td>
        <td>${esc(item.modelo)}</td>
        <td class="atl-tabular text-secondary">${esc(item.anio)}</td>
        <td>
            <a href="${esc(item.clienteDetallesUrl)}" data-sin-ajax class="text-primary">${esc(item.clienteNombre)}</a>
        </td>
        <td>
            <div class="atl-table-actions">
                <a href="${esc(item.nuevaOrdenUrl)}" data-sin-ajax class="btn btn-sm btn-outline-secondary">+ Orden</a>
                <a href="${esc(item.editarUrl)}" class="btn btn-sm btn-outline-primary">Editar</a>
                <a href="${esc(item.eliminarUrl)}" class="btn btn-sm btn-outline-danger">Eliminar</a>
            </div>
        </td>
    </tr>`);

    registrar("mecanicos", (item, { escapar: esc }) => `<tr>
        <td>
            <div>${esc(item.nombre)}</div>
            ${item.dni ? `<div class="small text-secondary atl-tabular">DNI: ${esc(item.dni)}</div>` : ""}
        </td>
        <td>
            <span class="atl-tabular">${esc(item.telefono)}</span>
            ${item.correo ? `<div class="small text-secondary">${esc(item.correo)}</div>` : ""}
        </td>
        <td class="text-secondary">${item.domicilio ? esc(item.domicilio) : "—"}</td>
        <td>${item.especialidad ? esc(item.especialidad) : "—"}</td>
        <td>
            <div class="atl-table-actions">
                <a href="${esc(item.editarUrl)}" class="btn btn-sm btn-outline-primary">Editar</a>
                <a href="${esc(item.eliminarUrl)}" class="btn btn-sm btn-outline-danger">Eliminar</a>
            </div>
        </td>
    </tr>`);

    registrar("inspecciones", (item, { escapar: esc }) => `<tr>
        <td><a href="${esc(item.ordenUrl)}" class="atl-badge atl-badge-order">#${esc(item.ordenId)}</a></td>
        <td class="atl-tabular text-secondary">${esc(item.fechaTexto)}</td>
        <td class="atl-tabular">${esc(item.kilometrajeTexto)}</td>
        <td>${esc(item.condicionGeneral)}</td>
        <td>
            <div class="atl-table-actions">
                <a href="${esc(item.detallesUrl)}" class="btn btn-sm btn-outline-primary">Ver detalles</a>
            </div>
        </td>
    </tr>`);

    registrar("observaciones", (item, { escapar: esc }) => `<tr>
        <td><a href="${esc(item.ordenUrl)}" class="atl-badge atl-badge-order">#${esc(item.ordenId)}</a></td>
        <td class="atl-tabular text-secondary">${esc(item.fechaTexto)}</td>
        <td>${esc(item.descripcion)}</td>
        <td>
            <div class="atl-table-actions">
                <a href="${esc(item.detallesUrl)}" class="btn btn-sm btn-outline-primary">Ver detalles</a>
            </div>
        </td>
    </tr>`);

    // =========================================================================
    // Registro de módulos operativos y facturación (Sprint 3)
    // =========================================================================

    registrar("servicios", (item, { escapar: esc }) => {
        const descripcion = item.descripcion ? esc(item.descripcion) : "—";
        return `<tr>
            <td>${esc(item.nombre)}</td>
            <td class="text-secondary">${descripcion}</td>
            <td class="atl-tabular">${esc(item.precioTexto)}</td>
            <td>
                <div class="atl-table-actions">
                    <a href="${esc(item.editarUrl)}" class="btn btn-sm btn-outline-primary">Editar</a>
                    <a href="${esc(item.eliminarUrl)}" class="btn btn-sm btn-outline-danger">Eliminar</a>
                </div>
            </td>
        </tr>`;
    });

    registrar("ordenes", (item, { escapar: esc }) => {
        const claseEstado = item.estado === "Finalizada"
            ? "atl-badge atl-badge-success"
            : item.estado === "En proceso"
                ? "atl-badge atl-badge-progress"
                : "atl-badge atl-badge-pending";

        const cantServicios = Number(item.cantidadServicios ?? 0);
        const notaServicios = cantServicios > 0
            ? `<span class="small text-secondary">${cantServicios} ${cantServicios === 1 ? "servicio detallado" : "servicios detallados"}</span>`
            : "";

        let botonFactura = "";
        if (item.verFacturaUrl) {
            botonFactura = `<a href="${esc(item.verFacturaUrl)}" class="btn btn-sm btn-outline-secondary">Factura</a>`;
        } else if (item.estado === "Finalizada" && item.facturarUrl) {
            botonFactura = `<a href="${esc(item.facturarUrl)}" class="btn btn-sm btn-primary">Facturar</a>`;
        }

        return `<tr>
            <td>
                <span class="atl-badge atl-badge-order">#${esc(item.ordenId)}</span>
                <div class="small text-secondary atl-tabular mt-1">${esc(item.fechaTexto)}</div>
            </td>
            <td>
                <div><span class="atl-plate">${esc(item.vehiculoPlaca)}</span> <span class="small text-secondary">${esc(item.vehiculoDescripcion)}</span></div>
                <div class="small text-secondary">${esc(item.clienteNombre)}</div>
            </td>
            <td>${esc(item.mecanicoNombre)}</td>
            <td>
                <div>${esc(item.servicio)}</div>
                ${notaServicios}
            </td>
            <td class="atl-tabular">${esc(item.costoTexto)}</td>
            <td><span class="${claseEstado}">${esc(item.estado)}</span></td>
            <td>
                <div class="atl-table-actions">
                    <a href="${esc(item.detallesUrl)}" class="btn btn-sm btn-outline-primary">Gestionar</a>
                    ${botonFactura}
                </div>
            </td>
        </tr>`;
    });

    registrar("cai", (item, { escapar: esc }) => {
        const vencido = Boolean(item.estaVencido);
        const agotado = item.estado === "Agotado";
        const claseEstado = vencido || agotado
            ? "atl-badge atl-badge-danger"
            : item.estado === "Activo"
                ? "atl-badge atl-badge-success"
                : "atl-badge bg-light text-secondary border";
        const etiquetaEstado = vencido && item.estado === "Activo" ? "Vencido" : esc(item.estado);

        return `<tr>
            <td class="atl-tabular small">${esc(item.codigoCAI)}</td>
            <td class="atl-tabular">
                <div>${esc(item.prefijoNumeracion)}</div>
                <div class="small text-secondary">${esc(item.rangoTexto)}</div>
            </td>
            <td class="atl-tabular">${esc(item.proximoNumeroFactura)}</td>
            <td class="atl-tabular">${esc(item.correlativosDisponibles)}</td>
            <td class="atl-tabular text-secondary">${esc(item.fechaLimiteTexto)}</td>
            <td><span class="${claseEstado}">${etiquetaEstado}</span></td>
            <td>
                <div class="atl-table-actions">
                    <a href="${esc(item.editarUrl)}" class="btn btn-sm btn-outline-primary">Editar</a>
                    <a href="${esc(item.eliminarUrl)}" class="btn btn-sm btn-outline-danger">Eliminar</a>
                </div>
            </td>
        </tr>`;
    });

    registrar("facturas", (item, { escapar: esc }) => {
        const claseEstado = item.estado === "Anulada"
            ? "atl-badge atl-badge-danger"
            : "atl-badge atl-badge-success";

        return `<tr>
            <td class="atl-tabular">${esc(item.numeroFactura)}</td>
            <td class="atl-tabular text-secondary">${esc(item.fechaTexto)}</td>
            <td><a href="${esc(item.ordenUrl)}" class="atl-badge atl-badge-order">#${esc(item.ordenId)}</a></td>
            <td>
                <div>${esc(item.nombreCliente)}</div>
                <div class="small text-secondary atl-tabular">${esc(item.rtnTexto)}</div>
            </td>
            <td class="atl-tabular">${esc(item.totalTexto)}</td>
            <td><span class="${claseEstado}">${esc(item.estado)}</span></td>
            <td>
                <div class="atl-table-actions">
                    <a href="${esc(item.detallesUrl)}" class="btn btn-sm btn-outline-primary">Ver / Imprimir</a>
                </div>
            </td>
        </tr>`;
    });

    window.AutoTallerAjax = { registrar, activar, escapar };
    activar(document);
})();

