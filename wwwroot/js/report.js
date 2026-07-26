// Report screen - live name autocomplete backed by the
// /Employee/SuggestNames "web service" (Google-style search).
(function () {
    "use strict";

    const input = document.getElementById("nameSearch");
    const box = document.getElementById("nameSuggest");
    if (!input) return;

    let timer = null;

    function hide() { box.innerHTML = ""; box.style.display = "none"; }

    function render(names) {
        box.innerHTML = "";
        if (!names.length) { hide(); return; }
        names.forEach(n => {
            const a = document.createElement("button");
            a.type = "button";
            a.className = "list-group-item list-group-item-action py-1";
            a.textContent = n;
            a.addEventListener("click", () => {
                input.value = n;
                hide();
                input.focus();
            });
            box.appendChild(a);
        });
        box.style.display = "block";
    }

    input.addEventListener("input", () => {
        const term = input.value.trim();
        clearTimeout(timer);
        if (term.length < 1) { hide(); return; }
        // debounce so we don't hit the service on every keystroke
        timer = setTimeout(() => {
            fetch(`/Employee/SuggestNames?term=${encodeURIComponent(term)}`)
                .then(r => r.json())
                .then(render)
                .catch(hide);
        }, 200);
    });

    document.addEventListener("click", e => {
        if (!box.contains(e.target) && e.target !== input) hide();
    });
})();
