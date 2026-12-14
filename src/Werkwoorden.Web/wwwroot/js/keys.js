// Keyboard shortcuts for exercises: digits choose an option, Enter goes on.
// Ignored while typing in a field, and Enter on a focused button is left to the browser.
export function listen(dotnet) {
    const handler = (e) => {
        const tag = e.target && e.target.tagName;
        if (tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT') return;
        if (e.key === 'Enter' && (tag === 'BUTTON' || tag === 'A')) return;
        if (/^[1-9]$/.test(e.key) || e.key === 'Enter') {
            e.preventDefault();
            dotnet.invokeMethodAsync('OnKey', e.key);
        }
    };
    document.addEventListener('keydown', handler);
    return { dispose: () => document.removeEventListener('keydown', handler) };
}
