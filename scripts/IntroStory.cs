using Godot;

namespace PhaseShift;

public partial class IntroStory : Node
{
    [Export] private string title = "PHASE-SHIFT";
    [Export] private string bodyText = "";
    [Export] private float delayBeforeStart = 0.5f;

    private StoryOverlay? _overlay;
    private bool _hasPlayed = false;

    public override void _Ready()
    {
        if (_hasPlayed) return;
        
        // Wait a bit then show intro
        GetTree().CreateTimer(delayBeforeStart).Timeout += OnDelayComplete;
    }

    private void OnDelayComplete()
    {
        if (_hasPlayed || !IsInstanceValid(this)) return;
        
        ShowIntro();
    }

    public void ShowIntro()
    {
        if (_hasPlayed) return;
        _hasPlayed = true;

        _overlay = new StoryOverlay();
        GetTree().CurrentScene.AddChild(_overlay);
        
        // Wait for overlay to be ready
        _overlay.Ready += () =>
        {
            _overlay.ShowLog(title, bodyText, OnIntroComplete);
        };
    }

    private void OnIntroComplete()
    {
        // Intro finished - can trigger game start events here if needed
        GD.Print("Intro complete - level gameplay begins");
    }

    public static IntroStory? CreateAndPlay(Node parent, string title, string body, float delay = 0.5f)
    {
        var intro = new IntroStory
        {
            Title = title,
            BodyText = body,
            DelayBeforeStart = delay
        };
        parent.AddChild(intro);
        return intro;
    }
}