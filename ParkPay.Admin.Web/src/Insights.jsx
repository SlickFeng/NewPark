import React,{useState} from 'react'
import {ArrowUpRight,ChevronRight,RefreshCw,Inbox,CircleCheck,CircleAlert,DatabaseZap} from 'lucide-react'
import {pages,url,money,options,labels,submitFilters,api} from './catalog'
import {ParamTag} from './Params'

// 概览只统计缴费端产生的平台记录，旧系统同步记录另行汇总。
const stats=[['orders','缴费订单',{Origin:'platform'}],['payments','确认收款',{Origin:'platform'}],['orders','入账异常',{PostingStatus:'failed'}],['invoices','待开发票',{InvoiceStatus:'pending'}]]
const lotName=(s,code)=>s.lots.find(l=>l.LotCode===code)?.DisplayName||code
const Status=({ok,yes='启用',no='停用'})=><span className={'status '+(ok?'green':'gray')}>{ok?yes:no}</span>

// 运营概览数据：累计指标 + 区间统计（按日、按停车场）。
export function loadHome(api,query){
  const params=new URLSearchParams()
  for(const k of ['start','end','lot'])if(query.get(k))params.set(k,query.get(k))
  return Promise.all([...stats.map(([key,,p])=>api('ops/'+key+'?'+new URLSearchParams(p))),api('ops/stats?'+params)])
}

// 按日支付金额柱状图；没有订单的日期补零，便于看出断档。
function DailyChart({data}){
  const days=[],byDay=Object.fromEntries(data.days.map(d=>[d.StatDay,d]))
  for(let d=new Date(data.start+'T00:00:00');d<=new Date(data.end+'T00:00:00');d.setDate(d.getDate()+1)){
    const key=d.getFullYear()+'-'+String(d.getMonth()+1).padStart(2,'0')+'-'+String(d.getDate()).padStart(2,'0')
    days.push({key,amount:Number(byDay[key]?.PaidAmount||0),count:Number(byDay[key]?.PaidCount||0)})
  }
  const max=Math.max(...days.map(d=>d.amount),0)
  if(!max)return <div className="chart empty"><Inbox size={28}/>所选区间暂无已支付订单</div>
  const w=100/days.length
  return <div className="chart" role="img" aria-label="每日支付金额">
    <span className="axis">¥ {money(max)}</span>
    <svg viewBox="0 0 100 40" preserveAspectRatio="none">
      {days.map((d,i)=><rect key={d.key} x={i*w+w*0.15} width={w*0.7} y={40-d.amount/max*38} height={d.amount/max*38}><title>{d.key}：¥ {money(d.amount)}，{d.count} 笔</title></rect>)}
    </svg>
    <div className="ticks"><span>{data.start}</span><span>{data.end}</span></div>
  </div>
}

