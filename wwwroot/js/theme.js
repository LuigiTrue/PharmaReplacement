window.repyTheme = {
    read() {
        try {
            const mode = localStorage.getItem("repypharm.theme");
            if (mode === "light" || mode === "dark") return mode === "dark";
        } catch { /* Private browsing can disable local storage. */ }
        return window.matchMedia("(prefers-color-scheme: dark)").matches;
    },
    save(dark) {
        try { localStorage.setItem("repypharm.theme", dark ? "dark" : "light"); } catch {}
    }
};
