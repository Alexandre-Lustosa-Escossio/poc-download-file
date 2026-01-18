using Minio;
using Minio.DataModel.Args;
using System.Net.Http.Headers;
using System.Text.Json;

public record ThirdPartyResponse(string document_url);

public class CacheService
{
    private readonly IMinioClient _minioClient;
    private readonly HttpClient _httpClient;
    private readonly string _bucketName;

    public CacheService(IConfiguration configuration)
    {
        var minioConfig = configuration.GetSection("MinIO");
        _minioClient = new MinioClient()
            .WithEndpoint(minioConfig["Endpoint"])
            .WithCredentials(minioConfig["AccessKey"], minioConfig["SecretKey"])
            .WithSSL(false)
            .Build();
        _httpClient = new HttpClient();
        _bucketName = minioConfig["BucketName"];

        // Ensure bucket exists
        var bucketExistsArgs = new BucketExistsArgs().WithBucket(_bucketName);
        if (!_minioClient.BucketExistsAsync(bucketExistsArgs).Result)
        {
            _minioClient.MakeBucketAsync(new MakeBucketArgs().WithBucket(_bucketName)).Wait();
        }
    }

    public async Task<Stream> GetOrDownloadFileAsync(string fileId)
    {
        var objectName = $"{fileId}.pdf";

        // Check if file exists in cache
        try
        {
            var statObjectArgs = new StatObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectName);
            await _minioClient.StatObjectAsync(statObjectArgs);

            // File exists, get it
            var memoryStream = new MemoryStream();
            var getObjectArgs = new GetObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectName)
                .WithCallbackStream(s => s.CopyToAsync(memoryStream));
            await _minioClient.GetObjectAsync(getObjectArgs);
            memoryStream.Position = 0;
            return memoryStream;
        }
        catch
        {
            // File not in cache, download and cache
            var awsUrl = await GetAwsUrlFromThirdPartyAsync(fileId);
            var fileStream = await DownloadFromAwsAsync(awsUrl);

            // Upload to MinIO
            var putObjectArgs = new PutObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectName)
                .WithStreamData(fileStream)
                .WithObjectSize(fileStream.Length)
                .WithContentType("application/pdf");
            await _minioClient.PutObjectAsync(putObjectArgs);

            fileStream.Position = 0;
            return fileStream;
        }
    }

    private async Task<string> GetAwsUrlFromThirdPartyAsync(string fileId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "https://xp-kyp-core.apps.staging.inova4.space/api/attachment/terms/audit_regulation");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJvbmJvYXJkaW5nQGFkbWluIiwiZXhwIjoxNzY4NzY4NjM1LCJleHRyYXMiOnsiZ3JhbnRfdHlwZSI6InBhc3N3b3JkIiwicm9sZSI6IkFkbWluIiwibmFtZSI6Ik9uYm9hcmRpbmcgQWRtaW4iLCJzY29wZXMiOlsiUFJPU1BFQ1RfUkVHSVNURVIiLCJBRE1JTl9MSVNUX0REX0ZPUk1TIiwiQURNSU5fR0VUX0ZPUk0iLCJBTlRJX0ZSQVVEX0JMT0NLRURfTElTVCIsIkFOVElfRlJBVURfVU5MT0NLRURfTElTVCIsIkFOVElfRlJBVURfQ1BGX1VOTE9DSyIsIkFOVElfRlJBVURfTElTVCIsIkFQUF9MSVNUIiwiQVBQX0RFVEFJTCIsIkFUVEFDSF9GSU5EIl19fQ.ceunZl2xgEpYOBf7Dy79DswzAC03vU_aAitE3xaK8fc");

        var response = await _httpClient.SendAsync(request);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync();
        var data = JsonSerializer.Deserialize<ThirdPartyResponse>(json);
        return data.document_url;
    }

    private async Task<MemoryStream> DownloadFromAwsAsync(string url)
    {
        var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();
        var memoryStream = new MemoryStream();
        await response.Content.CopyToAsync(memoryStream);
        memoryStream.Position = 0;
        return memoryStream;
    }
}