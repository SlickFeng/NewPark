const find = selector => document.querySelector(selector)
const main = find('main'), form = find('form')
const tabs = document.querySelectorAll('nav button')
const plateBox = find('#plate'), cardField = find('#card'), keyboard = find('#keyboard'), recent = find('#recent')
const submit = find('#ask')
const views = { query: find('#query'), quote: find('#quote'), done: find('#done') }
const ready = main.dataset.ready === '1'
let mode = 0

// ---- 车牌键盘：不允许手动输入，第 1 位选省份，第 2 位只能是字母，其后为字母和数字（不含 I、O）。
const provinces = '粤京津沪渝冀豫云辽黑湘皖鲁新苏浙赣鄂桂甘晋蒙陕吉闽贵青藏川宁琼'.split('')
const letters = 'ABCDEFGHJKLMNPQRSTUVWXYZ'.split('')
const digits = '1234567890'.split('')
const tails = ['学', '警', '港', '澳', '挂']
const city = main.dataset.city || ''
const plate = { chars: [], energy: false, cursor: 0 }
const length = () => plate.energy ? 8 : 7
const value = () => plate.chars.join('')
const complete = () => plate.chars.length === length() && plate.chars.every(Boolean)

function startPlate() {
  const saved = remembered()[0]
  if (saved) { setPlate(saved); return }
  // 广州车场默认“粤A”，可修改
  plate.chars = city.includes('广州') ? ['粤', 'A'] : []
  plate.energy = false
  plate.cursor = plate.chars.length
}
function setPlate(text) {
  plate.chars = Array.from(text)
  plate.energy = plate.chars.length === 8
  plate.cursor = Math.min(plate.chars.length, length() - 1)
  render()
}
function renderPlate() {
  plateBox.innerHTML = ''
  for (let i = 0; i < 8; i++) {
    const cell = document.createElement('button')
    cell.type = 'button'
    const extra = i === 7 && !plate.energy
    cell.className = 'cell' + (i === 1 ? ' gap' : '') + (extra ? ' energy' : '') + (i === plate.cursor && !keyboard.hidden ? ' active' : '')
    cell.textContent = extra ? '新能源' : (plate.chars[i] || '')
    cell.setAttribute('aria-label', extra ? '切换为新能源车牌' : '车牌第 ' + (i + 1) + ' 位')
    cell.onclick = () => {
      if (extra) { plate.energy = true; plate.cursor = Math.min(plate.chars.length, 7) }
      else plate.cursor = Math.min(i, plate.chars.length)
      openKeyboard()
    }
    plateBox.append(cell)
  }
  plateBox.classList.toggle('energy-on', plate.energy)
}
function renderKeyboard() {
  const pos = plate.cursor
  const keys = pos === 0 ? provinces : pos === 1 ? letters : [...digits, ...letters, ...(pos === length() - 1 && !plate.energy ? tails : [])]
  keyboard.innerHTML = ''
  const grid = document.createElement('div')
  grid.className = 'keys' + (pos === 0 ? ' provinces' : '')
  for (const key of keys) {
    const b = document.createElement('button')
    b.type = 'button'
    b.textContent = key
    b.onclick = () => press(key)
    grid.append(b)
  }
  const bar = document.createElement('div')
  bar.className = 'bar'
  bar.innerHTML = '<button type="button" data-k="energy"></button><button type="button" data-k="del">删除</button><button type="button" data-k="done">完成</button>'
  bar.querySelector('[data-k=energy]').textContent = plate.energy ? '普通车牌' : '新能源'
  bar.querySelector('[data-k=energy]').onclick = () => {
    plate.energy = !plate.energy
    if (!plate.energy) plate.chars = plate.chars.slice(0, 7)
    plate.cursor = Math.min(plate.cursor, length() - 1)
    render()
  }
  bar.querySelector('[data-k=del]').onclick = () => {
    if (plate.chars[plate.cursor]) plate.chars.splice(plate.cursor, 1)
    else if (plate.cursor > 0) { plate.cursor--; plate.chars.splice(plate.cursor, 1) }
    render()
  }
  bar.querySelector('[data-k=done]').onclick = closeKeyboard
  keyboard.append(grid, bar)
}
function press(key) {
  plate.chars[plate.cursor] = key
  plate.chars = plate.chars.slice(0, length())
  if (plate.cursor < length() - 1) plate.cursor++
  else closeKeyboard()
  render()
}
function openKeyboard() { keyboard.hidden = false; main.classList.add('typing'); render() }
function closeKeyboard() { keyboard.hidden = true; main.classList.remove('typing'); render() }
function render() {
  if (mode !== 0) { submit.disabled = !/^\d{1,24}$/.test(cardField.value); return }
  renderPlate()
  if (!keyboard.hidden) renderKeyboard()
  submit.disabled = !complete()
}

