using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace CloverleafTrack.Services;

/// <summary>
/// Finds what an approved meet, athlete or season summary says that its fact sheet, rebuilt from today's data, no longer does: marks,
/// all-time places, school records, personal bests and counts. InputHash can't tell: it changes with every prompt version and every
/// percentile, and never says what changed. It reads the usual wordings, so an empty list is a good sign and not a proof.
/// </summary>
public static partial class SummaryFactCheck
{
    private const string NumberWords = "one|two|three|four|five|six|seven|eight|nine|ten|eleven|twelve";
    private const string OrdinalWords = "first|second|third|fourth|fifth|sixth|seventh|eighth|ninth|tenth";
    private const string Ordinal = $@"(?:{OrdinalWords}|\d+(?:st|nd|rd|th))";
    private const string MarkPattern = @"\d+' \d+(?:\.\d+)?""|\d{1,2}:\d\d\.\d\d|(?<![\d.:])\d{1,3}\.\d\d(?!\d)";

    /// <param name="factSheet">Null when there are no results left to summarize.</param>
    public static List<string> Problems(string text, string? factSheet)
    {
        if (factSheet == null) return ["There are no results on file for it any more."];

        text = text.Replace('′', '\'').Replace('’', '\'').Replace('″', '"').Replace('“', '"').Replace('”', '"');
        var sheet = JsonNode.Parse(factSheet)!;
        var strings = new List<string>();
        var facts = new List<Fact>();
        Collect(sheet, "", "", strings, facts);

        var onFile = strings.SelectMany(s => Marks(s)).ToHashSet();
        var named = Marks(text).Distinct().ToList();
        var problems = named.Where(m => !onFile.Contains(m)).Select(m => $"{m} is not on file.").ToList();
        // Several lists in one sheet can have the same mark, and only some of them give its place.
        var about = facts.Where(f => named.Contains(f.Mark)).GroupBy(f => (f.Who, f.Event, f.Mark))
            .Select(g => g.First() with { Rank = g.Max(f => f.Rank), Record = g.Any(f => f.Record), PersonalBest = g.Any(f => f.PersonalBest) }).ToList();

        problems.AddRange(Places(text, about));
        problems.AddRange(RecordClaims(text, about));
        if (sheet["meet"] != null) problems.AddRange(PersonalBests(text, about));
        if (sheet["careerArc"] is JsonArray arc) problems.AddRange(Progress(text, arc).Except(problems));
        problems.AddRange(Totals(text, sheet["totals"]));
        return problems;
    }

    /// <summary>
    /// Each all-time place needs a mark in the same sentence with that place, or anywhere in the text if the sentence has no mark. Counted, so
    /// two "eighth all-time" need two eighths.
    /// </summary>
    private static IEnumerable<string> Places(string text, List<Fact> about)
    {
        foreach (var sentence in SentenceEnd().Split(text))
        {
            var marks = Marks(sentence).ToHashSet();
            var facts = about.Where(f => f.Rank != null && (marks.Count == 0 || marks.Contains(f.Mark))).OrderBy(f => f.Rank).ToList();
            var claims = PlaceClaim().Matches(sentence).SelectMany(m => m.Groups["n"].Captures).Select(c => Number(c.Value)).ToList();
            foreach (var place in claims.Distinct().Where(p => claims.Count(c => c == p) > facts.Count(f => f.Rank == p)))
            {
                var now = facts.Select(f => $"{f.Mark} is {PageText.Ordinal(f.Rank!.Value)}").Distinct().ToList();
                yield return $"“{PageText.Ordinal(place)} all-time” is out of date. {(now.Count == 0 ? "No mark it could mean is in the top 10" : $"Now {PageText.JoinNames(now)}")}.";
            }
        }
    }

    /// <summary>A sentence about a school record needs at least one mark that is one.</summary>
    private static IEnumerable<string> RecordClaims(string text, List<Fact> about)
    {
        foreach (var sentence in SentenceEnd().Split(text).Where(s => s.Contains("school record", StringComparison.OrdinalIgnoreCase)))
        {
            var marks = Marks(sentence).ToHashSet();
            var facts = about.Where(f => marks.Contains(f.Mark)).ToList();
            if (facts.Count > 0 && !facts.Any(f => f.Record))
                yield return $"{PageText.JoinNames(facts.Select(f => f.Mark).Distinct().ToList())} is called a school record and is not one now.";
        }
    }

    private static IEnumerable<string> PersonalBests(string text, List<Fact> about) =>
        PersonalBestMark().Matches(text).Select(m => m.Groups["mark"].Value).Distinct()
            .Where(mark => about.Any(f => f.Mark == mark) && !about.Any(f => f.Mark == mark && f.PersonalBest))
            .Select(mark => $"{mark} is called a personal best and has no PR on the page.");

    /// <summary>"Opened at 6' 6"" and "improved by 4' 2"": the mark can be on file somewhere else and still be the wrong one.</summary>
    private static IEnumerable<string> Progress(string text, JsonArray arc)
    {
        var first = arc.SelectMany(a => Marks(a!["first"]?["mark"]?.ToString() ?? "")).ToHashSet();
        var gains = arc.SelectMany(a => Marks(a!["improvement"]?.ToString() ?? "")).ToHashSet();
        foreach (var mark in FirstMark().Matches(text).Select(m => m.Groups["mark"].Value).Where(m => !first.Contains(m)))
            yield return $"{mark} is called a first mark and isn’t the first on file in any event.";
        foreach (var mark in Gain().Matches(text).Select(m => m.Groups["mark"].Value).Where(m => !gains.Contains(m)))
            yield return $"An improvement of {mark} doesn’t match any event.";
    }

