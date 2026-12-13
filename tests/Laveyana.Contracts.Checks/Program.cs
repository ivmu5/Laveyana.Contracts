using System.Text;
using System.Text.Json;
using Laveyana.Contracts;

var ping = KnownCommands.Common.Ping;
var volume = KnownCommands.LavPulse.SetVolume;
var capabilities = KnownQueries.Common.GetCapabilities;
var key = new OperationKey("lavpulse.playback.volume.set", 1);
Check(volume.Key == key, "Stable volume key");
Check(ping.Key == new OperationKey("laveyana.common.ping", 1), "Stable ping key");
Check(key != new OperationKey(key.Id, 2), "Version is identity");
Check(volume.Kind == OperationKind.Command && (int)OperationKind.Stream == 4, "Stable kind");
Check(!default(OperationKey).IsValid, "Default invalid");
Throws<ArgumentException>(() => _ = new CommandDescriptor<PingRequest, PingResult>(default, "Invalid"), "Default descriptor");
foreach (var id in new[] { "", "Upper", "a..b", ".a", "a.", "a/b", "é", new string('a', 161) })
    Throws<ArgumentException>(() => _ = new OperationKey(id, 1), "Invalid ID");
Throws<ArgumentException>(() => _ = new OperationKey("a", 0), "Invalid version");
Check(new OperationKey(new string('a', 160), 1).IsValid, "Max ID");
Check(JsonSerializer.Deserialize<OperationKey>(JsonSerializer.Serialize(key)) == key, "Key round-trip");
Throws<JsonException>(() => JsonSerializer.Serialize(default(OperationKey)), "Default key serialization");
Throws<JsonException>(() => JsonSerializer.Deserialize<OperationKey>("{}"), "Missing key fields");
Throws<JsonException>(() => JsonSerializer.Deserialize<OperationKey>("""{"id":"a","version":0}"""), "Invalid key version");
Throws<JsonException>(() => JsonSerializer.Deserialize<OperationKey>("""{"id":"a","id":"b","version":1}"""), "Duplicate key");

Golden("ping-request.json", ContractJson.WriteRequest(ping, new PingRequest()));
Golden("ping-result.json", ContractJson.WriteResult(ping, new PingResult()));
Golden("volume-request.json", ContractJson.WriteRequest(volume, new SetVolumeRequest(0.75)));
Golden("volume-result.json", ContractJson.WriteResult(volume, new SetVolumeResult(0.75)));
Check(ContractJson.ReadRequest(volume, Fixture("volume-request.json")).Volume == 0.75, "Volume round-trip");
Check(ContractJson.ReadResult(volume, Fixture("volume-result.json")).ActualVolume == 0.75, "Result round-trip");
Check(ContractJson.ReadRequest(ping, Fixture("ping-request.json")) == new PingRequest(), "Ping round-trip");
foreach (var number in new[] { 0d, 1d, 0.5 })
    volume.ValidateRequest(new(number));
foreach (var number in new[] { -0.01, 1.01, double.NaN, double.PositiveInfinity, double.NegativeInfinity })
{
    Throws<ArgumentException>(() => volume.ValidateRequest(new(number)), "Invalid volume request");
    Throws<ArgumentException>(() => volume.ValidateResult(new(number)), "Invalid volume result");
}
foreach (var json in new[] { "{}", "null", """{"volume":"0.5"}""", """{"volume":0,"volume":1}""",
    """{"volume":0.5,"$type":"Example"}""", """{"Volume":0.5}""", """{"volume":NaN}""" })
    Throws<JsonException>(() => ContractJson.ReadRequest(volume, Encoding.UTF8.GetBytes(json)), "Invalid JSON");
Throws<ArgumentException>(() => ContractJson.ReadRequest(volume, """{"volume":1.1}"""u8), "Validation after JSON");
Check(ContractJson.ReadRequest(volume, """{"volume":0.5,"optionalFuture":true}"""u8).Volume == 0.5, "Optional field compatibility");
Throws<JsonException>(() => ContractJson.ReadRequest(volume, new byte[1025]), "Input limit");
Throws<JsonException>(() => ContractJson.Serialize(new string('x', 100), 16), "Output limit");

