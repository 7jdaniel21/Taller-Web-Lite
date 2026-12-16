/**
 * Módulo reutilizable y escalable de validación de entradas en cliente — AutoTaller Lite
 * Previene "Garbage In, Garbage Out" (GIGO) bloqueando caracteres inválidos en tiempo real
 * y al pegar, mediante el atributo declarativo `data-input-type`:
 *   - digits  : solo dígitos 0-9 (DNI 13 dígitos, RTN 14 dígitos, correlativos CAI)
 *   - phone   : dígitos, +, - y espacios
 *   - alpha   : solo letras (incluyendo tildes y ñ), espacios, punto, guion y apóstrofe
 *   - decimal : números positivos con hasta 2 decimales (costos, precios, cantidades)
 *   - integer : enteros positivos (año, kilometraje)
 *   - plate   : letras mayúsculas, números y guion (placas vehiculares)
 */
(() => {
    const filtros = {
        digits: valor => valor.replace(/\D+/g, ""),
        integer: valor => valor.replace(/\D+/g, ""),
        phone: valor => valor.replace(/[^0-9+\-\s]/g, ""),
        alpha: valor => valor.replace(/[^\p{L}\s'.\-]/gu, ""),
        plate: valor => valor.toUpperCase().replace(/[^A-Z0-9\-]/g, ""),
        decimal: valor => {
            let limpio = valor.replace(",", ".").replace(/[^0-9.]/g, "");
            const primerPunto = limpio.indexOf(".");
            if (primerPunto !== -1) {
                limpio = limpio.slice(0, primerPunto + 1) + limpio.slice(primerPunto + 1).replace(/\./g, "");
                const partes = limpio.split(".");
                if (partes[1]?.length > 2) {
                    limpio = `${partes[0]}.${partes[1].slice(0, 2)}`;
                }
            }
            return limpio;
        }
    };

    const teclasBloqueadasEnNumero = new Set(["e", "E", "+", "-"]);

    function sanitizarCampo(input) {
        const tipo = (input.dataset.inputType || "").trim().toLowerCase();
        const fn = filtros[tipo];
        if (!fn) return;

        const original = input.value;
        let nuevo = fn(original);

        const maxLen = input.maxLength;
        if (maxLen > 0 && nuevo.length > maxLen) {
            nuevo = nuevo.slice(0, maxLen);
        }

        if (nuevo !== original) {
            const pos = input.selectionStart;
            input.value = nuevo;
            if (typeof pos === "number" && input.type !== "number") {
                const ajuste = Math.max(0, pos - (original.length - nuevo.length));
                input.setSelectionRange(ajuste, ajuste);
            }
        }
    }

    document.addEventListener("input", evento => {
        const campo = evento.target.closest("[data-input-type]");
        if (campo) sanitizarCampo(campo);
    });

    document.addEventListener("keydown", evento => {
        const campo = evento.target.closest("[data-input-type], input[type='number']");
        if (!campo) return;

        if (evento.ctrlKey || evento.metaKey || evento.altKey) return;

        const tipo = (campo.dataset.inputType || "").trim().toLowerCase();
        if (campo.type === "number" || tipo === "decimal" || tipo === "integer" || tipo === "digits") {
            if (teclasBloqueadasEnNumero.has(evento.key)) {
                evento.preventDefault();
                return;
            }
            if ((tipo === "digits" || tipo === "integer") && (evento.key === "." || evento.key === ",")) {
                evento.preventDefault();
            }
        }
    });

    document.addEventListener("blur", evento => {
        const campo = evento.target.closest("input[type='text'], input[type='tel'], input[type='email'], textarea");
        if (!campo || campo.readOnly || campo.disabled) return;
        if (campo.type === "password") return;

        const recortado = campo.value.trim();
        if (recortado !== campo.value) {
            campo.value = recortado;
        }
    }, true);
})();

