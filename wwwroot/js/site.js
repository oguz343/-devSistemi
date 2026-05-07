if (window.jQuery && window.jQuery.validator) {
    window.jQuery.extend(window.jQuery.validator.messages, {
        required: "Bu alan zorunludur.",
        remote: "Lütfen bu alanı düzeltin.",
        email: "Lütfen geçerli bir e-posta adresi girin.",
        url: "Lütfen geçerli bir adres girin.",
        date: "Lütfen geçerli bir tarih girin.",
        dateISO: "Lütfen geçerli bir tarih girin.",
        number: "Lütfen geçerli bir sayı girin.",
        digits: "Lütfen yalnızca rakam girin.",
        equalTo: "Lütfen aynı değeri tekrar girin.",
        maxlength: window.jQuery.validator.format("Lütfen en fazla {0} karakter girin."),
        minlength: window.jQuery.validator.format("Lütfen en az {0} karakter girin."),
        rangelength: window.jQuery.validator.format("Lütfen {0} ile {1} karakter arasında bir değer girin."),
        range: window.jQuery.validator.format("Lütfen {0} ile {1} arasında bir değer girin."),
        max: window.jQuery.validator.format("Lütfen {0} veya daha küçük bir değer girin."),
        min: window.jQuery.validator.format("Lütfen {0} veya daha büyük bir değer girin.")
    });
}
