// The session token beside the API's cookie (architecture rule, Session): the token and its expiry only, never a name or an e-mail.
// A session to remember stands in localStorage, another in sessionStorage, so it ends with the browser session as the cookie does.
// A browser without storage keeps nothing: the cookie alone carries the session.
const key = 'ticketdesk.session';

function stores() {
    try {
        return [window.localStorage, window.sessionStorage];
    } catch {
        return [];
    }
}

export function load() {
    for (const store of stores()) {
        const value = store.getItem(key);
        if (value) {
            return value;
        }
    }
    return null;
}

export function save(value, persistent) {
    clear();
    const [local, session] = stores();
    try {
        (persistent ? local : session)?.setItem(key, value);
    } catch {
        // No storage: the cookie alone carries the session.
    }
}

export function clear() {
    for (const store of stores()) {
        store.removeItem(key);
    }
}
