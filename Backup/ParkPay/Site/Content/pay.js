const find = selector => document.querySelector(selector)
const form = find('form'), result = find('#result'), field = find('#number'), term = find('#term')
const tabs = document.querySelectorAll('nav button')
let mode=0
for(let i=1;i<=12;i++) term.add(new Option(i+' 个月',i))
function edit(){
  form.hidden=false
  result.hidden=true
}
function change(index){
  mode=index
  tabs.forEach((tab,i)=>tab.setAttribute('aria-pressed',i===index))
  find('label').textContent=['车牌号码','停车卡号','月卡卡号'][mode]
  field.value=['粤A12345','10001234','20005678'][mode]
  field.maxLength=mode?24:8
  field.pattern=mode?'[0-9]{1,24}':'[一-龥][a-zA-Z][a-zA-Z0-9]{5,6}'
  field.inputMode=mode?'numeric':'text'
  find('#months').hidden=mode!==2
  form.querySelector('button').textContent=mode===2?'查看续费金额':'查询停车费'
  edit()
}
// Hide tabs whose service is turned off for this lot; the backend must check the same switches.
const enabled=[true,find('main').dataset.card!=='0',find('main').dataset.monthly!=='0']
tabs.forEach((tab,i)=>{tab.hidden=!enabled[i];tab.onclick=()=>change(i)})
find('#back').onclick=edit
form.onsubmit=event=>{
  event.preventDefault()
  form.hidden=true
  result.hidden=false
  find('#summary').textContent=field.value.toUpperCase()+' · '+(mode===2?'续费 '+term.value+' 个月':'停车 2 小时 15 分钟')
  find('strong').textContent='¥ '+(mode===2?300*Number(term.value):15).toFixed(2)
}
change(0)
