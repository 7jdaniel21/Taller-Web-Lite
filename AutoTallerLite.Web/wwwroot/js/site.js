(() => {
    // Filtrado ligero progresivo para vistas estándar sin navegación AJAX (ej. Inspecciones y Observaciones).
    // Los módulos con [data-modulo-ajax="true"] son gestionados íntegramente por modulos.js.
    if (document.querySelector('[data-modulo-ajax="true"]')) return;

    const contenedorBusqueda = document.querySelector("[data-busqueda]");
    const campo = contenedorBusqueda?.querySelector("input");
    const cuerpo = document.querySelector("[data-registros]");
    const sinResultados = document.querySelector("[data-sin-resultados]");

    if (!contenedorBusqueda || !campo || !cuerpo) return;

    const normalizar = texto =>
        texto.normalize("NFD").replace(/\p{M}/gu, "").toLocaleLowerCase("es");

    contenedorBusqueda.hidden = false;

    campo.addEventListener("input", () => {
        const terminos = normalizar(campo.value.trim()).split(/\s+/).filter(Boolean);
        let visibles = 0;

        for (const fila of cuerpo.querySelectorAll("tr")) {
            const datos = Array.from(fila.cells).slice(0, -1)
                .map(celda => celda.textContent).join(" ");
            const texto = normalizar(datos);
            fila.hidden = terminos.length > 0 && !terminos.every(t => texto.includes(t));
            if (!fila.hidden) visibles++;
        }

        if (sinResultados) {
            sinResultados.hidden = visibles !== 0;
        }
    });
})();
