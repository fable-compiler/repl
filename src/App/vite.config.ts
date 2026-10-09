import { defineConfig } from 'vite'

// https://vitejs.dev/config/
export default defineConfig((env) => {
    const isDevelpoment = env.mode === 'development';

    return {
        css: {
            devSourcemap: isDevelpoment
        },
        server: {
            watch: {
                // The app's own sources reload through Fable's output, not through this.
                // The examples under src/Examples are read raw, so they stay watched.
                ignored: [
                    "**/src/App/**/*.fs"
                ]
            },
            host: true,
            port: 8070
        },
        clearScreen: false
    }
})
