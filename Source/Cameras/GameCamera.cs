using Aleya;
using Aleya.Gfx;
using Aleya.Input;
using Aleya.Math;
using Aleya.Platform;
using Aleya.Scene;
using Aleya.Scene.Components;
using RPG.Core;
using RPG.Core.Coroutines;
using RPG.GlobalEvents;
using RPG.Input;
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace RPG.Cameras;

internal class GameCamera : SceneNode
{
    private class TrackingTarget
    {
        private readonly SceneNode? _node;
        private readonly Vector2 _position;

        public TrackingTarget(SceneNode node)
        {
            _node = node;
        }

        public TrackingTarget(Vector2 position)
        {
            _position = position;
        }

        public float Distance()
        {
            return Vector2.Distance(CalculateTarget(), GameCamera.GetPosition() - new Vector2(0, TRACK_OFFSET_Y));
        }

        public void Follow()
        {
            GameCamera.SetPosition(GameCamera.GetPosition().LerpSafe(CalculateTarget() + new Vector2(0, TRACK_OFFSET_Y),
                TRACK_SPEED * Time.ScaledDeltaTime));
        }

        private Vector2 CalculateTarget()
        {
            Vector2 target = _node == null
                ? _position
                : _node.Transform.Translation2D;

            if (_instance._panBounds != null)
            {
                return _instance._panBounds.Value.Constrain(target);
            }

            return target;
        }
    }

    public const int MASK = 1;

    public static RequestTracker UserControlDisableRequests { get; } = new();

    private const float DEFAULT_ZOOM = 0.5f;
    private const float MIN_ZOOM = 0.5f;
    private const float MAX_ZOOM = 0.5f;
    //private const float ZOOM_INCREMENT = 0.05f;
    private const float ZOOM_LERP_SPEED = 9.5f;
    private const float DRAG_PAN_SPEED = 2f;
    private const float KEY_PAN_SPEED = 750;
    private const float TRACK_SPEED = 4.5f;
    private const float TRACK_OFFSET_Y = 10;
    private const float FOCUS_FADE_IN_TIME = 0.3f;
    private const float FOCUS_FADE_OUT_TIME = 0.4f;

    [NotNull] private static GameCamera? _instance = null;

    private readonly IWindow _window;
    private readonly OrthographicCameraComponent _camera;
    private readonly SpriteComponent _fade;
    private readonly float _baseWidth;
    private readonly float _baseHeight;

    private float _targetZoom;
    private float _zoom;
    private Vector2 _dragStart;
    private Vector2 _dragStartMouse;
    private bool _isDragging;
    private float _focusFadeTarget;
    private float _focusFadeAmount;

    private TrackingTarget? _trackingTarget;
    private RectangleBounds? _panBounds;
    private Vector2 _lastPos;

    public GameCamera(float width, float height, IWindow window, float zoom = DEFAULT_ZOOM)
        : base("GameCamera")
    {
        _instance = this;
        _window = window;
        _baseWidth = width;
        _baseHeight = height;
        _targetZoom = zoom;

        Transform.OnChanged += (sender, e) =>
        {
            Events.GameCameraMoved.Send(_lastPos, Transform.Translation2D);
            _lastPos = Transform.Translation2D;
        };

        _camera = AttachComponent(new OrthographicCameraComponent(width, height)
        {
            RenderPriority = 0,
            RenderMask = MASK,
        });

        _fade = AttachComponent(new SpriteComponent(new SpriteSettings(
            new Material(BuiltinMaterials.UntexturedSingleColor),
            new Vector2(width, height))
        {
            RenderMask = MASK,
            Color = Color4f.Transparent,
            Usage = GpuUsage.Dynamic,
            ZOrder = ZOrdering.GAME_FOCUS_FADE,
        }));

        SetZoom(zoom);

        Application.SceneManager.EnableCamera(_camera);
        UserControlDisableRequests.Toggled += () =>
        {
            if (UserControlDisableRequests.Any)
            {
                _isDragging = false;
                _dragStart = default;
                _dragStartMouse = default;
            }
        };

        Events.LoadScreenVisibleChanged.GameCamera = this;
    }