// ---- 常用车牌：只保存在本机浏览器，最多 3 个，不上传。
function remembered() {
  try { return JSON.parse(localStorage.getItem('parkpay.plates') || '[]').filter(p => /^.{7,8}$/.test(p)) } catch { return [] }
}
function remember(text) {
  try { localStorage.setItem('parkpay.plates', JSON.stringify([text, ...remembered().filter(p => p !== text)].slice(0, 3))) } catch { }
}
function renderRecent() {
  const list = remembered()
  recent.hidden = mode !== 0 || !list.length
  recent.innerHTML = '<span>最近使用</span>'
  for (const p of list) {
    const b = document.createElement('button')
    b.type = 'button'
    b.textContent = p
    b.onclick = () => { setPlate(p); closeKeyboard() }
    recent.append(b)
  }
}

// ---- 通用：请求、加载状态、提示
// 本机预览用 host 参数模拟扫码域名，所有接口都带上。
const host = new URLSearchParams(location.search).get('host') || ''
const ua = navigator.userAgent
// 支付方式按扫码环境：微信内只显示微信支付，支付宝内只显示支付宝支付，普通浏览器两者都显示供选择；
// 只列出本场已配置收款商户的方式（服务器同样按扫码环境确定，不采用页面的选择）。
// 本机预览可用 scan=wechat|alipay 模拟在微信、支付宝中扫码（生产页面不开放，以 UA 为准）。
const scanParam = new URLSearchParams(location.search).get('scan')
const scanned = /MicroMessenger/i.test(ua) ? 'wechat' : /AlipayClient/i.test(ua) ? 'alipay' : ['wechat', 'alipay'].includes(scanParam) ? scanParam : null
const configured = (main.dataset.wallets || '').split(',').filter(Boolean)
const wallets = (scanned ? [scanned] : ['wechat', 'alipay']).filter(w => configured.includes(w))
const saved = localStorage.getItem('parkpay.wallet')
let wallet = wallets.includes(saved) ? saved : wallets[0] || null
const icons = {
  wechat: '<svg viewBox="0 0 32 32" aria-hidden="true"><rect width="32" height="32" rx="7" fill="#07C160"/><path fill="#fff" d="M13.2 7.5c-4.6 0-8.2 3-8.2 6.8 0 2.1 1.1 4 3 5.2l-.8 2.4 2.8-1.5c1 .3 2.1.5 3.2.5h.6a6 6 0 01-.2-1.6c0-3.7 3.5-6.6 7.9-6.6h.5c-.7-3-4.2-5.2-8.8-5.2z"/><circle cx="10.4" cy="12.6" r="1.1" fill="#07C160"/><circle cx="15.9" cy="12.6" r="1.1" fill="#07C160"/><path fill="#fff" d="M21.5 14.2c-3.8 0-6.8 2.5-6.8 5.6s3 5.6 6.8 5.6c.8 0 1.6-.1 2.3-.3l2.3 1.2-.6-2c1.6-1 2.6-2.6 2.6-4.5 0-3.1-3-5.6-6.6-5.6z"/><circle cx="19.2" cy="18.6" r=".95" fill="#07C160"/><circle cx="23.8" cy="18.6" r=".95" fill="#07C160"/></svg>',
  alipay: '<svg viewBox="0 0 32 32" aria-hidden="true"><rect width="32" height="32" rx="7" fill="#1677FF"/><text x="16" y="23" text-anchor="middle" font-size="19" font-weight="700" fill="#fff" font-family="PingFang SC,Microsoft YaHei,sans-serif">支</text></svg>'
}
const walletName = w => w === 'alipay' ? '支付宝' : '微信'
const money = n => '¥' + Number(n || 0).toFixed(2)
const esc = text => String(text ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]))
const wait = ms => new Promise(r => setTimeout(r, ms))

