using NC.Application.HTTP;
using NC.Exceptions;
using NC.Injection;
using NoTiming.Application.Contracts.TrackRecords;
using NoTiming.Domain.Core.Objects.TrackRecords;
using NoTiming.Ui.Contracts.Features.TrackRecords;

namespace NoTiming.Ui.Application.Features.TrackRecords;

public sealed class UiTrackRecordService : ITrackRecordService, IScoped
{
    const string TRACK_RECORDS = "track-records";

    readonly ApiClient _client;

    public UiTrackRecordService(ApiClient client)
    {
        _client = client;
    }

    public async Task<IReadOnlyList<TrackRecordSubject>> ReadSubjects(TrackRecordKind kind)
    {
        var response = (await _client.Get($"{TRACK_RECORDS}/{kind}")).EnsureSuccess();
        var models = response.ReadResult<TrackRecordSubjectModel[]>().Data ?? [];
        return models.Select(x => x.MapToEntity()).ToList();
    }

    public async Task<TrackRecord> Read(TrackRecordSubject subject)
    {
        var name = Uri.EscapeDataString(subject.Name);
        var endpoint = $"{TRACK_RECORDS}/{subject.Kind}/{subject.Id}?name={name}";
        var model = (await _client.Get(endpoint)).EnsureSuccess().ReadResult<TrackRecordModel>().Data;
        return model?.MapToEntity() ?? throw GuardHelper.Exception($"The API returned no track record for '{subject}'");
    }
}
