// The probes of a cut-over (preregistration §7.4), run by k6 beside the system while a module is extracted: a constant rate, the
// extracted module's operations in turn. The harness writes plan.json, stops k6 after the cut-over, and computes the downtime.

import exec from 'k6/execution';
import { Trend } from 'k6/metrics';
import { requests } from './operations.js';

const plan = JSON.parse(open('./plan.json'));

// How long the client waited, with the name resolution and the connection, which k6's own http_req_duration leaves out.
const probe = new Trend('waybill_probe', true);

export const options = {
  discardResponseBodies: true,
  // While the gateway is stopped its name does not resolve, and afterwards it may have another address.
  dns: { ttl: '0' },
  // Another container may get the old address of the gateway: a connection kept open to it would go on failing.
  noConnectionReuse: true,
  scenarios: {
    probes: {
      executor: 'constant-arrival-rate',
      rate: plan.rate,
      timeUnit: '1s',
      duration: `${plan.mostSeconds}s`,
      preAllocatedVUs: plan.users,
      maxVUs: plan.users,
      gracefulStop: '0s',
    },
  },
};

export default function () {
  const position = exec.scenario.iterationInTest;
  const operation = plan.operations[position % plan.operations.length];
  const started = Date.now();
  const response = requests[operation](Math.floor(position / plan.operations.length));
  probe.add(Date.now() - started, { operation, answer: String(response.status), started: String(started) });
}