    private static IEnumerable<string> Totals(string text, JsonNode? totals)
    {
        if (totals == null) yield break;
        foreach (var (claim, noun, keys) in new[]
                 {
                     (TopTenCount(), "all-time top 10 marks", new[] { "top10AllTimeMarks", "topTenAllTimeMarks" }),
                     (PersonalBestCount(), "personal records", ["personalRecords"]),
                     (RecordCount(), "school records", ["schoolRecords", "schoolRecordsSet", "schoolRecordBreaks"])
                 })
        {
            var actual = keys.Select(k => totals[k]).OfType<JsonNode>().Select(n => n.GetValue<int>()).ToList();
            if (actual.Count == 0) continue;
            foreach (var said in claim.Matches(text).Select(m => Number(m.Groups["n"].Value)).Distinct().Where(n => !actual.Contains(n)))
                yield return $"It says {said} {noun}. There are {actual[0]}.";
        }
    }

    private sealed record Fact(string Who, string Event, string Mark, int? Rank, bool Record, bool PersonalBest);

    /// <summary>Every text in the sheet, and every object that has a mark. A meet's results sit inside their event, so the event is passed down.</summary>
    private static void Collect(JsonNode? node, string evt, string team, List<string> strings, List<Fact> facts)
    {
        switch (node)
        {
            case JsonObject obj:
                if (obj["event"] is JsonValue name) evt = $"{name} {obj["environment"] ?? obj["gender"]}";
                if (obj["mark"] is JsonValue mark)
                {
                    var who = obj["athlete"] ?? obj["relayTeam"] ?? obj["relay"];
                    facts.Add(new Fact($"{team} {who?.ToJsonString()}", evt, mark.ToString(), obj["allTimeRank"]?.GetValue<int>(),
                        obj["sr"] != null || obj["stillRecord"]?.GetValue<bool>() == true, obj["pr"] != null || obj["firstMark"] != null));
                }
                foreach (var (key, value) in obj) Collect(value, evt, key is "boys" or "girls" or "mixed" ? key : team, strings, facts);
                break;
            case JsonArray array:
                foreach (var item in array) Collect(item, evt, team, strings, facts);
                break;
            case JsonValue value:
                strings.Add(value.ToString());
                break;
        }
    }

    private static IEnumerable<string> Marks(string text) => Mark().Matches(text).Select(m => m.Value);

    private static int Number(string word)
    {
        var digits = string.Concat(word.TakeWhile(char.IsDigit));
        if (digits.Length > 0) return int.Parse(digits, CultureInfo.InvariantCulture);
        var ordinal = Array.IndexOf(OrdinalWords.Split('|'), word.ToLowerInvariant());
        return 1 + (ordinal >= 0 ? ordinal : Array.IndexOf(NumberWords.Split('|'), word.ToLowerInvariant()));
    }

    [GeneratedRegex(MarkPattern)]
    private static partial Regex Mark();

    /// <summary>
    /// "eighth all-time", "third on the all-time list", "third and fifth all-time", "fifth-best mark in school history", "No. 8", and the second
    /// half of "ranks fourth all-time in the 200M and sixth in the 100M".
    /// </summary>
    [GeneratedRegex($@"\b(?:(?<n>{Ordinal}) and )?(?<n>{Ordinal})(?:-best)?(?: (?:mark|in|on|the|school's|school))* (?:all-time|history)\b|\bNo\. (?<n>\d+)|(?<=\branks {Ordinal} all-time\b(?:[^.]|\.\d)*), and (?<n>{Ordinal}) in the\b", RegexOptions.IgnoreCase)]
    private static partial Regex PlaceClaim();

    [GeneratedRegex($@"\bpersonal[ -]best (?:of )?(?<mark>{MarkPattern})", RegexOptions.IgnoreCase)]
    private static partial Regex PersonalBestMark();

    [GeneratedRegex($@"\b(?:open(?:ed|ing)(?: in the [\w ]+?)? at|first (?:mark|throw|jump|height|time) of) (?<mark>{MarkPattern})", RegexOptions.IgnoreCase)]
    private static partial Regex FirstMark();

    [GeneratedRegex($@"\b(?:improve(?:d|ment)|gain(?:ed)?) (?:of|by) (?<mark>{MarkPattern})", RegexOptions.IgnoreCase)]
    private static partial Regex Gain();

    /// <summary>Marks of the whole meet: "five marks reaching the all-time top 10". "Neville had two all-time top-10 marks" is not one of these.</summary>
    [GeneratedRegex($@"\b(?<n>{NumberWords}|\d+) (?:Cloverleaf )?marks\b(?:[^.]|\.\d)*?\btop[ -]10\b", RegexOptions.IgnoreCase)]
    private static partial Regex TopTenCount();

    [GeneratedRegex($@"\b(?<n>{NumberWords}|\d+) personal (?:bests|records)\b", RegexOptions.IgnoreCase)]
    private static partial Regex PersonalBestCount();

    [GeneratedRegex($@"\b(?<n>{NumberWords}|\d+) school records\b", RegexOptions.IgnoreCase)]
    private static partial Regex RecordCount();

    [GeneratedRegex(@"(?<!\bNo)(?<=[.!?])\s+(?=[A-Z])")]
    private static partial Regex SentenceEnd();
}
