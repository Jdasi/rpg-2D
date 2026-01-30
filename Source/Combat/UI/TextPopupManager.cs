using Aleya;
using Aleya.Gfx;
using Aleya.Scene;
using Aleya.Scene.Components;
using RPG.Cameras;
using RPG.Core;
using System.Numerics;

namespace RPG.Combat.UI;

internal class TextPopupManager
{
    private readonly struct ActivePopup
    {
        public float ExpireTime { get; }
        public TextComponent Component { get; }

        public ActivePopup(float duration, TextComponent component)
        {
            ExpireTime = Time.ScaledPlayTime + duration;
            Component = component;
        }
    }

    private readonly Color4f COLOR_DEFAULT = Color4f.White;

    private const int MAX_POPUPS = 3;
    private const float POPUP_DURATION = 2f;
    private const float POPUP_SPEED = 10f;
    private const float DELAY_BETWEEN_POPUPS = 1.35f;

    private readonly SceneNode _origin;
    private readonly SceneNode _root;
    private readonly Stack<TextComponent> _inactivePopups;
    private readonly List<ActivePopup> _activePopups;

    private List<(TextPopupPriorities Priority, string Text, Color4f Color)>? _queue;
    private float _nextPopupTime;
    private bool _highPriorityMode;

    public TextPopupManager(SceneNode origin)
    {
        _origin = origin;
        _root = Application.SceneManager.CreateChildSceneNode("TextPopupManager");
        _inactivePopups = new Stack<TextComponent>(MAX_POPUPS);
        _activePopups = new List<ActivePopup>(MAX_POPUPS);

        for (int i = 0; i < MAX_POPUPS; ++i)
        {
            var textComponent = new TextComponent(
                font: Fonts.Numbers,
                text: "",
                fontSize: 16,
                color: Color4f.White,
                alignment: TextAlignment.Center,
                zOrder: ZOrdering.GAME_TEXT_POPUP,
                usage: GpuUsage.Dynamic,
                renderMask: GameCamera.MASK)
            {
                IsEnabled = false,
            };

            var textRoot = _root.CreateChildSceneNode("TextPopup");
            textRoot.AttachComponent(textComponent);

            _inactivePopups.Push(textComponent);
        }
    }

    public void Cleanup()
    {
        _root.DetachFromParent();
    }

    public void Enqueue(TextPopupInfo? info)
    {
        if (info == null)
        {
            return;
        }

        if (_highPriorityMode
            && info.Value.Priority < TextPopupPriorities.Damage)
        {
            return;
        }

        _queue ??= [];
        _queue.Add((info.Value.Priority, info.Value.Text, info.Value.Color));
        _queue.Sort((a, b) => a.Priority.CompareTo(b.Priority));
    }

    public void EnableHighPriorityMode()
    {
        if (_highPriorityMode)
        {
            return;
        }

        if (_queue != null)
        {
            for (int i = _queue.Count - 1; i >= 0; --i)
            {
                if (_queue[i].Priority >= TextPopupPriorities.Damage)
                {
                    continue;
                }

                _queue.RemoveAt(i);
            }
        }

        _highPriorityMode = true;
    }

    public void Update()
    {
        ProcessQueue();
        UpdateActivePopups();

        return;

        void ProcessQueue()
        {
            if (_queue == null
                || _inactivePopups.Count == 0
                || Time.PlayTime < _nextPopupTime)
            {
                return;
            }

            (_, string Text, Color4f Color) = _queue[^1];
            _queue.RemoveAt(_queue.Count - 1);

            if (_queue.Count == 0)
            {
                _queue = null;
            }

            var popup = _inactivePopups.Pop();
            popup.Node!.Transform.SetPosition(_origin.WorldTransform.Translation2D + new Vector2(0, 5));
            popup.Color = Color;
            popup.Text = Text;
            popup.IsEnabled = true;

            _activePopups.Add(new ActivePopup(POPUP_DURATION, popup));
            _nextPopupTime = Time.PlayTime + DELAY_BETWEEN_POPUPS;
        }

        void UpdateActivePopups()
        {
            for (int i = _activePopups.Count - 1; i >= 0; --i)
            {
                var popup = _activePopups[i];

                popup.Component.IsEnabled = true;
                popup.Component.Node!.Transform.Translate(0, POPUP_SPEED * Time.ScaledDeltaTime);

                if (popup.ExpireTime > Time.ScaledPlayTime)
                {
                    continue;
                }

                popup.Component.IsEnabled = false;
                _inactivePopups.Push(popup.Component);
                _activePopups.RemoveAt(i);
            }
        }
    }
}