export function Home({s,data,route,refresh}){
  const period=data[4],q=route.query
  const total=period.lots.reduce((a,l)=>({count:a.count+Number(l.PaidCount),amount:a.amount+Number(l.PaidAmount),refund:a.refund+Number(l.RefundAmount),failed:a.failed+Number(l.PostingFailed)}),{count:0,amount:0,refund:0,failed:0})
  return <>
    <div className="line"><h1>运营概览</h1><button className="btn" onClick={refresh}><RefreshCw size={14}/>刷新</button></div>
    <p>{s.admin?'已授权 '+s.lots.length+' 个停车场':s.lots[0]?.DisplayName} · 平台累计数据，旧系统流水请在车场历史流水中查看</p>
    <div className="metrics overview">{stats.map(([key,title,params],i)=>
      <a className="metric" href={url(key,params)} key={title}><span>{title}<ArrowUpRight size={16}/></span>
        <strong>{i===1?'¥ '+money(data[i].summary.TotalAmount):data[i].summary.RowCountValue}</strong></a>)}</div>

    <div className="line"><h2>区间统计</h2></div>
    <form className="filters" onSubmit={submitFilters}>
      <input type="hidden" name="key" value="home"/>
      {s.lots.length>1&&<select name="lot" aria-label="停车场" defaultValue={q.get('lot')||''}><option value="">全部停车场</option>{s.lots.map(l=><option key={l.LotCode} value={l.LotCode}>{l.DisplayName}</option>)}</select>}
      <input type="date" name="start" aria-label="开始日期" defaultValue={q.get('start')||period.start}/>至<input type="date" name="end" aria-label="结束日期" defaultValue={q.get('end')||period.end}/>
      <button>统计</button><a className="btn" href={url('home')}>最近 30 天</a>
    </form>
    <div className="metrics period">
      <div className="metric"><span>已支付</span><strong>¥ {money(total.amount)}</strong><small>{total.count} 笔</small></div>
      <div className="metric"><span>已退款</span><strong>¥ {money(total.refund)}</strong><small>退款成功金额</small></div>
      <div className="metric"><span>入账失败</span><strong>{total.failed}</strong><small>已支付但车场未入账</small></div>
    </div>
    <DailyChart data={period}/>
    <div className="scroll"><table><thead><tr><th>停车场</th><th>订单数</th><th>已支付笔数</th><th>已支付（元）</th><th>其中月卡（元）</th><th>退款（元）</th><th>入账失败</th><th>已开发票</th></tr></thead>
      <tbody>{period.lots.map(l=><tr key={l.LotCode}>
        <td>{s.admin?<a href={url('lot',{code:l.LotCode})}>{lotName(s,l.LotCode)}</a>:lotName(s,l.LotCode)}</td>
        <td>{l.Orders}</td><td>{l.PaidCount}</td><td>{money(l.PaidAmount)}</td><td>{money(l.MonthlyAmount)}</td><td>{money(l.RefundAmount)}</td>
        <td>{Number(l.PostingFailed)?<a className="danger" href={url('orders',{lot:l.LotCode,PostingStatus:'failed'})}>{l.PostingFailed}</a>:0}</td><td>{l.Invoices}</td></tr>)}
      {!period.lots.length&&<tr><td colSpan="8" className="empty"><Inbox size={28}/>所选区间暂无平台订单</td></tr>}</tbody></table></div>

    <LegacySummary s={s} rows={period.legacy}/>
    <h2>常用操作</h2>
    <div className="shortcuts">{(s.admin?['lots','accounts','merchants','issuers','slots','payments']:['orders','payments','cards','invoices']).filter(k=>s.menus.includes(k)).map(k=>{
      const {title,Icon}=pages[k]
      return <a href={url(k)} key={k}><Icon/>{title}<ChevronRight size={15}/></a>
    })}</div>
    <div className="line"><h2>最近订单</h2><a href={url('orders')}>全部订单 →</a></div>
    <div className="scroll"><table><thead><tr><th>订单号</th><th>停车场</th><th>类型</th><th>支付状态</th><th>金额（元）</th></tr></thead>
      <tbody>{data[0].rows.slice(0,6).map(r=><tr key={r.OrderNo}><td><a href={url('orders',{q:r.OrderNo})}>{r.OrderNo}</a></td><td>{lotName(s,r.LotCode)}</td><td>{options.BizType[r.BizType]}</td><td>{options.PayStatus[r.PayStatus]}</td><td>{money(r.Amount)}</td></tr>)}
      {!data[0].rows.length&&<tr><td colSpan="5" className="empty"><Inbox size={28}/>暂无平台订单　<a href={url('payments',{Origin:'legacy'})}>查看旧系统支付流水 →</a></td></tr>}</tbody></table></div>
  </>
}

// 已同步的旧系统流水（与平台订单分开统计）。
function LegacySummary({s,rows}){
  if(!rows)return <p className="muted">旧系统记录同步表尚未创建（数据库脚本 005），暂不统计旧流水。</p>
  const lots=[...new Set(rows.map(r=>r.LotCode))]
  const cell=(lot,kind)=>{const r=rows.find(x=>x.LotCode===lot&&x.Kind===kind);return r?<>¥ {money(r.Amount)}<small> / {r.Records} {kind==='invoice'?'张':'笔'}</small></>:<span className="muted">—</span>}
  return <>
    <div className="line"><h2>旧系统流水（已同步）</h2><a href={url('payments',{Origin:'legacy'})}>查看明细 →</a></div>
    <div className="scroll"><table><thead><tr><th>停车场</th><th>支付流水</th><th>长期卡收费</th><th>发票流水</th></tr></thead>
      <tbody>{lots.map(l=><tr key={l}><td>{lotName(s,l)}</td><td>{cell(l,'pay')}</td><td>{cell(l,'card')}</td><td>{cell(l,'invoice')}</td></tr>)}
      {!lots.length&&<tr><td colSpan="4" className="empty"><Inbox size={28}/>所选区间暂无已同步的旧记录</td></tr>}</tbody></table></div>
  </>
}

