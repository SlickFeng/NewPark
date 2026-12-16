import React,{useState,useEffect} from 'react'
import {X,LockKeyhole} from 'lucide-react'
import {api,options} from './catalog'

// 参数完整度标签：完整为绿色，缺项为橙色，其余灰色。
export function ParamTag({value}){
  if(!value)return <span className="muted">—</span>
  const tone=value==='完整'?'green':value.startsWith('缺')?'amber':'gray'
  return <span className={'status '+tone}>{value}</span>
}

function readFile(file){
  return new Promise((resolve,reject)=>{
    const reader=new FileReader()
    reader.onload=()=>resolve(String(reader.result).replace(/^data:[^,]*,/,''))
    reader.onerror=()=>reject(new Error('文件读取失败'))
    reader.readAsDataURL(file)
  })
}
const initial=fields=>Object.fromEntries(fields.filter(f=>!f.File).map(f=>[f.Key,f.Value||'']))
const missingCount=(fields,values)=>fields.filter(f=>f.Required&&!(f.File&&f.Saved)&&!(values[f.Key]||'').trim()).length

// 渠道参数输入。密钥解密后显示原文，便于平台运营核对；清空即删除。证书显示摘要，不选文件表示保留。
function ParamInputs({fields,values,set,clear,setClear,disabled,readOnly,fail}){
  async function choose(field,file){
    fail('')
    if(!file){set(v=>({...v,[field.Key]:''}));return}
    if(file.size>64*1024){fail(field.Label+'文件大小应在 64 KB 以内');return}
    try{const text=await readFile(file);set(v=>({...v,[field.Key]:text}))}catch(e){fail(e.message)}
  }
  return fields.map(f=>{
    const state=f.Secret&&f.Saved?(f.Readable===false?<span className="status red">无法解密，请重新填写</span>:<span className="status green">加密保存{f.UpdatedAt?' · '+f.UpdatedAt.slice(0,16):''}</span>):null
    return <div key={f.Key} className="param"><label>
      <span className="param-head">{f.Label}{!f.Required&&<small>（选填）</small>}{state}</span>
      {f.File?<>
          {f.Saved&&<div className="cert">{f.CertInfo||'已保存'}</div>}
          {!readOnly&&<input type="file" accept=".p12,.pfx" disabled={disabled} onChange={e=>choose(f,e.target.files[0])}/>}
          {readOnly&&!f.Saved&&<div className="cert muted">未上传</div>}
        </>:
        <input type="text" autoComplete="off" spellCheck={false} maxLength={f.Max} disabled={disabled} readOnly={readOnly}
          inputMode={f.Rate?'decimal':undefined} placeholder={readOnly?'未填写':f.Hint||''} value={values[f.Key]||''}
          onChange={e=>{const v=e.target.value;set(old=>({...old,[f.Key]:v}))}}/>}
      {f.Hint&&!readOnly&&<small>{f.Hint}</small>}</label>
      {f.File&&f.Saved&&!readOnly&&<label className="check"><input type="checkbox" checked={clear.includes(f.Key)} disabled={disabled||!!values[f.Key]}
        onChange={e=>setClear(c=>e.target.checked?[...c,f.Key]:c.filter(k=>k!==f.Key))}/>清除已保存的证书</label>}
    </div>
  })
}
const secretNote=<p className="muted"><LockKeyhole size={13}/> 密钥和证书加密保存，平台运营查看时显示原文以便核对；清空即删除。</p>

