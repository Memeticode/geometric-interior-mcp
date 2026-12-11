// Lifecycle fixture: proves page reuse, serialization, and cancellation recovery
// independently of expensive WebGL rendering.
let active = false;
let calls = 0;
window.renderGeometricImage = async ({ config }) => {
    if (active) throw new Error("Overlapping renders");
    active = true;
    if (config.height === 2) return await new Promise(() => {});
    if (config.height === 3) throw new Error("Deliberate fixture failure");
    await new Promise(resolve => setTimeout(resolve, 80));
    active = false;
    return {
        imageBase64: "AQID",
        config: { calls: ++calls },
        timings: { renderAndPngMs: 80, base64Ms: 0 }
    };
};
