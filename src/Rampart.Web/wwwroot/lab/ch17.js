// Chapter 17: the assistant chat in the customer portal.
// Questions about someone's orders ("show me the orders...") go to the tool that reads orders
// (/assistant/orders, case 17.2); all the others go to the free answer (/assistant/ask, case 17.1).
window.rampartCh17 = {
    async ask() {
        const input = document.getElementById('question');
        const question = input.value.trim();
        if (!question) return;
        input.value = '';
        this.add(question, 'is-user');
        const wantsOrders = /\borders\b/i.test(question) && /\b(show|list|which|see)/i.test(question);
        const response = await fetch(wantsOrders ? '/assistant/orders' : '/assistant/ask', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ question }),
        });
        const data = response.ok ? await response.json() : { answer: `Error ${response.status}.` };
        this.add(data.answer, 'is-assistant');
    },
    add(text, kind) {
        const chat = document.getElementById('chat');
        const bubble = document.createElement('div');
        bubble.className = `rampart-chat-bubble ${kind}`;
        bubble.textContent = text;
        chat.appendChild(bubble);
        chat.scrollTop = chat.scrollHeight;
    },
};
