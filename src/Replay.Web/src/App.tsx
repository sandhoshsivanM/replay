import { useEffect, useState, type FormEvent } from 'react';
import { HubConnectionBuilder } from '@microsoft/signalr';

type ScenarioId = 'idempotency' | 'rabbit' | 'database' | 'backpressure';
type Result = Record<string, string | number | boolean>;
type Sample = { scenario: ScenarioId; improved: boolean; recordedAt: string; result: Result };
type RabbitStatus = { connected: boolean; eventsReady: number; deadLettersReady: number };
const api = import.meta.env.VITE_API_URL ?? '';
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
  const [authenticated, setAuthenticated] = useState(false);
  const [sessionReady, setSessionReady] = useState(false);
  const [demoPassword, setDemoPassword] = useState('');
  const [loginError, setLoginError] = useState('');
  const [rabbitStatus, setRabbitStatus] = useState<RabbitStatus | null>(null);
  const [samples, setSamples] = useState<Sample[]>(() => { try { return JSON.parse(sessionStorage.getItem('replay-samples') ?? '[]') as Sample[]; } catch { return []; } });
  const [key, setKey] = useState('checkout-7f2a');
  const [requestCount, setRequestCount] = useState(30);
  const push = (line: string) => setLogs(x => [`${new Date().toLocaleTimeString()}  ${line}`, ...x].slice(0, 8));
  const call = async (path: string, body?: object) => { const r = await fetch(`${api}${path}`, { method: body ? 'POST' : 'GET', credentials: 'include', headers: body ? { 'Content-Type': 'application/json' } : {}, body: body ? JSON.stringify(body) : undefined }); if (!r.ok) throw new Error(await r.text()); return r.status === 204 ? undefined : r.json(); };
  useEffect(() => { let alive = true; call('/api/session').then((s: { authenticated: boolean }) => alive && setAuthenticated(s.authenticated)).catch(() => {}).finally(() => alive && setSessionReady(true)); return () => { alive = false; }; }, []);
  useEffect(() => { let alive = true; call('/health').then(() => alive && setHealth('online')).catch(() => alive && setHealth('offline')); if (!authenticated) return () => { alive = false; }; const c = new HubConnectionBuilder().withUrl(`${api}/events`).withAutomaticReconnect().build(); c.on('scenario', (e: { type: string; messagesProcessed?: number; messagesRedelivered?: number }) => push(e.type === 'rabbit-redelivery' ? `Broker dead-lettered a failed retry (${e.messagesRedelivered ?? 0} events).` : `Consumer acknowledged a message (${e.messagesProcessed ?? 0} processed).`)); c.start().catch(() => {}); return () => { alive = false; void c.stop(); }; }, [authenticated]);
  async function login(event: FormEvent) { event.preventDefault(); setLoginError(''); try { await call('/api/session', { password: demoPassword }); setAuthenticated(true); setDemoPassword(''); } catch { setLoginError('Access code was not accepted.'); } }
  async function logout() { await fetch(`${api}/api/session`, { method: 'DELETE', credentials: 'include' }).catch(() => {}); setAuthenticated(false); }
  useEffect(() => { if (active !== 'rabbit' || !authenticated) return; let alive = true; call('/api/rabbit/status').then((status: RabbitStatus) => alive && setRabbitStatus(status)).catch(() => alive && setRabbitStatus(null)); return () => { alive = false; }; }, [active, authenticated]);
  async function run() { setBusy(true); setResult(null); try {
    let data: Result;
    if (active === 'idempotency') { await call('/api/idempotency/mode', { enabled: fixed }); data = await call('/api/idempotency/charge', { key, amountCents: 1250 }); push(`${fixed ? 'Protected' : 'Unprotected'} request applied. Ledger effects: ${data.committedEffects}.`); }
    else if (active === 'rabbit') { await call('/api/rabbit/mode', { enabled: !fixed }); data = fixed ? await call('/api/rabbit/replay', {}) : await call('/api/rabbit/publish', { count: 1 }); push(fixed ? `Replayed ${data.replayed} dead-lettered messages.` : `Published ${data.published} synthetic message. Consumer failure injected.`); }
    else if (active === 'database') { await call('/api/database/mode', { enabled: fixed }); data = await call('/api/database/run', { search: 'order-019' }); push(`Query completed in ${Number(data.elapsedMs).toFixed(1)} ms.`); }
    else { await call('/api/backpressure/mode', { enabled: fixed }); data = await call('/api/backpressure/run', { requests: requestCount, concurrency: 4 }); push(`Load run: ${data.accepted} accepted, ${data.rejected} rejected.`); }
    if (active === 'rabbit') {
      const deadline = Date.now() + 5000;
      while (Date.now() < deadline) {
        let status: RabbitStatus;
        try { status = await call('/api/rabbit/status'); }
        catch { setRabbitStatus(null); break; }
        setRabbitStatus(status);
        if (!status.connected || (!fixed && status.deadLettersReady > 0) || (fixed && status.eventsReady === 0 && status.deadLettersReady === 0)) break;
        await new Promise(resolve => window.setTimeout(resolve, 250));
      }
    }
    setResult(data); const sample: Sample = { scenario: active, improved: fixed, recordedAt: new Date().toISOString(), result: data }; setSamples(previous => { const next = [...previous, sample].slice(-80); sessionStorage.setItem('replay-samples', JSON.stringify(next)); return next; });
  } catch (e) { push(`Request failed: ${e instanceof Error ? e.message : String(e)}`); } finally { setBusy(false); } }
  async function reset() { try { const d = await call('/api/reset', {}); setFixed(false); setResult(d); setSamples([]); sessionStorage.removeItem('replay-samples'); push('Lab state reset.'); } catch (e) { push(`Reset failed: ${e instanceof Error ? e.message : String(e)}`); } }
  const selected = scenarios.find(s => s.id === active)!;
  if (!sessionReady) return <div className="login-shell"><div className="login-card"><span className="brand-mark">R</span><h1>REPLAY</h1><p>Connecting to the learning lab…</p></div></div>;
  if (!authenticated) return <div className="login-shell"><form className="login-card" onSubmit={login}><span className="brand-mark">R</span><div className="eyebrow">RESTRICTED DEMO</div><h1>Enter the lab</h1><p>This shared demo is protected by an access code. Ask the project owner for access.</p><label className="field-label" htmlFor="demo-password">ACCESS CODE</label><input id="demo-password" type="password" autoComplete="current-password" value={demoPassword} onChange={e => setDemoPassword(e.target.value)} required/><button className="run-btn" type="submit">Continue <span>↗</span></button>{loginError && <p role="alert" className="login-error">{loginError}</p>}</form></div>;
  return <div className="shell"><aside className="rail"><div className="brand"><span className="brand-mark">R</span><span>REPLAY<small>FAILURE LAB</small></span></div><div className="rail-label">SCENARIOS</div><nav aria-label="Scenarios">{scenarios.map(s => <button key={s.id} className={`nav-item ${active === s.id ? 'selected' : ''}`} aria-current={active === s.id ? 'page' : undefined} onClick={() => { setActive(s.id); setFixed(false); setResult(null); }}><span>{s.number}</span>{s.title}</button>)}</nav><div className="rail-bottom"><div className={`status-dot ${health}`}></div><span>API {health}</span><button className="reset" onClick={reset}>↻ Reset lab</button></div></aside>
    <main><header><div><div className="eyebrow">LEARNING ENVIRONMENT <span> / </span> SCENARIO {selected.number}</div><h1>{selected.title}</h1></div><div className="header-right"><span className="local"><i/> RESTRICTED DEMO</span><button className="icon-btn" title="Reset lab" aria-label="Reset lab" onClick={reset}>↻</button><button className="icon-btn" title="Sign out" aria-label="Sign out" onClick={logout}>⇥</button></div></header>
      <div className="content"><section className="intro"><div><span className="tag">{selected.tag}</span><p>{selected.description}</p></div><div className="stepper"><span className="step active">01 <small>INJECT</small></span><b>—</b><span className="step">02 <small>OBSERVE</small></span><b>—</b><span className="step">03 <small>IMPROVE</small></span></div></section>
      <div className="columns"><section className="panel experiment"><div className="panel-heading"><div><span className="eyebrow">EXPERIMENT CONTROL</span><h2>Run the workload</h2></div><span className="spark">✳</span></div>
       {active === 'idempotency' && <><div className="explain"><b>Same key, two attempts.</b><br/>Retry a synthetic charge to observe whether both requests create ledger effects.</div><label className="field-label" htmlFor="idempotency-key">IDEMPOTENCY KEY</label><input id="idempotency-key" value={key} onChange={e => setKey(e.target.value)} maxLength={100}/><div className="toggle-row"><div><b>Idempotency guard</b><small>{fixed ? 'Repeated keys are recognized' : 'Failure mode: every retry is applied'}</small></div><button className={`toggle ${fixed ? 'on' : ''}`} onClick={() => setFixed(!fixed)} aria-pressed={fixed} aria-label="Toggle idempotency guard"><span/></button></div></>}
       {active === 'rabbit' && <><div className="explain"><b>Break the consumer, then recover.</b><br/>The failed delivery is requeued once, then dead-lettered. Restore the consumer and run again to replay dead letters.</div><div className="toggle-row"><div><b>Consumer recovered</b><small>{fixed ? 'Healthy: replay available' : 'Failure mode: one retry before dead-letter'}</small></div><button className={`toggle ${fixed ? 'on' : ''}`} onClick={() => setFixed(!fixed)} aria-pressed={fixed} aria-label="Toggle consumer"><span/></button></div></>}
       {active === 'database' && <><div className="explain"><b>Same lookup, with or without an index.</b><br/>Run a prefix search over the generated records, then add a PostgreSQL pattern index and compare.</div><div className="toggle-row"><div><b>Reference index</b><small>{fixed ? 'text_pattern_ops index enabled' : 'Failure mode: index unavailable'}</small></div><button className={`toggle ${fixed ? 'on' : ''}`} onClick={() => setFixed(!fixed)} aria-pressed={fixed} aria-label="Toggle database index"><span/></button></div></>}
       {active === 'backpressure' && <><div className="explain"><b>Send a bounded burst.</b><br/>The lab caps each run at 200 synthetic requests and 32 concurrent tasks.</div><label className="field-label" htmlFor="request-count">REQUESTS <strong>{requestCount}</strong></label><input id="request-count" type="range" min="10" max="200" step="10" value={requestCount} onChange={e => setRequestCount(Number(e.target.value))}/><div className="toggle-row"><div><b>Enable backpressure</b><small>{fixed ? 'Reject excess work immediately' : 'Failure mode: queue all work'}</small></div><button className={`toggle ${fixed ? 'on' : ''}`} onClick={() => setFixed(!fixed)} aria-pressed={fixed} aria-label="Toggle backpressure"><span/></button></div></>}
       <button className="run-btn" disabled={busy || health === 'offline'} onClick={run}>{busy ? 'Running…' : '▶  Run experiment'}<span>↗</span></button><div className="safe-note"><span>◇</span> Synthetic workloads only. This restricted demo shares one lab state among authorized visitors.</div></section>
        <section className="panel observe"><div className="panel-heading"><div><span className="eyebrow">LIVE TELEMETRY</span><h2>What happened</h2></div><span className="live"><i/> LIVE</span></div><div className="telemetry-grid"><Metric label="API STATUS" value={health === 'online' ? 'Healthy' : health === 'offline' ? 'Offline' : '…'} color={health === 'online' ? 'green' : 'amber'}/><Metric label="LAST RUN" value={result ? 'Complete' : 'Waiting'} color="blue"/></div>{active === 'rabbit' && <div className="telemetry-grid broker-metrics"><Metric label="EVENTS READY" value={rabbitStatus?.connected ? String(rabbitStatus.eventsReady) : '…'} color="blue"/><Metric label="DEAD LETTERS READY" value={rabbitStatus?.connected ? String(rabbitStatus.deadLettersReady) : '…'} color={rabbitStatus?.deadLettersReady ? 'amber' : 'green'}/></div>}
       {result ? <div className="result"><div className="result-title">RUN RESULT</div>{Object.entries(result).map(([k,v]) => <div className="result-row" key={k}><span>{humanize(k)}</span><b>{typeof v === 'number' ? Number.isInteger(v) ? v : `${v.toFixed(2)} ms` : String(v)}</b></div>)}</div> : <div className="empty"><div className="pulse">⌁</div><b>No experiment run yet</b><span>Run the workload to see its outcome and measurements.</span></div>}
       <Comparison scenario={active} samples={samples}/>
       <div className="trace" role="log" aria-live="polite"><div className="trace-heading"><span>EVENT STREAM</span><span>RECENT</span></div>{logs.slice(0,4).map((l,i)=><div className="logline" key={`${l}-${i}`}><i className={i===0?'bright':''}/>{l}</div>)}</div></section></div>
      <footer><span>REPLAY <b>·</b> Break systems before production does.</span><span>Open source learning lab <b>·</b> v1.0</span></footer></div></main></div>;
}
function Metric({label,value,color}:{label:string;value:string;color:string}) { return <div className="metric"><span>{label}</span><b className={color}>{value}</b></div>; }
function Comparison({scenario,samples}:{scenario:ScenarioId;samples:Sample[]}) {
  const runs = samples.filter(x => x.scenario === scenario);
  const baseline = runs.filter(x => !x.improved); const improved = runs.filter(x => x.improved);
  const value = (list:Sample[]) => {
    if (!list.length) return '—';
    if (scenario === 'database' || scenario === 'backpressure') { const vals = list.map(x => Number(x.result.elapsedMs)).filter(Number.isFinite); return vals.length ? `${(vals.reduce((a,b)=>a+b,0)/vals.length).toFixed(2)} ms avg · ${vals.length} runs` : '—'; }
    if (scenario === 'idempotency') return `${list.filter(x => x.result.duplicateRequest === true).length} duplicate effects suppressed · ${list.length} requests`;
    return list[0]?.improved ? `${list.reduce((a,x)=>a+Number(x.result.replayed ?? 0),0)} replayed · ${list.length} recovery runs` : `${list.reduce((a,x)=>a+Number(x.result.published ?? 0),0)} published · ${list.length} failure runs`;
  };
  const mean = (list:Sample[]) => { const vals = list.map(x => Number(x.result.elapsedMs)).filter(Number.isFinite); return vals.length ? vals.reduce((a,b)=>a+b,0)/vals.length : null; };
  const before = mean(baseline); const after = mean(improved);
  const change = before !== null && after !== null && before > 0 ? `${((after-before)/before*100).toFixed(1)}% elapsed-time change` : null;
  const exportRuns = () => { const blob = new Blob([JSON.stringify(runs, null, 2)], { type: 'application/json' }); const url = URL.createObjectURL(blob); const link = document.createElement('a'); link.href = url; link.download = `replay-${scenario}-samples.json`; link.click(); window.setTimeout(() => URL.revokeObjectURL(url), 1000); };
  return <div className="result comparison"><div className="compare-heading"><div className="result-title">SESSION COMPARISON</div>{runs.length > 0 && <button onClick={exportRuns}>Export JSON</button>}</div><div className="result-row"><span>Baseline · {scenario}</span><b>{value(baseline)}</b></div><div className="result-row"><span>Mitigated · {scenario}</span><b>{value(improved)}</b></div>{change && <div className="result-row"><span>Mitigated vs baseline</span><b>{change}</b></div>}<small>Measurements and run conditions stay in this browser session. Repeat each condition with the same workload; recorded timings are local observations, not a performance guarantee.</small></div>;
}
function humanize(s:string) { return s.replace(/([A-Z])/g,' $1').replace(/^./,x=>x.toUpperCase()).replace(/Ms$/, 'duration'); }
