// Reads a localStorage value as bytes. Blazor receives it as a stream, which has no
// SignalR message-size limit (a plain string over ~32 KB would break the circuit).
// Blazor can stream neither null nor zero bytes, so the first byte is a marker:
// "0" = missing, "1" = present (the value follows).
export function getBytes(key) {
    const value = localStorage.getItem(key);
    return new TextEncoder().encode(value === null ? "0" : "1" + value);
}
