// The workload of preregistration §5.2 and §5.3, run by k6 beside the stage, on its network. The harness writes plan.json and
// copies the pools next to this file; see README.md one folder up.
//
// Every request has a position in one sequence: the phase's offset plus k6's count of the phase's iterations. The position gives
// the operation, from the shuffled block of the mix, and the operation's own count, which picks the identifiers. An identifier that
// changes state is used once: confirmed pickups take the awaiting-pickup pool from its start, cancellations from its end.
//
// A fault scenario adds one more k6 scenario, which injects the fault at its time (see fault() below).

import http from 'k6/http';
import exec from 'k6/execution';
import { sleep } from 'k6';
import { Counter } from 'k6/metrics';
import { json, requests } from './operations.js';

const plan = JSON.parse(open('./plan.json'));

const phases = Object.fromEntries(plan.phases.map((phase) => [phase.name, phase]));

// Thresholds that always hold, only so that the summary reports every phase on its own. By the scenario, which is the phase:
// k6 does not give dropped iterations the scenario's own tags.
const perPhase = (metric, condition) =>
  Object.fromEntries(plan.phases.map((phase) => [`${metric}{scenario:${phase.name}}`, [condition]]));

// The fault's events, with k6's time stamps, in the per-request results: injected and removed, or kill-requested for FS3.
const faultEvents = new Counter('waybill_fault');

const faultProvider = { fs1: 'payments', fs2: 'notifications' };

// §5.3: FS1, the payment provider returns errors; FS2, the notification provider adds 2 s of latency and fails 50 %.
const faultBehaviour = {
  fs1: (normal) => ({ latencyMs: normal.latencyMs, failureRate: 1 }),
  fs2: (normal) => ({ latencyMs: normal.latencyMs + 2000, failureRate: 0.5 }),
};

const faultScenario = plan.fault
  ? {
      fault: {
        executor: 'per-vu-iterations',
        exec: 'fault',
        vus: 1,
        iterations: 1,
        startTime: `${plan.fault.startSeconds}s`,
        maxDuration: `${plan.fault.seconds + 30}s`,
        tags: { phase: 'fault', measured: 'false' },
      },
    }
  : {};

export const options = {
  discardResponseBodies: true,
  systemTags: ['status', 'method', 'name', 'scenario', 'expected_response', 'error_code'],
  summaryTrendStats: ['avg', 'min', 'med', 'p(95)', 'p(99)', 'max'],
  scenarios: {
    ...faultScenario,
    ...Object.fromEntries(
    plan.phases.map((phase) => [
      phase.name,
      {
        executor: 'constant-arrival-rate',
        exec: 'request',
        rate: phase.perMinute,
        timeUnit: '1m',
        duration: `${phase.seconds}s`,
        startTime: `${phase.startSeconds}s`,
        preAllocatedVUs: phase.readyUsers,
        maxVUs: phase.mostUsers,
        gracefulStop: `${plan.requestTimeoutSeconds}s`,
        tags: { phase: phase.name, measured: String(phase.measured) },
      },
    ]),
  ),
  },
  thresholds: {
    ...perPhase('http_reqs', 'count>=0'),
    ...perPhase('http_req_duration', 'p(95)>=0'),
    ...perPhase('http_req_failed', 'rate>=0'),
    ...perPhase('dropped_iterations', 'count>=0'),
  },
};

export function request() {
  const phase = phases[exec.scenario.name];
  if (exec.scenario.iterationInTest >= phase.positions) {
    // The next phase's positions start here: a request would reuse an identifier. The harness reserves too few.
    exec.test.abort(`${phase.name} ran past its ${phase.positions} positions`);
  }
  const position = phase.offset + exec.scenario.iterationInTest;
  const place = position % plan.blockSize;
  const operation = plan.block[place];
  const n = Math.floor(position / plan.blockSize) * plan.perMille[operation] + plan.rank[place];
  requests[operation](n);
}

// FS1 and FS2 change the mock provider's behaviour and reset it after the fault's length, so that their times are on the clock of
// the requests. FS3 asks the harness, which watches this output, to kill the process.
export function fault() {
  const kind = plan.fault.kind;
  if (kind === 'fs3') {
    faultEvents.add(1, { event: 'kill-requested' });
    console.log(plan.fault.killMarker);
    return;
  }

  const url = `${plan.fault.controlUrl}/control/${faultProvider[kind]}`;
  const control = { headers: json, tags: { name: 'control' }, responseType: 'text', timeout: '10s' };
  const expect = (response, step) => {
    if (response.status !== 200) {
      exec.test.abort(`${kind}: ${step} failed with ${response.status}`);
    }
    return response;
  };
  const normal = JSON.parse(expect(http.get(url, control), 'reading the provider').body);
  expect(http.put(url, JSON.stringify(faultBehaviour[kind](normal)), control), 'injecting');
  faultEvents.add(1, { event: 'injected' });
  sleep(plan.fault.seconds);
  expect(http.del(url, null, control), 'removing');
  faultEvents.add(1, { event: 'removed' });
}

export function handleSummary(data) {
  return { 'summary.json': JSON.stringify(data, null, 1) };
}