async function call(action, data, method = 'POST') {
  const url = '/pay/' + action + '?host=' + encodeURIComponent(host) + (scanParam ? '&scan=' + encodeURIComponent(scanParam) : '') + (method === 'GET' ? '&' + new URLSearchParams(data) : '')
  const abort = new AbortController()
  const timer = setTimeout(() => abort.abort(), 20000)
  let response
  try {
    response = await fetch(url, method === 'GET'
      ? { cache: 'no-store', signal: abort.signal }
      : { method, headers: { 'X-ParkPay': 'pay' }, body: new URLSearchParams(data), signal: abort.signal })
  } catch (e) {
    throw Object.assign(new Error(e.name === 'AbortError' ? '网络较慢，请稍后重试' : '网络连接失败，请检查网络后重试'), { network: true })
  } finally { clearTimeout(timer) }
  let body = {}
  try { body = await response.json() } catch { }
  if (!response.ok) throw Object.assign(new Error(body.message || '服务暂时不可用，请稍后再试'), { status: response.status, quote: body.quote })
  return body
}

let toastTimer
function toast(text, kind = '') {
  const t = find('#toast')
  t.textContent = text
  t.className = kind
  t.hidden = false
  clearTimeout(toastTimer)
  toastTimer = setTimeout(() => { t.hidden = true }, 3200)
}
// 按钮进入加载状态：显示转圈和文字，禁止重复点击；返回恢复函数。
function loading(button, text) {
  const old = button.innerHTML
  button.disabled = true
  button.classList.add('busy')
  button.innerHTML = '<i class="spin"></i><span>' + esc(text) + '</span>'
  return () => { button.disabled = false; button.classList.remove('busy'); button.innerHTML = old }
}
function cover(text) {
  const c = find('#cover')
  c.hidden = !text
  c.querySelector('span').textContent = text || ''
}
function show(name) {
  for (const key in views) views[key].hidden = key !== name
  main.dataset.view = name
  closeKeyboard()
  scrollTo({ top: 0, behavior: 'smooth' })
}

// ---- 页签：车牌查询 / 卡号查询（月卡由查询结果自动识别，与旧系统一致）
function change(index) {
  mode = index
  tabs.forEach((tab, i) => tab.setAttribute('aria-pressed', i === index))
  find('#plate-field').hidden = mode !== 0
  find('#card-field').hidden = mode === 0
  closeKeyboard()
  renderRecent()
  render()
  if (mode === 1) cardField.focus()
}
tabs[1].hidden = main.dataset.card === '0'
tabs.forEach((tab, i) => { tab.onclick = () => change(i) })
cardField.addEventListener('input', () => { cardField.value = cardField.value.replace(/\D/g, '').slice(0, 18); render() })
// 点击键盘和车牌以外的区域时收起键盘；按键会重绘，已移出页面的元素不算“外部”。
document.addEventListener('click', e => { if (!keyboard.hidden && e.target.isConnected && !e.target.closest('#keyboard,#plate')) closeKeyboard() })

// ---- 查询
let current = null      // { quote, plate, card }
let querying = false
form.onsubmit = async event => {
  event.preventDefault()
  if (querying || submit.disabled) return
  if (!ready) { toast('请通过停车场二维码进入本页面'); return }
  const params = mode === 0 ? { plate: value() } : { card: cardField.value }
  querying = true
  closeKeyboard()
  const done = loading(submit, '正在查询…')
  try {
    const { quote } = await call('query', params)
    if (mode === 0) { remember(value()); renderRecent() }
    current = { quote, params }
    renderQuote()
  } catch (e) { toast(e.message, 'error') }
  finally { querying = false; done(); render() }
}

