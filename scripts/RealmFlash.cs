using Godot;

/// <summary>
/// Echo Realm — Realm Shift Flash Effect
/// Attach to a full-screen ColorRect inside a CanvasLayer.
/// Flashes white and fades when the realm shifts.
/// </summary>
public partial class RealmFlash : ColorRect
{
    private float _alpha     = 0f;
    private float _fadeSpeed = 5.0f;

    public override void _Ready()
    {
        // Fill the whole viewport
        Size     = GetViewportRect().Size;
        Color    = new Color(1, 1, 1, 0);
        MouseFilter = MouseFilterEnum.Ignore;

        // Connect to RealmManager's signal (it adds itself to "realm_manager" group)
        CallDeferred(nameof(ConnectToRealmManager));
    }

    private void ConnectToRealmManager()
    {
        var rm = GetTree().GetFirstNodeInGroup("realm_manager");
        if (rm != null)
            rm.Connect("RealmChanged", Callable.From<int>(_ => Flash()));
    }

    private void Flash() => _alpha = 0.45f;

    public override void _Process(double delta)
    {
        if (_alpha <= 0f) return;
        _alpha = Mathf.MoveToward(_alpha, 0f, _fadeSpeed * (float)delta);
        Color  = new Color(1, 1, 1, _alpha);
    }
}
