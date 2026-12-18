(function () {
    let estado = {
        activo: false,
        dialog: null,
        header: null,
        offsetX: 0,
        offsetY: 0
    };

    document.addEventListener("mousedown", function (e) {
        if (e.button !== 0 || e.target.closest("button")) return;

        const header = e.target.closest("#cc-modal-dictamen-header");
        if (!header) return;

        const dialog = header.closest(".mud-dialog");
        if (!dialog) return;

        const overlay = dialog.closest(".mud-overlay");
        if (overlay) {
            overlay.classList.add("cc-overlay-libre");
        }

        const rect = dialog.getBoundingClientRect();
        dialog.style.position = "fixed";
        dialog.style.margin = "0";
        dialog.style.transform = "none";
        dialog.style.left = `${rect.left}px`;
        dialog.style.top = `${rect.top}px`;

        estado.activo = true;
        estado.dialog = dialog;
        estado.header = header;
        estado.offsetX = e.clientX - rect.left;
        estado.offsetY = e.clientY - rect.top;
        header.style.cursor = "grabbing";
    });

    window.addEventListener("mousemove", function (e) {
        if (!estado.activo || !estado.dialog) return;

        estado.dialog.style.left = `${e.clientX - estado.offsetX}px`;
        estado.dialog.style.top = `${e.clientY - estado.offsetY}px`;
    });

    window.addEventListener("mouseup", function () {
        if (!estado.activo) return;
        if (estado.header) {
            estado.header.style.cursor = "move";
        }
        estado.activo = false;
        estado.dialog = null;
        estado.header = null;
    });

    window.ccHabilitarArrastreModal = function (headerId, intentos = 15) {
        const header = document.getElementById(headerId);
        if (!header) {
            if (intentos > 0) {
                requestAnimationFrame(() => window.ccHabilitarArrastreModal(headerId, intentos - 1));
            }
            return;
        }

        header.style.cursor = "move";
        const dialog = header.closest(".mud-dialog");
        const overlay = dialog ? dialog.closest(".mud-overlay") : null;
        if (overlay) {
            overlay.classList.add("cc-overlay-libre");
        }
    };
})();