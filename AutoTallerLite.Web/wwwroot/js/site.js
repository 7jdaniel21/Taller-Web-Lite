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
})();
