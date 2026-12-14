// The header is static, but some pages (the verb list) change their address in the browser.
// When a language link is clicked, point its "terug" (back) parameter at the current address,
// so search text and filters survive a language change. Without JavaScript the server's value is used.
document.addEventListener('click', (e) => {
    const link = e.target instanceof Element ? e.target.closest('.lang-menu a') : null;
    if (!link) return;
    const url = new URL(link.href, location.href);
    url.searchParams.set('terug', location.pathname + location.search);
    link.href = url.pathname + url.search;
}, true);
