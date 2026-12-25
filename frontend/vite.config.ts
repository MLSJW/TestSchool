import { defineConfig, loadEnv } from 'vite'

export default defineConfig(({ mode }) => {
    const { SCHOOLTEST_API } = loadEnv(mode, '.', 'SCHOOLTEST_')
    const proxy = { '/api': SCHOOLTEST_API || 'http://127.0.0.1:5000' }

    return {
        server: { proxy },
        preview: { proxy },
        build: { target: 'chrome87' },
    }
})
