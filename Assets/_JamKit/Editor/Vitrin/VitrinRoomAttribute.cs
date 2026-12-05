using System;

/// <summary>Marks a static method (VitrinContext) that builds one showcase room. Rooms are laid out by order.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class VitrinRoomAttribute : Attribute
{
    public readonly int Order;
    public readonly string Title;

    public VitrinRoomAttribute(int order, string title)
    {
        Order = order;
        Title = title;
    }
}
