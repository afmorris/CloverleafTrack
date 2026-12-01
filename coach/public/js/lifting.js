// Winter lifting, 2026-27: a Starting Strength-style program for the whole team. BRAIN.md [C140].
// One source for the /lifting guide, the "Winter lifting: ..." templates, and the dated practice plans
// (scripts/winter-lifting-sql.mjs writes both from this file). Pure: no DOM.

/** Main lifts. barLabel is what "the empty bar" means for that lift. */
export const LIFTS = {
  squat: { name: "Squat", short: "Squat", barLabel: "empty bar", jump: "+10 lb (+5 lb once the bar slows down)" },
  bench: { name: "Bench Press", short: "Bench", barLabel: "empty bar", jump: "+5 lb (+2.5 lb with small plates once it slows)" },
  press: { name: "Overhead Press", short: "Press", barLabel: "empty bar", jump: "+5 lb (+2.5 lb with small plates once it slows)" },
  deadlift: { name: "Hex Bar Deadlift", short: "Deadlift", barLabel: "empty hex bar", jump: "+10 lb (+5 lb once the bar slows down)" },
  clean: { name: "Power Clean", short: "Clean", barLabel: "empty bar", jump: "+5 lb" }
};

const round = (x, step) => Math.round(x / step) * step;

/**
 * Warm-up sets before the work sets, Starting Strength style: the empty bar for 2 sets of 5, then a few even jumps
 * up to the work weight with fewer reps as it gets heavier (5, then 3, then 2), so the warm-ups prepare without
 * tiring. Heavier work weights get more jumps. Power cleans warm up in triples. Weights round to `step` (5 lb: the
 * smallest pair of plates most racks have). Returns [] when the work weight is the empty bar.
 * @returns {{ weight: number, reps: number, sets: number }[]}
 */
export function warmupSets(work, { bar = 45, step = 5, lift = "squat" } = {}) {
  const w = round(Number(work), step);
  if (!Number.isFinite(w) || w <= bar) return [];
  const gap = w - bar;
  const n = gap <= 20 ? 0 : gap <= 50 ? 1 : gap <= 100 ? 2 : gap <= 170 ? 3 : 4;
  const jumps = [];
  for (let k = 1; k <= n; k++) {
    const x = round(bar + (gap * k) / (n + 1), step);
    if (x > (jumps.at(-1) ?? bar) && x < w) jumps.push(x);
  }
  const reps = (i) => {
    const fromEnd = jumps.length - 1 - i;
    if (lift === "clean") return fromEnd === 0 ? 2 : 3;
    if (jumps.length === 1) return 3;
    return fromEnd === 0 ? 2 : fromEnd === 1 ? 3 : 5;
  };
  return [{ weight: bar, reps: 5, sets: 2 }, ...jumps.map((weight, i) => ({ weight, reps: reps(i), sets: 1 }))];
}

/** "45 x 5 x 2, 75 x 3, 105 x 2" */
export const formatWarmups = (sets) =>
  sets.map((s) => `${s.weight} x ${s.reps}${s.sets > 1 ? ` x ${s.sets}` : ""}`).join(", ");

/** Work weights for the printable chart: from the first weight above the bar up to `max`. */
export function chartWeights(bar = 45, max = 315, every = 10) {
  const out = [];
  for (let w = Math.ceil((bar + 5) / every) * every; w <= max; w += every) out.push(w);
  return out;
}

// ---- The program -----------------------------------------------------------------------------------------------

/** Each cycle: A is the main lift in the rack; B and C are done beside the rack between A's sets. */
const cycle = (lift, sets, b, c) => ({ lift, sets, b, c });

export const WORKOUTS = {
  dec: {
    label: "December",
    A: [
      cycle("squat", "3 x 5", "DB Bicep Rows x 10", "Wall Tib Raises x 25"),
      cycle("bench", "3 x 5", "DB SL RDL x 8 each leg", "Side Plank w/ Leg Abduction x 10 each side"),
      cycle("deadlift", "1 x 5", "Bent Knee SL Calf Raises x 12 each leg", "MB Twist x 15")
    ],
    B: [
      cycle("squat", "3 x 5", "DB Reverse Fly x 10", "MB Twist x 15"),
      cycle("press", "3 x 5", "Poloquin Step Downs x 10 each leg", "Bent Knee SL Calf Raises x 12 each leg"),
      cycle("deadlift", "1 x 5", "Push Ups x 15", "Front Plank 30 sec")
    ]
  },
  jan: {
    label: "January-February",
    A: [
      cycle("squat", "3 x 5", "DB 3pt Row x 8 each arm", "Band 4 Way Ankle x 10 each way"),
      cycle("bench", "3 x 5", "DB Reverse Lunge x 6 each leg", "Copenhagen Adductor Plank 20 sec each side"),
      cycle("deadlift", "1 x 5", "Broad Jumps x 5", "Front Plank 30 sec")
    ],
    B: [
      cycle("squat", "3 x 5", "Plank DB Pull Through x 18", "Band TKE x 10 each leg"),
      cycle("press", "3 x 5", "Box Jumps x 5", "Nordic or Band Hamstring Curls x 5"),
      cycle("clean", "5 x 3", "DB Farmers Carry 30 sec", "Wall Tib Raises x 25")
    ]
  }
};

