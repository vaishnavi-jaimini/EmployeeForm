// Global helpers shared across pages.

// Toast notifications (top-right, auto-dismiss).
window.showToast = function (message, type) {
    const wrap = document.getElementById("toastWrap");
    if (!wrap) return;
    const icon = type === "ok" ? "✅" : type === "err" ? "⚠️" : "ℹ️";
    const el = document.createElement("div");
    el.className = "app-toast " + (type || "");
    el.innerHTML = `<span class="ico">${icon}</span><span>${message}</span>`;
    wrap.appendChild(el);
    setTimeout(() => {
        el.style.transition = "opacity .3s, transform .3s";
        el.style.opacity = "0";
        el.style.transform = "translateX(30px)";
        setTimeout(() => el.remove(), 300);
    }, 3200);
};

// Show a toast queued before a full-page reload (e.g. after save/delete).
document.addEventListener("DOMContentLoaded", function () {
    const pending = sessionStorage.getItem("flashToast");
    if (pending) {
        sessionStorage.removeItem("flashToast");
        try {
            const t = JSON.parse(pending);
            window.showToast(t.message, t.type);
        } catch (e) { /* ignore */ }
    }

    // ---- Dark / light theme toggle ----
    const btn = document.getElementById("themeToggle");
    if (btn) {
        const paint = () => {
            const dark = document.documentElement.getAttribute("data-theme") === "dark";
            btn.querySelector(".theme-ico").textContent = dark ? "☀️" : "🌙";
            btn.title = dark ? "Switch to light mode" : "Switch to dark mode";
        };
        paint();
        btn.addEventListener("click", () => {
            const dark = document.documentElement.getAttribute("data-theme") === "dark";
            const next = dark ? "light" : "dark";
            document.documentElement.setAttribute("data-theme", next);
            localStorage.setItem("theme", next);
            paint();
            window.showToast(next === "dark" ? "Dark mode on 🌙" : "Light mode on ☀️", "ok");
        });
    }
});
