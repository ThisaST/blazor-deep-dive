namespace Shared.DeepDive.Models;

/// <summary>
/// Represents a node in the Blazor render tree.
/// This is a simplified representation of the internal RenderTreeFrame structure.
/// </summary>
public class RenderTreeNode
{
    /// <summary>
    /// The type of frame (Element, Text, Component, Attribute, etc.)
    /// </summary>
    public RenderTreeFrameType FrameType { get; set; }

    /// <summary>
    /// The sequence number - critical for diffing algorithm.
    /// Must be a compile-time constant in actual Blazor code.
    /// </summary>
    public int Sequence { get; set; }

    /// <summary>
    /// For Element frames: the tag name (e.g., "div", "span")
    /// </summary>
    public string? ElementName { get; set; }

    /// <summary>
    /// For Attribute frames: the attribute name (e.g., "class", "style")
    /// </summary>
    public string? AttributeName { get; set; }

    /// <summary>
    /// For Attribute frames: the attribute value
    /// </summary>
    public object? AttributeValue { get; set; }

    /// <summary>
    /// For Text frames: the text content
    /// </summary>
    public string? TextContent { get; set; }

    /// <summary>
    /// For Component frames: the component type name
    /// </summary>
    public string? ComponentType { get; set; }

    /// <summary>
    /// For Component frames: the component ID
    /// </summary>
    public int? ComponentId { get; set; }

    /// <summary>
    /// Child nodes in the tree
    /// </summary>
    public List<RenderTreeNode> Children { get; set; } = new();

    /// <summary>
    /// Depth in the tree (for visualization)
    /// </summary>
    public int Depth { get; set; }

    /// <summary>
    /// Parent node reference
    /// </summary>
    public RenderTreeNode? Parent { get; set; }
}

/// <summary>
/// Represents the types of frames in a Blazor render tree.
/// These correspond to the internal RenderTreeFrameType enum.
/// </summary>
public enum RenderTreeFrameType
{
    /// <summary>
    /// No frame type specified
    /// </summary>
    None = 0,

    /// <summary>
    /// An HTML element (e.g., &lt;div&gt;, &lt;span&gt;)
    /// </summary>
    Element = 1,

    /// <summary>
    /// Text content
    /// </summary>
    Text = 2,

    /// <summary>
    /// An attribute on an element
    /// </summary>
    Attribute = 3,

    /// <summary>
    /// A child component
    /// </summary>
    Component = 4,

    /// <summary>
    /// A logical region grouping
    /// </summary>
    Region = 5,

    /// <summary>
    /// Captures a reference to an element (@ref)
    /// </summary>
    ElementReferenceCapture = 6,

    /// <summary>
    /// Captures a reference to a component (@ref)
    /// </summary>
    ComponentReferenceCapture = 7,

    /// <summary>
    /// Raw HTML markup
    /// </summary>
    Markup = 8,

    /// <summary>
    /// A named event handler
    /// </summary>
    NamedEvent = 9
}

