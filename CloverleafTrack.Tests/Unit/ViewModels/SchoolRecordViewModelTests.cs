using CloverleafTrack.ViewModels;
using FluentAssertions;

namespace CloverleafTrack.Tests.Unit.ViewModels;

public class SchoolRecordViewModelTests
{
    [Fact]
    public void HasRecordHolder_IsFalse_ForRelayRecordWithNoAthlete()
    {
        new SchoolRecordViewModel { EventName = "4x800M Relay" }.HasRecordHolder.Should().BeFalse();
    }

    [Fact]
    public void HasRecordHolder_IsTrue_ForIndividualRecord()
    {
        var vm = new SchoolRecordViewModel { RecordHolderFirstName = "Jane", RecordHolderLastName = "Doe" };

        vm.HasRecordHolder.Should().BeTrue();
        vm.RecordHolderSlug.Should().Be("jane-doe");
    }
}
