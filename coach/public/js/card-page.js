// /lifting/card: printable athlete lifting cards, two per letter page. BRAIN.md [C142].
import { api, el, fill } from "./app.js";
import { CARD_LIFTS, CARD_RULES, LIFTS, cardRows } from "./lifting.js";

const $ = (id) => document.getElementById(id);
const rows = cardRows();
let athletes = [];

function card(a) {
  const name = a ? `${a.firstName} ${a.lastName}` : "";
  return el("article", { class: "lift-card" },
    el("div", { class: "lift-card-head" },
      el("div", { class: "lift-card-title" }, "Cloverleaf winter lifting 2026-27"),
      el("div", { class: "lift-card-name" }, "Name: ", el("span", { class: "blank-line" }, name)),
      el("div", { class: "lift-card-class" }, "Class of ", el("span", { class: "blank-line short" },
        a ? String(a.graduationYear) : ""))),
    el("table", { class: "lift-card-table" },
      el("thead", {}, el("tr", {},
        el("th", {}, "Date"), el("th", {}, "Lift"),
        CARD_LIFTS.map((l) => el("th", {}, LIFTS[l].short)))),
      el("tbody", {}, rows.map((r, i) => el("tr", { class: i > 0 && rows[i - 1].date < "2027-01-01" && r.date >= "2027-01-01" ? "new-phase" : null },
        el("td", {}, r.label), el("td", {}, r.day),
        r.cells.map((c) => el("td", { class: c.done ? "box" : "off" }, c.hang ? el("span", { class: "hang" }, "hang") : "")))))),
    el("p", { class: "lift-card-rules" }, CARD_RULES));
}

function render() {
  const who = $("who").value;
  const blanks = Math.max(0, Math.min(60, Number($("blanks").value) || 0));
  const list = who === "blank" ? [] : athletes.filter((a) => who === "all" || String(a.gender) === who);
  const cards = [...list.map(card), ...Array.from({ length: blanks }, () => card(null))];
  $("count").textContent = `${cards.length} card${cards.length === 1 ? "" : "s"}, ${Math.ceil(cards.length / 2)} page${cards.length > 2 ? "s" : ""}`;
  // Two cards per sheet; each sheet is one printed page (BRAIN.md [C143]).
  const sheets = [];
  for (let i = 0; i < cards.length; i += 2)
    sheets.push(el("div", { class: "card-sheet" }, cards[i], cards[i + 1] ? el("div", { class: "cut-line" }) : null, cards[i + 1]));
  fill($("cards"), sheets.length ? sheets : el("p", { class: "empty" }, "No cards: pick athletes or add blank cards."));
}

$("who").addEventListener("change", render);
$("blanks").addEventListener("input", render);
$("print").addEventListener("click", () => window.print());

try {
  athletes = await api("/athletes");
} catch {
  $("count").textContent = "Couldn't load the roster; blank cards only.";
}
render();