// 旧记录同步：只读车场库，增量复制到运营库。
function LegacySync({lot,legacy,refresh}){
  const [busy,setBusy]=useState(false),[message,setMessage]=useState('')
  async function run(full){
    setBusy(true);setMessage('')
    try{
      const {results}=await api('ops/sync',full?{LotCode:lot,Full:1}:{LotCode:lot})
      const added=results.reduce((a,r)=>a+r.added,0),updated=results.reduce((a,r)=>a+(r.updated||0),0),errors=results.filter(r=>r.error),more=results.some(r=>r.more)
      setMessage((errors.length?'部分失败：'+errors.map(r=>options.Kind[r.kind]+'，'+r.error).join('；')+'。':'')+'本次新增 '+added+' 条'+(updated?'，更新订单状态 '+updated+' 条':'')+(more?'，记录较多尚未同步完，请再次点击继续':''))
      refresh()
    }catch(e){setMessage('同步失败：'+e.message)}finally{setBusy(false)}
  }
  return <>
    <div className="line"><h2>旧记录同步</h2>{legacy&&<span className="actions"><a className="text" href={url('legacy',{lot})}>同步记录</a><button type="button" className="btn" disabled={busy} title="从头核对一遍，补写已同步流水缺少的订单号，不会重复新增" onClick={()=>run(true)}>全部重新核对</button>
      <button disabled={busy} onClick={()=>run(false)}><DatabaseZap size={15}/>{busy?'正在同步…':'立即同步'}</button></span>}</div>
    {!legacy?<p className="muted">同步表尚未创建，请先执行数据库脚本 Database/SqlServer/005-legacy-sync.sql。</p>:<>
      <p className="muted">只读取本场旧系统数据库：支付订单（M_Order）每次全量比对并更新状态；支付流水、长期卡收费、发票流水按原编号追加。重复同步不会产生重复记录。</p>
      {!legacy.some(r=>r.Kind==='order')&&<div className="notice inline">执行数据库脚本 Database/SqlServer/008-legacy-orders.sql 后可同步旧系统支付订单，并把支付流水、发票流水与订单号关联。</div>}
      {message&&<div className="notice" role="status">{message}</div>}
      <div className="scroll"><table><thead><tr><th>记录类型</th><th>已同步</th><th>同步到原编号／读取订单数</th><th>最近同步</th><th>上次新增</th><th>状态</th></tr></thead>
        <tbody>{legacy.map(r=><tr key={r.Kind}><td><a href={url({order:'orders',pay:'payments',card:'cards',invoice:'invoices'}[r.Kind],{lot,...(r.Kind==='card'?{}:{Origin:'legacy'})})}>{options.Kind[r.Kind]}</a></td><td>{r.Total}</td><td>{r.LastSourceId??'—'}</td><td>{r.LastSyncAt||'从未同步'}</td><td>{r.LastAdded??'—'}</td>
          <td>{r.LastError?<span className="status red">{r.LastError}</span>:r.LastSyncAt?<span className="status green">正常</span>:<span className="status gray">待同步</span>}</td></tr>)}</tbody></table></div>
    </>}
  </>
}

