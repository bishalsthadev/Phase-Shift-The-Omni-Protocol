using Godot;

/// <summary>
/// Echo Realm — Moving Platform
/// Oscillates horizontally or vertically between two points.
/// RealmLayer: 0 = shared (always active), 1 = day-only, 2 = night-only.
/// Attach visuals and collision via LevelBase helpers before adding to scene.
/// </summary>
public partial class MovingPlatform : AnimatableBody2D
{
    public enum Axis { Horizontal, Vertical }

    public Axis  MoveAxis   = Axis.Horizontal;
    public float Distance   = 64f;   // peak-to-peak travel in pixels
    public float Speed      = 40f;   // peak velocity in px/s
    public int   RealmLayer = 0;     // 0=shared, 1=day-only, 2=night-only

    private Vector2 _origin;
    private float   _phase  = 0f;
    private bool    _active = true;

    public override void _Ready()
    {
        _origin       = Position;
        SyncToPhysics = true;

        // Night-only platforms start ghosted/inactive in the Day realm
        if (RealmLayer == 2)
        {
            _active  = false;
            Modulate = new Color(1f, 1f, 1f, 0.28f);
        }

        CallDeferred(MethodName.ConnectToRealm);
    }

    private void ConnectToRealm()
    {
        var rm = GetTree().GetFirstNodeInGroup("realm_manager") as Node;
        if (rm != null && rm.HasSignal("RealmChanged"))
            rm.Connect("RealmChanged", Callable.From<bool>(OnRealmChanged));
    }

    private void OnRealmChanged(bool isDay)
    {
        if (RealmLayer == 0) return;   // shared — ignore realm changes
        _active  = (RealmLayer == 1) == isDay;
        Modulate = _active ? Colors.White : new Color(1f, 1f, 1f, 0.28f);
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_active) return;

        // dphase/dt = 2*Speed/Distance  →  peak velocity = Speed px/s
        _phase += (float)delta * 2f * Speed / Distance;

        float   offset = Mathf.Sin(_phase) * (Distance * 0.5f);
        Vector2 target = MoveAxis == Axis.Horizontal
            ? _origin + new Vector2(offset, 0f)
            : _origin + new Vector2(0f, offset);

        MoveAndCollide(target - Position);
    }
}
