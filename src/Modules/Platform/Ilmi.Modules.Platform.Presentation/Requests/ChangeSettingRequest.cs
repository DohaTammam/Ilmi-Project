namespace Ilmi.Modules.Platform.Presentation.Requests;

/// <summary>
/// Body of PUT /api/settings/{key}. The key is in the route, so the command record (Key + Value) cannot be the body as it is for
/// other endpoints: a missing "key" in the body would be refused by model validation.
/// </summary>
public sealed record ChangeSettingRequest(string Value);
