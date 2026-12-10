namespace Report.Api.Options;

/// <summary>
/// File storage settings: which provider to use, the local folder or the Azure connection string and
/// container.
/// </summary>
public class StorageOptions
{
    public string Provider { get; set; } = "Local";
    public string LocalRoot { get; set; } = "C:\\MediCareReports";
    public string AzureConnectionString { get; set; } = "";
    public string AzureContainer { get; set; } = "reports";
    public int SignedUrlTtlMinutes { get; set; } = 5;
}