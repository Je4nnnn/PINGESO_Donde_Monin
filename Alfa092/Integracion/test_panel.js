// Actual inline script, simulated DOM. Does not certify a browser or visual layout.
const fs=require('fs'),vm=require('vm');let count=0;
function check(ok,msg){if(!ok)throw Error('FAIL '+msg);console.log('PASS '+msg);count++;}
const html=fs.readFileSync(__dirname+'/panel.html','utf8'),script=html.match(/<script>([\s\S]*?)<\/script>/)[1];
check(!/FoodTruck01|FoodTruck02|FoodTruck03/.test(html),'HTML no fija opciones de tres locales');
const nodes={},listeners={};let tick,interval,calls=0,status=200,lastUrl='',lastPost=null;
function element(tag){return {tag:tag||'',id:'',value:'',checked:true,textContent:'',hidden:false,children:[],append(c){this.children.push(c);},replaceChildren(){this.children=[];}};}
let sample={
  vat_summary:{
    start:'2026-11-01',end:'2026-11-30',scope:'2 de 2 locales registrados (2 activos, 0 inactivos): operaciones recibidas',
    generated_utc:'2026-11-25',total:15000,voided_sales:1,voided_gross:2380,unknown:15000,known_vat:0,hypothetical_unknown_19:2395,incomplete:true,
    warning:'Estimacion incompleta',by_truck:{CarroNorte:15000,CarroSur:0},daily:{'2026-11-25':15000},monthly:{'2026-11':15000},
    payments:{cash:0,card:6000,transfer:0,unreported:9000},
    card_breakdown:{debit:2500,credit:2000,unsplit:1500},
    purchases_lab:{total_documents:2,validated_count:1,pending_count:1,rejected_count:0,voided_count:1,total_gross:23800,validated_lab_credit:1900,pending_vat:1900},
    vat_control:{regime:'PRO_PYME_GENERAL',tax_period:'2026-11',today_chile:'2026-11-25',today_sales:15000,today_debit_vat:2395,month_sales:15000,month_net:12605,sales_debit_vat:100000,purchases_credit_vat:30000,credit_invoices_count:1,costs_without_credit:10000,no_credit_docs_count:1,previous_remnant:0,estimated_payable:70000,next_remnant:0,due_date:'2026-12-20',days_until_due:25,due_label:'Vence el 20 de diciembre (faltan 25 días)',by_truck_vat:{CarroNorte:{display_name:'Food Truck Norte',sales:2,total:15000,debit_vat:100000}},disclaimer:'Estimación de control interno (Pro Pyme General). El monto oficial es el que aparece en tu declaración F29 en el SII.'},
    included_locations:[{code:'CarroNorte'},{code:'CarroSur'}]
  },
  trucks:[
    {label:'CarroNorte',display_name:'Food Truck Norte',business_status:'ACTIVE',credential_state:'VIGENTE',status:'AL_DIA_SEGUN_ULTIMO_INFORME',stream_complete:true,total:15000,pending:0,last_success:'2026-11-25T00:00:00Z',shifts:[],inventory:[]},
    {label:'CarroSur',display_name:'Food Truck Sur',business_status:'ACTIVE',credential_state:'VIGENTE',status:'SIN_PRIMERA_RECEPCION',stream_complete:false,total:0,pending:null,last_success:null,shifts:[],inventory:[]}
  ],
  errors:[]
};
const context=vm.createContext({
  document:{hidden:false,getElementById:id=>nodes[id]||(nodes[id]=element()),createElement:tag=>element(tag),addEventListener:(k,f)=>listeners[k]=f},
  Intl,Date,URLSearchParams,AbortController,TextEncoder,Uint8Array,URL,setTimeout,confirm:()=>true,
  setInterval:(f,ms)=>{tick=f;interval=ms;},
  fetch:async(url,opts)=>{lastUrl=url;if(opts&&opts.method==='POST'){lastPost={url,body:JSON.parse(opts.body)};return {status:200,ok:true,json:async()=>({ok:true})};}calls++;return {status,ok:status===200,json:async()=>sample};}
});
vm.runInContext(script,context);
const run=s=>vm.runInContext(s,context);
const text=x=>(x.textContent||'')+(x.children||[]).map(text).join(' ');
function findById(node,id){if(node.id===id)return node;for(const c of (node.children||[])){const r=findById(c,id);if(r)return r;}return null;}
async function main(){
  check(interval===30000,'Frecuencia de actualizacion 30 segundos');
  tick();check(calls===0,'Sin sesion no consulta');
  run("token='temporal'");context.document.hidden=true;tick();check(calls===0,'Pagina oculta no consulta');
  context.document.hidden=false;await run('query()');
  check(calls===1&&lastUrl.includes('include_inactive=1'),'Sesion autorizada consulta API con parametro include_inactive');
  let rendered=text(nodes.view);
  check(rendered.includes('Sin determinar')&&rendered.includes('2.395')&&rendered.includes('NO DETERMINADO'),'Render real separa hipotesis y pago desconocido');
  check(rendered.includes('Ventas anuladas')&&rendered.includes('2.380'),'Muestra resumen transparente de ventas anuladas');
  check(rendered.includes('Ventas diarias')&&rendered.includes('Sin medio informado'),'Muestra desglose y medios desconocidos');
  check(rendered.includes('Tarjeta débito')&&rendered.includes('2.500')&&rendered.includes('Tarjeta crédito')&&rendered.includes('2.000')&&rendered.includes('Tarjeta sin desglose (legado)')&&rendered.includes('1.500'),'Muestra desglose debito/credito y tarjeta sin desglose sin inventar');
  check(rendered.includes('Compras de laboratorio sincronizadas')&&rendered.includes('1.900')&&rendered.includes('Crédito compras SII: NO DETERMINADO'),'Muestra compras de laboratorio separadas del credito SII NO DETERMINADO');
  check(rendered.includes('Control mensual del IVA (Pro Pyme General')&&rendered.includes('Plata para apartar este mes')&&rendered.includes('70.000')&&rendered.includes('Vence el 20 de diciembre')&&rendered.includes('declaración F29 en el SII'),'Muestra tarjetas claras Pro Pyme General, vencimiento dia 20 y aviso F29');
  check(rendered.includes('Gastos sin factura (solo costo)')&&rendered.includes('10.000'),'Muestra gastos con boleta separados de credito IVA');
  check(nodes.truck.children.length===3&&nodes.truck.children[1].value==='CarroNorte'&&nodes.truck.children[2].value==='CarroSur','Selector dinamico puebla exactamente 2 locales registrados');
  check(rendered.includes('ACTIVO')&&rendered.includes('SIN_PRIMERA_RECEPCION')&&rendered.includes('VIGENTE'),'Tabla separa estado negocio, credencial y sincronizacion');
  const toggleBtn=findById(nodes.view,'toggle_CarroSur');
  check(toggleBtn&&toggleBtn.textContent==='Inactivar','Panel muestra control ADMIN para inactivar local');
  await toggleBtn.onclick();
  check(lastPost&&lastPost.url==='/api/locations/status'&&lastPost.body.code==='CarroSur'&&lastPost.body.business_status==='INACTIVE','Boton gestion envia POST /api/locations/status autenticado');
  sample=JSON.parse(JSON.stringify(sample));
  sample.trucks[1].business_status='INACTIVE';
  sample.trucks.push({label:'CarroCentro',display_name:'Centro',business_status:'ACTIVE',credential_state:'VIGENTE',status:'SIN_PRIMERA_RECEPCION',stream_complete:false,total:0,pending:null,last_success:null,shifts:[],inventory:[]});
  sample.trucks.push({label:'CarroPlaya',display_name:'Playa',business_status:'ACTIVE',credential_state:'REVOCADA',status:'CREDENCIAL_REVOCADA',stream_complete:false,total:0,pending:null,last_success:null,shifts:[],inventory:[]});
  sample.vat_summary.included_locations=[{code:'CarroNorte'},{code:'CarroCentro'},{code:'CarroPlaya'}];
  nodes.includeInactive.checked=false;
  await run('query()');
  check(lastUrl.includes('include_inactive=0'),'Checkbox inactivos envia include_inactive=0');
  check(nodes.truck.children.length===5&&nodes.truck.children[2].textContent.includes('[INACTIVO]')&&nodes.truck.children[4].value==='CarroPlaya','Selector dinamico actualiza a 4 locales e identifica INACTIVO');
  let r2=text(nodes.view);
  check(r2.includes('INACTIVO')&&r2.includes('CREDENCIAL_REVOCADA')&&r2.includes('REVOCADA'),'Distingue local INACTIVO de credencial REVOCADA');
  status=429;await run('query()');check(nodes.message.textContent.includes('espere')&&nodes.view.children.length===0,'429 rate-limit limpia resultados antiguos y advierte espera');
  status=200;nodes.logout.onclick();tick();check(nodes.view.children.length===0,'Cerrar sesion limpia cifras y detiene consultas');
  run("token='temporal'");status=401;await run('query()');tick();check(run('token')===''&&nodes.view.children.length===0,'401 elimina autorizacion y resultados antiguos');
  check(!/localStorage|sessionStorage|innerHTML/.test(script),'No persiste token ni inserta datos con innerHTML');
  console.log('PASS TOTAL '+count);
}
main().catch(e=>{console.error(e);process.exitCode=1;});