var catalog = OperationCatalog.Known;
Check(catalog.TryGet(key, OperationKind.Command, out var descriptor) && ReferenceEquals(descriptor, volume), "Exact lookup");
Check(!catalog.TryGet(key, OperationKind.Query, out _), "Wrong kind");
Check(!catalog.TryGet(new(key.Id, 2), OperationKind.Command, out _), "No version fallback");
Check(!catalog.TryGet(default, OperationKind.Command, out _), "Default lookup");
Check(volume.AcceptsTarget("com.laveyana.lavpulse") && !volume.AcceptsTarget("com.laveyana.lavhub"), "Fixed target");
Check(ping.AcceptsTarget("com.laveyana.lavhub") && !ping.AcceptsTarget(""), "Explicit common target");
Throws<ArgumentException>(() => catalog.WithCustom([volume]), "Official collision");
var query = new QueryDescriptor<PingRequest, PingResult>(new("custom.test.query", 1), new("Test"));
var evt = new EventDescriptor<PingRequest, PingResult>(new("custom.test.event", 1), new("Test"));
var stream = new StreamDescriptor<PingRequest, PingResult>(new("custom.test.stream", 1), new("Test"));
var custom = new OperationDescriptor[] { query, evt, stream };
var extended = catalog.WithCustom(custom);
custom[0] = volume;
Check(extended.Custom[0] == query && catalog.Custom.Count == 0, "Catalog snapshot");
Throws<NotSupportedException>(() => ((IList<OperationDescriptor>)extended.Custom)[0] = volume, "Read-only catalog");
var fields = new[] { new FieldSchema("x", FieldKind.Number, minimum: 0, maximum: 1) };
var metadata = new OperationMetadata("Test", requestFields: fields);
fields[0] = new("y", FieldKind.String);
Check(metadata.RequestFields[0].Id == "x", "Field snapshot");
Throws<ArgumentException>(() => _ = new OperationMetadata("Test", requestFields: [fields[0], fields[0]]), "Duplicate field");
Throws<ArgumentException>(() => _ = new FieldSchema("x", FieldKind.Number, minimum: 1, maximum: 0), "Field range");
evt.ValidateResult(new(0, 1, new()));
Throws<ArgumentException>(() => evt.ValidateResult(new(-1, 1, new())), "Negative sequence");
Throws<ArgumentException>(() => stream.ValidateResult(new(0, 2, new())), "Wrong item version");

