<script setup lang="ts">
import { computed, ref, onBeforeUnmount } from 'vue'
import DhButton from './shared/components/atoms/DhButton.vue'
import DhInput from './shared/components/atoms/DhInput.vue'
import DhTextarea from './shared/components/atoms/DhTextarea.vue'
import DhCard from './shared/components/molecules/DhCard.vue'
import DhDataTable from './shared/components/molecules/DhDataTable.vue'
type Row = Record<string, unknown>
const modules = ['Resumen','Tickets','Disponibilidad','Incidentes','Infraestructura','Observabilidad','Realtime','DevOps','Seguridad','Activos','Backups','Base de conocimiento','Configuración'] as const
type Module = typeof modules[number]
const active = ref<Module>('Resumen')
const dark = ref(document.documentElement.classList.contains('dark'))
const authEnabled = import.meta.env.VITE_FENNEC_AUTH_ENABLED === 'true'
const canPreview = import.meta.env.DEV && !authEnabled
const preview = ref(false)
const email = ref(''), password = ref(''), token = ref(''), message = ref('')
const rows = ref<Row[]>([]), loading = ref(false)
const subject = ref(''), description = ref(''), operation = ref('')
const cols = computed(() => active.value === 'Tickets'
  ? [{key:'number',label:'Ticket'},{key:'subject',label:'Asunto'},{key:'system',label:'Sistema'},{key:'status',label:'Estado'}]
  : [{key:'id',label:'Servicio'},{key:'state',label:'Estado'},{key:'checkedAt',label:'Última verificación'}])
