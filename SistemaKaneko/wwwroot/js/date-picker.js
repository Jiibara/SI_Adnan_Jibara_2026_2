window.datePicker = {
    // Lê "dd/mm/aaaa" ou só os dígitos "ddmmaaaa". O leitor padrão do flatpickr
    // separava "22102005" errado (virava 22/02/2005). Data impossível (31/02) ou ano antes de 1900 não é aceita.
    lerData: function (texto) {
        const digitos = (texto || "").replace(/\D/g, "");
        const partes = (texto || "").split(/\D+/).filter(p => p !== "");

        let dia, mes, ano;
        if (partes.length === 3) {
            [dia, mes, ano] = partes.map(Number);
        } else if (digitos.length === 8) {
            dia = Number(digitos.slice(0, 2));
            mes = Number(digitos.slice(2, 4));
            ano = Number(digitos.slice(4));
        } else {
            return undefined;
        }

        if (ano < 1900 || ano > 9999)
            return undefined;

        const data = new Date(ano, mes - 1, dia);
        if (data.getFullYear() !== ano || data.getMonth() !== mes - 1 || data.getDate() !== dia)
            return undefined;

        return data;
    },

    // Coloca as barras enquanto a pessoa digita: 22102005 -> 22/10/2005.
    mascarar: function (evento) {
        const campo = evento.target;
        if (evento.inputType && evento.inputType.startsWith("delete"))
            return;

        const digitos = campo.value.replace(/\D/g, "").slice(0, 8);
        let texto = digitos.slice(0, 2);
        if (digitos.length > 2) texto += "/" + digitos.slice(2, 4);
        if (digitos.length > 4) texto += "/" + digitos.slice(4);
        if (digitos.length === 2 || digitos.length === 4) texto += "/";

        if (campo.value !== texto)
            campo.value = texto;
    },

    init: function (elemento, dotnet, valor, dataMinima, dataMaxima) {
        if (!elemento)
            return;

        elemento.setAttribute("inputmode", "numeric");
        elemento.setAttribute("maxlength", "10");
        elemento.addEventListener("input", window.datePicker.mascarar);

        elemento._datePicker = flatpickr(elemento, {
            locale: "pt",
            dateFormat: "d/m/Y",
            parseDate: (texto, formato) =>
                formato === "d/m/Y"
                    ? window.datePicker.lerData(texto)
                    : flatpickr.parseDate(texto, formato),
            allowInput: !elemento.disabled,
            clickOpens: !elemento.disabled,
            disableMobile: true,
            defaultDate: valor || null,
            minDate: dataMinima || null,
            maxDate: dataMaxima || null,
            onChange: function (datas, dataTexto) {
                dotnet.invokeMethodAsync(
                    "DateChanged",
                    dataTexto || null
                ).catch(() => { });
            },
            onClose: function (datas, dataTexto) {
                dotnet.invokeMethodAsync(
                    "DateChanged",
                    dataTexto || null
                ).catch(() => { });
            }
        });
    },

    update: function (elemento, valor, dataMinima, dataMaxima) {
        if (!elemento)
            return;

        const calendario = elemento._datePicker;

        if (!calendario)
            return;

        calendario.set("minDate", dataMinima || null);
        calendario.set("maxDate", dataMaxima || null);
        calendario.set("allowInput", !elemento.disabled);
        calendario.set("clickOpens", !elemento.disabled);

        const valorAtual = calendario.input.value;

        if (valorAtual !== (valor || ""))
            calendario.setDate(valor || null, false, "d/m/Y");

        if (elemento.disabled && calendario.isOpen)
            calendario.close();
    },

    destroy: function (elemento) {
        if (!elemento)
            return;

        const calendario = elemento._datePicker;

        if (!calendario)
            return;

        delete elemento._datePicker;
        elemento.removeEventListener("input", window.datePicker.mascarar);
        calendario.destroy();
    }
};