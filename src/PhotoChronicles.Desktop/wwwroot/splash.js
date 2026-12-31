// Hides the splash screen when the app has drawn its first view, but not earlier than after a moment,
// because a picture that only flashes looks like a fault.
(() => {
    const minimumMs = 1500;
    const app = document.getElementById("app");
    const splash = document.getElementById("splash");

    const hide = () => {
        splash.classList.add("splash--hidden");
        setTimeout(() => splash.remove(), 500);
    };

    const observer = new MutationObserver(() => {
        if (app.childElementCount > 0) {
            observer.disconnect();
            setTimeout(hide, Math.max(0, minimumMs - performance.now()));
        }
    });
    observer.observe(app, { childList: true });
})();
