window.repyDialog = {
    show(dialog, dismissOnBackdrop) {
        if (!dialog?.isConnected || dialog.open) return;
        const dismiss = () => dialog.querySelector('[data-dialog-close]')?.click();
        dialog.addEventListener('cancel', event => { event.preventDefault(); dismiss(); });
        if (dismissOnBackdrop) dialog.addEventListener('click', event => {
            if (event.target !== dialog) return;
            const box = dialog.getBoundingClientRect();
            if (event.clientX < box.left || event.clientX > box.right || event.clientY < box.top || event.clientY > box.bottom) dismiss();
        });
        dialog.showModal();
    },
    close(dialog) { if (dialog?.open) dialog.close(); }
};

// A ação da barra de anexo aciona o mesmo input usado para arrastar e soltar.
document.addEventListener('click', event => {
    const anchor = event.target.closest('button[id]');
    if (!anchor) return;
    const input = document.querySelector('input[type=file][data-selection-anchor="' + CSS.escape(anchor.id) + '"]');
    if (input && !input.disabled) input.click();
});
