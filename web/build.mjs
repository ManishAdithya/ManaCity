// Bundles web/src into site/app.js. three and esbuild: npm install in this folder.
import { createRequire } from 'module'; import path from 'path'; import { fileURLToPath } from 'url'; import fs from 'fs';
const here = path.dirname(fileURLToPath(import.meta.url)), lib = [path.join(here, 'node_modules'), path.join(here, '../Builds/web3/node_modules')].find(p => fs.existsSync(p + '/esbuild')), { build } = createRequire(lib + '/x.js')('esbuild');
const r = await build({ entryPoints: [path.join(here, 'src/main.js')], outfile: path.join(here, '../site/app.js'), bundle: true, minify: !process.argv.includes('dev'), format: 'esm', target: ['chrome107', 'safari16.4', 'firefox115'], loader: { '.json': 'json' }, nodePaths: [lib], metafile: true, legalComments: 'none', banner: { js: '/* Chowrastha. Uses three.js, MIT, https://threejs.org. Source: github.com/ManishAdithya/ManaCity/tree/main/web */' } });
console.log('app.js', fs.statSync(path.join(here, '../site/app.js')).size);
