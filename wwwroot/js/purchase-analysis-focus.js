export function focusPanel(panel) {
    if (!panel?.isConnected) return;
    panel.focus({ preventScroll: true });
    panel.scrollIntoView({ block: "start", inline: "nearest", behavior: "instant" });
}