export const WARMUP_GENERAL =
  "Jog or bike 3 min, leg swings x 10 each way, walking lunges 2 x 6 each leg, inchworms x 5, glute bridges x 10, " +
  "band pull-aparts x 15. Then go to your rack: the first lift's warm-up sets are part of cycle 1.";
export const COOLDOWN =
  "Write today's work weights on your card: got every rep with good form, add weight next session; missed reps, same " +
  "weight. Strip the bars, rack the plates and dumbbells, then hip flexor and hamstring stretch 30 sec each.";
export const RACK_NOTE =
  "3 per rack: one lifts, one spots, one does B then C. Rotate after every set. Only the A lift uses the rack.";
export const PROGRESSION = [
  "Got all your reps with good form? Add weight next session. Squat and deadlift: +10 lb (+5 lb once the bar slows down). " +
    "Bench and press: +5 lb (+2.5 lb with small plates). Power clean: +5 lb.",
  "Missed reps? Stay at the same weight next time.",
  "Missed the same weight three sessions in a row? Drop 10% and build back up.",
  "B and C are not tested: pick a weight you can do with clean reps and keep the rotation moving."
];
/** How to find a starting weight the first time an athlete does a lift. */
export function firstSessionText(lift) {
  const reps = lift === "clean" ? 3 : 5;
  const add = lift === "squat" || lift === "deadlift" ? "10-20 lb" : "5-10 lb";
  const rest = lift === "deadlift" ? "The deadlift is one work set, so that set was it."
    : `Do your remaining work sets at that weight (${lift === "clean" ? "5 sets of 3" : "3 sets of 5"} in all).`;
  return `Finding your starting weight (first time doing this lift): ${LIFTS[lift].barLabel} for 2 sets of ${reps}. ` +
    `Add ${add} and do another set of ${reps}. Keep adding while the bar moves fast and your form stays the same. ` +
    `When the bar slows down or form slips, stop adding: the last good set is your work weight. ${rest} ` +
    "Write it on your card.";
}

/** Minutes for each cycle, so a session fits 3:00-4:00 (warm-up 8, cool-down 5). */
const MINUTES = { squat: 17, bench: 15, press: 15, deadlift: 12, clean: 15 };

const liftName = (c, opts) => (c.lift === "clean" && opts.hangClean ? "Hang Power Clean" : LIFTS[c.lift].name);

/** Example warm-ups for the block text, at a typical early-winter work weight. */
const EXAMPLE = { squat: 135, bench: 95, press: 75, deadlift: 155, clean: 95 };

function warmupText(c, opts) {
  const ex = EXAMPLE[c.lift];
  const sets = formatWarmups(warmupSets(ex, { lift: c.lift }));
  const reps = c.lift === "clean" ? "triples, then a double" : "5s, then a 3, then a 2";
  return `Warm-up sets: ${LIFTS[c.lift].barLabel} 2 x 5, then 1-4 even jumps up to your work weight (more jumps ` +
    `when it's heavier), doing ${reps} as you get close. Example, ${ex} lb ${liftName(c, opts).toLowerCase()}: ` +
    `${sets}, then ${ex} for your work sets. The warm-up chart at your rack has every weight.`;
}

/**
 * One practice block for a cycle. opts.firstTime: the athletes' first session with this lift (find starting weights).
 * opts.hangClean: clean from the hang (learning weeks).
 */