var cap = new OperationCapability(key, OperationKind.Command);
var pingCap = new OperationCapability(ping.Key, ping.Kind);
var advertisement = new GetCapabilitiesResult([cap]);
Golden("capabilities-result.json", ContractJson.WriteResult(capabilities, advertisement));
Check(ContractJson.ReadResult(capabilities, Fixture("capabilities-result.json")).Operations[0] == cap, "Capability round-trip");
Check(CapabilityNegotiation.Intersect(catalog, "com.laveyana.lavpulse", [cap, pingCap], [cap]).Single() == volume, "Exact intersection");
Check(CapabilityNegotiation.Intersect(catalog, "com.laveyana.lavhub", [cap], [cap]).Count == 0, "Wrong target");
Check(CapabilityNegotiation.Intersect(catalog, "com.laveyana.lavpulse", [cap], [new(new(key.Id, 2), cap.Kind)]).Count == 0, "Unsupported version");
Check(CapabilityNegotiation.Intersect(catalog, "com.laveyana.lavpulse", [cap], []).Count == 0, "No automatic capability");
Throws<ArgumentException>(() => CapabilityNegotiation.ValidateAdvertisement([cap, cap]), "Duplicate capability");
Throws<ArgumentException>(() => CapabilityNegotiation.ValidateAdvertisement([cap, new(key, OperationKind.Query)]), "Conflicting kind");
Throws<ArgumentException>(() => CapabilityNegotiation.ValidateAdvertisement([new(key, (OperationKind)99)]), "Undefined kind");
Throws<ArgumentException>(() => capabilities.ValidateResult(new(null!)), "Null advertisement");
Check(PlannedOperations.All.Count == 24 && catalog.Official.Count == 7, "Roadmap separate");
var info = KnownQueries.Common.GetInformation;
var health = KnownQueries.Common.GetHealth;
var modules = KnownQueries.LavOSC.GetModules;
var applications = KnownQueries.LavHub.GetApplications;
var infoResult = new GetInformationResult("com.laveyana.lavosc", "LavOSC", "1.26.12.1");
Check(ContractJson.ReadResult(info, ContractJson.WriteResult(info, infoResult)) == infoResult, "Information round-trip");
Throws<ArgumentException>(() => info.ValidateResult(new("INVALID", "x", "1")), "Invalid reported component");
Throws<ArgumentException>(() => info.ValidateResult(new("a", new string('x', 129), "1")), "Display name length");
Check(ContractJson.ReadResult(health, """{"state":1}"""u8).State == HealthState.Healthy, "Health wire value");
Throws<ArgumentException>(() => ContractJson.ReadResult(health, """{"state":99}"""u8), "Undefined health");
Throws<JsonException>(() => ContractJson.ReadResult(health, "{}"u8), "Missing health");
var module = new ModuleSummary("wheel", "Wheel", true, false);
Check(ContractJson.ReadResult(modules, ContractJson.WriteResult(modules, new([module]))).Modules.Single() == module, "Module round-trip");
Throws<ArgumentException>(() => modules.ValidateResult(new([module, module])), "Duplicate module ID");
Throws<ArgumentException>(() => modules.ValidateResult(new([module with { ModuleId = "\n" }])), "Invalid module ID");
Throws<ArgumentException>(() => modules.ValidateResult(new(new ModuleSummary[257])), "Module count bound");
Check(!modules.AcceptsTarget("com.laveyana.lavhub"), "Module target");
var app = new ApplicationSummary("com.laveyana.lavpulse", "LavPulse", InstallationState.Installed, "1.26.12.1");
Check(ContractJson.ReadResult(applications, ContractJson.WriteResult(applications, new([app]))).Applications.Single() == app, "Application round-trip");
Throws<ArgumentException>(() => applications.ValidateResult(new([app with { InstalledVersion = null }])), "Missing installed version");
Throws<ArgumentException>(() => applications.ValidateResult(new([app with { State = InstallationState.NotInstalled }])), "Unexpected installed version");
Throws<ArgumentException>(() => applications.ValidateResult(new([app with { State = (InstallationState)99 }])), "Undefined installation state");
Throws<ArgumentException>(() => CapabilityNegotiation.ValidateAdvertisement(Enumerable.Range(0, 4097).Select(i => new OperationCapability(new("test." + i, 1), OperationKind.Query))), "Capability count limit");
Throws<JsonException>(() => ContractJson.Serialize(new Dictionary<string, string> { ["$type"] = "Example" }, 1024), "Reject output type metadata");
Throws<ArgumentException>(() => _ = new FieldSchema("bad.id", FieldKind.String), "Invalid field ID");
Throws<ArgumentException>(() => _ = new FieldSchema("number", FieldKind.Number, maxLength: 3), "Inapplicable length");
Parallel.For(0, 256, _ =>
{
    Check(catalog.TryGet(key, OperationKind.Command, out var item) && item == volume, "Concurrent lookup");
    Check(ContractJson.ReadRequest(volume, ContractJson.WriteRequest(volume, new SetVolumeRequest(0.5))).Volume == 0.5, "Concurrent codec");
});
Check(catalog.TryResolveRequest(key, "com.laveyana.lavpulse", out var resolved) &&
    resolved.Kind == OperationKind.Command && ReferenceEquals(resolved, volume), "Request kind derived from local descriptor");
Check(catalog.TryResolveRequest(capabilities.Key, "com.laveyana.lavhub", out resolved) &&
    resolved.Kind == OperationKind.Query, "Query request resolution");
