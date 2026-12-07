// Rolar o mouse sobre um campo numérico selecionado mudava o valor (comportamento padrão do navegador).
// Ao rolar, o campo perde o foco: o valor fica como está (e é confirmado, como ao sair do campo) e a
// página rola normalmente. Vale para todos os <input type="number"> do sistema, inclusive os criados depois.
document.addEventListener("wheel", function (e) {
    var campo = e.target;
    if (campo instanceof HTMLInputElement && campo.type === "number" && campo === document.activeElement) {
        campo.blur();
    }
}, { passive: true });
