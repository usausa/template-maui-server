namespace Template.MobileServer.Accessors;

[DataAccessor]
[ExecuteConfig(typeof(DataProfile))]
public sealed partial class DeviceAccessor
{
    //--------------------------------------------------------------------------------
    // Query
    //--------------------------------------------------------------------------------

    [Query]
    public partial ValueTask<List<DeviceEntity>> QueryAllAsync(CancellationToken cancellationToken);

    [QueryFirstOrDefault]
    [SelectSingle(typeof(DeviceEntity))]
    public partial ValueTask<DeviceEntity?> QueryAsync(string terminalId);

    //--------------------------------------------------------------------------------
    // Write
    //--------------------------------------------------------------------------------

    [Execute]
    public partial ValueTask<int> InsertAsync(DeviceEntity entity);

    [QueryFirstOrDefault]
    public partial ValueTask<DeviceEntity?> UpdateAsync(DeviceEntity entity);

    [QueryFirstOrDefault]
    public partial ValueTask<DeviceEntity?> UpdateNameAsync(string terminalId, string name);

    [Execute]
    [Delete(typeof(DeviceEntity))]
    public partial ValueTask<int> DeleteAsync(DbTransaction tx, string terminalId);
}
