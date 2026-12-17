// Українські повідомлення jQuery Validation для правил, що беруться з HTML-атрибутів
(function ($) {
    if (!$ || !$.validator) return;
    $.extend($.validator.messages, {
        required: "Це поле обов'язкове.",
        email: "Введіть коректну адресу електронної пошти.",
        url: "Введіть коректну URL-адресу.",
        date: "Введіть коректну дату.",
        number: "Введіть число.",
        digits: "Вводьте лише цифри.",
        equalTo: "Значення не збігаються.",
        maxlength: $.validator.format("Введіть не більше {0} символів."),
        minlength: $.validator.format("Введіть щонайменше {0} символів."),
        rangelength: $.validator.format("Введіть від {0} до {1} символів."),
        range: $.validator.format("Введіть значення від {0} до {1}."),
        max: rangeOr("Введіть значення, не більше за {0}."),
        min: rangeOr("Введіть значення, не менше за {0}.")
    });

    // .NET 10 додає до <input type="number"> атрибути min/max з [Range];
    // тоді показуємо повідомлення з атрибута [Range] моделі (data-val-range), а не загальне
    function rangeOr(text) {
        return function (param, element) {
            return (element && element.getAttribute("data-val-range")) || $.validator.format(text, param);
        };
    }
})(window.jQuery);
