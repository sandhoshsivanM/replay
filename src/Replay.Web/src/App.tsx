import { useEffect, useState } from 'react';
import { HubConnectionBuilder } from '@microsoft/signalr';

type ScenarioId = 'idempotency' | 'rabbit' | 'database' | 'backpressure';
type Result = Record<string, string | number | boolean>;
const api = import.meta.env.VITE_API_URL ?? 'http://localhost:5080';
const scenarios: { id: ScenarioId; number: string; title: string; description: string; tag: string }[] = [
  { id: 'idempotency', number: '01', title: 'Duplicate charges', description: 'A retried request can apply the same financial effect twice.', tag: 'DATA INTEGRITY' },
  { id: 'rabbit', number: '02', title: 'Consumer failure', description: 'A failing worker rejects delivery and the broker redelivers.', tag: 'MESSAGING' },
  { id: 'database', number: '03', title: 'Query bottleneck', description: 'Compare an unselective lookup with a prefix query and index.', tag: 'DATABASE' },
  { id: 'backpressure', number: '04', title: 'Traffic overload', description: 'Bound concurrency and see excess requests rejected early.', tag: 'CAPACITY' },
];
export default function App() {
  const [active, setActive] = useState<ScenarioId>('idempotency');
  const [fixed, setFixed] = useState(false);
  const [logs, setLogs] = useState<string[]>(['Lab ready. Workloads use synthetic data.']);
  const [result, setResult] = useState<Result | null>(null);
  const [busy, setBusy] = useState(false);
  const [health, setHealth] = useState('connecting');
  const [key, setKey] = useState('checkout-7f2a');
  const [requestCount, setRequestCount] = useState(30);
  const push = (line: string) => setLogs(x => [`${new Date().toLocaleTimeString()}  ${line}`, ...x].slice(0, 8));
  const call = async (path: string, body?: object) => { const r = await fetch(`${api}${path}`, { method: body ? 'POST' : 'GET', headers: body ? { 'Content-Type': 'application/json' } : {}, body: body ? JSON.stringify(body) : undefined }); if (!r.ok) throw new Error(await r.text()); return r.json(); };
  useEffect(() => { let alive = true; const checkHealth = () => { call('/health').then(() => alive && setHealth('online')).catch(() => alive && setHealth('offline')); }; checkHealth(); const poll = window.setInterval(checkHealth, 5000); const c = new HubConnectionBuilder().withUrl(`${api}/events`).withAutomaticReconnect().build(); c.on('scenario', (e: { type: string; MessagesProcessed?: number; MessagesRedelivered?: number }) => push(e.type === 'rabbit-redelivery' ? `Broker dead-lettered a failed retry (${e.MessagesRedelivered ?? 0} events).` : `Consumer acknowledged a message (${e.MessagesProcessed ?? 0} processed).`)); c.start().catch(() => {}); return () => { alive = false; window.clearInterval(poll); void c.stop(); }; }, []);
  async function run() { setBusy(true); setResult(null); try {
    let data: Result;
    if (active === 'idempotency') { await call('/api/idempotency/mode', { enabled: fixed }); data = await call('/api/idempotency/charge', { key, amountCents: 1250 }); push(`${fixed ? 'Protected' : 'Unprotected'} request applied. Ledger effects: ${data.committedEffects}.`); }
    else if (active === 'rabbit') { await call('/api/rabbit/mode', { enabled: !fixed }); data = await call('/api/rabbit/publish', { count: 1 }); push(`Published ${data.published} synthetic message. ${fixed ? 'Consumer recovery enabled.' : 'Consumer failure injected.'}`); }
    else if (active === 'database') { await call('/api/database/mode', { enabled: fixed }); data = await call('/api/database/run', { search: 'order-019' }); push(`Query completed in ${Number(data.elapsedMs).toFixed(1)} ms.`); }
    else { await call('/api/backpressure/mode', { enabled: fixed }); data = await call('/api/backpressure/run', { requests: requestCount, concurrency: 4 }); push(`Load run: ${data.accepted} accepted, ${data.rejected} rejected.`); }
    setResult(data);
  } catch (e) { push(`Request failed: ${e instanceof Error ? e.message : String(e)}`); } finally { setBusy(false); } }
  async function reset() { try { const d = await call('/api/reset', {}); setFixed(false); setResult(d); push('Lab state reset.'); } catch (e) { push(`Reset failed: ${e instanceof Error ? e.message : String(e)}`); } }
  const selected = scenarios.find(s => s.id === active)!;
  return <div className="shell"><aside className="rail"><div className="brand"><span className="brand-mark">R</span><span>REPLAY<small>FAILURE LAB</small></span></div><div className="rail-label">SCENARIOS</div><nav>{scenarios.map(s => <button key={s.id} className={`nav-item ${active === s.id ? 'selected' : ''}`} onClick={() => { setActive(s.id); setFixed(false); setResult(null); }}><span>{s.number}</span>{s.title}</button>)}</nav><div className="rail-bottom"><div className={`status-dot ${health}`}></div><span>API {health}</span><button className="reset" onClick={reset}>↻ Reset lab</button></div></aside>
    <main><header><div><div className="eyebrow">LEARNING ENVIRONMENT <span> / </span> SCENARIO {selected.number}</div><h1>{selected.title}</h1></div><div className="header-right"><span className="local"><i/> LOCAL SIMULATION</span><button className="icon-btn" title="Reset lab" onClick={reset}>↻</button></div></header>
      <div className="content"><section className="intro"><div><span className="tag">{selected.tag}</span><p>{selected.description}</p></div><div className="stepper"><span className="step active">01 <small>INJECT</small></span><b>—</b><span className="step">02 <small>OBSERVE</small></span><b>—</b><span className="step">03 <small>IMPROVE</small></span></div></section>
      <div className="columns"><section className="panel experiment"><div className="panel-heading"><div><span className="eyebrow">EXPERIMENT CONTROL</span><h2>Run the workload</h2></div><span className="spark">✳</span></div>
       {active === 'idempotency' && <><div className="explain"><b>Same key, two attempts.</b><br/>Retry a synthetic charge to observe whether both requests create ledger effects.</div><label className="field-label">IDEMPOTENCY KEY</label><input value={key} onChange={e => setKey(e.target.value)} maxLength={100}/><div className="toggle-row"><div><b>Idempotency guard</b><small>{fixed ? 'Repeated keys are recognized' : 'Failure mode: every retry is applied'}</small></div><button className={`toggle ${fixed ? 'on' : ''}`} onClick={() => setFixed(!fixed)} aria-label="Toggle idempotency guard"><span/></button></div></>}
       {active === 'rabbit' && <><div className="explain"><b>Break the consumer, then recover.</b><br/>Publish one synthetic event. Toggle to restore the consumer and publish again.</div><div className="toggle-row"><div><b>Consumer recovered</b><small>{fixed ? 'Healthy: messages are acknowledged' : 'Failure mode: messages are requeued'}</small></div><button className={`toggle ${fixed ? 'on' : ''}`} onClick={() => setFixed(!fixed)} aria-label="Toggle consumer"><span/></button></div></>}
       {active === 'database' && <><div className="explain"><b>Same lookup, with or without an index.</b><br/>Run a prefix search over the generated records, then add a PostgreSQL pattern index and compare.</div><div className="toggle-row"><div><b>Reference index</b><small>{fixed ? 'text_pattern_ops index enabled' : 'Failure mode: index unavailable'}</small></div><button className={`toggle ${fixed ? 'on' : ''}`} onClick={() => setFixed(!fixed)} aria-label="Toggle database index"><span/></button></div></>}
       {active === 'backpressure' && <><div className="explain"><b>Send a bounded burst.</b><br/>The lab caps each run at 200 synthetic requests and 32 concurrent tasks.</div><label className="field-label">REQUESTS <strong>{requestCount}</strong></label><input type="range" min="10" max="200" step="10" value={requestCount} onChange={e => setRequestCount(Number(e.target.value))}/><div className="toggle-row"><div><b>Enable backpressure</b><small>{fixed ? 'Reject excess work immediately' : 'Failure mode: queue all work'}</small></div><button className={`toggle ${fixed ? 'on' : ''}`} onClick={() => setFixed(!fixed)} aria-label="Toggle backpressure"><span/></button></div></>}
       <button className="run-btn" disabled={busy || health === 'offline'} onClick={run}>{busy ? 'Running…' : '▶  Run experiment'}<span>↗</span></button><div className="safe-note"><span>◇</span> Runs locally with synthetic data. No external systems are targeted.</div></section>
       <section className="panel observe"><div className="panel-heading"><div><span className="eyebrow">LIVE TELEMETRY</span><h2>What happened</h2></div><span className="live"><i/> LIVE</span></div><div className="telemetry-grid"><Metric label="API STATUS" value={health === 'online' ? 'Healthy' : health === 'offline' ? 'Offline' : '…'} color={health === 'online' ? 'green' : 'amber'}/><Metric label="LAST RUN" value={result ? 'Complete' : 'Waiting'} color="blue"/></div>
       {result ? <div className="result"><div className="result-title">RUN RESULT</div>{Object.entries(result).map(([k,v]) => <div className="result-row" key={k}><span>{humanize(k)}</span><b>{typeof v === 'number' ? Number.isInteger(v) ? v : `${v.toFixed(2)} ms` : String(v)}</b></div>)}</div> : <div className="empty"><div className="pulse">⌁</div><b>No experiment run yet</b><span>Run the workload to see its outcome and measurements.</span></div>}
       <div className="trace"><div className="trace-heading"><span>EVENT STREAM</span><span>RECENT</span></div>{logs.slice(0,4).map((l,i)=><div className="logline" key={`${l}-${i}`}><i className={i===0?'bright':''}/>{l}</div>)}</div></section></div>
      <footer><span>REPLAY <b>·</b> Break systems before production does.</span><span>Open source learning lab <b>·</b> v0.1</span></footer></div></main></div>;
}
function Metric({label,value,color}:{label:string;value:string;color:string}) { return <div className="metric"><span>{label}</span><b className={color}>{value}</b></div>; }
function humanize(s:string) { return s.replace(/([A-Z])/g,' $1').replace(/^./,x=>x.toUpperCase()).replace(/Ms$/, 'duration'); }