const integrated = computed(() => active.value === 'Tickets' || active.value === 'Disponibilidad')
let generation = 0
let expiry: ReturnType<typeof setTimeout> | undefined
function toggleTheme(){ dark.value = !dark.value; document.documentElement.classList.toggle('dark',dark.value) }
function clearSession(){ preview.value=false; ++generation; if(expiry) clearTimeout(expiry); token.value=''; email.value=''; password.value=''; rows.value=[]; subject.value=''; description.value=''; operation.value=''; message.value=''; loading.value=false }
function unwrap(value: any): any { for(let i=0;i<4;i++){ if(!value || typeof value !== 'object') break; const next=value.data ?? value.value ?? value.result; if(next===undefined)break; value=next } return value }
async function login(){
  if(!authEnabled || loading.value)return
  const g=++generation; loading.value=true; message.value=''
  try{
    const response=await fetch('/api/auth/login',{method:'POST',headers:{'Content-Type':'application/json'},body:JSON.stringify({email:email.value,password:password.value,system:'fennec'}),cache:'no-store'})
    if(!response.ok)throw new Error('Acceso no autorizado o autenticación no disponible.')
    const result=unwrap(await response.json())
    if(g!==generation)return
    if(result?.mustChangePassword)throw new Error('Actualiza tu contraseña mediante el flujo autorizado de Dhole.')
    const ttl=Date.parse(result?.accessTokenExpiresAt)-Date.now()
    if(typeof result?.accessToken!=='string' || !Number.isFinite(ttl) || ttl<=0)throw new Error('La sesión no es válida.')
    token.value=result.accessToken
    expiry=setTimeout(()=>{clearSession();message.value='Sesión vencida.'},Math.min(ttl,2147483647))
    active.value='Tickets'; await load()
  }catch(e){if(g===generation){token.value='';message.value=e instanceof Error?e.message:'No fue posible iniciar sesión.'}}
  finally{password.value='';if(g===generation)loading.value=false}
}
async function api(path:string,init:RequestInit={}){
  if(!token.value)throw new Error('Se requiere autenticación.')
  const requestToken=token.value
  const response=await fetch('/api/fennec'+path,{...init,cache:'no-store',headers:{...init.headers,Authorization:'Bearer '+requestToken,'Content-Type':'application/json'}})
  if(response.status===401){if(token.value===requestToken)clearSession();throw new Error('Sesión no autorizada.')}
  if(!response.ok)throw new Error('Solicitud rechazada ('+response.status+').')
  return response.json()
}
async function load(){
  if(!token.value || !integrated.value)return
  const g=++generation; loading.value=true; rows.value=[]; message.value=''
  try{const result=await api(active.value==='Tickets'?'/tickets/mine?page=1&pageSize=25':'/monitoring/targets')
    if(g===generation)rows.value=result.items}
  catch(e){if(g===generation || !token.value)message.value=e instanceof Error?e.message:'Error de consulta.'}
  finally{if(g===generation)loading.value=false}
}
function select(module:Module){ ++generation; active.value=module; rows.value=[]; message.value=''; loading.value=false; void load() }
async function create(){
  if(preview.value || !token.value || loading.value || !subject.value.trim() || !description.value.trim())return
  const g=++generation; loading.value=true;message.value=''
  if(!operation.value)operation.value=crypto.randomUUID()
  try{await api('/tickets',{method:'POST',body:JSON.stringify({subject:subject.value,description:description.value,system:'Fennec',operationId:operation.value})});if(g!==generation)return;subject.value='';description.value='';operation.value='';await load()}
  catch(e){if(g===generation || !token.value)message.value=e instanceof Error?e.message:'No se pudo guardar.'}
  finally{if(g===generation)loading.value=false}
}
onBeforeUnmount(clearSession)
</script>
<template>
  <main class="mx-auto grid max-w-screen-2xl min-w-0 gap-4 p-4 sm:p-6">
    <DhCard title="Fennec IT" subtitle="Centro de tecnología, soporte y monitoreo · 2.0.1 candidato">
      <template #actions><DhButton variant="secondary" :label="dark?'Modo claro':'Modo oscuro'" @click="toggleTheme"/></template>
      <p>Plataforma independiente para Dhole, Galago y Pangolin.</p>
    </DhCard>
    <DhCard v-if="!token && !preview" title="Acceso técnico" subtitle="Identidad centralizada de Dhole">
      <p v-if="!authEnabled" role="status">Acceso deshabilitado hasta validar el sistema Fennec y sus scopes en DholeAuth.</p>
      <form v-else class="grid gap-3" @submit.prevent="login">
        <DhInput v-model="email" label="Correo" type="email" autocomplete="username"/>
        <DhInput v-model="password" label="Contraseña" type="password" autocomplete="current-password"/>
        <DhButton type="submit" label="Ingresar" :loading="loading" :disabled="!email || !password"/>
      </form>
      <DhButton v-if="canPreview" label="Vista local de desarrollo" variant="secondary" @click="preview=true"/>
    </DhCard>
    <div v-else class="grid min-w-0 gap-4 lg:grid-cols-[16rem_minmax(0,1fr)]">
      <DhCard title="Sistema" as="nav">
        <div class="grid gap-2">
          <DhButton v-for="module in modules" :key="module" :label="module" :variant="module===active?'primary':'ghost'" @click="select(module)"/>
          <DhButton label="Bloquear pantalla local" variant="secondary" @click="clearSession"/>
        </div>
      </DhCard>
      <DhCard :title="active">
        <p v-if="preview" role="status" class="mb-4 text-sm text-[var(--dh-text-muted)]">Vista local sin conexión. No muestra datos reales ni permite registrar solicitudes.</p>
        <template #actions><DhButton v-if="integrated && !preview" label="Consultar" variant="secondary" :loading="loading" @click="load"/></template>
        <div v-if="active==='Tickets'" class="grid gap-4">
          <form class="grid gap-3" @submit.prevent="create">
            <DhInput v-model="subject" label="Asunto" :disabled="loading || preview" @update:model-value="operation=''"/>
            <DhTextarea v-model="description" label="Descripción" :disabled="loading" @update:model-value="operation=''"/>
            <DhButton type="submit" label="Crear ticket" :loading="loading" :disabled="preview || !subject.trim() || !description.trim()"/>
          </form>
          <DhDataTable :rows="rows" :columns="cols" :loading="loading"/>
        </div>
        <DhDataTable v-else-if="active==='Disponibilidad'" :rows="rows" :columns="cols" :loading="loading"/>
        <p v-else>Este módulo está planificado; aún no tiene integración operativa.</p>
      </DhCard>
    </div>
    <p v-if="message" role="alert" class="text-[var(--dh-text)]">{{ message }}</p>
  </main>
</template>
