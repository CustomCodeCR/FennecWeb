import { createApp } from 'vue'
import { createI18n } from 'vue-i18n'
import './assets/theme.css'
import './assets/base.css'
import App from './App.vue'
const i18n = createI18n({legacy:false,locale:'es',messages:{es:{common:{loading:'Cargando',noData:'Sin registros'}}}})
createApp(App).use(i18n).mount('#app')
