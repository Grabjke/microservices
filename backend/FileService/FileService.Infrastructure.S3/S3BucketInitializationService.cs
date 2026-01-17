using Amazon.S3;
using Amazon.S3.Model;
using Amazon.S3.Util;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FileService.Infrastructure.S3;

public class S3BucketInitializationService : BackgroundService
{
    private readonly S3Options _options;
    private readonly IAmazonS3 _s3Client;
    private readonly ILogger<S3BucketInitializationService> _logger;

    public S3BucketInitializationService(
        IOptions<S3Options> options,
        IAmazonS3 s3Client,
        ILogger<S3BucketInitializationService> logger)
    {
        _options = options.Value;
        _s3Client = s3Client;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            _logger.LogInformation("S3BucketInitializationService is starting.");

            if (_options.RequiredBuckets.Count == 0)
            {
                _logger.LogInformation("S3BucketInitializationService requires buckets.");
                throw new ArgumentException("RequiredBuckets is required.");
            }

            _logger.LogInformation("Start S3 bucket initialization.Required buckets: {Buckets}.",
                string.Join(",", _options.RequiredBuckets));

            var tasks = _options.RequiredBuckets
                .Select(bucketName => InitializeBucketAsync(bucketName, stoppingToken))
                .ToArray();

            await Task.WhenAll(tasks);
        }
        catch(OperationCanceledException)
        {
            _logger.LogInformation("S3BucketInitializationService is stopping.");
        }
        catch (Exception e)
        {
            _logger.LogError(e, "S3BucketInitializationService is stopping.");
            throw;
        }
    }

    private async Task InitializeBucketAsync(string bucketName, CancellationToken cancellationToken)
    {
        try
        {
            var bucketExists = await AmazonS3Util.DoesS3BucketExistV2Async(_s3Client, bucketName);
            if (bucketExists)
            {
                _logger.LogInformation("S3Bucket already exists.");
                return;
            }

            _logger.LogInformation("Creating bucket: {BucketName}.", bucketName);

            var putBucketRequest = new PutBucketRequest
            {
                BucketName = bucketName
            };

            await _s3Client.PutBucketAsync(putBucketRequest, cancellationToken);

            var policy = $$"""
                           {
                               "Version": "2012-10-17",
                               "Statement": [
                                   {
                                       "Effect": "Allow",
                                       "Principal": {
                                           "AWS": ["*"]
                                       },
                                       "Action": ["s3:GetObject"],
                                       "Resource": ["arn:aws:s3:::{{bucketName}}/*"]
                                   }
                               ]
                           }
                           """;

            var putPolicyRequest = new PutBucketPolicyRequest
            {
                BucketName = bucketName,
                Policy = policy
            };

            await _s3Client.PutBucketPolicyAsync(putPolicyRequest, cancellationToken);

            _logger.LogInformation("Bucket '{BucketName}' created successfully", bucketName);
        }
        catch (Exception e)
        {
            _logger.LogError(e,"Failed to initialize bucket '{BucketName}'",bucketName);
            throw;
        }
    }
}