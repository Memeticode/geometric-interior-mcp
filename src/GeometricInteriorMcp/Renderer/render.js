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
    // Random mode preserves supplied settings and randomizes the rest.
    // Configured mode lets renderStill apply its normal defaults.
    const resolvedConfig = randomize
        ? randomRenderStillConfig(config)
        : config;

    const result = await renderStill(resolvedConfig);
    return await blobToBase64(result.image);
};