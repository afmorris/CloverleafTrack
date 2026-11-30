// /lifting: the winter lifting guide, warm-up calculator, and printable rack chart. BRAIN.md [C140].
import { el, fill } from "./app.js";
import {
  LIFTS, PROGRESSION, RACK_NOTE, WORKOUTS, chartWeights, firstSessionText, formatWarmups, warmupSets
} from "./lifting.js";

const $ = (id) => document.getElementById(id);

document.getElementById("rack-note").textContent = RACK_NOTE;

// ---- Workouts ----
fill($("workouts"), Object.values(WORKOUTS).map((phase) =>
  ["A", "B"].map((day) => el("div", { class: "lift-day" },
    el("h3", {}, `Lift ${day} (${phase.label})`),
    el("table", { class: "lift-table" },
      el("thead", {}, el("tr", {}, el("th", {}, ""), el("th", {}, "A (rack)"), el("th", {}, "B"), el("th", {}, "C"))),
      el("tbody", {}, phase[day].map((c, i) => el("tr", {},
        el("th", { scope: "row" }, String(i + 1)),
        el("td", {}, el("strong", {}, LIFTS[c.lift].name), ` ${c.sets}`),
        el("td", {}, c.b), el("td", {}, c.c)))))))));

// ---- Examples ----
const EXAMPLES = [["press", 65], ["bench", 95], ["squat", 135], ["deadlift", 225], ["squat", 315], ["clean", 135]];
const workSets = (lift) => (lift === "clean" ? "5 x 3" : lift === "deadlift" ? "1 x 5" : "3 x 5");
fill($("warmup-examples"), el("table", { class: "lift-table" },
  el("caption", {}, "Examples (45 lb bar)"),
  el("thead", {}, el("tr", {}, el("th", {}, "Lift and work weight"), el("th", {}, "Warm-up sets (weight x reps)"),
    el("th", {}, "Then"))),
  el("tbody", {}, EXAMPLES.map(([lift, w]) => el("tr", {},
    el("td", {}, `${LIFTS[lift].name}, ${w} lb`),
    el("td", {}, formatWarmups(warmupSets(w, { lift })) || "none: work sets are the empty bar"),
    el("td", {}, `${w} x ${workSets(lift)}`))))));

// ---- Calculator ----
const liftSel = $("calc-lift");
fill(liftSel, Object.entries(LIFTS).map(([id, l]) => el("option", { value: id }, l.name)));
function calc() {
  const lift = liftSel.value, bar = Number($("calc-bar").value) || 45, work = Number($("calc-work").value);
  if (!(work > 0)) return fill($("calc-out"), el("p", { class: "empty" }, "Enter a work weight."));
  const w = Math.round(work / 5) * 5;
  const sets = warmupSets(w, { bar, lift });
  const rows = [
    ...sets.map((s, i) => [i === 0 ? "Warm-up (bar)" : "Warm-up", `${s.weight} lb`, `${s.reps}`, `${s.sets}`]),
    ["Work sets", `${w} lb`, lift === "clean" ? "3" : "5", lift === "clean" ? "5" : lift === "deadlift" ? "1" : "3"]
  ];
  fill($("calc-out"), el("table", { class: "lift-table calc" },
    el("thead", {}, el("tr", {}, ["", "Weight", "Reps", "Sets"].map((h) => el("th", {}, h)))),
    el("tbody", {}, rows.map((r, i) => el("tr", { class: i === rows.length - 1 ? "work" : null },
      r.map((v) => el("td", {}, v)))))),
  w <= bar ? el("p", { class: "hint" }, "The work weight is the bar: no warm-up sets, just start.") : null);
}
for (const id of ["calc-lift", "calc-bar", "calc-work"]) $(id).addEventListener("input", calc);
calc();

// ---- Chart ----
function chart() {
  const kind = $("chart-kind").value, bar = Number($("chart-bar").value);
  const lift = kind === "clean" ? "clean" : "squat";
  const max = kind === "clean" ? 245 : 405;
  fill($("chart"), el("table", { class: "lift-table chart" },
    el("caption", {}, kind === "clean"
      ? `Power clean warm-ups, ${bar} lb bar. Work sets: 5 x 3.`
      : `Warm-ups for squat, bench, press, and deadlift, ${bar} lb bar. Work sets: 3 x 5 (deadlift 1 x 5).`),
    el("thead", {}, el("tr", {}, el("th", {}, "Work weight"), el("th", {}, "Warm-up sets (weight x reps)"))),
    el("tbody", {}, chartWeights(bar, max).map((w) => el("tr", {},
      el("th", { scope: "row" }, String(w)),
      el("td", {}, formatWarmups(warmupSets(w, { bar, lift })) || "none"))))));
}
$("chart-kind").addEventListener("change", chart);
$("chart-bar").addEventListener("change", chart);
chart();
$("print-chart").addEventListener("click", () => {
  document.body.classList.add("print-chart");
  window.print();
});
window.addEventListener("afterprint", () => document.body.classList.remove("print-chart"));

// ---- Progression ----
$("first-session").textContent = firstSessionText("squat").replace(" (first time doing this lift)", ", the first time you do a lift");
fill($("progression"), PROGRESSION.map((p) => el("li", {}, p)));
