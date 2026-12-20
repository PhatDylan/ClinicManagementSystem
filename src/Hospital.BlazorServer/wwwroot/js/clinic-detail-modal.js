const modalHandlers = new WeakMap();

export function openModal(dialog, dotNetReference) {

    if (!dialog || dialog.open) {
        return;
    }

    const previousFocus = document.activeElement;

    const handleCancel = (event) => {

        event.preventDefault();

        dotNetReference
            .invokeMethodAsync("RequestCloseAsync")
            .catch(error => {
                console.debug("Modal closed:", error);
            });
    };

    modalHandlers.set(dialog, {handleCancel, previousFocus
    });

    dialog.addEventListener("cancel", handleCancel);

    dialog.showModal();

    dialog.scrollTop = 0;
}

export function closeModal(dialog) {

    if (!dialog) {
        return;
    }

    const state = modalHandlers.get(dialog);

    if (state) {

        dialog.removeEventListener("cancel", state.handleCancel);
    }

    if (dialog.open) {
        dialog.close();
    }

    if (state?.previousFocus?.isConnected) {

        state.previousFocus.focus({preventScroll: true
        });
    }

    modalHandlers.delete(dialog);
}