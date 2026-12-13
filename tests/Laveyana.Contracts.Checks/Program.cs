using Laveyana.Contracts;

var command = KnownCommands.LavPulse.SetVolume;
Check(command.Key == new OperationKey("lavpulse.playback.volume.set", 1), "Stable key");
Check(command.Key != new OperationKey(command.Key.Id, 2), "Version is part of identity");
Check(command.Kind == OperationKind.Command, "Command kind");
Check(!default(OperationKey).IsValid, "Default key invalid");
try { _ = new CommandDescriptor<PingRequest, PingResult>(default, "Invalid"); throw new Exception("Default key accepted"); }
catch (ArgumentException) { }
Console.WriteLine("Contracts checks passed.");
static void Check(bool value, string name) { if (!value) throw new Exception(name); }