export function cycleBlock(c, n, groups, opts = {}) {
  const main = `${n}A ${liftName(c, opts)} ${c.sets}`;
  const where = c.lift === "deadlift" || c.lift === "clean" ? "on the floor by your rack" : "in the rack";
  const between = c.lift === "deadlift"
    ? `Do ${n}B and ${n}C beside the rack while the others in your rack pull, 2-3 rounds.`
    : `Do ${n}B and ${n}C beside the rack between your ${LIFTS[c.lift].short.toLowerCase()} sets.`;
  const lines = [
    `${main}${opts.firstTime ? " (first time: find your starting weight)" : " at your work weight"}, ${where}.`,
    `${n}B ${c.b}`,
    `${n}C ${c.c}`,
    between,
    opts.firstTime ? firstSessionText(c.lift) : warmupText(c, opts)
  ];
  if (c.lift === "clean" && opts.hangClean)
    lines.push("Learning weeks: start from just above the knee, jump and shrug, catch on your shoulders with elbows up. Light and fast.");
  return {
    kind: "strength", title: `${n}. ${liftName(c, opts)} cycle`, minutes: MINUTES[c.lift], groups: [...groups],
    details: lines.join("\n"), workoutId: null, attempts: null, results: []
  };
}

export function sessionBlocks(workout, groups, opts = {}) {
  const blk = (kind, title, minutes, details) =>
    ({ kind, title, minutes, groups: [...groups], details, workoutId: null, attempts: null, results: [] });
  return [
    blk("warmup", "General warm-up", 8, WARMUP_GENERAL),
    ...workout.map((c, i) => cycleBlock(c, i + 1, groups, {
      firstTime: opts.firstTime?.has(c.lift), hangClean: opts.hangClean
    })),
    blk("cooldown", "Put it away + stretch", 5, COOLDOWN)
  ];
}

// ---- Calendar --------------------------------------------------------------------------------------------------

/**
 * Field house, 3:00-4:00. December: Tue/Thu through Dec 15. January to first practice: Mon/Tue/Thu, no lifting on
 * MLK Day (Jan 18) or Presidents Day (Feb 15). Lift A and B alternate; January's workouts start Jan 4.
 */
export const SESSION_DATES = [
  "2026-12-01", "2026-12-03", "2026-12-08", "2026-12-10", "2026-12-15",
  "2027-01-04", "2027-01-05", "2027-01-07", "2027-01-11", "2027-01-12", "2027-01-14", "2027-01-19", "2027-01-21",
  "2027-01-25", "2027-01-26", "2027-01-28", "2027-02-01", "2027-02-02", "2027-02-04", "2027-02-08", "2027-02-09",
  "2027-02-11", "2027-02-16", "2027-02-18"
];
/** Power cleans come from the hang before this date, then from the floor. */
export const CLEAN_FROM_FLOOR = "2027-01-18";

/** Every session: date, phase (dec/jan), A or B, and which lifts are new that day. */
export function schedule(dates = SESSION_DATES) {
  const seen = new Set();
  let phase = null, i = 0;
  return dates.map((date, n) => {
    const p = date < "2027-01-01" ? "dec" : "jan";
    if (p !== phase) { phase = p; i = 0; }
    const day = i++ % 2 === 0 ? "A" : "B";
    const lifts = WORKOUTS[p][day].map((c) => c.lift);
    const firstTime = new Set(lifts.filter((l) => !seen.has(l)));
    lifts.forEach((l) => seen.add(l));
    return { date, number: n + 1, phase: p, day, firstTime, hangClean: date < CLEAN_FROM_FLOOR };
  });
}

// ---- Athlete card ----------------------------------------------------------------------------------------------

/** Column order on the athlete card. */
export const CARD_LIFTS = ["squat", "bench", "press", "deadlift", "clean"];

const DOW = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];

/**
 * One row per session for the printed athlete card: "Tue 12/1", A or B, and for each card column whether that lift
 * is done that day (and for the clean, whether it's from the hang). Dates are parsed as UTC (BRAIN.md [C134]).
 */
export function cardRows(dates = SESSION_DATES) {
  return schedule(dates).map((s) => {
    const d = new Date(`${s.date}T00:00:00Z`);
    const lifts = new Set(WORKOUTS[s.phase][s.day].map((c) => c.lift));
    return {
      date: s.date,
      label: `${DOW[d.getUTCDay()]} ${d.getUTCMonth() + 1}/${d.getUTCDate()}`,
      day: s.day,
      cells: CARD_LIFTS.map((lift) => ({ lift, done: lifts.has(lift), hang: lift === "clean" && lifts.has(lift) && s.hangClean }))
    };
  });
}

export const CARD_RULES =
  "Write your work weight in the box. Got every rep with good form? Circle it, and add weight next time: squat and " +
  "deadlift +10 lb, bench and press +5, clean +5 (smaller jumps once the bar slows). Missed reps? Same weight next " +
  "time. Missed the same weight 3 times in a row? Drop 10%. Warm-ups: empty bar 2 x 5, then the chart at your rack.";
