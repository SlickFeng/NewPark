import {defineConfig} from 'vite'
export default defineConfig({
  server: {host:'localhost',cors:false,port:5176,strictPort:true,proxy:{
    '/api/': { target:'http://localhost:49837', changeOrigin:true, rewrite:path=>path.slice(4) }
  }}
})