    public static SceneNode CreateChild(string name)
    {
        return _instance.CreateChildSceneNode(name);
    }

    public static Vector2 GetWorldMousePosition()
    {
        return Application.InputManager.GetWorldMousePosition(_instance._camera);
    }

    public static Vector2 GetPosition()
    {
        return _instance.Transform.Translation2D;
    }

    public static void SetPosition(Vector2 position)
    {
        if (_instance._panBounds != null)
        {
            position = _instance._panBounds.Value.Constrain(position);
        }

        _instance.Transform.SetPosition(position);
    }

    public static void SetDefaultZoom()
    {
        _instance.SetTargetZoom(DEFAULT_ZOOM);
        _instance.SetZoom(DEFAULT_ZOOM);
    }

    public static void SetPanBounds(Vector2 center, Vector2 dimensions)
    {
        var bounds = new RectangleBounds
        {
            Center = center,
            Dimensions = dimensions
        };

        _instance._panBounds = bounds;
    }

    public static void SetPanBounds(Vector2 center, float left, float right, float bottom, float top)
    {
        var bounds = new RectangleBounds();
        bounds.Recalculate(center, left, right, bottom, top);

        _instance._panBounds = bounds;
    }

    public static void ClearPanBounds()
    {
        _instance._panBounds = null;
    }

    public static void SetTrackingTarget(SceneNode node)
    {
        _instance.SetTargetZoom(DEFAULT_ZOOM);
        _instance._trackingTarget = new TrackingTarget(node);
    }

    public static void SetTrackingTarget(Vector2 position, bool instant = false)
    {
        _instance.SetTargetZoom(DEFAULT_ZOOM);

        if (instant)
        {
            SetPosition(position + new Vector2(0, TRACK_OFFSET_Y));
        }
        else
        {
            _instance._trackingTarget = new TrackingTarget(position);
        }
    }

    public static float DistanceToTrackingTarget()
    {
        if (_instance._trackingTarget == null)
        {
            return 0;
        }

        return _instance._trackingTarget.Distance();
    }

    public static void ClearTrackingTarget()
    {
        _instance._trackingTarget = null;
    }

    public static IEnumerator Track(SceneNode target, float finishDistance = 4, bool canCancel = true)
    {
        SetTrackingTarget(target);

        while (DistanceToTrackingTarget() > finishDistance)
        {
            yield return null;

            if (canCancel && Coroutines.IsCurrentCancelled())
            {
                GameCamera.ClearTrackingTarget();
                yield break;
            }
        }
    }

    public static bool IsFocusFadedIn()
    {
        return _instance._focusFadeAmount == 1;
    }

    public static bool IsFocusFadedOut()
    {
        return _instance._focusFadeAmount == 0;
    }

    public static void FocusFadeIn()
    {
        _instance._focusFadeTarget = 1;
        _instance._focusFadeAmount = 0;
    }

    public static void FocusFadeOut()
    {
        _instance._focusFadeTarget = 0;
        _instance._focusFadeAmount = 1;
    }

    public static void ClearFocusFade()
    {
        _instance._focusFadeTarget = 0;
        _instance._focusFadeAmount = -1;
    }

