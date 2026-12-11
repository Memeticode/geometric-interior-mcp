import {
    renderStill,
    randomRenderStillConfig
} from "@memeticode/geometric-interior";

function blobToBase64(blob) {
    return new Promise((resolve, reject) => {
        const reader = new FileReader();

        reader.onerror = () => reject(
            reader.error ?? new Error("Failed to read the rendered PNG.")
        );

        reader.onload = () => {
            // Remove the "data:image/png;base64," prefix.
            const dataUrl = reader.result;
            resolve(dataUrl.substring(dataUrl.indexOf(",") + 1));
        };

        reader.readAsDataURL(blob);
    });
}

window.renderGeometricImage = async function ({ config, randomize }) {
    const renderConfig = randomize
        ? randomRenderStillConfig(config)
        : config;

    // renderStill includes scene setup, WebGL rendering, and PNG encoding.
    const renderStarted = performance.now();
    const result = await renderStill(renderConfig);
    const renderAndPngMs = performance.now() - renderStarted;
    const base64Started = performance.now();
    const imageBase64 = await blobToBase64(result.image);

    return {
        imageBase64,
        config: result.config,
        timings: {
            renderAndPngMs,
            base64Ms: performance.now() - base64Started
        }
    };
}; 