const row = (name, text, extra = '') => text == null || text === '' ? '' : '<div class="row' + extra + '"><span>' + name + '</span><b>' + esc(text) + '</b></div>'
function duration(minutes) {
  const d = Math.floor(minutes / 1440), h = Math.floor(minutes % 1440 / 60), m = minutes % 60
  return (d ? d + ' 天 ' : '') + (d || h ? h + ' 小时 ' : '') + m + ' 分钟'
}
const payButton = amount => wallet ? '<button type="button" class="primary pay"><span>' + walletName(wallet) + '支付 ' + money(amount) + '</span></button>' : ''
function walletPicker() {
  if (!wallets.length) return '<p class="notice">本场暂未开通' + (scanned ? walletName(scanned) : '') + '在线支付，请到岗亭缴费</p>'
  return '<div class="wallets" role="radiogroup" aria-label="支付方式">' + wallets.map(w =>
    '<button type="button" role="radio" data-w="' + w + '" aria-checked="' + (w === wallet) + '">' + icons[w] + '<span>' + walletName(w) + '支付</span><i class="radio"></i></button>').join('') + '</div>'
}
let months = 1
function renderQuote(notice) {
  const q = current.quote
  const box = views.quote
  let html = ''
  const again = '<button type="button" class="link back">重新查询</button>'
  if (notice) html += '<p class="notice">' + esc(notice) + '</p>'
  if (q.kind === 'none') {
    html += '<div class="empty"><i class="mark info">i</i><h2>' + esc(q.message) + '</h2>' +
      (q.plate || q.cardNo ? '<p>' + esc([q.plate, q.cardNo ? '卡号 ' + q.cardNo : ''].filter(Boolean).join(' · ')) + '</p>' : '') +
      (q.monthlyEnd ? '<p>有效期至 ' + esc(q.monthlyEnd) + '</p>' : '') + '</div>' +
      '<button type="button" class="primary back"><span>返回</span></button>'
  } else if (q.kind === 'monthly') {
    if (!q.terms.some(t => t.months === months)) months = 1
    const term = q.terms.find(t => t.months === months)
    html += '<div class="head"><span class="tag">月卡续费</span><h2>' + esc(q.plate || '卡号 ' + q.cardNo) + '</h2>' + again + '</div>' +
      '<div class="rows">' + row('卡号', q.cardNo) + row('当前有效期至', q.monthlyEnd + (q.monthlyExpired ? '（已过期）' : ''), q.monthlyExpired ? ' warn' : '') +
      row('月租', money(q.monthlyFee) + ' / 月') + '</div>' +
      '<label class="caption">选择续费时长</label><div class="terms">' + q.terms.map(t =>
        '<button type="button" data-m="' + t.months + '" aria-pressed="' + (t.months === months) + '"><b>' + t.months + ' 个月</b><small>' + money(t.amount) + '</small></button>').join('') + '</div>' +
      '<div class="total"><span>续费后有效期至 <b>' + esc(term.through) + '</b></span><strong>' + money(term.amount) + '</strong></div>' +
      walletPicker() + payButton(term.amount)
  } else {
    const free = q.amount <= 0
    html += '<div class="head"><span class="tag">' + (q.second ? (free ? '已缴费' : '超时补缴') : '临时停车') + '</span><h2>' + esc(q.plate || '卡号 ' + q.cardNo) + '</h2>' + again + '</div>' +
      '<div class="amount"><small>' + (free ? '当前无需缴费' : '应付金额') + '</small><strong>' + money(q.amount) + '</strong>' +
      (q.discount > 0 ? '<small class="off">已优惠 ' + money(q.discount) + (q.discountMinutes > 0 ? ' · ' + q.discountMinutes + ' 分钟' : '') + '</small>' : '') + '</div>' +
      '<div class="rows">' +
      row(q.second ? '上次缴费时间' : '入场时间', q.second ? q.lastPaid : q.start) +
      row('计费截至', q.now) + row('停车时长', duration(q.minutes)) + row('卡号', q.cardNo) + row('车位', q.site) + row('收费标准', q.notes) + '</div>' +
      (q.second && !free ? '<p class="notice">您已缴费，但超过免费离场时间，需补缴超时费用</p>' : '') +
      (free ? '<p class="notice ok">' + (q.second ? '仍在免费离场时间内' : '仍在免费停车时间内') + '，请直接驶离</p><button type="button" class="primary back"><span>知道了</span></button>'
        : walletPicker() + payButton(q.amount) +
          '<p class="tip">金额按 ' + esc(q.now) + ' 计算，' + (q.exitMinutes > 0 ? '缴费后请在 ' + q.exitMinutes + ' 分钟内离场' : '缴费后请尽快离场') + '</p>')
  }
  box.innerHTML = html
  box.querySelectorAll('.back').forEach(b => { b.onclick = () => show('query') })
  box.querySelectorAll('.terms button').forEach(b => { b.onclick = () => { months = Number(b.dataset.m); renderQuote() } })
  box.querySelectorAll('.wallets button').forEach(b => { b.onclick = () => { wallet = b.dataset.w; localStorage.setItem('parkpay.wallet', wallet); renderQuote(notice) } })
  const pay = box.querySelector('.pay')
  if (pay) pay.onclick = () => startPay(pay)
  show('quote')
}

// ---- 下单与支付
let paying = false
async function startPay(button) {
  if (paying) return
  paying = true
  const q = current.quote
  const expected = q.kind === 'monthly' ? q.terms.find(t => t.months === months).amount : q.amount
  const done = loading(button, '正在创建订单…')
  try {
    const order = await call('order', { ...current.params, months: q.kind === 'monthly' ? months : 0, expected, wallet })
    sessionStorage.setItem('parkpay.order', order.orderNo)
    done()
    await payOrder(order)
  } catch (e) {
    done()
    if (e.quote) { current.quote = e.quote; renderQuote(e.message) }   // 金额变化：显示新金额，请用户重新确认
    else toast(e.message, 'error')
  } finally { paying = false }
}

