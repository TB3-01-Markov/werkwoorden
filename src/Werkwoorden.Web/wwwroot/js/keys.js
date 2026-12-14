// Keyboard shortcuts for exercises: digits choose an option, Enter goes on.
// Ignored while typing in a field, with a modifier (Ctrl+1 is the browser's first tab),
// for auto-repeat and during IME composition. Enter on a focused button is left to the browser.
export function listen(dotnet) {
    const handler = (e) => {
        if (e.ctrlKey || e.metaKey || e.altKey || e.repeat || e.isComposing) return;
        const tag = e.target && e.target.tagName;
        if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT') return;
        if (e.key === 'Enter' && (tag === 'BUTTON' || tag === 'A')) return;
        if (/^[1-9]$/.test(e.key) || e.key === 'Enter') {
            e.preventDefault();
            dotnet.invokeMethodAsync('OnKey', e.key).catch(() => { /* the circuit is already gone */ });
        }
    };
    document.addEventListener('keydown', handler);
    return { dispose: () => document.removeEventListener('keydown', handler) };
}
