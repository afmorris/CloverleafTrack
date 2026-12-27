using CloverleafTrack.DataAccess.Dtos;

namespace CloverleafTrack.DataAccess.Interfaces;

public interface IDataQualityRepository
{
    Task<DataQualityDto> GetAsync();
}
