import React,{useState,useEffect,useRef} from 'react'
import {createRoot} from 'react-dom/client'
import {PanelLeft,ChevronRight,Check,Minus} from 'lucide-react'
import {groups,pages,api,money,url,options,product,route,navigate,submitFilters,isPage,upgradeLegacyUrl} from './catalog'
import Manage from './Manage'
import {Home,LotDetail,loadHome} from './Insights'
// 样式顺序：Arco 基础样式、公共样式 admin.css、运营页样式 operations.css。
import '@arco-design/web-react/es/Button/style/css.js'
import './admin.css'
import './operations.css'

// 可见页面以服务端按角色返回的 menus 为准；接口同样按角色校验。
const visible=(s,key)=>(s.menus||[]).includes(key)
const local=['password','roles']
function load(s,r){
  if(!visible(s,r.id))return Promise.reject(new Error('当前账号没有权限访问此页面'))
  if(local.includes(r.id))return Promise.resolve(null)
  if(r.id==='home')return loadHome(api,r.query)
  if(r.id==='lot')return api('ops/lot?'+new URLSearchParams({code:r.query.get('code')||''}))
  const params=new URLSearchParams(r.query)
  params.delete('key')
  return api('ops/'+r.id+'?'+params)
}
// 角色权限：按服务端定义列出两类角色可访问的菜单（只读）。
function Roles({s}){
  const roles=[['operator','平台运营'],['manager','停车场负责人']]
  return <>
    <h1>角色权限</h1>
    <p>平台运营可管理已授权停车场的全部配置；停车场负责人固定绑定一个停车场，只能查看本场交易、开票及历史流水，不能修改配置或查看数据库连接。接口按同一规则逐次校验。</p>
    <div className="scroll"><table><thead><tr><th>菜单分组</th><th>菜单</th>{roles.map(([k,name])=><th key={k}>{name}</th>)}</tr></thead>
      <tbody>{groups.flatMap(([group,items])=>items.map(([k,title],i)=><tr key={k}>
        <td>{i===0?group:''}</td><td>{title}</td>
        {roles.map(([role])=><td key={role}>{s.roles?.[role]?.includes(k)?<span className="status green"><Check size={13}/>可访问</span>:<span className="muted"><Minus size={13}/></span>}</td>)}
      </tr>))}</tbody></table></div>
  </>
}
function Password(){
  const [message,setMessage]=useState(''),[done,setDone]=useState(false),[busy,setBusy]=useState(false)
  async function submit(e){
    e.preventDefault()
    if(busy)return
    const form=e.currentTarget,data=new FormData(form)
    if(data.get('next')!==data.get('confirm')){setMessage('两次输入的新密码不一致');return}
    setBusy(true);setMessage('');setDone(false)
    try{
      await api('auth/password',{current:data.get('current'),next:data.get('next')})
      form.reset();setDone(true)
    }catch(error){setMessage(error.message)}finally{setBusy(false)}
  }
  return <>
    <h1>修改密码</h1>
    <p>修改后，本账号在其他浏览器或设备上的登录会失效，当前页面保持登录。</p>
    <form className="password" onSubmit={submit}>
      <label>原密码<input name="current" type="password" required maxLength={128} autoComplete="current-password"/></label>
      <label>新密码<input name="next" type="password" required minLength={10} maxLength={128} autoComplete="new-password" placeholder="至少 10 个字符"/></label>
      <label>确认新密码<input name="confirm" type="password" required minLength={10} maxLength={128} autoComplete="new-password"/></label>
      {message&&<div className="error" role="alert">{message}</div>}
      {done&&<div className="status green" role="status">密码已修改</div>}
      <div><button disabled={busy}>{busy?'正在保存…':'保存新密码'}</button></div>
    </form>
  </>
}
// 仅开发服务器（npm run dev）预填账号密码，取自本机 .env.development.local（不入库）；生产构建不含这些值。
const devLogin=import.meta.env.DEV?{user:import.meta.env.VITE_DEV_LOGIN_USER||'',password:import.meta.env.VITE_DEV_LOGIN_PASSWORD||''}:{}
function Login(){
  const [message,setMessage]=useState(''),[busy,setBusy]=useState(false)
  async function login(e){
    e.preventDefault()
    if(busy)return
    const form=new FormData(e.currentTarget)
    setBusy(true)
    try{await api('auth/login',form);location.replace('/')}
    catch(error){setMessage(error.message);setBusy(false)}
  }
  return <div className="login"><form onSubmit={login}>
    <div className="brand"><b>锦</b>{product}</div><h1>登录运营后台</h1>
    <label>登录账号<input name="user" required autoComplete="username" placeholder="请输入账号" defaultValue={devLogin.user}/></label>
    <label>密码<input name="password" type="password" required autoComplete="current-password" placeholder="请输入密码" defaultValue={devLogin.password}/></label>
    {message&&<div className="error" role="alert">{message}</div>}
    <button disabled={busy}>{busy?'正在登录…':'登录'}</button>
  </form></div>
}
function App(){
  const [signedOut,setSignedOut]=useState(false)
  const [s,session]=useState(null),[error,fail]=useState('')
  const [search,setSearch]=useState(location.pathname+location.search),[version,bump]=useState(0)
  const [view,show]=useState(null),[loading,setLoading]=useState(true)
  const [collapsed,toggle]=useState(innerWidth<850)
  const request=useRef(0)
  const r=route(search)
  useEffect(()=>{
    const logout=()=>setSignedOut(true)
    const restore=event=>{if(event.persisted)location.reload()}
    const changed=()=>{setSearch(location.pathname+location.search);bump(v=>v+1)}
    // 站内页面链接改为页面内导航，保留新窗口打开等浏览器默认行为。
    const click=event=>{
      if(event.defaultPrevented||event.button!==0||event.metaKey||event.ctrlKey||event.shiftKey||event.altKey)return
      const link=event.target.closest?.('a[href]')
      if(!link||link.target||link.hasAttribute('download'))return
      const target=new URL(link.href,location.href)
      if(target.origin!==location.origin||!isPage(target.pathname))return
      event.preventDefault()
      navigate(target.pathname+target.search)
    }
    window.addEventListener('signedout',logout)
    window.addEventListener('pageshow',restore)
    window.addEventListener('popstate',changed)
    window.addEventListener('routechange',changed)
    document.addEventListener('click',click)
    api('ops/session').then(session).catch(e=>{fail(e.message);setLoading(false)})
    return ()=>{
      window.removeEventListener('signedout',logout);window.removeEventListener('pageshow',restore)
      window.removeEventListener('popstate',changed);window.removeEventListener('routechange',changed)
      document.removeEventListener('click',click)
    }
  },[])
  useEffect(()=>{document.title=r.page.title+' · '+product},[search])
  useEffect(()=>{
    if(!s)return
    const ticket=++request.current
    setLoading(true)
    load(s,r).then(data=>{
      if(ticket!==request.current)return
      fail('');show({route:r,data});setLoading(false)
      document.querySelector('main')?.scrollTo?.(0,0)
    }).catch(e=>{
      if(ticket!==request.current)return
      fail(e.message);show(null);setLoading(false)
    })
  },[s,search,version])
  if(signedOut)return <Login/>
  // 保存配置后同时刷新会话（停车场、商户等下拉选项）和当前页数据。
  const refresh=()=>api('ops/session').then(session).catch(e=>fail(e.message))
  const current=view?.route
  return <>
    {!collapsed&&<aside>
      <a className="brand" href={url('home')}><b>锦</b><span>{product}<small>运营后台</small></span></a>
      <div className="menus">{s&&groups.map(([heading,items])=>{
        const shown=items.filter(([k])=>visible(s,k))
        if(!shown.length)return null
        return <div key={heading}><h4>{heading}</h4>{shown.map(([k,title,Icon])=><a key={k} href={url(k)} className={r.id===k||r.page.parent===k?'active':''}><Icon size={16}/>{title}</a>)}</div>
      })}</div>
      {s&&<div className="identity"><b>{s.name[0]}</b><div>{s.name}<small>{s.admin?'平台运营':'停车场负责人'}</small></div></div>}
    </aside>}
    <main><header><button className="icon" aria-label="切换导航" onClick={()=>toggle(!collapsed)}><PanelLeft size={17}/></button>
      {r.page.group} <ChevronRight size={13}/> <strong>{r.page.title}</strong><span>{s?.admin?s.lots.length+' 个停车场':s?.lots[0]?.DisplayName}</span>
      {s&&<a className="text" href={url('password')}>修改密码</a>}
      {s&&<button className="text" onClick={async()=>{try{await api('auth/logout',{});location.replace('/')}catch(e){fail(e.message)}}}>退出登录</button>}</header>
    {loading&&<div className="progress" role="progressbar" aria-label="正在读取数据"/>}
    <section aria-busy={loading}>{error?<div role="alert" className="error">{error}　<a className="btn" href={url('home')}>返回概览</a></div>
      :!view?'正在读取数据…'
      :current.id==='home'?<Home key={current.key} s={s} data={view.data} route={current} refresh={refresh}/>
      :current.id==='lot'?<LotDetail data={view.data} refresh={()=>bump(v=>v+1)}/>
      :current.id==='password'?<Password/>
      :current.id==='roles'?<Roles s={s}/>
      :<Manage key={current.key} data={view.data} s={s} route={current} refresh={refresh}/>}</section></main>
  </>
}
upgradeLegacyUrl()
createRoot(document.getElementById('root')).render(<App/>)
