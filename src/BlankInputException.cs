namespace Trysac.DotnetModern;

/// <summary>Thrown when a text input is empty or whitespace only.</summary>
public class BlankInputException : DotnetModernException
{
    /// <summary>Initializes a new instance with the default message.</summary>
    public BlankInputException()
        : base("blank_input", "input is blank")
    {
    }

    /// <summary>Initializes a new instance with a custom message.</summary>
    /// <param name="message">The error message.</param>
    public BlankInputException(string message)
        : base("blank_input", message)
    {
    }

    /// <summary>Initializes a new instance with a custom message and inner cause.</summary>
    /// <param name="message">The error message.</param>
    /// <param name="innerException">The underlying cause.</param>
    public BlankInputException(string message, Exception innerException)
        : base("blank_input", message, innerException)
    {
    }
}
