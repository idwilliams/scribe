namespace Scribe.Reflection;

/// <summary>
/// Exception thrown when metadata extraction exceeds the allowed timeout period.
/// Provides detailed information about the extraction progress when the timeout occurred.
/// </summary>
public class MetadataExtractionTimeoutException : TimeoutException
{
    /// <summary>
    /// Gets the number of items that were processed before the timeout occurred.
    /// </summary>
    public int ItemsProcessed { get; }

    /// <summary>
    /// Gets the elapsed time when the timeout occurred.
    /// </summary>
    public TimeSpan ElapsedTime { get; }

    /// <summary>
    /// Gets the maximum allowed time that was configured.
    /// </summary>
    public TimeSpan MaxAllowedTime { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="MetadataExtractionTimeoutException"/> class.
    /// </summary>
    /// <param name="itemsProcessed">The number of items processed before timeout.</param>
    /// <param name="elapsedTime">The elapsed time when timeout occurred.</param>
    /// <param name="maxAllowedTime">The maximum allowed time that was configured.</param>
    public MetadataExtractionTimeoutException(int itemsProcessed, TimeSpan elapsedTime, TimeSpan maxAllowedTime)
        : base($"Metadata extraction exceeded the maximum allowed time of {maxAllowedTime.TotalSeconds} seconds. " +
               $"Processed {itemsProcessed} items in {elapsedTime.TotalSeconds:F2} seconds before timeout.")
    {
        ItemsProcessed = itemsProcessed;
        ElapsedTime = elapsedTime;
        MaxAllowedTime = maxAllowedTime;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MetadataExtractionTimeoutException"/> class with a custom message.
    /// </summary>
    /// <param name="message">The custom error message.</param>
    /// <param name="itemsProcessed">The number of items processed before timeout.</param>
    /// <param name="elapsedTime">The elapsed time when timeout occurred.</param>
    /// <param name="maxAllowedTime">The maximum allowed time that was configured.</param>
    public MetadataExtractionTimeoutException(string message, int itemsProcessed, TimeSpan elapsedTime, TimeSpan maxAllowedTime)
        : base(message)
    {
        ItemsProcessed = itemsProcessed;
        ElapsedTime = elapsedTime;
        MaxAllowedTime = maxAllowedTime;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MetadataExtractionTimeoutException"/> class with a custom message and inner exception.
    /// </summary>
    /// <param name="message">The custom error message.</param>
    /// <param name="innerException">The inner exception that caused this exception.</param>
    /// <param name="itemsProcessed">The number of items processed before timeout.</param>
    /// <param name="elapsedTime">The elapsed time when timeout occurred.</param>
    /// <param name="maxAllowedTime">The maximum allowed time that was configured.</param>
    public MetadataExtractionTimeoutException(string message, Exception innerException, int itemsProcessed, TimeSpan elapsedTime, TimeSpan maxAllowedTime)
        : base(message, innerException)
    {
        ItemsProcessed = itemsProcessed;
        ElapsedTime = elapsedTime;
        MaxAllowedTime = maxAllowedTime;
    }
}
