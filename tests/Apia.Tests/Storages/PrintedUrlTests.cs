using System.Text.Json;
using Apia.S3;
using Xunit;

namespace Apia.Tests.Storages;

public sealed class PrintedUrlTests
{
    [Fact]
    public void SignedUrl_PrintsItsAddress_WithoutTheSignature()
    {
        Assert.EndsWith(
            "Url = https://storage/posters/night }",
            $"{new SignedUrl(new Uri("https://storage/posters/night?signature=secret"))}"
        );
    }

    [Fact]
    public void RawDataUrlInS3_PrintsItsAddress_WithoutTheSignature()
    {
        Assert.EndsWith(
            "Url = https://storage/posters/night }",
            $"{new S3.RawDataUrl(new Uri("https://storage/posters/night?signature=secret"))}"
        );
    }

    [Fact]
    public void SendingPlaceInS3_PrintsItsAddress_WithoutTheSignature()
    {
        Assert.EndsWith(
            "Url = https://storage/posters/night }",
            $"{new S3.SendingPlace(Guid.Empty, new Uri("https://storage/posters/night?signature=secret"))}"
        );
    }

    [Fact]
    public void RawDataUrlInAzure_PrintsItsAddress_WithoutTheSignature()
    {
        Assert.EndsWith(
            "Url = https://storage/posters/night }",
            $"{new Azure.RawDataUrl(new Uri("https://storage/posters/night?signature=secret"))}"
        );
    }

    [Fact]
    public void SendingPlaceInAzure_PrintsItsAddress_WithoutTheSignature()
    {
        Assert.EndsWith(
            "Url = https://storage/posters/night }",
            $"{new Azure.SendingPlace(Guid.Empty, new Uri("https://storage/posters/night?signature=secret"))}"
        );
    }

    [Fact]
    public void Url_PrintsItsAddress_WithoutTheSignature()
    {
        Assert.Equal(
            "https://storage/posters/night",
            $"{new SignedUrl(new Uri("https://storage/posters/night?signature=secret")).Url}"
        );
    }

    [Fact]
    public void Url_KeepsItsSignature_InTheAbsoluteAddress()
    {
        Assert.Equal(
            "https://storage/posters/night?signature=secret",
            new SignedUrl(new Uri("https://storage/posters/night?signature=secret")).Url
                .AbsoluteUri
        );
    }

    [Fact]
    public void Url_KeepsItsSignature_InJson()
    {
        Assert.Equal(
            "\"https://storage/posters/night?signature=secret\"",
            JsonSerializer.Serialize<object>(
                new SignedUrl(new Uri("https://storage/posters/night?signature=secret")).Url
            )
        );
    }
}
