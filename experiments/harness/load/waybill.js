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
import { SharedArray } from 'k6/data';
import { Counter } from 'k6/metrics';

const plan = JSON.parse(open('./plan.json'));

const rows = (name) =>
  open(`./pools/${name}.csv`)
    .split('\n')
    .filter((line) => line.length > 0);

const trackingNumbers = new SharedArray('tracking-numbers', () => rows('tracking-numbers'));
const shipments = new SharedArray('shipments', () => rows('shipments'));
const awaitingPickup = new SharedArray('awaiting-pickup', () =>
  rows('awaiting-pickup').map((row) => row.split(',')),
);
const inTransit = new SharedArray('in-transit', () => rows('in-transit'));

// The bookable slots of each delivery area; index 0 is unused, areas are numbered from 1.
const slotsByArea = new SharedArray('slots', () => {
  const areas = Array.from({ length: 21 }, () => []);
  for (const row of rows('slots')) {
    const [id, area] = row.split(',');
    areas[Number(area)].push(id);
  }
  return areas;
});

// Senders, weighted roughly by city size as in the data generator; recipients abroad at 8 %.
const domestic = [
  ['Zagreb', '10000', 30], ['Split', '21000', 10], ['Rijeka', '51000', 8], ['Osijek', '31000', 6],
  ['Zadar', '23000', 5], ['Pula', '52100', 4], ['Slavonski Brod', '35000', 3], ['Karlovac', '47000', 3],
  ['Varaždin', '42000', 3], ['Šibenik', '22000', 3], ['Sisak', '44000', 3], ['Dubrovnik', '20000', 3],
  ['Bjelovar', '43000', 2], ['Koprivnica', '48000', 2], ['Čakovec', '40000', 2], ['Vukovar', '32000', 2],
  ['Požega', '34000', 2], ['Virovitica', '33000', 2], ['Krapina', '49000', 2], ['Gospić', '53000', 1],
].flatMap(([city, postalCode, weight]) => Array(weight).fill({ city, postalCode, country: 'HR' }));
const abroad = [
  ['Berlin', '10117', 'DE'], ['München', '80331', 'DE'], ['Hamburg', '20095', 'DE'], ['Milano', '20121', 'IT'],
  ['Roma', '00184', 'IT'], ['Trieste', '34121', 'IT'], ['Paris', '75001', 'FR'], ['Lyon', '69001', 'FR'],
  ['Madrid', '28001', 'ES'], ['Barcelona', '08001', 'ES'],
].map(([city, postalCode, country]) => ({ city, postalCode, country }));
const serviceLevels = [
  ...Array(5).fill('Economy'), ...Array(11).fill('Standard'), ...Array(4).fill('Express'),
];

// The delivery area of a postal code, as the domain derives it from the postal district.
const areaOf = (postalCode) => (Number(postalCode.slice(0, 2)) % 20) + 1;

const senderPlace = (n) => domestic[(n * 37) % domestic.length];
const recipientPlace = (n) =>
  n % 100 < 8 ? abroad[Math.floor(n / 100) % abroad.length] : domestic[(n * 53 + 11) % domestic.length];

const parcels = (n) => {
  const count = n % 100 < 75 ? 1 : n % 100 < 93 ? 2 : 3;
  return Array.from({ length: count }, (_, i) => ({
    weightKg: 0.5 + ((n + i) % 6) * 0.5,
    lengthCm: 30,
    widthCm: 20,
    heightCm: 10 + ((n + i) % 3) * 5,
  }));
};

const party = (role, n, place) => ({
  name: `${role} ${n}`,
  email: `${role.toLowerCase()}${n}@example.com`,
  phone: `+38591${String(n % 10000000).padStart(7, '0')}`,
  address: { street: `Ulica ${(n % 200) + 1}`, city: place.city, postalCode: place.postalCode, country: place.country },
});

const json = { 'Content-Type': 'application/json' };
const params = (operation, headers) => ({
  headers,
  tags: { name: operation },
  timeout: `${plan.requestTimeoutSeconds}s`,
  responseType: 'none',
});

const requests = {
  O1: (n) => http.get(`${plan.baseUrl}/api/tracking/${trackingNumbers[n % trackingNumbers.length]}`, params('O1')),
  O2: (n) => http.get(`${plan.baseUrl}/api/shipments/${shipments[n % shipments.length]}`, params('O2')),
  O3: (n) => {
    const sender = senderPlace(n);
    const slots = slotsByArea[areaOf(sender.postalCode)];
    const body = {
      sender: party('Sender', n, sender),
      recipient: party('Recipient', n, recipientPlace(n)),
      parcels: parcels(n),
      serviceLevel: serviceLevels[n % serviceLevels.length],
      pickupSlotId: slots[n % slots.length],
    };
    return http.post(`${plan.baseUrl}/api/shipments`, JSON.stringify(body), params('O3', json));
  },
  O4: (n) => {
    const [shipmentId] = awaitingPickup[awaitingPickup.length - 1 - n];
    return http.post(`${plan.baseUrl}/api/shipments/${shipmentId}/cancel`, null, params('O4'));
  },
  O5: (n) => {
    const from = senderPlace(n);
    const to = recipientPlace(n);
    const body = {
      from: { postalCode: from.postalCode, country: from.country },
      to: { postalCode: to.postalCode, country: to.country },
      serviceLevel: serviceLevels[n % serviceLevels.length],
      parcels: parcels(n),
    };
    return http.post(`${plan.baseUrl}/api/pricing/quotes`, JSON.stringify(body), params('O5', json));
  },
  O9: (n) => {
    const [shipmentId, courierId] = awaitingPickup[n];
    return http.post(
      `${plan.baseUrl}/api/delivery/shipments/${shipmentId}/pickup`,
      JSON.stringify({ courierId }),
      params('O9', json),
    );
  },
  O10: (n) => {
    // 85 % delivered, the rest a failed attempt, as in the data set's history.
    const body =
      n % 100 < 85
        ? { outcome: 'Delivered', receivedBy: n % 10 === 0 ? 'Reception' : `Recipient ${n}`, reason: null }
        : { outcome: 'Failed', receivedBy: null, reason: 'Nobody at home' };
    return http.post(
      `${plan.baseUrl}/api/delivery/shipments/${inTransit[n]}/attempts`,
      JSON.stringify(body),
      params('O10', json),
    );
  },
};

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
