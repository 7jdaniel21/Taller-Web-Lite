(() => {
    const selector = '[data-modulo-ajax="true"]';
    const panel = document.querySelector(selector);
    const estado = document.querySelector("#estado-modulo");
    const error = document.querySelector("#error-modulo");
    let consulta = "";
    let cargando = false;

    function normalizar(texto) {
        return texto.normalize("NFD").replace(/\p{M}/gu, "").toLocaleLowerCase("es");
    }

    function filtrar() {
        const filas = panel.querySelectorAll("[data-registros] tr");
        const terminos = normalizar(consulta.trim()).split(/\s+/);
        let visibles = 0;

        for (const fila of filas) {
            const datos = Array.from(fila.cells).slice(0, -1)
                .map(celda => celda.textContent).join(" ");
            const texto = normalizar(datos);
            fila.hidden = !terminos.every(termino => texto.includes(termino));
            if (!fila.hidden) visibles++;
        }

        panel.querySelector("[data-sin-resultados]").hidden = visibles !== 0;
        estado.textContent = visibles === 1 ? "1 resultado." : `${visibles} resultados.`;
    }

    function activarContenido() {
        const campo = panel.querySelector("[data-busqueda] input");
        if (campo) {
            campo.closest("[data-busqueda]").hidden = false;
            campo.value = consulta;
            campo.addEventListener("input", () => {
                consulta = campo.value;
                filtrar();
            });
            filtrar();
        }

        const formulario = panel.querySelector("form");
        if (formulario && window.jQuery?.validator?.unobtrusive) {
            window.jQuery.validator.unobtrusive.parse(formulario);
        }
    }

    async function cargar(url, datos = null, guardarHistorial = true) {
        if (cargando) return;

        cargando = true;
        error.hidden = true;
        estado.textContent = "Cargando.";
        panel.setAttribute("aria-busy", "true");
        const boton = datos && panel.querySelector("button[type='submit']");
        if (boton) boton.disabled = true;

        try {
            const opciones = { cache: "no-store" };
            if (datos) Object.assign(opciones, { method: "POST", body: datos });
            const respuesta = await fetch(url, opciones);
            if (!respuesta.ok) {
                if (respuesta.status === 404) throw new Error("El registro ya no está disponible.");
                if (respuesta.status === 400) {
                    throw new Error("La solicitud caducó. Abre el módulo de nuevo e inténtalo otra vez.");
                }
                throw new Error("La solicitud no se pudo completar.");
            }

            const pagina = new DOMParser().parseFromString(await respuesta.text(), "text/html");
            const contenido = pagina.querySelector(selector);
            if (!contenido) {
                window.location.assign(respuesta.url);
                return;
            }

            panel.replaceChildren(...contenido.childNodes);
            document.title = pagina.title;
            if (guardarHistorial && respuesta.url !== window.location.href) {
                if (datos) window.history.replaceState(null, "", respuesta.url);
                else window.history.pushState(null, "", respuesta.url);
            }

            estado.textContent = "";
            activarContenido();
            if (datos && respuesta.redirected) estado.textContent = "Cambios guardados.";
            const titulo = panel.querySelector("h1");
            if (titulo) {
                titulo.tabIndex = -1;
                titulo.focus();
            }
        } catch (fallo) {
            estado.textContent = "";
            error.textContent = fallo instanceof TypeError
                ? "No se recibió respuesta del servidor. Revisa el listado antes de volver a enviar."
                : fallo.message;
            error.hidden = false;
        } finally {
            if (boton) boton.disabled = false;
            panel.removeAttribute("aria-busy");
            cargando = false;
        }
    }

    panel.addEventListener("click", evento => {
        const enlace = evento.target.closest("a[href]");
        if (!enlace || evento.defaultPrevented || evento.button !== 0 || evento.metaKey ||
            evento.ctrlKey || evento.shiftKey || evento.altKey || enlace.origin !== location.origin) return;

        evento.preventDefault();
        void cargar(enlace.href);
    });

    panel.addEventListener("submit", evento => {
        if (evento.defaultPrevented) return;

        evento.preventDefault();
        const formulario = evento.target;
        void cargar(formulario.action, new URLSearchParams(new FormData(formulario)));
    });

    window.addEventListener("popstate", () => {
        if (cargando) window.location.reload();
        else void cargar(window.location.href, null, false);
    });

    activarContenido();
})();