// 真实渠道在此调起微信、支付宝收银台；本机预览显示模拟收银台。
function payOrder(order) {
  return new Promise(resolve => {
    const sheet = find('#sheet')
    sheet.innerHTML = '<div class="panel"><h3>' + walletName(order.wallet) + '支付 <small>模拟</small></h3>' +
      '<strong>' + money(order.amount) + '</strong><p>' + esc(main.querySelector('h1').textContent) + '</p>' +
      '<p class="mono">订单号 ' + esc(order.orderNo) + '</p>' +
      '<button type="button" class="primary confirm"><span>确认支付</span></button>' +
      '<button type="button" class="link cancel">取消支付</button>' +
      '<p class="tip">本机预览：不连接支付渠道，不产生扣款</p></div>'
    sheet.hidden = false
    const close = () => { sheet.hidden = true; resolve() }
    sheet.querySelector('.cancel').onclick = () => { sessionStorage.removeItem('parkpay.order'); close(); toast('已取消支付，未扣款') }
    sheet.querySelector('.confirm').onclick = async e => {
      const button = e.currentTarget
      const done = loading(button, '支付中…')
      try {
        await call('simulate', { orderNo: order.orderNo })
        close()
        await follow(order.orderNo)
      } catch (err) { done(); toast(err.message, 'error') }
    }
  })
}

// ---- 支付结果：轮询订单，直到车场入账完成或确认失败。
async function follow(orderNo) {
  cover('正在确认支付结果…')
  let order = null
  try {
    for (let i = 0; i < 20; i++) {
      try { order = (await call('status', { orderNo }, 'GET')).order } catch (e) { if (e.status === 404) break }
      if (order && order.payStatus !== 'pending' && order.postingStatus !== 'waiting') break
      if (order && order.payStatus === 'paid') cover('支付成功，正在通知车场…')
      await wait(i < 5 ? 1000 : 2000)
    }
  } finally { cover() }
  renderDone(order)
}

function renderDone(order) {
  const box = views.done
  if (!order) {
    box.innerHTML = '<div class="empty"><i class="mark info">?</i><h2>暂未查到支付结果</h2><p>如已付款请勿重复支付，可稍后刷新本页查看</p></div>' +
      '<button type="button" class="primary again"><span>刷新结果</span></button>'
  } else if (order.payStatus !== 'paid') {
    box.innerHTML = '<div class="empty"><i class="mark info">!</i><h2>' + (order.payStatus === 'pending' ? '订单尚未支付' : '订单已关闭') + '</h2><p class="mono">' + esc(order.orderNo) + '</p></div>' +
      '<button type="button" class="primary home"><span>返回首页</span></button>'
  } else {
    const posted = order.postingStatus === 'posted'
    const grace = Number(main.dataset.grace) || (current && current.quote.exitMinutes) || 0
    const monthly = order.bizType === 'monthly'
    box.innerHTML = '<div class="success"><i class="mark ok">✓</i><h2>支付成功</h2><strong>' + money(order.amount) + '</strong></div>' +
      (posted ? '<p class="notice ok">' + (monthly ? '月卡已续费 ' + order.months + ' 个月，车场已更新有效期' : '车场已确认收款，' + (grace > 0 ? '请在 ' + grace + ' 分钟内离场' : '请尽快离场')) + '</p>'
        : '<p class="notice">已付款，车场系统正在处理。如出场时道闸未开，请联系岗亭出示本页面，切勿重复缴费</p>') +
      '<div class="rows">' + row('车辆', order.source) + row('业务', monthly ? '月卡续费 ' + order.months + ' 个月' : '临时停车') +
      row('支付方式', walletName(order.wallet)) + row('支付时间', order.paidAt) + row('订单号', order.orderNo, ' mono') + '</div>' +
      (main.dataset.invoice === '1' ? '<button type="button" class="ghost invoice-btn" disabled><span>开具电子发票（支付后 48 小时内，暂未开放）</span></button>' : '') +
      '<button type="button" class="primary home"><span>完成</span></button>'
  }
  const again = box.querySelector('.again')
  if (again) again.onclick = () => follow(sessionStorage.getItem('parkpay.order'))
  const home = box.querySelector('.home')
  if (home) home.onclick = () => { sessionStorage.removeItem('parkpay.order'); show('query') }
  show('done')
}

startPlate()
change(0)
// 刷新或从收银台返回时，继续查看上一笔订单的结果。
const last = sessionStorage.getItem('parkpay.order')
if (last && ready) follow(last)