Check(!catalog.TryResolveRequest(key, "com.laveyana.lavhub", out _), "Request target mismatch");
Check(!catalog.TryResolveRequest(key, "", out _), "Missing request target");
Check(!catalog.TryResolveRequest(new(key.Id, 2), "com.laveyana.lavpulse", out _), "Request version mismatch");
Check(!catalog.TryResolveRequest(default, "com.laveyana.lavpulse", out _), "Invalid request key");
Check(!extended.TryResolveRequest(evt.Key, "com.laveyana.lavpulse", out _), "Event cannot enter request dispatcher");
Check(!extended.TryResolveRequest(stream.Key, "com.laveyana.lavpulse", out _), "Stream cannot enter request dispatcher");
Throws<JsonException>(() => ContractJson.ReadRequest(ping, "null"u8), "Null is not an empty Ping DTO");
Throws<JsonException>(() => ContractJson.ReadResult(ping, "null"u8), "Null is not an empty Ping result");
Throws<JsonException>(() => ContractJson.ReadRequest(ping, []), "Empty bytes are not an empty Ping DTO");
Check(new OperationKey("custom.test-with-hyphen", 1).IsValid, "Preserve existing hyphen grammar");
// Ignored fields must still obey wire syntax and Unicode rules.
byte[] invalidUtf8 = [.. "{\"volume\":0.5,\"future\":\""u8, 0xC0, 0xAF, .. "\"}"u8];
Throws<JsonException>(() => ContractJson.ReadRequest(volume, invalidUtf8), "Invalid UTF-8 in ignored field");
Throws<JsonException>(() => ContractJson.ReadRequest(volume, """{"volume":0.5,"future":"\uD800"}"""u8), "Unpaired surrogate in ignored field");
Throws<JsonException>(() => ContractJson.ReadRequest(volume, """{"volume":0.5,"future":{"x":1,"\u0078":2}}"""u8), "Escaped duplicate nested field");
Throws<JsonException>(() => ContractJson.ReadRequest(volume, """{"volume":0.5,"future":{"$type":"ignored"}}"""u8), "Nested reserved metadata");
Check(ContractJson.ReadRequest(volume, """{"volume":0.5,"future":"\uD83D\uDE00"}"""u8).Volume == 0.5, "Valid surrogate pair");
Check(ContractJson.ReadRequest(volume, """{"volume":0.5,"future":"тест"}"""u8).Volume == 0.5, "Valid UTF-8");
var deep = "{\"volume\":0.5,\"future\":" + new string('[', 33) + "0" + new string(']', 33) + "}";
Throws<JsonException>(() => ContractJson.ReadRequest(volume, Encoding.UTF8.GetBytes(deep)), "Nested depth limit");
Throws<JsonException>(() => ContractJson.ReadRequest(volume, """{"volume":0.5} {}"""u8), "Multiple JSON roots");
Throws<ArgumentNullException>(() => _ = new OperationKey(null!, 1), "Preserve null argument behavior");
var maximum = Enumerable.Range(0, CapabilityNegotiation.MaxOperations)
    .Select(i => new OperationCapability(new("test." + i, 1), OperationKind.Query)).ToArray();
CapabilityNegotiation.ValidateAdvertisement(maximum);
Check(CapabilityNegotiation.Intersect(catalog, "com.laveyana.lavpulse", maximum, maximum).Count == 0, "Unknown capabilities excluded");
Check(CapabilityNegotiation.Intersect(catalog, "com.laveyana.lavpulse", [cap], [new(key, OperationKind.Query)]).Count == 0, "Peer kind mismatch");
var versions = new OperationCatalog([volume, new CommandDescriptor<SetVolumeRequest, SetVolumeResult>(new(key.Id, 2), "Volume v2")]);
var v2 = new OperationCapability(new(key.Id, 2), OperationKind.Command);
Check(CapabilityNegotiation.Intersect(versions, "com.laveyana.lavpulse", [v2, cap], [cap, v2]).Select(d => d.Key.Version).SequenceEqual([1, 2]), "Exact sorted multiple versions");

// Diagnostic micro-measurements, not a timing-dependent pass/fail gate.
for (int i = 0; i < 256; i++)
    _ = ContractJson.ReadRequest(volume, """{"volume":0.5}"""u8);
Measure("Volume decode", 10000, () => _ = ContractJson.ReadRequest(volume, """{"volume":0.5}"""u8));
Measure("Volume encode", 10000, () => _ = ContractJson.WriteRequest(volume, new SetVolumeRequest(0.5)));
Measure("Maximum capability validation", 100, () => CapabilityNegotiation.ValidateAdvertisement(maximum));
Console.WriteLine("Contracts checks passed.");

static void Measure(string name, int count, Action action)
{
    action();
    var before = GC.GetAllocatedBytesForCurrentThread();
    var timer = System.Diagnostics.Stopwatch.StartNew();
    for (int i = 0; i < count; i++) action();
    timer.Stop();
    long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
    Console.WriteLine(FormattableString.Invariant($"{name}: {count} iterations; {timer.Elapsed.TotalMilliseconds:F3} ms; {allocated / (double)count:F1} B/op"));
}

static byte[] Fixture(string name) => Encoding.UTF8.GetBytes(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name)).Trim());
static void Golden(string name, byte[] actual) => Check(actual.AsSpan().SequenceEqual(Fixture(name)), name);
static void Check(bool value, string name) { if (!value) throw new Exception(name); }
static void Throws<T>(Action action, string name) where T : Exception
{
    try { action(); } catch (T) { return; }
    throw new Exception("Expected " + typeof(T).Name + ": " + name);
}
