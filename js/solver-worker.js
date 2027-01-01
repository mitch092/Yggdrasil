// The solver's web worker. It starts a .NET runtime of its own and calls the methods of WebApp.SolverExports,
// so that a long search never freezes the page. See solver-client.js for the page's side.

let solver = null;

// Loads the runtime's files the way the page did (see resolveBrotliDecoderUrl in solver-client.js): compressed, and from the same addresses,
// so that they come out of the browser's cache. This mirrors brotliloader.min.js of the PublishSPAforGitHubPages.Build package.
function brotliLoader(decode) {
    return (type, name, defaultUri) => {
        if (type === 'dotnetjs' || type === 'configuration') {
            return undefined;
        }
        return fetch(defaultUri + '.br', { cache: 'no-cache' })
            .then(response => {
                if (!response.ok) {
                    throw new Error(response.statusText);
                }
                return response.arrayBuffer();
            })
            .then(buffer => {
                const contentType = type === 'dotnetwasm' ? 'application/wasm' : 'application/octet-stream';
                return new Response(decode(new Int8Array(buffer)), { headers: { 'content-type': contentType } });
            });
    };
}

async function start(dotnetJsUrl, brotliDecoderUrl) {
    const { dotnet } = await import(dotnetJsUrl);
    let builder = dotnet;
    if (brotliDecoderUrl) {
        const { BrotliDecode } = await import(brotliDecoderUrl);
        builder = builder.withResourceLoader(brotliLoader(BrotliDecode));
    }
    const { getAssemblyExports, getConfig } = await builder.create();
    const exports = await getAssemblyExports(getConfig().mainAssemblyName);
    return exports.WebApp.SolverExports;
}

self.addEventListener('message', async event => {
    const data = event.data;
    if (data.type === 'init') {
        solver = start(data.dotnetJsUrl, data.brotliDecoderUrl);
        try {
            await solver;
            self.postMessage({ type: 'ready' });
        } catch (error) {
            self.postMessage({ type: 'ready', error: error?.message ?? String(error) });
        }
        return;
    }

    try {
        const exports = await solver;
        const result = exports[data.method](...data.args);
        self.postMessage({ type: 'result', id: data.id, result });
    } catch (error) {
        self.postMessage({ type: 'result', id: data.id, error: error?.message ?? String(error) });
    }
});
