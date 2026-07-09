#if !UNITY_2023_2_OR_NEWER
using System;

// Compatibility stand-ins for the UI Toolkit [UxmlElement]/[UxmlAttribute] attributes
// introduced in Unity 2023.2. The Convai configuration window constructs all of its
// visual elements directly in C# (no UXML assets), so on Unity 2022.3 these markers
// only need to exist for the code to compile; no UXML factory behavior is required.
[AttributeUsage(AttributeTargets.Class)]
internal sealed class UxmlElementAttribute : Attribute
{
    public UxmlElementAttribute() { }
    public UxmlElementAttribute(string uxmlName) { }
}

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field)]
internal sealed class UxmlAttributeAttribute : Attribute
{
    public UxmlAttributeAttribute() { }
    public UxmlAttributeAttribute(string name, params string[] obsoleteNames) { }
}
#endif
