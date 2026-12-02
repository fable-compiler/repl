import { defineConfig } from 'vite'

// https://vitejs.dev/config/
export default defineConfig((env) => {
    const isDevelopment = env.mode === 'development';
    // The sandboxed preview frame sends `Origin: null`; GitHub Pages answers every origin.
    const previewOrigins = [/^https?:\/\/(?:(?:[^:]+\.)?localhost|127\.0\.0\.1|\[::1\])(?::\d+)?$/, 'null'];

    return {
        // GitHub Pages serves the site under /repl/.
        base: env.mode === 'production' ? '/repl/' : '/',
        css: {
            devSourcemap: isDevelopment
        },
        server: {
            watch: {
                // Fable's output drives the reload; src/Examples files are imported raw and stay watched.
                ignored: [
                    "**/src/App/**/*.fs"
                ]
            },
            host: true,
            port: 8070,
            cors: { origin: previewOrigins }
        },
        preview: {
            cors: { origin: previewOrigins }
        },
        clearScreen: false
    }
})
