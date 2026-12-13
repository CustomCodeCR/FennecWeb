import {test} from 'node:test'
import assert from 'node:assert/strict'
import {readFileSync,readdirSync,existsSync} from 'node:fs'
import {createHash} from 'node:crypto'
const read=p=>readFileSync(new URL('../'+p,import.meta.url))
test('DH sources are exact pinned copies',()=>{const manifest=JSON.parse(read('design-source.json'));for(const file of manifest.files){assert.equal(createHash('sha1').update('blob '+read(file.path).length+'\0').update(read(file.path)).digest('hex'),file.sha,file.path)}})
test('no new shared components or custom CSS',()=>{assert.deepEqual(readdirSync(new URL('../src/shared/components/atoms/',import.meta.url)).sort(),['DhButton.vue','DhInput.vue','DhTextarea.vue']);assert.deepEqual(readdirSync(new URL('../src/shared/components/molecules/',import.meta.url)).sort(),['DhCard.vue','DhDataTable.vue']);assert.doesNotMatch(read('src/App.vue').toString(),/<style/);})
test('access fails closed by default',()=>{assert.match(read('.env.example').toString(),/VITE_FENNEC_AUTH_ENABLED=false/);const app=read('src/App.vue').toString();assert.match(app,/import\.meta\.env\.DEV && !authEnabled/);assert.match(app,/if\(preview\.value \|\| !token\.value/);assert.match(app,/if\(!token\.value\)throw/);})
test('repository and CI are frontend only',()=>{assert.equal(existsSync(new URL('../services/',import.meta.url)),false);assert.equal(existsSync(new URL('../tests/integration.mjs',import.meta.url)),false);assert.doesNotMatch(read('.github/workflows/ci.yml').toString(),/dotnet|postgres|setup-dotnet|Postgres__/i);const manifest=JSON.parse(read('release-manifest.json'));assert.deepEqual(manifest.components.map(c=>c.name),['FennecWeb']);assert.equal(manifest.version,JSON.parse(read('package.json')).version);})