// 停车场详情：一页看全本场配置，并列出上线前仍缺的项目。
export function LotDetail({data,refresh}){
  const {lot,recent,domains,merchants,routes,issuers,slots,accounts}=data
  const code=lot.LotCode
  const wallet=w=>routes.some(r=>r.Wallet===w&&r.Enabled)
  const checks=[
    ['已绑定并启用扫码域名',domains.some(d=>d.Enabled),url('domains',{lot:code})],
    ['已配置车场数据库连接',lot.Connection!=='missing',url('lots',{q:code})],
    ['微信扫码已指定启用的支付配置',wallet('wechat'),url('merchants',{lot:code})],
    ['支付宝扫码已指定启用的支付配置',wallet('alipay'),url('merchants',{lot:code})],
    ['扫码使用的支付配置参数已填写完整',routes.length>0&&routes.every(r=>merchants.find(m=>m.MerchantKey===r.MerchantKey)?.ParamStatus==='完整'),url('merchants',{lot:code})],
    ['已配置开票企业',issuers.some(i=>i.Enabled),url('issuers',{lot:code})],
    ...(issuers.some(i=>i.Enabled)?[['开票参数已填写完整',issuers.every(i=>!i.Enabled||i.ParamStatus==='完整'),url('issuers',{lot:code})]]:[]),
    ['已开设停车场负责人账号',accounts.some(a=>a.Enabled),url('accounts',{lot:code,create:'1'})],
    ...(lot.AdsEnabled?[['已开启广告并配置广告位',slots.some(a=>a.Enabled),url('slots',{lot:code})]]:[])
  ]
  const Section=({title,link,cols,rows,render})=><>
    <div className="line"><h2>{title}</h2><a href={link}>管理 →</a></div>
    <div className="scroll"><table><thead><tr>{cols.map(c=><th key={c}>{c}</th>)}</tr></thead><tbody>
      {rows.map((r,i)=><tr key={i}>{render(r).map((v,j)=><td key={j}>{v}</td>)}</tr>)}
      {!rows.length&&<tr><td colSpan={cols.length} className="empty">尚未配置</td></tr>}
    </tbody></table></div>
  </>
  return <>
    <div className="line"><h1>{lot.DisplayName}<small> · {code}</small></h1><div className="links"><a className="btn" href={url('lots',{q:code})}>编辑停车场</a><a className="btn" href={url('orders',{lot:code})}>本场订单</a><a className="btn" href={url('payments',{lot:code})}>支付流水</a></div></div>
    <p>{[lot.City,lot.AddressText,lot.ServicePhone&&'客服 '+lot.ServicePhone].filter(Boolean).join(' · ')||'未填写地址和客服电话'}</p>
    <div className="tags">
      <Status ok={lot.Enabled}/>
      {['DirectEnabled','AdsEnabled','CardEnabled','MonthlyEnabled'].map(f=><span key={f} className={'status '+(lot[f]?'green':'gray')}>{labels[f]}{lot[f]?'开启':'关闭'}</span>)}
      <span className="status gray">{options.DatabaseType[lot.DatabaseType]} · {{sealed:'连接已加密保存',server:'连接在服务器配置文件',missing:'未配置连接'}[lot.Connection]}</span>
      {lot.GraceMinutes!=null&&<span className="status gray">离场时限 {lot.GraceMinutes} 分钟</span>}
    </div>
    <div className="metrics period">
      <div className="metric"><span>近 30 天已支付</span><strong>¥ {money(recent.PaidAmount)}</strong><small>{recent.PaidCount||0} 笔 / 订单 {recent.Orders}</small></div>
      <div className="metric"><span>入账失败</span><strong>{recent.PostingFailed||0}</strong><small>近 30 天</small></div>
      <div className="metric"><span>配置完成度</span><strong>{checks.filter(c=>c[1]).length} / {checks.length}</strong><small>以下清单仅核对配置是否齐全</small></div>
    </div>
    <h2>上线核对</h2>
    <ul className="checklist">{checks.map(([text,ok,link])=><li key={text} className={ok?'ok':'todo'}>
      {ok?<CircleCheck size={16}/>:<CircleAlert size={16}/>}{text}{!ok&&<a href={link}>去配置 →</a>}</li>)}</ul>
    <p className="muted">配置齐全不代表可上线：域名解析、证书、IIS 绑定、商户授权和真实支付回调仍需在现场逐项实测。</p>
    <LegacySync lot={code} legacy={data.legacy} refresh={refresh}/>
    <Section title="扫码域名" link={url('domains',{lot:code})} cols={['域名','状态']} rows={domains} render={r=>[r.HostName,<Status ok={r.Enabled}/>]}/>
    <Section title="支付路由" link={url('routes',{lot:code})} cols={['扫码方式','支付渠道','状态']} rows={routes} render={r=>[options.Wallet[r.Wallet]||r.Wallet,r.ChannelName||r.MerchantKey,<Status ok={r.Enabled}/>]}/>
    <Section title="商户支付配置" link={url('merchants',{lot:code})} cols={['支付渠道','商户号','参数','状态']} rows={merchants} render={r=>[r.ChannelName||r.ChannelCode,r.MerchantNo,<ParamTag value={r.ParamStatus}/>,<Status ok={r.Enabled}/>]}/>
    <Section title="开票企业" link={url('issuers',{lot:code})} cols={['销方名称','纳税人识别号','服务商','参数','状态']} rows={issuers} render={r=>[r.SellerName,r.TaxNo,r.ProviderCode,<ParamTag value={r.ParamStatus}/>,<Status ok={r.Enabled}/>]}/>
    <Section title="广告位" link={url('slots',{lot:code})} cols={['展示位置','广告联盟','广告位编号','状态']} rows={slots} render={r=>[options.Placement[r.Placement]||r.Placement,r.NetworkCode,r.UnitCode,<Status ok={r.Enabled}/>]}/>
    <Section title="负责人账号" link={url('accounts',{lot:code})} cols={['登录账号','姓名','状态']} rows={accounts} render={r=>[r.AccountName,r.DisplayName,<Status ok={r.Enabled}/>]}/>
  </>
}
