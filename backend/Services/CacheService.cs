using Minio;
using Minio.DataModel.Args;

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
        _minioClient.MakeBucketAsync(new MakeBucketArgs().WithBucket(_bucketName)).Wait();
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
            var getObjectArgs = new GetObjectArgs()
                .WithBucket(_bucketName)
                .WithObject(objectName)
                .WithCallbackStream(async stream =>
                {
                    await stream.CopyToAsync(Stream.Null); // Just to check
                });
            var memoryStream = new MemoryStream();
            await _minioClient.GetObjectAsync(getObjectArgs.WithCallbackStream(s => s.CopyToAsync(memoryStream)));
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
        // Mock third-party API call
        // In real, call third-party endpoint and parse response for AWS URL
        // For POC, return a sample PDF URL
        return "https://www.w3.org/WAI/ER/tests/xhtml/testfiles/resources/pdf/dummy.pdf"; // Sample public PDF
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