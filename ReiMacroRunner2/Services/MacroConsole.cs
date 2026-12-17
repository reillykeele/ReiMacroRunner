using ReiMacroRunner.Data;

namespace ReiMacroRunner2.Services;

/// <summary>
/// Buffers <see cref="MacroLogger"/> output so the console component can render it.
/// The WPF host appends straight into a TextBlock; Blazor needs the lines to survive
/// between renders, so they live here instead of in the component.
/// </summary>
public sealed class MacroConsole : IDisposable
{
    private const int MaxLines = 5000;

    private readonly List<string> _lines = [];
    private readonly Lock _gate = new();

    /// <summary>Raised when lines are appended or cleared. May fire from a macro thread.</summary>
    public event Action? Changed;

    public MacroConsole()
    {
        MacroLogger.LogInformationEvent += WriteLine;
    }

    public IReadOnlyList<string> Lines
    {
        get
        {
            lock (_gate)
            {
                return _lines.ToArray();
            }
        }
    }

    public void WriteLine(string message)
    {
        lock (_gate)
        {
            _lines.Add(message);

            if (_lines.Count > MaxLines)
                _lines.RemoveRange(0, _lines.Count - MaxLines);
        }

        Changed?.Invoke();
    }

    public void Clear()
    {
        lock (_gate)
        {
            _lines.Clear();
        }

        Changed?.Invoke();
    }

    public void Dispose()
    {
        MacroLogger.LogInformationEvent -= WriteLine;
    }
}