// 开票参数（开票企业 → 参数）。
export function ParamEditor({lot,scope,title,close,saved,readOnly,info}){
  const [data,setData]=useState(null),[values,set]=useState({}),[clear,setClear]=useState([])
  const [error,fail]=useState(''),[saving,busy]=useState(false)
  useEffect(()=>{
    let active=true
    api('ops/params?'+new URLSearchParams({LotCode:lot,Scope:scope}))
      .then(d=>{if(!active)return;setData(d);set(initial(d.fields))})
      .catch(e=>{if(active)fail(e.message)})
    return ()=>{active=false}
  },[lot,scope])
  async function submit(e){
    e.preventDefault()
    if(saving||!data)return
    busy(true);fail('')
    try{
      const payload={LotCode:lot,Scope:scope,clear:clear.join(',')}
      for(const f of data.fields)payload[f.Key]=values[f.Key]||''
      const result=await api('ops/params',payload)
      saved(result.note?'参数已保存 · '+result.note:'参数已保存')
    }catch(e){fail(e.message);busy(false)}
  }
  const missing=data?missingCount(data.fields,values):0
  return <div className="shade" onKeyDown={e=>{if(e.key==='Escape'&&!saving)close()}}>
    <div className="drawer" role="dialog" aria-modal="true" aria-label={title}>
      <div className="line"><h2>{title}</h2><button aria-label="关闭" className="icon" disabled={saving} onClick={close}><X/></button></div>
      <form onSubmit={submit}>
        <div className="fields params">
          {!data&&!error&&<p>正在读取…</p>}
          {data&&<>
            {info&&info.map(([k,v])=><div className="pair" key={k}><small>{k}</small><div>{v??'—'}</div></div>)}
            <p><strong>{data.Title}</strong>　{data.Note}</p>
            {secretNote}
            {data.keyError&&<p className="error">{data.keyError}</p>}
            <ParamInputs fields={data.fields} values={values} set={set} clear={clear} setClear={setClear} disabled={saving} readOnly={readOnly} fail={fail}/>
            <p className="muted">{missing?'还缺 '+missing+' 项必填参数'+(readOnly?'。':'，可先保存已填写的部分。'):'必填参数已齐全。'}</p>
          </>}
        </div>
        {error&&<p className="error" role="alert">{error}</p>}
        <footer><button type="button" className="btn" onClick={close} disabled={saving}>{readOnly?'关闭':'取消'}</button>
          {!readOnly&&<button disabled={saving||!data}>{saving?'提交中…':'保存参数'}</button>}</footer>
      </form>
    </div>
  </div>
}

