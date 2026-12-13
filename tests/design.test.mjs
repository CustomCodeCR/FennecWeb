import {test} from 'node:test'
import assert from 'node:assert/strict'
import {readFileSync,readdirSync} from 'node:fs'
import {createHash} from 'node:crypto'
const read=p=>readFileSync(new URL('../'+p,import.meta.url))
test('DH sources are exact pinned copies',()=>{const manifest=JSON.parse(read('design-source.json'));for(const file of manifest.files){assert.equal(createHash('sha1').update('blob '+read(file.path).length+'\0').update(read(file.path)).digest('hex'),file.sha,file.path)}})
test('no new shared components or custom CSS',()=>{assert.deepEqual(readdirSync(new URL('../src/shared/components/atoms/',import.meta.url)).sort(),['DhButton.vue','DhInput.vue','DhTextarea.vue']);assert.deepEqual(readdirSync(new URL('../src/shared/components/molecules/',import.meta.url)).sort(),['DhCard.vue','DhDataTable.vue']);assert.doesNotMatch(read('src/App.vue').toString(),/<style/);})
test('access fails closed by default',()=>{assert.match(read('.env.example').toString(),/VITE_FENNEC_AUTH_ENABLED=false/);assert.match(read('services/FennecSupport/appsettings.json').toString(),/"Enabled": false/);assert.match(read('services/FennecSupport/Program.cs').toString(),/RequireAuthorization/);})
