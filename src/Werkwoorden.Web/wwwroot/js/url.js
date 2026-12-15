// Changes the address in the browser without loading anything. NavigationManager.NavigateTo on a page with a
// static router would start an enhanced navigation: a full HTTP request that renders the whole page again.
export function replace(url) {
    history.replaceState(history.state, '', url);
}
