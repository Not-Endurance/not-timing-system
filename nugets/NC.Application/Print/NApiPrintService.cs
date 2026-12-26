using NC.Application.HTTP;
using NC.Files;
using NC.Injection;
using NC.Print;

namespace NC.Application.Print;

public interface INPrintApiService : ITransient
{
    Task<NFile> CreatePdf(NPrintDocumentRequest request, CancellationToken cancellationToken = default);

    Task<NFile> CreateZip(NPrintBatchRequest request, CancellationToken cancellationToken = default);
}

public class NApiPrintService : INPrintApiService
{
    readonly NHttpClient _client;

    public NApiPrintService(NHttpClient client)
    {
        _client = client;
    }

    public Task<NFile> CreatePdf(NPrintDocumentRequest request, CancellationToken cancellationToken = default)
    {
        return Post(
            "print/pdf",
            request,
            NFileContentTypes.Pdf,
            EnsureExtension(request.FileName, ".pdf"),
            cancellationToken
        );
    }

    public Task<NFile> CreateZip(NPrintBatchRequest request, CancellationToken cancellationToken = default)
    {
        return Post(
            "print/zip",
            request,
            NFileContentTypes.Zip,
            EnsureExtension(request.FileName, ".zip"),
            cancellationToken
        );
    }

    async Task<NFile> Post(
        string endpoint,
        object payload,
        string contentType,
        string fallbackName,
        CancellationToken cancellationToken
    )
    {
        var response = (await _client.PostContent(endpoint, payload, cancellationToken)).EnsureSuccess();
        var fileName = string.IsNullOrWhiteSpace(response.FileName) ? fallbackName : response.FileName;
        var resolvedContentType = string.IsNullOrWhiteSpace(response.ContentType) ? contentType : response.ContentType;
        return new NFile(fileName, resolvedContentType, response.Content);
    }

    static string EnsureExtension(string fileName, string extension)
    {
        return fileName.EndsWith(extension, StringComparison.OrdinalIgnoreCase) ? fileName : $"{fileName}{extension}";
    }
}
