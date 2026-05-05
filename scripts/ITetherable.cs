using Godot;
using PhaseShift;

/// <summary>
/// Phase-Shift — Kinetic Tether Target Interface
/// Objects that implement this can be targeted by the player's Kinetic Tether.
///
/// Two tether archetypes:
///   Static (Echo, anchors) — player gets spring-pulled toward the target.
///   Dynamic (Enemy)        — enemy gets dragged toward the player; dies on wall impact.
/// </summary>
public interface ITetherable
{
    /// <summary>World-space position where the tether line attaches.</summary>
    Vector2 GetTetherPoint();

    /// <summary>
    /// True when this object is in a state where it can accept a tether.
    /// Echoes return false when they are intangible (wrong realm).
    /// Enemies return false when ghosted (inactive realm).
    /// </summary>
    bool CanTether();

    /// <summary>
    /// The realm this object belongs to, or null if it exists in all realms.
    /// Used to auto-break the tether on realm shifts.
    /// </summary>
    RealmType? TetherRealm { get; }

    /// <summary>True for enemies (dynamic); false for static targets like Echo.</summary>
    bool IsDynamicTarget { get; }

    /// <summary>Called when the tether successfully attaches.</summary>
    void OnTetherAttached(Node2D source);

    /// <summary>Called when the tether is released or broken for any reason.</summary>
    void OnTetherDetached();

    /// <summary>
    /// Called when a dynamic target hits a wall while being dragged.
    /// Enemies die on impact; static targets can ignore this.
    /// </summary>
    void OnTetherImpactKill();
}
