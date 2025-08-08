using Scribe.Reflection;

namespace Reflection.Tests.Security;

public class MetadataExtractionTimeoutExceptionTests
{
    [Fact]
    public void Constructor_WithBasicParameters_SetsPropertiesAndMessage()
    {
        // Arrange
        var itemsProcessed = 150;
        var elapsedTime = TimeSpan.FromSeconds(45.7);
        var maxAllowedTime = TimeSpan.FromSeconds(30);

        // Act
        var exception = new MetadataExtractionTimeoutException(itemsProcessed, elapsedTime, maxAllowedTime);

        // Assert
        exception.ItemsProcessed.Should().Be(itemsProcessed);
        exception.ElapsedTime.Should().Be(elapsedTime);
        exception.MaxAllowedTime.Should().Be(maxAllowedTime);
        exception.Message.Should().Contain("30 seconds");
        exception.Message.Should().Contain("150 items");
        exception.Message.Should().Contain("45.70 seconds");
        exception.Message.Should().Contain("Metadata extraction exceeded");
        exception.InnerException.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithCustomMessage_UsesCustomMessage()
    {
        // Arrange
        var customMessage = "Custom timeout message for testing";
        var itemsProcessed = 75;
        var elapsedTime = TimeSpan.FromSeconds(12.5);
        var maxAllowedTime = TimeSpan.FromSeconds(10);

        // Act
        var exception = new MetadataExtractionTimeoutException(customMessage, itemsProcessed, elapsedTime, maxAllowedTime);

        // Assert
        exception.Message.Should().Be(customMessage);
        exception.ItemsProcessed.Should().Be(itemsProcessed);
        exception.ElapsedTime.Should().Be(elapsedTime);
        exception.MaxAllowedTime.Should().Be(maxAllowedTime);
        exception.InnerException.Should().BeNull();
    }

    [Fact]
    public void Constructor_WithInnerException_SetsInnerException()
    {
        // Arrange
        var customMessage = "Timeout with inner exception";
        var innerException = new InvalidOperationException("Inner exception message");
        var itemsProcessed = 200;
        var elapsedTime = TimeSpan.FromSeconds(60);
        var maxAllowedTime = TimeSpan.FromSeconds(30);

        // Act
        var exception = new MetadataExtractionTimeoutException(customMessage, innerException, itemsProcessed, elapsedTime, maxAllowedTime);

        // Assert
        exception.Message.Should().Be(customMessage);
        exception.InnerException.Should().BeSameAs(innerException);
        exception.ItemsProcessed.Should().Be(itemsProcessed);
        exception.ElapsedTime.Should().Be(elapsedTime);
        exception.MaxAllowedTime.Should().Be(maxAllowedTime);
    }

    [Fact]
    public void DefaultConstructor_MessageFormatsCorrectly()
    {
        // Arrange
        var itemsProcessed = 1000;
        var elapsedTime = TimeSpan.FromMilliseconds(5550); // 5.55 seconds
        var maxAllowedTime = TimeSpan.FromSeconds(5);

        // Act
        var exception = new MetadataExtractionTimeoutException(itemsProcessed, elapsedTime, maxAllowedTime);

        // Assert
        exception.Message.Should().Be("Metadata extraction exceeded the maximum allowed time of 5 seconds. " +
                                      "Processed 1000 items in 5.55 seconds before timeout.");
    }

    [Fact]
    public void Exception_InheritsFromTimeoutException()
    {
        // Arrange
        var exception = new MetadataExtractionTimeoutException(10, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(3));

        // Act & Assert
        exception.Should().BeOfType<MetadataExtractionTimeoutException>();
        exception.Should().BeAssignableTo<TimeoutException>();
        exception.Should().BeAssignableTo<SystemException>();
        exception.Should().BeAssignableTo<Exception>();
    }

    [Fact]
    public void Properties_CanBeSetToEdgeValues()
    {
        // Arrange & Act - zero values
        var zeroException = new MetadataExtractionTimeoutException(0, TimeSpan.Zero, TimeSpan.Zero);

        // Assert - zero values
        zeroException.ItemsProcessed.Should().Be(0);
        zeroException.ElapsedTime.Should().Be(TimeSpan.Zero);
        zeroException.MaxAllowedTime.Should().Be(TimeSpan.Zero);

        // Arrange & Act - large values
        var largeException = new MetadataExtractionTimeoutException(
            int.MaxValue, 
            TimeSpan.FromDays(1), 
            TimeSpan.FromHours(1));

        // Assert - large values
        largeException.ItemsProcessed.Should().Be(int.MaxValue);
        largeException.ElapsedTime.Should().Be(TimeSpan.FromDays(1));
        largeException.MaxAllowedTime.Should().Be(TimeSpan.FromHours(1));
    }

    [Fact]
    public void Constructor_NegativeItemsProcessed_StillWorks()
    {
        // Arrange & Act
        var exception = new MetadataExtractionTimeoutException(-1, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(3));

        // Assert
        exception.ItemsProcessed.Should().Be(-1);
        exception.Message.Should().Contain("-1 items");
    }

    [Fact]
    public void Constructor_TimeSpanEdgeCases_HandledCorrectly()
    {
        // Arrange & Act - milliseconds precision
        var elapsedTime = TimeSpan.FromMilliseconds(1234.567);
        var maxTime = TimeSpan.FromMilliseconds(1000);
        var exception = new MetadataExtractionTimeoutException(50, elapsedTime, maxTime);

        // Assert
        exception.ElapsedTime.Should().Be(elapsedTime);
        exception.MaxAllowedTime.Should().Be(maxTime);
        exception.Message.Should().Contain("1.23 seconds"); // Formatted to 2 decimal places
        exception.Message.Should().Contain("1 seconds"); // Max time in whole seconds
    }

    [Fact]
    public void Exception_CanBeThrown()
    {
        // Arrange
        var itemsProcessed = 42;
        var elapsedTime = TimeSpan.FromSeconds(15);
        var maxAllowedTime = TimeSpan.FromSeconds(10);

        // Act & Assert
        Action throwAction = () => throw new MetadataExtractionTimeoutException(itemsProcessed, elapsedTime, maxAllowedTime);
        
        throwAction.Should().Throw<MetadataExtractionTimeoutException>()
            .Which.ItemsProcessed.Should().Be(itemsProcessed);
    }

    [Fact]
    public void Exception_CanBeCaught()
    {
        // Arrange
        var itemsProcessed = 123;
        var elapsedTime = TimeSpan.FromSeconds(8);
        var maxAllowedTime = TimeSpan.FromSeconds(5);

        MetadataExtractionTimeoutException? caughtException = null;

        // Act
        try
        {
            throw new MetadataExtractionTimeoutException(itemsProcessed, elapsedTime, maxAllowedTime);
        }
        catch (MetadataExtractionTimeoutException ex)
        {
            caughtException = ex;
        }

        // Assert
        caughtException.Should().NotBeNull();
        caughtException!.ItemsProcessed.Should().Be(itemsProcessed);
        caughtException.ElapsedTime.Should().Be(elapsedTime);
        caughtException.MaxAllowedTime.Should().Be(maxAllowedTime);
    }
}
