(function ($) {
    if (!$ || !$.validator || !$.validator.unobtrusive) {
        return;
    }

    $.validator.addMethod("notinpast", function (value, element) {
        if (!value) {
            return true;
        }
        var parts = value.split("-");
        var picked = new Date(parts[0], parts[1] - 1, parts[2]);
        var today = new Date();
        today.setHours(0, 0, 0, 0);
        return picked >= today;
    });

    $.validator.unobtrusive.adapters.addBool("notinpast");
})(window.jQuery);
