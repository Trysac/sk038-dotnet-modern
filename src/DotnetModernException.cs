namespace Trysac.DotnetModern;

/// <summary>Base exception for all errors thrown by the Trysac.DotnetModern library.</summary>
public class DotnetModernException : ArgumentException
{
    /// <summary>Gets the stable machine-readable error code.</summary>
    public string Code { get; }

    /// <summary>Initializes a new instance of the <see cref="DotnetModernException"/> class.</summary>
    /// <param name="code">Machine-readable error code.</param>
    /// <param name="message">Human-readable error description (truncated if over 200 chars).</param>
    public DotnetModernException(string code, string message)
        : base(TruncateMessage(message))
    {
        ArgumentNullException.ThrowIfNull(code);
        Code = code;
    }

    /// <summary>Initializes a new instance of the <see cref="DotnetModernException"/> class with an inner exception.</summary>
    /// <param name="code">Machine-readable error code.</param>
    /// <param name="message">Human-readable error description (truncated if over 200 chars).</param>
    /// <param name="innerException">The underlying cause.</param>
    public DotnetModernException(string code, string message, Exception innerException)
        : base(TruncateMessage(message), innerException)
    {
        ArgumentNullException.ThrowIfNull(code);
        Code = code;
    }

    private static string TruncateMessage(string? message)
    {
        if (string.IsNullOrEmpty(message))
        {
            return "dotnet-modern error";
        }

        return message.Length <= 200 ? message : string.Concat(message.AsSpan(0, 197), "...");
    }
}
