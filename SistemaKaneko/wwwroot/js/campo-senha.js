// Botão de mostrar/ocultar senha do componente CampoSenha.razor.
// Um único ouvinte no documento: funciona no login (página sem interatividade) e nas telas interativas,
// inclusive em campos que aparecem depois (formulários em janela).
document.addEventListener('click', function (evento) {
    var botao = evento.target.closest('.campo-senha-botao');
    if (!botao) return;

    var campo = botao.closest('.campo-senha');
    var input = campo && campo.querySelector('input');
    if (!input) return;

    var mostrar = input.type === 'password';
    input.type = mostrar ? 'text' : 'password';
    campo.classList.toggle('senha-visivel', mostrar);

    var texto = mostrar ? 'Ocultar senha' : 'Mostrar senha';
    botao.title = texto;
    botao.setAttribute('aria-label', texto);
    botao.setAttribute('aria-pressed', String(mostrar));

    input.focus();
});
