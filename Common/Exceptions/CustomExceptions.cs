namespace DocuSync.AI.Common.Exceptions;

/// <summary>
/// Exception thrown when a security violation is detected
/// </summary>
public class SecurityException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SecurityException"/> class
    /// </summary>
    public SecurityException() : base("A security violation occurred")
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SecurityException"/> class with a specified error message
    /// </summary>
    /// <param name="message">The error message</param>
    public SecurityException(string message) : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="SecurityException"/> class with a specified error message and inner exception
    /// </summary>
    /// <param name="message">The error message</param>
    /// <param name="innerException">The inner exception</param>
    public SecurityException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

/// <summary>
/// Exception thrown when a file operation fails
/// </summary>
public class FileOperationException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FileOperationException"/> class
    /// </summary>
    public FileOperationException() : base("A file operation failed")
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="FileOperationException"/> class with a specified error message
    /// </summary>
    /// <param name="message">The error message</param>
    public FileOperationException(string message) : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="FileOperationException"/> class with a specified error message and inner exception
    /// </summary>
    /// <param name="message">The error message</param>
    /// <param name="innerException">The inner exception</param>
    public FileOperationException(string message, Exception innerException) : base(message, innerException)
    {
    }
}

/// <summary>
/// Exception thrown when source code analysis fails
/// </summary>
public class AnalysisException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AnalysisException"/> class
    /// </summary>
    public AnalysisException() : base("Source code analysis failed")
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AnalysisException"/> class with a specified error message
    /// </summary>
    /// <param name="message">The error message</param>
    public AnalysisException(string message) : base(message)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AnalysisException"/> class with a specified error message and inner exception
    /// </summary>
    /// <param name="message">The error message</param>
    /// <param name="innerException">The inner exception</param>
    public AnalysisException(string message, Exception innerException) : base(message, innerException)
    {
    }
}