using CloverleafTrack.ViewModels.Admin.DataQuality;

namespace CloverleafTrack.Services.Interfaces;

public interface IDataQualityService
{
    Task<DataQualityViewModel> GetReportAsync();
}
