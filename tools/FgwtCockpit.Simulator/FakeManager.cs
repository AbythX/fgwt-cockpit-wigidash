using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;
using WigiDashWidgetFramework;

namespace FgwtCockpit.Simulator;

/// <summary>Stands in for WigiDash Manager: keeps settings and the log, answers everything else with nothing.</summary>
internal sealed class FakeManager : RealProxy
{
    private readonly ConcurrentQueue<string> _log = new();

    public FakeManager()
        : base(typeof(IWidgetManager))
    {
    }

    public ConcurrentDictionary<string, string> Settings { get; } = new(StringComparer.Ordinal);

    public IReadOnlyList<string> Log => [.. _log];

    public IWidgetManager Manager => (IWidgetManager)GetTransparentProxy();

    public bool HasLogged(string level) => _log.Any(line => line.StartsWith(level, StringComparison.Ordinal));

    /// <inheritdoc />
    public override IMessage Invoke(IMessage msg)
    {
        var call = (IMethodCallMessage)msg;
        var method = (MethodInfo)call.MethodBase;
        object?[] args = [.. call.Args];
        object? result = method.ReturnType == typeof(void) || !method.ReturnType.IsValueType ? null : Activator.CreateInstance(method.ReturnType);

        switch (method.Name)
        {
            case "LoadSetting":
                result = Settings.TryGetValue((string)args[1]!, out string value);
                args[2] = value;
                break;

            case "StoreSetting":
                Settings[(string)args[1]!] = (string)args[2]!;
                result = true;
                break;

            case "WriteLogMessage":
                // The real manager drops the last argument.
                _log.Enqueue($"{args[1]} {args[2]}");
                break;
        }

        return new ReturnMessage(result, args, args.Length, call.LogicalCallContext, call);
    }
}
