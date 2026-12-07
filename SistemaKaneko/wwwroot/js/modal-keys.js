// Pilha de popups: o último registrado (o mais "por cima") responde primeiro.
window.modalKeys = (function () {
    const pilha = [];

    // Tira o foco do campo atual para o Blazor receber o evento 'change'
    // (sem isso, o último texto digitado ainda não chegou ao servidor).
    async function confirmarCampo() {
        const el = document.activeElement;
        if (el && el.tagName === 'INPUT') {
            el.blur();
            await new Promise(r => setTimeout(r, 40));
        }
        return el;
    }

    document.addEventListener('keydown', async function (e) {
        if (pilha.length === 0 || e.isComposing || e.repeat) return;

        const topo = pilha[pilha.length - 1];

        if (e.key === 'Escape') {
            e.preventDefault();
            await confirmarCampo();
            await topo.ref.invokeMethodAsync('Escape');
            return;
        }

        if (e.key === 'Enter') {
            const tag = document.activeElement ? document.activeElement.tagName : '';

            // Botões e links funcionam normalmente com Enter; textarea quebra linha.
            if (tag === 'BUTTON' || tag === 'A' || tag === 'TEXTAREA' || tag === 'SELECT') return;

            // Popup sem Enter: apenas impede que um formulário "de trás" seja enviado.
            if (!topo.temEnter) {
                if (tag === 'INPUT') e.preventDefault();
                return;
            }

            e.preventDefault();
            const el = await confirmarCampo();
            await topo.ref.invokeMethodAsync('Enter');

            if (el && document.contains(el) && el.tagName === 'INPUT') el.focus();
        }
    }, true);

    return {
        register: function (id, ref, temEnter) {
            pilha.push({ id: id, ref: ref, temEnter: temEnter });
        },
        unregister: function (id) {
            const i = pilha.findIndex(x => x.id === id);
            if (i >= 0) pilha.splice(i, 1);
        }
    };
})();
