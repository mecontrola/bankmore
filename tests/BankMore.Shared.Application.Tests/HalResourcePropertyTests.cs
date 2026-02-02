using BankMore.Shared.Application.HAL;
using FsCheck;
using FsCheck.Xunit;
using System.Text.Json;

namespace BankMore.Shared.Application.Tests;

/// <summary>
/// Feature: bankmore-foundation, Property 3: HAL Resource Serialization
/// **Validates: Requirements 1.5, 8.5**
/// 
/// Property 3: HAL Resource Serialization
/// *For any* HalResource with links added via AddLink(), serializing to JSON should produce a valid HAL 
/// structure with `_links` containing all added links with correct `href`, `method`, and optional `title` properties.
/// </summary>
public class HalResourcePropertyTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    /// <summary>
    /// Feature: bankmore-foundation, Property 3: HAL Resource Serialization
    /// **Validates: Requirements 1.5, 8.5**
    /// 
    /// For any HalResource with a single link added via AddLink(), serializing to JSON should produce
    /// a valid HAL structure with _links containing the link with correct href, method, and title properties.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool HalResource_WithSingleLink_ShouldSerializeCorrectly(
        NonEmptyString rel,
        NonEmptyString href,
        NonEmptyString method)
    {
        // Arrange
        var resource = new HalResource();
        resource.AddLink(rel.Get, href.Get, method.Get);

        // Act
        var json = JsonSerializer.Serialize(resource, JsonOptions);
        var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        // Assert
        // 1. _links property should exist
        if (!root.TryGetProperty("_links", out var linksElement))
            return false;

        // 2. The link with the given rel should exist
        if (!linksElement.TryGetProperty(rel.Get, out var linkElement))
            return false;

        // 3. href should match
        if (!linkElement.TryGetProperty("href", out var hrefElement) || hrefElement.GetString() != href.Get)
            return false;

        // 4. method should match
        if (!linkElement.TryGetProperty("method", out var methodElement) || methodElement.GetString() != method.Get)
            return false;

        return true;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 3: HAL Resource Serialization
    /// **Validates: Requirements 1.5, 8.5**
    /// 
    /// For any HalResource with a link that includes a title, the title should be present in the serialized JSON.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool HalResource_WithLinkTitle_ShouldSerializeTitleCorrectly(
        NonEmptyString rel,
        NonEmptyString href,
        NonEmptyString method,
        NonEmptyString title)
    {
        // Arrange
        var resource = new HalResource();
        resource.AddLink(rel.Get, href.Get, method.Get, title.Get);

        // Act
        var json = JsonSerializer.Serialize(resource, JsonOptions);
        var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        // Assert
        var linksElement = root.GetProperty("_links");
        var linkElement = linksElement.GetProperty(rel.Get);

        // Title should be present and match
        if (!linkElement.TryGetProperty("title", out var titleElement))
            return false;

        return titleElement.GetString() == title.Get;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 3: HAL Resource Serialization
    /// **Validates: Requirements 1.5, 8.5**
    /// 
    /// For any HalResource with a link that has null title, the title property should be excluded from JSON.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool HalResource_WithNullTitle_ShouldExcludeTitleFromJson(
        NonEmptyString rel,
        NonEmptyString href,
        NonEmptyString method)
    {
        // Arrange
        var resource = new HalResource();
        resource.AddLink(rel.Get, href.Get, method.Get, null);

        // Act
        var json = JsonSerializer.Serialize(resource, JsonOptions);
        var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        // Assert
        var linksElement = root.GetProperty("_links");
        var linkElement = linksElement.GetProperty(rel.Get);

        // Title should NOT be present when null
        return !linkElement.TryGetProperty("title", out _);
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 3: HAL Resource Serialization
    /// **Validates: Requirements 1.5, 8.5**
    /// 
    /// For any HalResource with multiple links added via AddLink(), all links should be present in the serialized JSON.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool HalResource_WithMultipleLinks_ShouldSerializeAllLinks(byte linkCountByte)
    {
        // Limit link count to 1-10 for reasonable test performance
        var linkCount = Math.Max(1, Math.Min(10, linkCountByte % 10 + 1));

        // Arrange
        var resource = new HalResource();
        var links = Enumerable.Range(1, linkCount)
            .Select(i => (rel: $"link{i}", href: $"/api/resource/{i}", method: i % 2 == 0 ? "POST" : "GET"))
            .ToList();

        foreach (var (rel, href, method) in links)
        {
            resource.AddLink(rel, href, method);
        }

        // Act
        var json = JsonSerializer.Serialize(resource, JsonOptions);
        var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        // Assert
        var linksElement = root.GetProperty("_links");

        // All links should be present with correct values
        foreach (var (rel, href, method) in links)
        {
            if (!linksElement.TryGetProperty(rel, out var linkElement))
                return false;

            if (linkElement.GetProperty("href").GetString() != href)
                return false;

            if (linkElement.GetProperty("method").GetString() != method)
                return false;
        }

        return true;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 3: HAL Resource Serialization
    /// **Validates: Requirements 1.5, 8.5**
    /// 
    /// For any HalResource with null Embedded property, _embedded should be excluded from JSON.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool HalResource_WithNullEmbedded_ShouldExcludeEmbeddedFromJson(
        NonEmptyString rel,
        NonEmptyString href)
    {
        // Arrange
        var resource = new HalResource();
        resource.AddLink(rel.Get, href.Get);
        // Embedded is null by default

        // Act
        var json = JsonSerializer.Serialize(resource, JsonOptions);
        var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        // Assert
        // _embedded should NOT be present when null
        return !root.TryGetProperty("_embedded", out _);
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 3: HAL Resource Serialization
    /// **Validates: Requirements 1.5, 8.5**
    /// 
    /// For any HalResource with non-null Embedded property, _embedded should be present in JSON.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool HalResource_WithEmbedded_ShouldIncludeEmbeddedInJson(
        NonEmptyString rel,
        NonEmptyString href,
        NonEmptyString embeddedKey,
        NonEmptyString embeddedValue)
    {
        // Arrange
        var resource = new HalResource();
        resource.AddLink(rel.Get, href.Get);
        resource.Embedded = new Dictionary<string, object>
        {
            { embeddedKey.Get, embeddedValue.Get }
        };

        // Act
        var json = JsonSerializer.Serialize(resource, JsonOptions);
        var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        // Assert
        // _embedded should be present
        if (!root.TryGetProperty("_embedded", out var embeddedElement))
            return false;

        // The embedded key should exist
        if (!embeddedElement.TryGetProperty(embeddedKey.Get, out var valueElement))
            return false;

        return valueElement.GetString() == embeddedValue.Get;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 3: HAL Resource Serialization
    /// **Validates: Requirements 1.5, 8.5**
    /// 
    /// AddSelfLink should add a link with rel "self" and method "GET".
    /// </summary>
    [Property(MaxTest = 25)]
    public bool HalResource_AddSelfLink_ShouldCreateSelfLinkWithGetMethod(NonEmptyString href)
    {
        // Arrange
        var resource = new HalResource();
        resource.AddSelfLink(href.Get);

        // Act
        var json = JsonSerializer.Serialize(resource, JsonOptions);
        var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        // Assert
        var linksElement = root.GetProperty("_links");

        if (!linksElement.TryGetProperty("self", out var selfLink))
            return false;

        var hrefCorrect = selfLink.GetProperty("href").GetString() == href.Get;
        var methodCorrect = selfLink.GetProperty("method").GetString() == "GET";

        return hrefCorrect && methodCorrect;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 3: HAL Resource Serialization
    /// **Validates: Requirements 1.5, 8.5**
    /// 
    /// AddLink with default method should use "GET".
    /// </summary>
    [Property(MaxTest = 25)]
    public bool HalResource_AddLinkWithDefaultMethod_ShouldUseGet(
        NonEmptyString rel,
        NonEmptyString href)
    {
        // Arrange
        var resource = new HalResource();
        resource.AddLink(rel.Get, href.Get); // No method specified, should default to GET

        // Act
        var json = JsonSerializer.Serialize(resource, JsonOptions);
        var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        // Assert
        var linksElement = root.GetProperty("_links");
        var linkElement = linksElement.GetProperty(rel.Get);

        return linkElement.GetProperty("method").GetString() == "GET";
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 3: HAL Resource Serialization
    /// **Validates: Requirements 1.5, 8.5**
    /// 
    /// Adding a link with the same rel should overwrite the previous link.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool HalResource_AddLinkWithSameRel_ShouldOverwritePreviousLink(
        NonEmptyString rel,
        NonEmptyString href1,
        NonEmptyString href2)
    {
        // Skip if hrefs are the same (can't verify overwrite)
        if (href1.Get == href2.Get)
            return true;

        // Arrange
        var resource = new HalResource();
        resource.AddLink(rel.Get, href1.Get);
        resource.AddLink(rel.Get, href2.Get); // Should overwrite

        // Act
        var json = JsonSerializer.Serialize(resource, JsonOptions);
        var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        // Assert
        var linksElement = root.GetProperty("_links");
        var linkElement = linksElement.GetProperty(rel.Get);

        // Should have the second href, not the first
        return linkElement.GetProperty("href").GetString() == href2.Get;
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 3: HAL Resource Serialization
    /// **Validates: Requirements 1.5, 8.5**
    /// 
    /// The _links property name should be exactly "_links" (with underscore prefix) in JSON output.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool HalResource_LinksPropertyName_ShouldBeUnderscoreLinks(
        NonEmptyString rel,
        NonEmptyString href)
    {
        // Arrange
        var resource = new HalResource();
        resource.AddLink(rel.Get, href.Get);

        // Act
        var json = JsonSerializer.Serialize(resource, JsonOptions);

        // Assert
        // The JSON should contain "_links" (with underscore)
        return json.Contains("\"_links\"");
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 3: HAL Resource Serialization
    /// **Validates: Requirements 1.5, 8.5**
    /// 
    /// HalLink href property should be serialized as "href" in JSON.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool HalLink_HrefPropertyName_ShouldBeHref(NonEmptyString href)
    {
        // Arrange
        var link = new HalLink { Href = href.Get };

        // Act
        var json = JsonSerializer.Serialize(link, JsonOptions);

        // Assert
        return json.Contains("\"href\"");
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 3: HAL Resource Serialization
    /// **Validates: Requirements 1.5, 8.5**
    /// 
    /// HalLink method property should be serialized as "method" in JSON.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool HalLink_MethodPropertyName_ShouldBeMethod(NonEmptyString method)
    {
        // Arrange
        var link = new HalLink { Method = method.Get };

        // Act
        var json = JsonSerializer.Serialize(link, JsonOptions);

        // Assert
        return json.Contains("\"method\"");
    }

    /// <summary>
    /// Feature: bankmore-foundation, Property 3: HAL Resource Serialization
    /// **Validates: Requirements 1.5, 8.5**
    /// 
    /// HalLink title property should be serialized as "title" in JSON when not null.
    /// </summary>
    [Property(MaxTest = 25)]
    public bool HalLink_TitlePropertyName_ShouldBeTitleWhenNotNull(NonEmptyString title)
    {
        // Arrange
        var link = new HalLink { Title = title.Get };

        // Act
        var json = JsonSerializer.Serialize(link, JsonOptions);

        // Assert
        return json.Contains("\"title\"");
    }
}