    public void Update()
    {
        if (Time.IsPaused)
        {
            if (!UserControlDisableRequests.Any)
            {
                _isDragging = false;
                HandleUserDrag();
            }

            return;
        }

        if (_zoom != _targetZoom)
        {
            HandleZoomLerp();
        }

        if (_trackingTarget != null)
        {
            HandleTargetTracking();
        }
        else if (!UserControlDisableRequests.Any)
        {
            //HandleUserZoom();
            HandleUserDrag();
            HandleUserPan();
        }

        if (_focusFadeAmount != _focusFadeTarget)
        {
            HandleFade();
        }

        return;

        void HandleZoomLerp()
        {
            float step = Math.Abs(_zoom - _targetZoom) > 0.001f
                ? Helpers.Lerp(_zoom, _targetZoom, ZOOM_LERP_SPEED * Time.ScaledDeltaTime)
                : _targetZoom;

            SetZoom(step);
        }

        void HandleTargetTracking()
        {
            _trackingTarget.Follow();
        }

        /*
        void HandleUserZoom()
        {
            if (Application.InputManager.MouseWheelDelta != 0)
            {
                SetTargetZoom(_zoom - Application.InputManager.MouseWheelDelta * (_zoom / MAX_ZOOM) * ZOOM_INCREMENT);
            }
        }
        */

        void HandleUserDrag()
        {
            if (Application.InputManager.IsMouseButtonDown(MouseButton.Middle))
            {
                if (!_isDragging)
                {
                    _dragStart = Transform.Translation2D;
                    _dragStartMouse = GetScaledMousePos();
                    _isDragging = true;
                }
                else
                {
                    Vector2 delta = GetScaledMousePos() - _dragStartMouse;
                    Vector2 step = delta * DRAG_PAN_SPEED * (_zoom * 0.5f);
                    Vector2 result = _dragStart + new Vector2(-step.X, step.Y);

                    if (_panBounds != null)
                    {
                        Vector2 unclamped = result;
                        result = _panBounds.Value.Constrain(result);
                        Vector2 diff = unclamped - result;

                        _dragStart -= diff;
                    }

                    SetPosition(result);
                }
            }
            else
            {
                _isDragging = false;
            }
        }

        void HandleUserPan()
        {
            bool upPressed = Application.InputManager.IsKeyboardKeyDown(Bindings.PAN_CAMERA_UP);
            bool downPressed = Application.InputManager.IsKeyboardKeyDown(Bindings.PAN_CAMERA_DOWN);
            bool leftPressed = Application.InputManager.IsKeyboardKeyDown(Bindings.PAN_CAMERA_LEFT);
            bool rightPressed = Application.InputManager.IsKeyboardKeyDown(Bindings.PAN_CAMERA_RIGHT);

            if (!upPressed && !downPressed && !leftPressed && !rightPressed)
            {
                return;
            }

            Vector2 delta = default;

            if (upPressed)
            {
                delta.Y += KEY_PAN_SPEED;
            }

            if (downPressed)
            {
                delta.Y -= KEY_PAN_SPEED;
            }

            if (leftPressed)
            {
                delta.X -= KEY_PAN_SPEED;
            }

            if (rightPressed)
            {
                delta.X += KEY_PAN_SPEED;
            }

            SetPosition(Transform.Translation2D + delta * _zoom * Time.ScaledDeltaTime);
        }

        void HandleFade()
        {
            bool fadingIn = _focusFadeTarget > 0;
            int unit = fadingIn ? 1 : -1;
            float duration = fadingIn ? FOCUS_FADE_IN_TIME : FOCUS_FADE_OUT_TIME;
            _focusFadeAmount += (Time.ScaledDeltaTime / duration) * unit;

            if (fadingIn)
            {
                if (_focusFadeAmount > 1)
                {
                    _focusFadeAmount = 1;
                }
            }
            else
            {
                if (_focusFadeAmount < 0)
                {
                    _focusFadeAmount = 0;
                }
            }

            _fade.Color = new Color4f(0, 0, 0, _focusFadeAmount * 0.85f);
        }
    }

    private Vector2 GetScaledMousePos()
    {
        var mousePos = Application.InputManager.MousePosition;

        // Adjust mouse position based on the current application dimensions
        return new Vector2(
            mousePos.X / _window.Dimensions.X * Application.Settings.RESOLUTION_WIDTH,
            mousePos.Y / _window.Dimensions.Y * Application.Settings.RESOLUTION_HEIGHT
        );
    }

    private void SetTargetZoom(float zoom)
    {
        _targetZoom = Math.Clamp(zoom, MIN_ZOOM, MAX_ZOOM);
    }

    private void SetZoom(float zoom)
    {
        _zoom = Math.Clamp(zoom, MIN_ZOOM, MAX_ZOOM);
        _camera.SetProjectionSize(_baseWidth * _zoom, _baseHeight * _zoom);
    }

    public void OnLoadScreenVisibleChanged(bool visible)
    {
        UserControlDisableRequests.Set(TrackedRequestSources.LoadScreen, visible);
    }
}
