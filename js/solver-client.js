// The page's side of the solver's web worker (solver-worker.js). Imported as a module by SolverClient.cs.

const startTimeoutMs = 60000;

// What calls are rejected with when the worker is ended under them. SolverClient.cs looks for it.
const stopped = 'solver-stopped';

let worker = null;
// Settles when the current worker has started, or cannot.
let ready = null;
// Rejects `ready`. It does nothing once the worker has started.
let failStart = null;
let nextId = 0;
const pending = new Map();

function rejectPending(message) {
    for (const request of pending.values()) {
        request.reject(new Error(message));
    }
    pending.clear();
}

// Ends the current worker for a reason. The next call starts a new one.
function end(message) {
    const ended = worker;
    const fail = failStart;
    worker = null;
    ready = null;
    failStart = null;
    if (ended) {
        ended.terminate();
    }
    if (fail) {
        fail(new Error(message));
    }
    rejectPending(message);
}

function resolveDotnetJsUrl() {
    // In a published app the name of dotnet.js has a fingerprint in it, which the page's import map knows.
    // A worker does not get the page's import map, so the name is resolved here and handed to it.
    const url = new URL('_framework/dotnet.js', document.baseURI).href;
    return import.meta.resolve?.(url) ?? url;
}

function resolveBrotliDecoderUrl() {
    // The site on GitHub Pages loads the runtime's files in their Brotli-compressed form, with a loader that
    // the PublishSPAforGitHubPages.Build package adds to the page when the site is published. The worker has to ask
    // for the very same files, or the browser would download the whole runtime a second time for it.
    const loader = document.querySelector('script[src$="brotliloader.min.js"]');
    return loader ? new URL('decode.min.js', loader.src).href : null;
}

// Starts the worker if it is not running. The promise is rejected if it cannot be started.
export function start() {
    if (ready) {
        return ready;
    }
    const created = new Worker(new URL('./solver-worker.js', import.meta.url), { type: 'module' });
    worker = created;
    ready = new Promise((resolve, reject) => {
        const timeout = setTimeout(() => {
            if (worker === created) {
                end('The solver took too long to start.');
            }
        }, startTimeoutMs);
        failStart = error => {
            clearTimeout(timeout);
            reject(error);
        };
        created.addEventListener('message', event => {
            const data = event.data;
            if (data.type === 'ready') {
                if (worker !== created) {
                    return;
                }
                if (data.error) {
                    end(data.error);
                } else {
                    clearTimeout(timeout);
                    resolve();
                }
            } else if (data.type === 'result') {
                const request = pending.get(data.id);
                if (request) {
                    pending.delete(data.id);
                    if (data.error) {
                        request.reject(new Error(data.error));
                    } else {
                        request.resolve(data.result);
                    }
                }
            }
        });
        created.addEventListener('error', event => {
            // Whatever state the worker is in now, it cannot be trusted with another call.
            if (worker === created) {
                end(event.message || 'The solver worker failed.');
            }
        });
    });
    created.postMessage({ type: 'init', dotnetJsUrl: resolveDotnetJsUrl(), brotliDecoderUrl: resolveBrotliDecoderUrl() });
    return ready;
}

// Calls a method of WebApp.SolverExports in the worker.
export async function call(method, ...args) {
    await start();
    const current = worker;
    if (!current) {
        throw new Error(stopped);
    }
    return await new Promise((resolve, reject) => {
        const id = ++nextId;
        pending.set(id, { resolve, reject });
        current.postMessage({ type: 'call', id, method, args });
    });
}

// Ends the worker, and whatever it was doing. Calls that were waiting for an answer are rejected with 'solver-stopped'.
// This is the only way to interrupt a search: the worker cannot look at its messages while it is searching.
export function stop() {
    end(stopped);
}
