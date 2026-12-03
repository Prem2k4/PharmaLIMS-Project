// PharmaLIMS — plain JavaScript helpers (no frameworks).

// Confirm before submitting destructive / signature actions.
document.addEventListener("click", function (e) {
    var btn = e.target.closest("[data-confirm]");
    if (btn && !window.confirm(btn.getAttribute("data-confirm"))) {
        e.preventDefault();
    }
});

// Auto-submit filter forms when a select changes (elements with data-autosubmit).
document.addEventListener("change", function (e) {
    var el = e.target.closest("[data-autosubmit]");
    if (el && el.form) el.form.submit();
});

// Toggle password visibility on elements marked data-toggle-password.
document.addEventListener("click", function (e) {
    var btn = e.target.closest("[data-toggle-password]");
    if (!btn) return;
    var input = document.getElementById(btn.getAttribute("data-target"));
    if (!input) return;
    input.type = input.type === "password" ? "text" : "password";
});