// 商户支付配置：① 选商户（停车场）② 选支付渠道 ③ 按渠道填写商户号、终端号和参数 ④ 选择用于哪种扫码 ⑤ 启用。一次保存。
export function PayConfigEditor({s,row,lot:defaultLot,close,saved,readOnly,onEdit}){
  const editing=!!row
  const [lot,setLot]=useState(row?.LotCode||defaultLot||s.lots[0]?.LotCode||'')
  const [channel,setChannel]=useState(row?.ChannelCode||'')
  const [merchantKey,setKey]=useState(row?.MerchantKey||'')
  const [data,setData]=useState(null),[loading,setLoading]=useState(false)
  const [values,set]=useState({}),[clear,setClear]=useState([]),[wallets,setWallets]=useState([])
  const [base,setBase]=useState({MerchantNo:'',TerminalNo:'',Enabled:1})
  const [error,fail]=useState(''),[saving,busy]=useState(false)
  useEffect(()=>{
    setData(null);fail('')
    if(!lot||!(channel||merchantKey))return
    let active=true
    setLoading(true)
    api('ops/payconfig?'+new URLSearchParams(merchantKey?{LotCode:lot,MerchantKey:merchantKey}:{LotCode:lot,ChannelCode:channel}))
      .then(d=>{
        if(!active)return
        setData(d);set(initial(d.fields));setClear([])
        const m=d.merchant
        setBase(m?{MerchantNo:m.MerchantNo||'',TerminalNo:m.TerminalNo||'',Enabled:m.Enabled}:{MerchantNo:'',TerminalNo:'',Enabled:1})
        const mine=m?d.routes.filter(r=>r.MerchantKey===m.MerchantKey).map(r=>r.Wallet)
          // 新配置：默认勾选本场尚未配置的扫码方式。
          :d.schema.Wallets.filter(w=>!d.routes.some(r=>r.Wallet===w))
        setWallets(mine)
      })
      .catch(e=>{if(active)fail(e.message)})
      .finally(()=>{if(active)setLoading(false)})
    return ()=>{active=false}
  },[lot,channel,merchantKey])
  async function submit(e){
    e.preventDefault()
    if(saving||!data||data.existing)return
    busy(true);fail('')
    try{
      const payload={LotCode:lot,ChannelCode:channel,MerchantKey:merchantKey,MerchantNo:base.MerchantNo,TerminalNo:base.TerminalNo,
        Enabled:base.Enabled?'1':'0',Wallets:(base.Enabled?wallets:[]).join(','),clear:clear.join(',')}
      for(const f of data.fields)payload[f.Key]=values[f.Key]||''
      await api('ops/payconfig',payload)
      saved(editing?'支付配置已保存':'支付配置已新增')
    }catch(e){fail(e.message);busy(false)}
  }
  const schema=data?.schema
  const lockedSelect=editing||saving||readOnly
  const missing=data?missingCount(data.fields,values)+(base.MerchantNo.trim()?0:1)+(schema.TerminalRequired&&!base.TerminalNo.trim()?1:0):0
  const lotName=code=>s.lots.find(l=>l.LotCode===code)?.DisplayName||code
  return <div className="shade" onKeyDown={e=>{if(e.key==='Escape'&&!saving)close()}}>
    <div className="drawer wide" role="dialog" aria-modal="true" aria-label="商户支付配置">
      <div className="line"><h2>{readOnly?'支付配置详情':editing?'编辑支付配置':'新增支付配置'}</h2><button aria-label="关闭" className="icon" disabled={saving} onClick={close}><X/></button></div>
      <form onSubmit={submit}>
        <div className="fields params">
          <h3>1. 选择商户</h3>
          <label>商户（停车场）
            <select required disabled={lockedSelect} value={lot} onChange={e=>{setLot(e.target.value);setKey('')}}>
              <option value="">请选择</option>{s.lots.map(l=><option key={l.LotCode} value={l.LotCode}>{l.DisplayName} · {l.LotCode}</option>)}
            </select></label>
          <h3>2. 选择支付渠道</h3>
          <label>支付渠道
            <select required disabled={lockedSelect} value={channel} onChange={e=>{setChannel(e.target.value);setKey('')}}>
              <option value="">请选择</option>{s.channels.map(c=><option key={c.ChannelCode} value={c.ChannelCode}>{c.DisplayName}</option>)}
            </select></label>
          {loading&&<p>正在读取…</p>}
          {data?.existing&&<div className="notice inline">本场已有该渠道的支付配置。
            <button type="button" className="text" onClick={()=>setKey(data.existing)}>编辑现有配置 →</button></div>}
          {data&&!data.existing&&<>
            <h3>3. 填写{schema.Title}参数</h3>
            <p className="muted">{schema.Note}</p>
            {secretNote}
            {data.keyError&&<p className="error">{data.keyError}</p>}
            <div className="param"><label><span className="param-head">{schema.MerchantNoLabel}</span>
              <input required maxLength={80} autoComplete="off" disabled={saving} readOnly={readOnly} value={base.MerchantNo} onChange={e=>setBase({...base,MerchantNo:e.target.value})}/></label></div>
            {schema.TerminalLabel&&<div className="param"><label><span className="param-head">{schema.TerminalLabel}{!schema.TerminalRequired&&<small>（选填）</small>}</span>
              <input required={schema.TerminalRequired} maxLength={64} autoComplete="off" disabled={saving} readOnly={readOnly} value={base.TerminalNo} onChange={e=>setBase({...base,TerminalNo:e.target.value})}/></label></div>}
            <ParamInputs fields={data.fields} values={values} set={set} clear={clear} setClear={setClear} disabled={saving} readOnly={readOnly} fail={fail}/>
            <h3>4. 用于哪种扫码</h3>
            <div className="wallets">{['wechat','alipay'].map(w=>{
              const supported=schema.Wallets.includes(w)
              const other=data.routes.find(r=>r.Wallet===w&&r.MerchantKey!==merchantKey)
              return <label key={w} className="check"><input type="checkbox" disabled={saving||readOnly||!supported||!base.Enabled} checked={!!base.Enabled&&wallets.includes(w)}
                onChange={e=>setWallets(list=>e.target.checked?[...list,w]:list.filter(x=>x!==w))}/>{options.Wallet[w]}扫码
                {!supported?<small>（{schema.Title}不支持）</small>:other&&wallets.includes(w)?<small className="warn">（保存后替换本场原用的{other.Channel}）</small>:other?<small>（本场当前使用{other.Channel}）</small>:null}</label>
            })}</div>
            <h3>5. 状态</h3>
            <label className="check"><input type="checkbox" disabled={saving||readOnly} checked={!!base.Enabled} onChange={e=>setBase({...base,Enabled:e.target.checked?1:0})}/>启用（停用后不能用于扫码收款）</label>
            <p className="muted">{lotName(lot)} · {missing?'还缺 '+missing+' 项必填参数'+(readOnly?'。':'，可先保存已填写的部分。'):'必填参数已齐全。'}参数齐全不代表可以收款，仍需在现场实测下单、回调和退款。</p>
          </>}
        </div>
        {error&&<p className="error" role="alert">{error}</p>}
        <footer><button type="button" className="btn" onClick={close} disabled={saving}>{readOnly?'关闭':'取消'}</button>
          {readOnly?onEdit&&<button type="button" onClick={onEdit}>编辑</button>:<button disabled={saving||!data||!!data.existing}>{saving?'提交中…':'保存'}</button>}</footer>
      </form>
    </div>
  </div>
}
