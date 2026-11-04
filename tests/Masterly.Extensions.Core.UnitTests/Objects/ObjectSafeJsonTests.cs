using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Xunit;

namespace Masterly.Extensions.Core.UnitTests.Objects;

public sealed class ObjectSafeJsonTests
{
    private const string Mask = "***";

    [Fact]
    public void ToSafeJson_WhenObjectHasSecrets_ShouldMaskThemAndKeepTheRest()
    {
        // Arrange
        object user = new { Name = "Ahmad", Password = "hunter2", ApiToken = "abc123" };

        // Act
        string json = user.ToSafeJson();

        // Assert
        json.Should().Be("{\"Name\":\"Ahmad\",\"Password\":\"***\",\"ApiToken\":\"***\"}");
    }

    [Theory]
    [InlineData("password")]
    [InlineData("user_password")]
    [InlineData("UserPassword")]
    [InlineData("SECRET")]
    [InlineData("clientSecret")]
    [InlineData("refreshToken")]
    [InlineData("access_token")]
    [InlineData("apikey")]
    [InlineData("Api-Key")]
    [InlineData("X_API_KEY")]
    [InlineData("PrivateKey")]
    [InlineData("private-key")]
    [InlineData("Authorization")]
    [InlineData("SetCookie")]
    [InlineData("CreditCard")]
    [InlineData("credit_card_number")]
    [InlineData("CardNumber")]
    [InlineData("ConnectionString")]
    [InlineData("db-connection-string")]
    public void ToSafeJson_WhenNameContainsASensitiveFragment_ShouldMaskTheValue(string name)
    {
        // Arrange
        Dictionary<string, object?> source = new Dictionary<string, object?> { [name] = "value" };

        // Act
        string? value = ReadStringProperty(source.ToSafeJson(), name);

        // Assert
        value.Should().Be(Mask);
    }

    [Theory]
    [InlineData("pin")]
    [InlineData("PIN")]
    [InlineData("Cvv")]
    [InlineData("cvc")]
    [InlineData("SSN")]
    [InlineData("s_s_n")]
    [InlineData("pwd")]
    [InlineData("OTP")]
    public void ToSafeJson_WhenNameIsAShortSensitiveName_ShouldMaskTheValue(string name)
    {
        // Arrange
        Dictionary<string, object?> source = new Dictionary<string, object?> { [name] = 1234 };

        // Act
        string? value = ReadStringProperty(source.ToSafeJson(), name);

        // Assert
        value.Should().Be(Mask);
    }

    [Theory]
    [InlineData("Shipping")]
    [InlineData("Spinner")]
    [InlineData("Opinion")]
    [InlineData("PinCode")]
    [InlineData("OtpCode")]
    [InlineData("Name")]
    [InlineData("Email")]
    public void ToSafeJson_WhenNameOnlyContainsAShortSensitiveName_ShouldNotMaskTheValue(string name)
    {
        // Arrange
        Dictionary<string, object?> source = new Dictionary<string, object?> { [name] = "visible" };

        // Act
        string? value = ReadStringProperty(source.ToSafeJson(), name);

        // Assert
        value.Should().Be("visible");
    }

    [Fact]
    public void ToSafeJson_WhenSecretsAreNestedInObjectsAndArrays_ShouldMaskThemAtAnyDepth()
    {
        // Arrange
        object order = new
        {
            Id = 7,
            Customer = new { Name = "Ann", Password = "p" },
            Payments = new[] { new { CardNumber = "4111", Amount = 10 }, new { CardNumber = "5500", Amount = 20 } },
        };

        // Act
        string json = order.ToSafeJson();

        // Assert
        json.Should().Be(
            "{\"Id\":7,\"Customer\":{\"Name\":\"Ann\",\"Password\":\"***\"},"
            + "\"Payments\":[{\"CardNumber\":\"***\",\"Amount\":10},{\"CardNumber\":\"***\",\"Amount\":20}]}");
    }

    [Fact]
    public void ToSafeJson_WhenASensitivePropertyHoldsAnObject_ShouldMaskTheWholeObject()
    {
        // Arrange
        object request = new { Url = "/api", Authorization = new { Scheme = "Bearer", Parameter = "abc" } };

        // Act
        string json = request.ToSafeJson();

        // Assert
        json.Should().Be("{\"Url\":\"/api\",\"Authorization\":\"***\"}");
    }

    [Fact]
    public void ToSafeJson_WhenASensitiveValueIsNull_ShouldKeepNull()
    {
        // Arrange
        object user = new { Name = "Ann", Password = (string?)null };

        // Act
        string json = user.ToSafeJson();

        // Assert
        json.Should().Be("{\"Name\":\"Ann\",\"Password\":null}");
    }

    [Fact]
    public void ToSafeJson_WhenRootIsAnArray_ShouldMaskEachItem()
    {
        // Arrange
        object tokens = new[] { new { Token = "a" }, new { Token = "b" } };

        // Act
        string json = tokens.ToSafeJson();

        // Assert
        json.Should().Be("[{\"Token\":\"***\"},{\"Token\":\"***\"}]");
    }

    [Fact]
    public void ToSafeJson_WhenAdditionalNamesAreGiven_ShouldMaskOnlyExactMatches()
    {
        // Arrange
        object employee = new { Name = "Ann", Salary = 5000, BaseSalary = 4000, NationalId = "123" };

        // Act
        string json = employee.ToSafeJson("salary", "National_Id");

        // Assert
        json.Should().Be("{\"Name\":\"Ann\",\"Salary\":\"***\",\"BaseSalary\":4000,\"NationalId\":\"***\"}");
    }

    [Fact]
    public void ToSafeJson_WhenObjectIsNull_ShouldReturnNullLiteral()
    {
        // Arrange
        object? value = null;

        // Act
        string json = value.ToSafeJson();

        // Assert
        json.Should().Be("null");
    }

    [Fact]
    public void ToSafeJson_WhenObjectIsAString_ShouldReturnAJsonString()
    {
        // Act
        string json = "hello".ToSafeJson();

        // Assert
        json.Should().Be("\"hello\"");
    }

    [Fact]
    public void ToSafeJson_WhenCalled_ShouldNotChangeTheOriginalObject()
    {
        // Arrange
        Credentials credentials = new Credentials { UserName = "ann", Password = "hunter2" };

        // Act
        string json = credentials.ToSafeJson();

        // Assert
        json.Should().Contain("\"Password\":\"***\"");
        credentials.Password.Should().Be("hunter2");
        credentials.UserName.Should().Be("ann");
    }

    [Fact]
    public void ToSafeJson_WhenAdditionalNamesArrayIsNull_ShouldThrowArgumentNullException()
    {
        // Arrange
        object value = new { Name = "Ann" };

        // Act
        Action act = () => value.ToSafeJson(null!);

        // Assert
        act.Should().Throw<ArgumentNullException>().WithParameterName("additionalSensitiveNames");
    }

    [Fact]
    public void ToSafeJson_WhenObjectGraphHasACycle_ShouldThrowJsonException()
    {
        // Arrange
        SelfReferencing node = new SelfReferencing();
        node.Next = node;

        // Act
        Action act = () => node.ToSafeJson();

        // Assert
        act.Should().Throw<JsonException>();
    }

    private static string? ReadStringProperty(string json, string name)
    {
        return JsonNode.Parse(json)?[name]?.GetValue<string>();
    }

    private sealed class Credentials
    {
        public string? UserName { get; set; }

        public string? Password { get; set; }
    }

    private sealed class SelfReferencing
    {
        public SelfReferencing? Next { get; set; }
    }
}
