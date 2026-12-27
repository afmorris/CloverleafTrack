using CloverleafTrack.Services;
using FluentAssertions;

namespace CloverleafTrack.Tests.Unit.Services;

public class SummaryFactCheckTests
{
    private const string Meet = """
        {"meet":"2026 Metro","totals":{"top10AllTimeMarks":6,"schoolRecords":1,"personalRecords":46},
         "girls":[{"event":"100M","results":[{"athlete":"Ada Fast","mark":"13.10","pr":true,"allTimeRank":9},{"athlete":"New Kid","mark":"14.00","firstMark":true},{"athlete":"Old Hand","mark":"14.20"}]},
                  {"event":"Pole Vault","results":[{"athlete":"Vi Vault","mark":"10-08.00","sr":true,"allTimeRank":1}]},
                  {"event":"4x100M Relay","results":[{"relayTeam":["A","B"],"mark":"50.71","allTimeRank":4,"rounds":["Prelim 51.02"]}]}]}
        """;

    private const string Athlete = """
        {"athlete":"Vi Vault","totals":{"schoolRecords":2},
         "highlights":[{"event":"100M","environment":"outdoor","mark":"12.98","allTimeRank":7},{"event":"200M","environment":"outdoor","mark":"26.21","allTimeRank":4}],
         "careerArc":[{"event":"Pole Vault","environment":"outdoor","first":{"mark":"6-00.00"},"best":"10-08.00","improvement":"4-08.00 (farther)"},{"event":"High Jump","environment":"outdoor","first":{"mark":"4-02.00"},"best":"6-06.00"}]}
        """;

    [Theory]
    [InlineData("Ada Fast ran a personal best 13.10 in the girls 100M, ninth all-time, one of six marks in the all-time top 10.")]
    [InlineData("Vi Vault set a school record of 10′ 8″. The relay ran 51.02, then 50.71, fourth on the all-time list. There were 46 personal bests.")]
    [InlineData("New Kid ran a personal best 14.00.")]
    public void AMeetTextThatStillAgrees_HasNoProblems(string text) => SummaryFactCheck.Problems(text, Meet).Should().BeEmpty();

    [Theory]
    [InlineData("Ada Fast ran 13.10, eighth all-time.", "“8th all-time” is out of date. Now 13.10 is 9th.")]
    [InlineData("Ada Fast ran 13.10, the eighth-best mark in school history.", "“8th all-time” is out of date. Now 13.10 is 9th.")]
    [InlineData("Ada Fast ran 13.10, fourth all-time. The relay ran 50.71.", "“4th all-time” is out of date. Now 13.10 is 9th.")]
    [InlineData("Ada Fast ran 13.11.", "13.11 is not on file.")]
    [InlineData("Old Hand ran a personal best 14.20.", "14.20 is called a personal best and has no PR on the page.")]
    [InlineData("Ada Fast set a school record of 13.10.", "13.10 is called a school record and is not one now.")]
    [InlineData("A strong day, with five marks reaching the all-time top 10.", "It says 5 all-time top 10 marks. There are 6.")]
    [InlineData("Cloverleaf athletes recorded 21 personal bests.", "It says 21 personal records. There are 46.")]
    public void AMeetTextThatNoLongerAgrees_SaysWhy(string text, string problem) => SummaryFactCheck.Problems(text, Meet).Should().Equal(problem);

    [Fact]
    public void AnAthletesProgress_IsCheckedAgainstTheRightMark()
    {
        SummaryFactCheck.Problems("Vi opened at 6' 0\" and improved by 4' 8\".", Athlete).Should().BeEmpty();
        SummaryFactCheck.Problems("Vi opened at 6' 6\" and improved by 4' 2\".", Athlete).Should().Equal(
            "6-06.00 is called a first mark and isn’t the first on file in any event.", "An improvement of 4-02.00 doesn’t match any event.");
    }

    [Fact]
    public void ASecondPlaceInTheSameSentence_IsRead()
    {
        SummaryFactCheck.Problems("Vi ranks fourth all-time in the 200M at 26.21, and seventh in the 100M at 12.98.", Athlete).Should().BeEmpty();
        SummaryFactCheck.Problems("Vi ranks fourth all-time in the 200M at 26.21, and sixth in the 100M at 12.98.", Athlete).Should().ContainSingle().Which.Should().StartWith("“6th all-time”");
    }

    [Fact]
    public void WithNothingLeftOnFile_ItSaysSo() => SummaryFactCheck.Problems("Anything.", null).Should().ContainSingle();
}
