import {LayoutDashboard,Building2,Globe,Users,ShieldCheck,Waypoints,Landmark,ArrowRightLeft,ClipboardList,Wallet,Radio,Undo2,FileCog,Files,PanelsTopLeft,ChartNoAxesCombined,History,CreditCard,CalendarDays,ReceiptText,KeyRound,UserCog,Archive} from 'lucide-react'

export const groups=[
  ['工作台',[['home','运营概览',LayoutDashboard]]],
  ['停车场',[['lots','停车场管理',Building2,'停车场'],['domains','域名绑定',Globe,'域名']]],
  ['交易中心',[['orders','支付订单',ClipboardList],['payments','支付流水',Wallet],['cards','长期卡收费',CalendarDays],['callbacks','支付回调',Radio],['refunds','退款记录',Undo2]]],
  ['支付配置',[['channels','支付渠道',Waypoints,'渠道'],['merchants','商户支付配置',Landmark,'支付配置'],['routes','支付路由',ArrowRightLeft,'路由']]],
  ['电子发票',[['issuers','开票企业',FileCog,'开票企业'],['invoices','发票流水',Files]]],
  ['广告运营',[['slots','广告位管理',PanelsTopLeft,'广告位'],['income','广告收益',ChartNoAxesCombined,'日报']]],
  ['数据同步',[['legacy','已同步旧记录',Archive]]],
  ['系统管理',[['accounts','负责人账号',Users,'负责人'],['grants','账号归属',ShieldCheck],['roles','角色权限',UserCog],['audit','操作日志',History]]],
  ['个人设置',[['password','修改密码',KeyRound]]]
]
export const pages=Object.fromEntries(groups.flatMap(([group,items])=>items.map(([id,title,Icon,entity])=>[id,{group,title,Icon,entity}])))
// 不在菜单中显示的页面：从停车场列表进入。
pages.lot={group:'停车场',title:'停车场详情',Icon:Building2,parent:'lots'}
export const labels={
  LotCode:'停车场',DisplayName:'名称',City:'城市',ServicePhone:'客服电话',GraceMinutes:'离场时限（分钟）',MonthlyEnabled:'月卡续费',Enabled:'状态',AddressText:'详细地址',DatabaseType:'数据库类型',DatabaseRef:'数据库连接',DirectEnabled:'直付',AdsEnabled:'广告',CardEnabled:'卡号缴费',HostName:'绑定域名',
  AccountName:'登录账号',AccountRole:'角色',ChannelCode:'渠道编码',MerchantKey:'商户编码',MerchantNo:'商户号',TerminalNo:'终端号',CredentialRef:'凭据变量名',ParamStatus:'参数',Wallets:'适用扫码',FeeRate:'支付费率',Wallet:'支付方式',
  OrderNo:'订单号',BizType:'业务类型',Amount:'金额（元）',PayStatus:'支付状态',PostingStatus:'车场入账',CreatedAt:'创建时间',MonthCount:'续费月数',PaidAt:'支付时间',PostedAt:'入账时间',SourceRef:'业务编号',
  ReceivedAmount:'实收金额（元）',GatewayTxn:'渠道交易号',ConfirmedAt:'确认时间',Verified:'验签结果',ResultCode:'处理结果',ReceivedAt:'接收时间',EventId:'事件编号',RefundNo:'退款单号',RefundStatus:'退款状态',
  SellerName:'销方名称',TaxNo:'纳税人识别号',ProviderCode:'服务商编码',InvoiceNo:'发票号码',InvoiceStatus:'开票状态',IssuedAt:'开票时间',RequestNo:'请求编号',
  Placement:'展示位置',NetworkCode:'广告联盟',UnitCode:'广告位编号',StatDay:'统计日期',Impressions:'曝光量',Clicks:'点击量',Revenue:'收益（元）',ActionCode:'操作',TargetRef:'操作对象',
  Kind:'记录类型',SourceId:'原记录编号',OccurredAt:'发生时间',Plate:'车牌',Discount:'优惠（元）',Method:'收费方式/商品',CardNo:'卡号',StartAt:'开始时间',EndAt:'有效期至',BuyerName:'购方名称',BuyerTaxNo:'购方税号',Note:'备注',SyncedAt:'同步时间',Origin:'来源',Scanned:'读取条数',Added:'新增',Updated:'更新',LastSourceId:'同步到原编号',LastError:'错误',FullScan:'全部重新核对',StartedAt:'开始时间',FinishedAt:'同步时间',
  OrderType:'订单类型',LegacyStatus:'订单状态',DiscountMinutes:'优惠时长（分钟）',Months:'月数',EnteredAt:'入场时间',ChargedAt:'计费截止',UpdatedAt:'状态更新'
}
export const options={
  DatabaseType:{sqlserver:'SQL Server',mysql:'MySQL'},
  DirectEnabled:{0:'关闭',1:'开启'},AdsEnabled:{0:'关闭',1:'开启'},CardEnabled:{0:'关闭',1:'开启'},Enabled:{0:'停用',1:'启用'},MonthlyEnabled:{0:'关闭',1:'开启'},Verified:{0:'未通过',1:'已通过'},
  Wallet:{wechat:'微信支付',alipay:'支付宝'},Placement:{home:'查询首页',success:'缴费成功页'},
  BizType:{parking:'临时停车',monthly:'月卡续费',balance:'储值充值'},
  PayStatus:{pending:'待支付',paid:'已支付',closed:'已关闭',refunded:'已退款',partial:'部分退款'},
  PostingStatus:{waiting:'待入账',posted:'已入账',failed:'入账失败'},RefundStatus:{pending:'处理中',success:'已退款',failed:'退款失败'},
  InvoiceStatus:{pending:'申请中',issued:'已开票',failed:'开票失败',void:'已作废'},AccountRole:{operator:'平台运营',manager:'停车场负责人'},Kind:{order:'支付订单',pay:'支付流水',card:'长期卡收费',invoice:'发票流水'},
  Origin:{platform:'缴费端',legacy:'旧系统同步'},FullScan:{0:'否',1:'是'}
}
export const tips={
  lots:'每个停车场使用独立数据库。连接串加密存储，修改时留空保留原值。',
  domains:'每个域名只绑定一个停车场。此处登记映射，DNS、证书及 IIS 绑定需在服务器配置。',
  accounts:'每个账号仅绑定一个停车场，保存后不可换场。重置密码或停用账号会使原登录失效。',
  grants:'此处核对账号归属。请在负责人账号中开户或停用。',
  channels:'维护渠道编码与显示名称。新增渠道需要配套支付接口才能收款。',
  merchants:'先选商户（停车场），再选支付渠道，按渠道填写商户号和参数，并选择用于微信或支付宝扫码。每场每个渠道一套配置，资金直接进入该商户；密钥加密保存，平台运营查看和编辑时显示原文以便核对。支付费率只做记录。',
  routes:'各停车场微信、支付宝扫码当前使用的支付配置。一般在“商户支付配置”中勾选扫码方式即可，无需在此单独维护。',
  orders:'缴费端产生的订单与从各车场旧系统同步的订单合并显示，“来源”区分。旧系统订单下单为待支付，支付回调成功后为已支付。支付成功后仍需核对车场入账状态。',
  payments:'缴费端确认的付款与车场旧系统支付流水（BB_YiDongZhiFu）合并显示，按订单号与支付订单关联；渠道交易号用于和渠道对账。',
  callbacks:'查看支付通知的验签与处理结果。',
  refunds:'查看已登记的退款进度，本页不会发起资金退回。',
  issuers:'每个停车场独立配置开票企业，服务商编码填 nuonuo。新增后点“参数”填写诺诺接口地址、appKey 和 appSecret。',
  invoices:'缴费端的开票申请及结果，与车场旧系统电子发票流水（bb_dianziliushui）合并显示，按订单号关联。',
  slots:'配置查询首页或缴费成功页的广告位。当前只保存配置，未接入广告投放脚本。',
  income:'按广告联盟日报录入。每个停车场、展示位置和日期只保留一条记录，收益单位为人民币元。',
  cards:'车场旧系统长期卡（月卡）收费记录（DATA_LONGFEE），从车场库同步。与线上月卡续费订单分开统计。',
  legacy:'每次从车场库同步的记录：同步时间、类型、读取和新增条数及错误，不含同步内容。在停车场详情中点击“立即同步”。',
  audit:'记录管理配置的新增、修改和撤销操作。'
}
export async function api(path,body){
  const response=await fetch('/api/'+path,body?{method:'POST',headers:{'X-ParkPay':'manage'},body:new URLSearchParams(body)}:{cache:'no-store'})
  if(response.status===401 && path!=='auth/login'){window.dispatchEvent(new Event('signedout'));throw new Error('请登录')}
  const value=await response.json().catch(()=>null)
  if(!response.ok||!value)throw new Error(value?.message||({400:'请检查日期与筛选参数',403:'没有访问权限',503:'未配置车场数据库连接'})[response.status]||'无法连接管理服务')
  return value
}
export const money=value=>Number(value||0).toLocaleString('zh-CN',{minimumFractionDigits:2,maximumFractionDigits:4})
export const product='锦亮机电车场管理系统'
// 页面地址：/lots、/orders、/history/pay 等；筛选条件仍放在查询串中。
const special={home:'/',lot:'/lots/detail'}
export const paths=Object.fromEntries(Object.keys(pages).map(id=>[id,special[id]||'/'+id]))
// 旧地址仍可打开，指向合并后的页面。
const byPath={...Object.fromEntries(Object.entries(paths).map(([id,path])=>[path,id])),'/history/pay':'payments','/history/card':'cards','/history/invoice':'invoices','/legacyorders':'orders'}
export const url=(id,params={})=>{
  const query=new URLSearchParams(params).toString()
  return paths[id]+(query?'?'+query:'')
}
// 当前路由由地址决定；页面内切换用 navigate，不整页刷新。未知地址显示运营概览。
export function route(href=location.pathname+location.search){
  const target=new URL(href,location.origin),path=target.pathname,search=target.search
  const id=byPath[path.replace(/\/+$/,'')||'/']||'home'
  return {path,search,key:path+search,query:new URLSearchParams(search),id,page:pages[id]}
}
export const isPage=path=>Object.hasOwn(byPath,path.replace(/\/+$/,'')||'/')
export function navigate(href,replace=false){
  const target=new URL(href,location.href)
  if(target.origin!==location.origin||!isPage(target.pathname)){location.href=target.href;return}
  if(target.pathname+target.search===location.pathname+location.search&&!replace){window.dispatchEvent(new Event('routechange'));return}
  history[replace?'replaceState':'pushState'](null,'',target.pathname+target.search)
  window.dispatchEvent(new Event('routechange'))
}
// 兼容旧地址 ?key=xxx：改写为对应路径，其余参数保留。
export function upgradeLegacyUrl(){
  const query=new URLSearchParams(location.search)
  const key=query.get('key')
  if(!key||!Object.hasOwn(pages,key))return
  query.delete('key')
  const rest=query.toString()
  history.replaceState(null,'',paths[key]+(rest?'?'+rest:''))
}
// 把 GET 筛选表单转换为页面内导航，空值不写入地址；隐藏字段 key 指定目标页面。
export function submitFilters(event){
  event.preventDefault()
  const params=new URLSearchParams()
  let id='home'
  for(const [name,value] of new FormData(event.currentTarget)){
    if(name==='key')id=value
    else if(value!=='')params.set(name,value)
  }
  navigate(url(id,Object.fromEntries(params)))
}


