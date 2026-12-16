import React,{useState,useEffect} from 'react'
import {X,Plus,Search,Inbox,ChevronLeft,ChevronRight,Download} from 'lucide-react'
import {api,pages,labels,options,tips,url,money,navigate,submitFilters} from './catalog'
import {ParamEditor,ParamTag,PayConfigEditor} from './Params'

function choices(field,s,lot,editing,id){
  if(field==='LotCode' && !(editing && id==='lots'))return Object.fromEntries(s.lots.map(l=>[l.LotCode,l.DisplayName+' · '+l.LotCode]))
  if(field==='ChannelCode' && id==='merchants')return Object.fromEntries(s.channels.map(c=>[c.ChannelCode,c.DisplayName]))
  if(field==='MerchantKey' && id==='routes')return Object.fromEntries(s.merchants.filter(m=>m.LotCode===lot&&m.Enabled).map(m=>[m.MerchantKey,(s.channels.find(c=>c.ChannelCode===m.ChannelCode)?.DisplayName||m.ChannelCode)+' · '+m.MerchantKey]))
  return options[field]
}
function Options({items}){
  return Object.entries(items).map(([code,name])=><option key={code} value={code}>{name}</option>)
}
function Cell({field,value,s,id}){
  if(field==='ParamStatus')return <ParamTag value={value}/>
  if(field==='FeeRate')return value==null||value===''?<span className="muted">未填写</span>:value+'%'
  if(field==='Wallets')return value?value.split(',').map(w=>options.Wallet[w]||w).join('、'):<span className="muted">未用于扫码</span>
  if(field==='ChannelCode'&&id!=='channels'&&s.channels)return s.channels.find(c=>c.ChannelCode===value)?.DisplayName||value
  if(value==null||value==='')return <span className="muted">—</span>
  if(field==='ActionCode'){
    const [module,op]=value.split('.')
    return (pages[module]?.title||module)+' · '+({create:'新增',update:'修改',remove:'撤销',export:'导出',sync:'同步'}[op]||op)
  }
  if(field==='LotCode')return s.lots.find(l=>l.LotCode===value)?.DisplayName||value
  if(['Amount','ReceivedAmount','Revenue'].includes(field))return money(value)
  const text=options[field]?.[value]??value
  if(/Status$|Enabled$|Verified/.test(field)){
    const tone=['paid','issued','posted','success',1].includes(value)?'green':value==='failed'||field==='Verified'&&!value?'red':['waiting','pending'].includes(value)?'amber':''
    return <span className={'status '+tone}>{text}</span>
  }
  return text
}
// 导出为 CSV（带 BOM，Excel 可直接打开中文）。取值与列表显示一致，文本前加 ' 防止被 Excel 当作公式。
function plain(field,value,s){
  if(value==null)return ''
  if(field==='ActionCode'){const [m,op]=String(value).split('.');return (pages[m]?.title||m)+' · '+({create:'新增',update:'修改',remove:'撤销',export:'导出',sync:'同步'}[op]||op)}
  if(field==='LotCode')return s.lots.find(l=>l.LotCode===value)?.DisplayName||value
  return options[field]?.[value]??value
}
function csvCell(value){
  if(typeof value!=='number'){value=String(value);if(/^[=+\-@\t\r]/.test(value))value="'"+value}
  return /[",\r\n]/.test(value)?'"'+String(value).replace(/"/g,'""')+'"':String(value)
}
async function exportRows(route,s,notify,setBusy){
  const {id,page,query}=route
  const params=new URLSearchParams(query)
  params.delete('page');params.set('export','1')
  setBusy(true)
  try{
    const data=await api('ops/'+id+'?'+params)
    const cols=data.columns
    const lines=[cols.map(f=>csvCell(f==='LotCode'&&id==='lots'?'停车场编码':labels[f]||f)).join(','),
      ...data.rows.map(row=>cols.map(f=>csvCell(f==='LotCode'&&id==='lots'?row[f]:plain(f,row[f],s))).join(','))]
    const blob=new Blob(['\ufeff'+lines.join('\r\n')],{type:'text/csv;charset=utf-8'})
    const link=document.createElement('a')
    link.href=URL.createObjectURL(blob)
    link.download=page.title+'-'+new Date().toISOString().slice(0,10)+'.csv'
    link.click()
    setTimeout(()=>URL.revokeObjectURL(link.href),1000)
    notify(data.summary.RowCountValue>data.rows.length?'已导出前 '+data.rows.length+' 条（共 '+data.summary.RowCountValue+' 条），请缩小筛选范围后分批导出':'已导出 '+data.rows.length+' 条')
  }catch(e){notify('导出失败：'+e.message)}finally{setBusy(false)}
}
function Editor({s,data,dialog,close,route,saved}){
  const {id,page,query}=route
  const {row,op}=dialog
  const [values,set]=useState(row||{DatabaseType:'sqlserver',Enabled:1,DirectEnabled:0,AdsEnabled:0,CardEnabled:1,MonthlyEnabled:0,City:'广州市',ProviderCode:'nuonuo',LotCode:id==='lots'?'':query.get('lot')||s.lots[0]?.LotCode||''})
  const [error,fail]=useState(''),[saving,busy]=useState(false)
  const [testing,test]=useState(false),[connected,success]=useState(false)
  const [loading,setLoading]=useState(id==='lots'&&!!row)
  const [original,remember]=useState('')
  useEffect(()=>{
    if(id!=='lots'||!row)return
    let active=true
    api('ops/connection',{op:'read',LotCode:row.LotCode,DatabaseType:row.DatabaseType})
      .then(({connectionString})=>{
        if(!active)return
        remember(connectionString)
        set(current=>({...current,ConnectionString:connectionString}))
      })
      .catch(e=>{if(active)fail(e.message)})
      .finally(()=>{if(active)setLoading(false)})
    return ()=>{active=false}
  },[row])
  const needConnection=op==='create'||values.DatabaseType!==row?.DatabaseType
  async function probe(){
    test(true);success(false);fail('')
    try{
      await api('ops/connection',{LotCode:values.LotCode,DatabaseType:values.DatabaseType,ConnectionString:values.ConnectionString||''})
      success(true)
    }catch(e){fail(e.message)}finally{test(false)}
  }
  const view=op==='view'||op==='remove'
  async function submit(e){
    e.preventDefault()
    if(saving||testing||loading)return
    busy(true)
    try{
      const payload={op,ConnectionString:values.ConnectionString||'',NewPassword:values.NewPassword||''}
      if(!needConnection&&payload.ConnectionString===original)payload.ConnectionString=''
      for(const field of data.columns)payload[field]=values[field]??''
      await api('ops/'+id,payload)
      saved(op==='remove'?'已撤销':op==='create'?'已新增':'已保存',op==='create'?url(id):null)
    }catch(e){fail(e.message);busy(false)}
  }
  return <div className="shade" onKeyDown={e=>{if(e.key==='Escape'&&!saving)close()}}>
    <div className="drawer" role="dialog" aria-modal="true" aria-label={page.title}>
      <div className="line"><h2>{{view:page.title+'详情',remove:'确认撤销',create:'新增'+page.entity,update:'编辑'+page.entity}[op]}</h2>
        <button aria-label="关闭" className="icon" disabled={saving} onClick={close}><X/></button></div>
      <form onSubmit={submit}>
        <div className="fields">
        <p>{op==='remove'?'撤销后该配置立即失效。':tips[id]}</p>
        {data.columns.map(field=>{
          const value=values[field]??''
          if(view&&field==='DatabaseRef')return <div key={field} className="db-connection">
            <label>数据库连接字符串<textarea readOnly rows={5} value={loading?'正在读取…':values.ConnectionString||''}/></label>
          </div>
          if(view)return <div className="pair" key={field}><small>{labels[field]}</small><div><Cell field={field} value={value} s={s}/></div></div>
          if(field==='DatabaseRef')return <div key={field} className="db-connection">
            <label>数据库连接字符串
              <textarea rows={5} autoComplete="off" spellCheck={false} required={needConnection} maxLength={3000} disabled={testing||loading}
                placeholder={loading?'正在读取…':needConnection?'请填写完整连接字符串':value+'，留空保留原值'}
                value={values.ConnectionString||''} onChange={e=>{success(false);fail('');set({...values,ConnectionString:e.target.value})}}/>
            </label>
            <small>云端示例 · 地址需能从运营 API 服务器访问</small>
            <code>{values.DatabaseType==='mysql'?'Server=db.example.com;Port=3306;Database=winplus;User ID=park;Password=…;SslMode=VerifyFull;':'Server=tcp:db.example.com,1433;Database=winplus;User ID=park;Password=…;Encrypt=True;TrustServerCertificate=False;'}</code>
            <button type="button" className="btn" disabled={loading||testing||saving||(needConnection&&!values.ConnectionString?.trim())} onClick={probe}>
              {testing?'正在连接…':'测试连接'}</button>
            {connected&&<span role="status" className="status green">连接成功 · 只读测试通过</span>}
          </div>
          const items=choices(field,s,values.LotCode,true,id)
          const optional=['AddressText','ServicePhone','GraceMinutes','TerminalNo'].includes(field)
          const locked=op==='update'&&(data.keys.includes(field)||id==='accounts'&&field==='LotCode')
          const type=field==='StatDay'?'date':['Revenue','GraceMinutes','Clicks','Impressions'].includes(field)?'number':'text'
          const props={required:!optional,disabled:locked||testing||loading,value,onChange:e=>{if(field==='DatabaseType'||field==='LotCode'){success(false);fail('')}set({...values,[field]:e.target.value,...(field==='DatabaseType'?{ConnectionString:e.target.value===row?.DatabaseType?original:''}:{}),...(field==='LotCode'&&id==='routes'?{MerchantKey:''}:{})})}}
          return <label key={field}>{field==='LotCode'&&id==='lots'?'停车场编码':labels[field]}{optional&&<small>（选填）</small>}
            {field==='AccountRole'?<input disabled value="停车场负责人"/>:items?
              <select {...props}><option value="">{Object.keys(items).length?'请选择':'暂无可选项，请先完成关联配置'}</option><Options items={items}/></select>:
              <input {...props} autoComplete="off" type={type} min={type==='number'?0:undefined} step={field==='Revenue'?'0.0001':undefined}
                placeholder={({HostName:'例如 gz001.example.com',AccountName:'用于登录运营端'})[field]}/>}
          </label>
        })}
        {!view&&id==='accounts'&&<label>{op==='create'?'初始密码':'重置密码（留空不变）'}
          <input type="password" required={op==='create'} minLength={10} maxLength={128} autoComplete="new-password"
            placeholder="至少 10 个字符" value={values.NewPassword||''} onChange={e=>set({...values,NewPassword:e.target.value})}/></label>}
        {op==='view'&&row.OrderNo&&<div className="links">{['orders','payments','refunds','invoices'].filter(k=>k!==id).map(k=><a key={k} href={url(k,{q:row.OrderNo})}>{pages[k].title} ↗</a>)}</div>}
        </div>
        {error&&<p className="error" role="alert">{error}</p>}
        <footer><button type="button" className="btn" onClick={close} disabled={saving}>{op==='view'?'关闭':'取消'}</button>
        {op!=='view'&&<button disabled={saving||testing||loading}>{saving?'提交中…':op==='remove'?'确认撤销':'保存'}</button>}</footer>
      </form>
    </div>
  </div>
}
// 商户支付配置页按业务叫法显示表头。
const heading=(f,id)=>f==='LotCode'&&id==='lots'?'停车场编码':id==='merchants'&&f==='LotCode'?'商户（停车场）':f==='ChannelCode'&&id!=='channels'?'支付渠道':labels[f]
export default function Manage({data,s,route,refresh}){
  const {id,page,query}=route
  const [dialog,open]=useState(id==='accounts'&&query.get('create')==='1'?{op:'create'}:null)
  const [notice,notify]=useState(''),[exporting,setExporting]=useState(false)
  useEffect(()=>{
    try{
      const message=sessionStorage.getItem('saved:'+id)
      if(message){sessionStorage.removeItem('saved:'+id);notify(message+page.entity)}
    }catch{}
  },[])
  useEffect(()=>{
    if(!notice)return
    const timer=setTimeout(()=>notify(''),3500)
    return ()=>clearTimeout(timer)
  },[notice])
  // 保存后不整页刷新：新增回到列表首页，其余就地重新读取当前页。
  function saved(message,next){
    open(null)
    if(next&&next!==route.key){
      try{sessionStorage.setItem('saved:'+id,message)}catch{}
      refresh();navigate(next)
    }else{notify(message+page.entity);refresh()}
  }
  const n=Number(query.get('page')||1),count=data.summary.RowCountValue,last=Math.max(1,Math.ceil(count/20))
  const href=p=>url(id,{...Object.fromEntries(query),page:p})
  const cols=id==='lots'?['LotCode','DisplayName','DatabaseType','DatabaseRef','DirectEnabled','AdsEnabled','CardEnabled','Enabled']:
    id==='merchants'?['LotCode','ChannelCode','MerchantNo','TerminalNo','FeeRate','Wallets','ParamStatus','Enabled']:
    id==='issuers'?[...data.columns,'ParamStatus']:data.columns.slice(0,7)
  return <>
    {notice&&<div className="notice" role="status">{notice}</div>}
    <div className="line"><h1>{page.title}</h1>{data.editable&&<button onClick={()=>open({op:'create'})}><Plus size={15}/>新增{page.entity}</button>}</div>
    <p>{tips[id]}</p>
    <form className="filters" onSubmit={submitFilters}>
      <input type="hidden" name="key" value={id}/>
      <label className="search"><Search size={15}/><input aria-label="关键词" name="q" defaultValue={query.get('q')||''} placeholder="搜索名称、编号或关键词"/></label>
      {['LotCode','Origin','Kind','Enabled','AccountRole','ChannelCode','BizType','PayStatus','PostingStatus','RefundStatus','InvoiceStatus','Placement','Verified','Wallet'].filter(f=>data.columns.includes(f)&&f!=='ChannelCode'||f==='ChannelCode'&&id==='merchants').map(f=>{
        const name=f==='LotCode'?'lot':f
        return <select key={f} aria-label={heading(f,id)} name={name} defaultValue={query.get(name)||''}><option value="">全部{heading(f,id)}</option><Options items={choices(f,s,undefined,false,id)}/></select>
      })}
      {data.dated&&<><input type="date" name="start" aria-label="开始日期" defaultValue={query.get('start')||''}/>至<input type="date" name="end" aria-label="结束日期" defaultValue={query.get('end')||''}/></>}
      <button>查询</button><a href={url(id)} className="btn">重置</a>
      <button type="button" className="btn" disabled={exporting||!count} onClick={()=>exportRows(route,s,notify,setExporting)}><Download size={14}/>{exporting?'正在导出…':'导出'}</button>
    </form>
    <div className="line totals">共 {count} 条{Object.hasOwn(data.summary,'TotalAmount')&&<strong>筛选合计　¥ {money(data.summary.TotalAmount)}</strong>}</div>
    <div className="scroll"><table><thead><tr>{cols.map(f=><th key={f}>{heading(f,id)}</th>)}<th>操作</th></tr></thead>
      <tbody>{data.rows.map((row,i)=>{
        const protectedRow=row.AccountRole==='operator'
        return <tr key={i}>{cols.map(f=><td key={f}>{f==='LotCode'&&id==='lots'?row[f]:<Cell field={f} s={s} id={id} value={row[f]}/>}</td>)}
          <td>{id==='lots'&&<><a className="text" href={url('lot',{code:row.LotCode})}>概况</a><a className="text" href={url('accounts',{lot:row.LotCode,create:'1'})}>开户</a></>}<button className="text" onClick={()=>open({row,op:'view'})}>详情</button>
          {data.editable&&!protectedRow&&id!=='grants'&&<button className="text" onClick={()=>open({row,op:'update'})}>编辑</button>}
          {data.editable&&id==='issuers'&&<button className="text" onClick={()=>open({row,op:'params'})}>参数</button>}
          {!protectedRow&&['grants','routes'].includes(id)&&<button className="text danger" onClick={()=>open({row,op:'remove'})}>撤销</button>}</td></tr>
      })}
      {!data.rows.length&&<tr><td className="empty" colSpan={cols.length+1}><Inbox size={28}/>暂无匹配记录</td></tr>}</tbody></table></div>
    <footer>{n>1&&<a href={href(n-1)} className="btn"><ChevronLeft size={14}/>上一页</a>}{n} / {last}{n<last&&<a href={href(n+1)} className="btn">下一页<ChevronRight size={14}/></a>}</footer>
    {id==='merchants'&&['create','update','view'].includes(dialog?.op)?<PayConfigEditor key={dialog.op} s={s} row={dialog.op==='create'?null:dialog.row} lot={query.get('lot')}
      readOnly={dialog.op==='view'} onEdit={()=>open({row:dialog.row,op:'update'})}
      close={()=>open(null)} saved={message=>{open(null);notify(message);refresh()}}/>:
    id==='issuers'&&dialog?.op==='view'?<ParamEditor lot={dialog.row.LotCode} scope="invoice" readOnly
      info={[['销方名称',dialog.row.SellerName],['纳税人识别号',dialog.row.TaxNo],['服务商编码',dialog.row.ProviderCode],['状态',dialog.row.Enabled?'启用':'停用']]}
      title={'开票企业详情 · '+(s.lots.find(l=>l.LotCode===dialog.row.LotCode)?.DisplayName||dialog.row.LotCode)} close={()=>open(null)}/>:
    dialog?.op==='params'?<ParamEditor lot={dialog.row.LotCode} scope="invoice"
      title={'开票参数 · '+(s.lots.find(l=>l.LotCode===dialog.row.LotCode)?.DisplayName||dialog.row.LotCode)}
      close={()=>open(null)} saved={message=>{open(null);notify(message);refresh()}}/>:
      dialog&&<Editor s={s} data={data} dialog={dialog} close={()=>open(null)} route={route} saved={saved}/>}
  </>
}


