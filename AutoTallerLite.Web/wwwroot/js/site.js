(() => {
    // Botón accesible de mostrar / ocultar contraseña en formularios de acceso y seguridad
    document.addEventListener("click", evento => {
        const boton = evento.target.closest("[data-toggle-password]");
        if (!boton) return;

        const contenedor = boton.closest(".atl-password-wrap");
        const campoClave = contenedor?.querySelector("input");
        if (!campoClave) return;

        const mostrar = campoClave.type === "password";
        campoClave.type = mostrar ? "text" : "password";
        boton.setAttribute("aria-pressed", mostrar ? "true" : "false");
        boton.setAttribute("aria-label", mostrar ? "Ocultar contraseña" : "Mostrar contraseña");
    });

    // Slide Menu responsive: colapsado por defecto con expansión al pasar el mouse,
    // más opción de fijar/desfijar (pin) persistida en localStorage.
    const sidebar = document.getElementById("sidebarTaller");
    const shell = document.querySelector(".atl-shell");
    const botonPin = document.querySelector("[data-sidebar-pin]");
    const claveStorage = "atl.sidebar.pinned";

    if (sidebar && shell && botonPin) {
        const aplicarEstadoPin = fijado => {
            sidebar.classList.toggle("is-pinned", fijado);
            shell.classList.toggle("sidebar-pinned", fijado);
            botonPin.setAttribute("aria-pressed", fijado ? "true" : "false");
            botonPin.title = fijado ? "Desfijar menú (ocultar automáticamente)" : "Fijar menú abierto";
        };

        try {
            aplicarEstadoPin(window.localStorage.getItem(claveStorage) === "true");
        } catch {
            aplicarEstadoPin(false);
        }

        botonPin.addEventListener("click", () => {
            const nuevoEstado = !sidebar.classList.contains("is-pinned");
            aplicarEstadoPin(nuevoEstado);
            try {
                window.localStorage.setItem(claveStorage, nuevoEstado ? "true" : "false");
            } catch {
                // Ignorar si el almacenamiento local no está disponible
            }
        });
    }
})();
