// Chapter 11, case 11.2: the quantity slider in the customer portal.
// The Blazor page registers its QuantityEditor object here. When the customer moves a slider,
// this script calls the [JSInvokable] SetQuantity method on the .NET object.
// The object can also be reached from the browser console (window.rampartCh11.editor):
// that is exactly what case 11.2 proves.
window.rampartCh11 = {
    editor: null,
    page: null,     // the page, only to reload the table after each change
    register(editor, page) {
        this.editor = editor;
        this.page = page ?? null;
    },
};

function ch11Find(className, line) {
    return document.querySelector(`.${className}[data-line="${line}"]`);
}

// While the slider is dragged: show the chosen number.
document.addEventListener('input', (event) => {
    const input = event.target;
    if (!(input instanceof HTMLInputElement) || !input.classList.contains('ch11-quantity')) return;
    const value = ch11Find('ch11-quantity-value', input.dataset.line);
    if (value) value.textContent = input.value;
});

// When the slider is released: send the new quantity to the server and reload the table.
document.addEventListener('change', async (event) => {
    const input = event.target;
    if (!(input instanceof HTMLInputElement) || !input.classList.contains('ch11-quantity')) return;
    if (!window.rampartCh11.editor) return;

    const line = Number(input.dataset.line);
    const status = ch11Find('ch11-quantity-status', input.dataset.line);
    if (status) status.textContent = 'sending to the server…';

    // The vulnerable version returns nothing; the secure one says whether it accepted.
    const result = await window.rampartCh11.editor.invokeMethodAsync('SetQuantity', line, Number(input.value));
    if (status) status.textContent = result === false ? 'rejected by the server' : 'sent to the server';

    if (window.rampartCh11.page) await window.rampartCh11.page.invokeMethodAsync('Reload');
});
