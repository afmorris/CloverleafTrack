import { describe, expect, it } from "vitest";
import {
  WORKOUTS, cardRows, chartWeights, cycleBlock, firstSessionText, formatWarmups, schedule, sessionBlocks, warmupSets
} from "../public/js/lifting.js";
import { GROUP_IDS, practiceLength } from "../public/js/practice.js";

describe("warmupSets (BRAIN.md [C140])", () => {
  it("is empty at or below the bar", () => {
    expect(warmupSets(45)).toEqual([]);
    expect(warmupSets(40)).toEqual([]);
  });

  it("is just the empty bar for light work weights", () =>
    expect(warmupSets(65)).toEqual([{ weight: 45, reps: 5, sets: 2 }]));

  it("one jump of 3 for a small gap", () =>
    expect(formatWarmups(warmupSets(95))).toBe("45 x 5 x 2, 70 x 3"));

  it("5s, then 3, then 2 as it gets heavier", () => {
    expect(formatWarmups(warmupSets(135))).toBe("45 x 5 x 2, 75 x 3, 105 x 2");
    expect(formatWarmups(warmupSets(225))).toBe("45 x 5 x 2, 80 x 5, 115 x 5, 155 x 3, 190 x 2");
    expect(formatWarmups(warmupSets(315))).toBe("45 x 5 x 2, 100 x 5, 155 x 5, 205 x 3, 260 x 2");
  });

  it("power cleans warm up in triples", () =>
    expect(formatWarmups(warmupSets(135, { lift: "clean" }))).toBe("45 x 5 x 2, 75 x 3, 105 x 2"));

  it("uses the bar weight given (a 35 lb bar or a heavier hex bar)", () => {
    expect(warmupSets(85, { bar: 35 })[0]).toEqual({ weight: 35, reps: 5, sets: 2 });
    expect(warmupSets(185, { bar: 60 })[0].weight).toBe(60);
  });

  it("rounds to 5 lb, climbs, and stays under the work weight", () => {
    for (let w = 50; w <= 500; w += 5) {
      const s = warmupSets(w);
      const weights = s.map((x) => x.weight);
      expect(weights.every((x) => x % 5 === 0 && x < w)).toBe(true);
      expect(weights.every((x, i) => i === 0 || x > weights[i - 1])).toBe(true);
      expect(s.length).toBeLessThanOrEqual(5);
    }
  });
});

describe("chartWeights", () => {
  it("starts above the bar and steps by 10", () => {
    const w = chartWeights(45, 95);
    expect(w).toEqual([50, 60, 70, 80, 90]);
  });
});

describe("schedule", () => {
  const s = schedule();

  it("24 sessions: 5 in December, 19 from Jan 4 to Feb 18", () => {
    expect(s).toHaveLength(24);
    expect(s.filter((x) => x.phase === "dec")).toHaveLength(5);
    expect(s.at(-1).date).toBe("2027-02-18");
  });

  it("alternates A and B, restarting with A on Jan 4", () => {
    expect(s.slice(0, 7).map((x) => x.day).join("")).toBe("ABABAAB");
    expect(s[5]).toMatchObject({ date: "2027-01-04", day: "A" });
  });

  it("skips MLK Day and Presidents Day", () => {
    expect(s.map((x) => x.date)).not.toContain("2027-01-18");
    expect(s.map((x) => x.date)).not.toContain("2027-02-15");
  });

  it("marks each lift's first session to find starting weights", () => {
    expect([...s[0].firstTime].sort()).toEqual(["bench", "deadlift", "squat"]);
    expect([...s[1].firstTime]).toEqual(["press"]);
    expect([...s[6].firstTime]).toEqual(["clean"]); // Jan 5
    expect(s[7].firstTime.size).toBe(0);
  });

  it("cleans from the hang for the first two weeks of January", () => {
    expect(s.find((x) => x.date === "2027-01-14").hangClean).toBe(true);
    expect(s.find((x) => x.date === "2027-01-19").hangClean).toBe(false);
  });
});

describe("session blocks", () => {
  it("every workout fits the hour", () => {
    for (const p of Object.values(WORKOUTS))
      for (const d of ["A", "B"]) expect(practiceLength(sessionBlocks(p[d], GROUP_IDS))).toBeLessThanOrEqual(60);
  });

  it("main lift is A, the cycle is B and C, with warm-up sets explained", () => {
    const b = cycleBlock(WORKOUTS.dec.A[0], 1, ["sprints"]);
    expect(b.title).toBe("1. Squat cycle");
    expect(b.details).toContain("1A Squat 3 x 5 at your work weight, in the rack.");
    expect(b.details).toContain("1B DB Bicep Rows x 10");
    expect(b.details).toContain("Warm-up sets: empty bar 2 x 5");
    expect(b.details).toContain("45 x 5 x 2, 75 x 3, 105 x 2, then 135");
    expect(b.details.length).toBeLessThanOrEqual(2000); // cleanBlocks limit
  });

  it("first time explains how to find a starting weight", () => {
    const b = cycleBlock(WORKOUTS.dec.A[0], 1, ["sprints"], { firstTime: true });
    expect(b.details).toContain("find your starting weight");
    expect(b.details).toContain("3 sets of 5 in all");
    expect(b.details).not.toContain("Warm-up sets:");
  });

  it("first-time text fits the lift", () => {
    expect(firstSessionText("deadlift")).toContain("one work set");
    expect(firstSessionText("deadlift")).toContain("empty hex bar for 2 sets of 5");
    expect(firstSessionText("clean")).toContain("2 sets of 3");
    expect(firstSessionText("clean")).toContain("5 sets of 3 in all");
    expect(firstSessionText("press")).toContain("Add 5-10 lb");
  });

  it("hang clean in the learning weeks", () => {
    const b = cycleBlock(WORKOUTS.jan.B[2], 3, ["throws"], { hangClean: true });
    expect(b.title).toBe("3. Hang Power Clean cycle");
    expect(b.details).toContain("3A Hang Power Clean 5 x 3");
  });
});

describe("deadlift cycle", () => {
  it("is one set on the floor, with B and C done while others pull", () => {
    const b = cycleBlock(WORKOUTS.dec.A[2], 3, ["distance"]);
    expect(b.details).toContain("3A Hex Bar Deadlift 1 x 5 at your work weight, on the floor by your rack.");
    expect(b.details).toContain("while the others in your rack pull");
    expect(b.details).toContain("empty hex bar 2 x 5");
  });
});

describe("cardRows (athlete card)", () => {
  const rows = cardRows();
  it("one row per session with a short date", () => {
    expect(rows).toHaveLength(24);
    expect(rows[0]).toMatchObject({ label: "Tue 12/1", day: "A" });
    expect(rows[5].label).toBe("Mon 1/4");
    expect(rows.at(-1).label).toBe("Thu 2/18");
  });
  it("marks the lifts done each day", () => {
    const done = (r) => r.cells.filter((c) => c.done).map((c) => c.lift).join(",");
    expect(done(rows[0])).toBe("squat,bench,deadlift");
    expect(done(rows[1])).toBe("squat,press,deadlift");
    expect(done(rows[6])).toBe("squat,press,clean"); // Tue 1/5, Jan-Feb Lift B
  });
  it("hang cleans before Jan 18", () => {
    const clean = (r) => r.cells.find((c) => c.lift === "clean");
    expect(clean(rows[6]).hang).toBe(true);
    expect(clean(rows.find((r) => r.date === "2027-01-21")).hang).toBe(false);
    expect(clean(rows[0]).hang).toBe(false);
  });
});
