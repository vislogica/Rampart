// Chapter 13, case 13.2: the customer's private note on the order page.
// The button asks the server for the note (GET /orders/{id}/note) and shows the answer on the page:
// the note if the server allows it, an access-denied message if it answers 403.
window.rampartCh13 = {
    async showNote(orderId) {
        const box = document.getElementById('private-note');
        const response = await fetch(`/orders/${orderId}/note`);
        if (response.ok) {
            const data = await response.json();
            box.className = 'rampart-note-result is-shown';
            box.textContent = data.note;
        } else if (response.status === 403) {
            box.className = 'rampart-note-result is-denied';
            box.textContent = 'Access denied: only the customer who placed the order may read the private note.';
        } else {
            box.className = 'rampart-note-result is-denied';
            box.textContent = `Error ${response.status}: note not available.`;
        }
        box.hidden = false;
    },
};
