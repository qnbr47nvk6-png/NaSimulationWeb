{\rtf1\ansi\ansicpg1252\cocoartf2867
\cocoatextscaling0\cocoaplatform0{\fonttbl\f0\fswiss\fcharset0 Helvetica;}
{\colortbl;\red255\green255\blue255;}
{\*\expandedcolortbl;;}
\paperw11900\paperh16840\margl1440\margr1440\vieww11520\viewh8400\viewkind0
\pard\tx720\tx1440\tx2160\tx2880\tx3600\tx4320\tx5040\tx5760\tx6480\tx7200\tx7920\tx8640\pardirnatural\partightenfactor0

\f0\fs24 \cf0 // ====== Ti\uc0\u7879 n \'edch ======\
const $ = (sel) => document.querySelector(sel);\
const log = (msg) => \{\
  const li = document.createElement('li');\
  li.textContent = `$\{new Date().toLocaleTimeString('vi-VN',\{hour12:false\})\} \'97 $\{msg\}`;\
  $('#eventLog').prepend(li);\
\};\
const clamp = (x,a,b) => Math.max(a, Math.min(b,x));\
\
// ====== UI ======\
const ui = \{\
  massNa: $('#massNa'), massNaVal: $('#massNaVal'),\
  shape: document.getElementsByName('shape'),\
  oxideToggle: $('#oxideToggle'),\
  tempInit: $('#tempInit'), tempInitVal: $('#tempInitVal'),\
  volumeSel: $('#volumeSel'),\
  incidentToggle: $('#incidentToggle'),\
  startBtn: $('#startBtn'), pauseBtn: $('#pauseBtn'), resumeBtn: $('#resumeBtn'),\
  resetBtn: $('#resetBtn'), exportBtn: $('#exportBtn'),\
  pHVal: $('#pHVal'), TVal: $('#TVal'), H2VolVal: $('#H2VolVal'), NaReactVal: $('#NaReactVal'),\
  pHread: $('#pHread'), Tread: $('#Tread'), alertBox: $('#alertBox'),\
  simCanvas: $('#simCanvas'),\
  chartPH: $('#chartPH'), chartT: $('#chartT'), chartH2: $('#chartH2')\
\};\
\
let sim = null, rafId = null;\
\
// ====== C\uc0\u7845 u h\'ecnh & kh\u7903 i t\u7841 o ======\
function config() \{\
  return \{\
    massNa_mg: Number(ui.massNa.value),\
    shape: [...ui.shape].find(r=>r.checked).value,\
    hasOxide: ui.oxideToggle.checked,\
    T0_C: Number(ui.tempInit.value),\
    volume_L: Number(ui.volumeSel.value),\
    incidentMode: ui.incidentToggle.checked\
  \};\
\}\
\
function initSim() \{\
  const cfg = config();\
  const MW_Na = 22.99;\
  const mass_g = cfg.massNa_mg / 1000.0;\
  const nNa = mass_g / MW_Na;\
  const totalH2_mol = 0.5 * nNa;\
\
  sim = \{\
    cfg, time_s: 0, dt_s: 0.05,\
    running: false, paused: false,\
    progress: 0,\
    rateBase: baseRate(cfg),\
    delay_s: cfg.hasOxide ? 1.0 : 0.0,\
    T_C: cfg.T0_C,\
    k_heat_per_molNa_to_C: heatCoeff(cfg),\
    nNa_total: nNa, nNa_reacted: 0.0,\
    nH2_total: totalH2_mol, nH2_released: 0.0,\
    alertShown: false,\
    hist: \{ t:[], pH:[], T:[], H2_mL:[] \}\
  \};\
\
  updateMeters(7.0);\
  clearCharts();\
  drawTank(0, 7.0, sim.cfg.volume_L, sim.T_C, false);\
  log('Kh\uc0\u7903 i t\u7841 o m\'f4 ph\u7887 ng tr\u7921 c tuy\u7871 n.');\
\}\
\
function baseRate(cfg)\{\
  const shapeFactor = cfg.shape==='sheet' ? 2.0 : 1.0;\
  const Q10 = 2.0;\
  const tempFactor = Math.pow(Q10, (cfg.T0_C - 25)/10.0);\
  const oxideFactor = cfg.hasOxide ? 0.6 : 1.0;\
  return 0.15 * shapeFactor * tempFactor * oxideFactor;\
\}\
\
function heatCoeff(cfg)\{\
  const k = 120.0; // \'b0C\'b7L/mol (gi\uc0\u7843  \u273 \u7883 nh tr\u7921 c quan)\
  return k / cfg.volume_L;\
\}\
\
// ====== V\'f2ng l\uc0\u7863 p ======\
function start() \{\
  if (!sim) initSim();\
  sim.running = true; sim.paused = false;\
  sim.time_s = 0; sim.progress = 0;\
  sim.nNa_reacted = 0; sim.nH2_released = 0;\
  sim.T_C = sim.cfg.T0_C; sim.alertShown = false;\
  log('Th\uc0\u7843  Na v\'e0o n\u432 \u7899 c.');\
  loop();\
\}\
function pause()\{ if(!sim||!sim.running) return; sim.paused = true; cancelAnimationFrame(rafId); log('T\uc0\u7841 m d\u7915 ng.'); \}\
function resume()\{ if(!sim||!sim.running||!sim.paused) return; sim.paused = false; log('Ti\uc0\u7871 p t\u7909 c.'); loop(); \}\
function reset()\{ cancelAnimationFrame(rafId); initSim(); \}\
\
function loop()\{ rafId = requestAnimationFrame(step); \}\
function step()\{\
  if (!sim || sim.paused) return;\
  sim.time_s += sim.dt_s;\
\
  // t\uc0\u7889 c \u273 \u7897  hi\u7879 u d\u7909 ng v\u7899 i oxit\
  let effectiveRate = sim.rateBase;\
  if (sim.cfg.hasOxide && sim.time_s < sim.delay_s) effectiveRate *= 0.2;\
  else if (sim.cfg.hasOxide && sim.time_s < sim.delay_s + 1.0) effectiveRate *= 0.6;\
\
  if (sim.progress >= 1.0) \{ finalize(); return; \}\
\
  sim.progress = clamp(sim.progress + effectiveRate * sim.dt_s, 0, 1);\
\
  const dNa_frac = effectiveRate * sim.dt_s;\
  const dNa_mol = dNa_frac * sim.nNa_total;\
  sim.nNa_reacted = sim.progress * sim.nNa_total;\
  sim.nH2_released = 0.5 * sim.nNa_reacted;\
\
  const dT = dNa_mol * sim.k_heat_per_molNa_to_C;\
  sim.T_C += dT;\
\
  const nNaOH = sim.nNa_reacted;\
  const conc_NaOH = nNaOH / sim.cfg.volume_L;\
  const OH = Math.max(conc_NaOH, 1e-9);\
  const pOH = -Math.log10(OH);\
  const pH = clamp(14 - pOH, 0, 14);\
\
  updateMeters(pH);\
  drawTank(sim.progress, pH, sim.cfg.volume_L, sim.T_C, false);\
  maybeBubbles();\
  maybeAlert();\
\
  pushHist(sim.time_s, pH, sim.T_C, sim.nH2_released * 22.4 * 1000);\
  drawCharts();\
\
  loop();\
\}\
\
function finalize()\{ sim.running = false; log('Ph\uc0\u7843 n \u7913 ng ho\'e0n t\u7845 t.'); \}\
\
// ====== Hi\uc0\u7875 n th\u7883  ======\
function updateMeters(pH=7.0)\{\
  ui.pHVal.textContent = pH.toFixed(2);\
  ui.TVal.textContent = `$\{sim.T_C.toFixed(1)\} \'b0C`;\
  const H2_mL = sim.nH2_released * 22.4 * 1000;\
  ui.H2VolVal.textContent = `$\{H2_mL.toFixed(1)\} mL`;\
  ui.NaReactVal.textContent = `$\{(sim.progress*100).toFixed(0)\}%`;\
  ui.pHread.textContent = pH.toFixed(2);\
  ui.Tread.textContent = sim.T_C.toFixed(1);\
\}\
\
function maybeAlert()\{\
  const H2_mL = sim.nH2_released * 22.4 * 1000;\
  const risk = (sim.T_C > 50 && H2_mL > 5);\
  if (risk && !sim.alertShown)\{\
    ui.alertBox.classList.remove('hidden');\
    log('C\uc0\u7843 nh b\'e1o: Nguy c\u417  ch\'e1y H\u8322 .');\
    if (sim.cfg.incidentMode) flashIncident();\
    sim.alertShown = true;\
  \}\
\}\
\
function flashIncident()\{\
  const c = ui.simCanvas.getContext('2d');\
  c.save(); c.globalAlpha = 0.35; c.fillStyle = '#ffd7d7';\
  c.fillRect(0,0,ui.simCanvas.width, ui.simCanvas.height);\
  c.restore();\
  setTimeout(()=>drawTank(sim.progress, Number(ui.pHVal.textContent), sim.cfg.volume_L, sim.T_C, true), 120);\
\}\
\
function drawTank(progress, pH, V, T, skipLiquid=false)\{\
  const ctx = ui.simCanvas.getContext('2d');\
  const W = ui.simCanvas.width, H = ui.simCanvas.height;\
  ctx.clearRect(0,0,W,H);\
\
  ctx.fillStyle = '#0b1020';\
  ctx.fillRect(40, 20, W-80, H-60);\
\
  const frac = clamp(V / 0.3, 0.33, 1.0);\
  const waterHeight = (H-80) * frac;\
  const yTop = H-40 - waterHeight;\
\
  const color = pHColor(pH);\
  if (!skipLiquid)\{\
    ctx.fillStyle = color;\
    ctx.fillRect(42, yTop, W-84, waterHeight);\
  \}\
\
  ctx.strokeStyle = '#1f2937'; ctx.lineWidth = 1;\
  for (let i=0;i<=3;i++)\{\
    const y = H-40 - (H-80)*(i/3);\
    ctx.beginPath(); ctx.moveTo(W-40, y); ctx.lineTo(W-60, y); ctx.stroke();\
    ctx.fillStyle = '#9ca3af'; ctx.font = '12px sans-serif'; ctx.textAlign = 'right';\
    ctx.fillText(`$\{(i+1)*100\} mL`, W-68, y-4);\
  \}\
\
  const x = 80 + (W-160) * (0.2 + 0.6 * Math.sin(performance.now()/1000));\
  const y = yTop - 8 + 4 * Math.sin(performance.now()/600);\
  ctx.fillStyle = '#c9d1d9';\
  const size = sim && sim.cfg.shape==='sheet' ? 16 : 12;\
  ctx.beginPath();\
  ctx.roundRect ? ctx.roundRect(x, y, size, size, 3) : ctx.rect(x, y, size, size);\
  ctx.fill();\
\
  if (pH >= 10) \{\
    ctx.strokeStyle = '#ff6b9a'; ctx.lineWidth = 2;\
    ctx.strokeRect(x-3, y-3, size+6, size+6);\
  \}\
\}\
\
function pHColor(pH)\{\
  const base = \{ r:220,g:230,b:255 \};\
  const pink1 = \{ r:255,g:201,b:218 \};\
  const pink2 = \{ r:255,g:143,b:177 \};\
  if (pH < 8.2) return `rgb($\{base.r\},$\{base.g\},$\{base.b\})`;\
  if (pH < 10) \{\
    const t = (pH - 8.2) / (10 - 8.2);\
    const r = Math.round(base.r + t*(pink1.r-base.r));\
    const g = Math.round(base.g + t*(pink1.g-base.g));\
    const b = Math.round(base.b + t*(pink1.b-base.b));\
    return `rgb($\{r\},$\{g\},$\{b\})`;\
  \}\
  const t = clamp((pH - 10)/4, 0, 1);\
  const r = Math.round(pink1.r + t*(pink2.r - pink1.r));\
  const g = Math.round(pink1.g + t*(pink2.g - pink1.g));\
  const b = Math.round(pink1.b + t*(pink2.b - pink1.b));\
  return `rgb($\{r\},$\{g\},$\{b\})`;\
\}\
\
// ====== Bong b\'f3ng ======\
let bubbles = [];\
function maybeBubbles()\{\
  const ctx = ui.simCanvas.getContext('2d');\
  const W = ui.simCanvas.width, H = ui.simCanvas.height;\
  const intensity = sim ? (sim.progress * 50) : 0;\
  const count = Math.floor(intensity * Math.random());\
  for (let i=0;i<count;i++)\{\
    bubbles.push(\{ x:60+Math.random()*(W-140), y:H-60-Math.random()*10, r:2+Math.random()*2, vy:-(0.6+Math.random()*0.8), alpha:0.6+Math.random()*0.3 \});\
  \}\
  bubbles = bubbles.filter(b=>b.y>30);\
  ctx.save();\
  for (const b of bubbles)\{\
    ctx.globalAlpha = b.alpha; ctx.strokeStyle = 'white';\
    ctx.beginPath(); ctx.arc(b.x, b.y, b.r, 0, Math.PI*2); ctx.stroke();\
    b.y += b.vy;\
  \}\
  ctx.restore();\
\}\
\
// ====== \uc0\u272 \u7891  th\u7883  \u273 \u417 n gi\u7843 n ======\
function clearCharts()\{\
  ['chartPH','chartT','chartH2'].forEach(id=>\{\
    const c = $(`#$\{id\}`).getContext('2d');\
    c.clearRect(0,0,c.canvas.width,c.canvas.height);\
    drawAxis(c, id);\
  \});\
  if (sim) sim.hist = \{ t:[], pH:[], T:[], H2_mL:[] \};\
\}\
function pushHist(t,pH,T,H2_mL)\{ sim.hist.t.push(t); sim.hist.pH.push(pH); sim.hist.T.push(T); sim.hist.H2_mL.push(H2_mL); \}\
function drawCharts()\{\
  drawLine($('#chartPH').getContext('2d'), sim.hist.t, sim.hist.pH, 0, 14, '#60a5fa', 'pH');\
  drawLine($('#chartT').getContext('2d'), sim.hist.t, sim.hist.T, sim.cfg.T0_C, Math.max(sim.cfg.T0_C+60, sim.T_C+5), '#34d399', '\'b0C');\
  drawLine($('#chartH2').getContext('2d'), sim.hist.t, sim.hist.H2_mL, 0, Math.max(12, (sim.nH2_total*22.4*1000)+2), '#f472b6', 'mL');\
\}\
function drawAxis(ctx, id)\{\
  const W = ctx.canvas.width, H = ctx.canvas.height;\
  ctx.fillStyle = '#0b1020'; ctx.fillRect(0,0,W,H);\
  ctx.strokeStyle = '#1f2937'; ctx.lineWidth = 1;\
  ctx.strokeRect(34, 12, W-44, H-34);\
  ctx.fillStyle = '#9ca3af'; ctx.font = '12px sans-serif';\
  const title = id==='chartPH' ? 'pH(t)' : id==='chartT' ? 'T(t)' : 'V_H2(t)'; ctx.fillText(title, 10, 16);\
\}\
function drawLine(ctx, tArr, yArr, yMin, yMax, color, unit)\{\
  drawAxis(ctx, ctx.canvas.id);\
  if (tArr.length < 2) return;\
  const W = ctx.canvas.width, H = ctx.canvas.height;\
  const x0=34, y0=12, w=W-44, h=H-34;\
  ctx.fillStyle = '#6b7280'; ctx.font = '11px sans-serif';\
  for (let i=0;i<=4;i++)\{ const x=x0+(i/4)*w; ctx.fillText((i*(tArr[tArr.length-1]/4)).toFixed(1)+'s', x-8, H-8); \}\
  for (let i=0;i<=4;i++)\{ const y=y0+(i/4)*h; const val=yMax-(i/4)*(yMax-yMin); ctx.fillText(val.toFixed(1), 4, y+4); \}\
  ctx.strokeStyle = color; ctx.lineWidth = 2; ctx.beginPath();\
  const tMax = tArr[tArr.length-1];\
  for (let i=0;i<tArr.length;i++)\{\
    const tx = tArr[i]/tMax; const ty=(yArr[i]-yMin)/(yMax-yMin);\
    const x=x0+clamp(tx,0,1)*w; const y=y0+(1-clamp(ty,0,1))*h;\
    if (i===0) ctx.moveTo(x,y); else ctx.lineTo(x,y);\
  \}\
  ctx.stroke();\
\}\
\
// ====== Xu\uc0\u7845 t CSV ======\
function exportCSV()\{\
  if (!sim || !sim.hist.t.length) \{ log('Ch\uc0\u432 a c\'f3 d\u7919  li\u7879 u \u273 \u7875  xu\u7845 t.'); return; \}\
  let csv = 't(s),pH,T(\'b0C),H2(mL)\\n';\
  for (let i=0;i<sim.hist.t.length;i++)\{\
    csv += `$\{sim.hist.t[i].toFixed(2)\},$\{sim.hist.pH[i].toFixed(3)\},$\{sim.hist.T[i].toFixed(2)\},$\{sim.hist.H2_mL[i].toFixed(2)\}\\n`;\
  \}\
  const blob = new Blob([csv], \{ type: 'text/csv;charset=utf-8;' \});\
  const url = URL.createObjectURL(blob);\
  const a = document.createElement('a');\
  a.href = url; a.download = 'Na_water_sim_online.csv';\
  document.body.appendChild(a); a.click(); document.body.removeChild(a);\
  URL.revokeObjectURL(url);\
  log('\uc0\u272 \'e3 xu\u7845 t CSV.');\
\}\
\
// ====== S\uc0\u7921  ki\u7879 n ======\
ui.massNa.addEventListener('input', e => \{ ui.massNaVal.textContent = e.target.value; \});\
ui.tempInit.addEventListener('input', e => \{ ui.tempInitVal.textContent = e.target.value; \});\
ui.startBtn.addEventListener('click', start);\
ui.pauseBtn.addEventListener('click', pause);\
ui.resumeBtn.addEventListener('click', resume);\
ui.resetBtn.addEventListener('click', reset);\
ui.exportBtn.addEventListener('click', exportCSV);\
\
// Kh\uc0\u7903 i t\u7841 o\
initSim();\
log('S\uc0\u7861 n s\'e0ng. \u272 i\u7873 u ch\u7881 nh tham s\u7889  r\u7891 i b\u7845 m \'93Th\u7843  Na\'94.');\
\
// Polyfill roundRect\
CanvasRenderingContext2D.prototype.roundRect = CanvasRenderingContext2D.prototype.roundRect || function (x, y, w, h, r) \{\
  if (w < 2*r) r = w/2; if (h < 2*r) r = h/2;\
  this.beginPath();\
  this.moveTo(x+r, y);\
  this.arcTo(x+w, y, x+w, y+h, r);\
  this.arcTo(x+w, y+h, x, y+h, r);\
  this.arcTo(x, y+h, x, y, r);\
  this.arcTo(x, y, x+w, y, r);\
  this.closePath();\
  return this;\
\};}