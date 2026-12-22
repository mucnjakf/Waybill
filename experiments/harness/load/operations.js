// The requests of preregistration §3.2, shared by the workload (waybill.js) and the cut-over probes (cut-over.js). Each takes n, the
// operation's own count, which picks the identifiers from the pools. An identifier that changes state is used once: confirmed
// pickups take the awaiting-pickup pool from its start, cancellations from its end.

import http from 'k6/http';
import { SharedArray } from 'k6/data';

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

// The dates of the data set's pickup slots (PickupSlots in the data generator's settings).
const slotDates = Array.from({ length: 14 }, (_, day) => `2027-01-${String(4 + day).padStart(2, '0')}`);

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

export const json = { 'Content-Type': 'application/json' };
const params = (operation, headers) => ({
  headers,
  tags: { name: operation },
  timeout: `${plan.requestTimeoutSeconds}s`,
  responseType: 'none',
});

export const requests = {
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
  O6: () => http.get(`${plan.baseUrl}/api/pricing/tariffs`, params('O6')),
  O7: (n) => http.get(`${plan.baseUrl}/api/billing/payments/${inTransit[n % inTransit.length]}`, params('O7')),
  O8: (n) =>
    http.get(
      `${plan.baseUrl}/api/delivery/pickup-slots?postalCode=${senderPlace(n).postalCode}&date=${slotDates[n % slotDates.length]}`,
      params('O8'),
    ),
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
  O11: (n) => http.get(`${plan.baseUrl}/api/notifications?shipmentId=${inTransit[n % inTransit.length]}`, params('O11')),
};
