using Aleya;
using Aleya.Audio;
using Aleya.Gfx;
using Aleya.Scene;
using Aleya.Scene.Components;
using RPG.Cameras;
using RPG.Core;
using RPG.Core.Coroutines;
using RPG.Input;
using RPG.Input.PlayerControl;
using System.Collections;
using System.Numerics;

namespace RPG.Dialogue;

internal class DialogueRunner : IPlayerControlHandler
{
    private class QueuedItem
    {
        public readonly DialogueBlock Block;

        public DialogueStates State { get; set; }
        public int MessageIndex;
        public int CharacterIndex;
        public float CharacterTimer;

        public QueuedItem(DialogueBlock block)
        {
            Block = block;
        }

        public void Cancel()
        {
            if (State is DialogueStates.Finished)
            {
                return;
            }

            State = DialogueStates.Cancelled;
        }
    }

    public PlayerControlHandlerIds PlayerControlHandlerId => PlayerControlHandlerIds.Dialogue;

    private const float BACKGROUND_VISIBLE_ALPHA = 100;
    private const float TITLE_BAR_POS_Y = 152;
    private const float TITLE_BAR_LENGTH_FACTOR = 22;
    private const float BUST_ACTIVE_POS_X = -704;
    private const float BUST_POS_Y = 195;
    private const float DELAY_BETWEEN_CHARACTERS = 0.01f;
    private const float TEXT_OFFSET_X = -450;
    private const float ARROW_START_X = 500;
    private const float ARROW_START_Y = -10;
    private const float ARROW_SPEED = 10;
    private const float ARROW_STRENGTH = 5;
    private const float LETTER_SOUND_VOLUME = 0.07f;
    private const int LETTERS_PER_SOUND = 4;

    private readonly SceneNode _root;
    private readonly SpriteComponent _sprBg;
    private readonly SpriteComponent _sprTitle;
    private readonly SpriteComponent _sprArrow;

    private Queue<QueuedItem>? _queue;
    private QueuedItem? _currentItem;
    private SoundEffect? _letterSound;

    private SpriteComponent? _sprBust;
    private TextComponent? _lblTitle;
    private TextComponent? _lblMessage;

    private bool _shouldShow;
    private bool _isReady;

    public DialogueRunner()
    {
        _root = Application.SceneManager.CreateChildSceneNode("DialogueManager");
        _root.Transform.SetPosition(UICamera.Width * 0.5f, 140);

        _sprBg = _root.AttachComponent(new SpriteComponent(new SpriteSettings(
            new Material(BuiltinMaterials.UntexturedSingleColor),
            new Vector2(UICamera.Width, 250),
            ZOrdering.GAME_DIALOGUE)
        {
            RenderMask = UICamera.MASK,
            Usage = GpuUsage.Dynamic,
        })
        {
            IsEnabled = false,
        });

        _sprTitle = _root.CreateChildSceneNode("DialogueTitleBar").AttachComponent(new SpriteComponent(new SpriteSettings(
            "Materials/Dialogue/Title_Bar",
            ZOrdering.GAME_DIALOGUE + 1)
        {
            RenderMask = UICamera.MASK,
            Usage = GpuUsage.Dynamic,
        })
        {
            IsEnabled = false,
        });
        _sprTitle.Transform!.SetPosition(0, TITLE_BAR_POS_Y);

        _sprArrow = _root.CreateChildSceneNode("DialogueMessageArrow").AttachComponent(new SpriteComponent(new SpriteSettings(
            "Materials/Dialogue/Message_Arrow",
            new Vector2(64, 64),
            ZOrdering.GAME_DIALOGUE + 1)
        {
            RenderMask = UICamera.MASK,
        })
        {
            IsEnabled = false,
        });
        _sprArrow.Transform!.SetPosition(ARROW_START_X, ARROW_START_Y);
    }

    public void Cleanup()
    {
        _root.DetachFromParent();
        CancelCurrentItem();
    }

    public void Update()
    {
        if (_isReady
            &&
            (_queue != null
            || _currentItem != null))
        {
            HandleMessages();
        }

        if (_sprArrow.IsEnabled)
        {
            float y = ARROW_START_Y + (float)Math.Sin(Time.ScaledPlayTime * ARROW_SPEED) * ARROW_STRENGTH;
            _sprArrow.Transform!.SetPosition(new Vector2(ARROW_START_X, ARROW_START_Y) + new Vector2(0, y));
        }

        return;

        void HandleMessages()
        {
            bool userPressedSkip =
                (LoadScreen.IsFadedOut()
                && Application.InputManager.IsKeyboardKeyPressed(Bindings.SKIP_DIALOGUE))
                ||
                (PlayerControl.HasFocus(this)
                && Application.InputManager.IsMouseButtonPressed(Aleya.Input.MouseButton.Left));

            if (_currentItem == null)
            {
                // queued items may have been cancelled
                while (_queue!.Count > 0)
                {
                    _currentItem = _queue!.Dequeue();

                    if (_currentItem.State == DialogueStates.Cancelled)
                    {
                        _currentItem.State = DialogueStates.Finished;

                        if (_queue.Count == 0)
                        {
                            EndOfQueue();
                            return;
                        }
                    }
                    else
                    {
                        break;
                    }
                }

                _currentItem!.State = DialogueStates.Playing;
                _sprBg.IsEnabled = true;

                // some messages have titles
                if (!string.IsNullOrWhiteSpace(_currentItem.Block.Title))
                {
                    _sprTitle.IsEnabled = true;
                    _sprTitle.Transform!.SetPosition(-(UICamera.Width * 0.5f) + (_currentItem.Block.Title.Length * TITLE_BAR_LENGTH_FACTOR), TITLE_BAR_POS_Y);
                    _sprTitle.Color = TitleColorPresetToColor(_currentItem.Block.TitleColorPreset);

                    if (_lblTitle == null)
                    {
                        _lblTitle = _root.CreateChildSceneNode("DialogueTitle").AttachComponent(new TextComponent(
                            font: Fonts.Names,
                            text: string.Empty,
                            fontSize: 32,
                            color: Color4f.White,
                            alignment: TextAlignment.LeftCentered,
                            zOrder: ZOrdering.GAME_DIALOGUE + 2,
                            usage: GpuUsage.Dynamic,
                            renderMask: UICamera.MASK));
                    }

                    _lblTitle.IsEnabled = true;
                    _lblTitle.Text = _currentItem.Block.Title;
                    _lblTitle.Transform!.SetPosition(TEXT_OFFSET_X, _sprTitle.Transform.Translation2D.Y);
                }
                else
                {
                    _sprTitle.IsEnabled = false;

                    if (_lblTitle != null)
                    {
                        _lblTitle.Node!.DetachFromParent();
                    }
                }

                // some messages have busts
                if (!string.IsNullOrWhiteSpace(_currentItem.Block.Bust))
                {
                    if (_sprBust == null)
                    {
                        _sprBust = _root.CreateChildSceneNode("DialogueBust").AttachComponent(new SpriteComponent(new SpriteSettings(
                            _currentItem.Block.Bust,
                            ZOrdering.GAME_DIALOGUE + 2)
                        {
                            RenderMask = UICamera.MASK,
                        }));
                        _sprBust.Transform!.SetPosition(BUST_ACTIVE_POS_X, BUST_POS_Y);
                    }
                    else
                    {
                        _sprBust.IsEnabled = true;
                        _sprBust.Material = new Material(_currentItem.Block.Bust);
                    }
                }
                else if (_sprBust != null)
                {
                    _sprBust.Node!.DetachFromParent();
                }

                if (_queue.Count == 0)
                {
                    _queue = null;
                }
            }

            // gradually reveal the message
            if (_currentItem.CharacterIndex < _currentItem.Block.Messages[_currentItem.MessageIndex].Length)
            {
                if (userPressedSkip)
                {
                    // skip to end of message
                    _lblMessage!.IsEnabled = true;
                    _lblMessage.Text = _currentItem.Block.Messages[_currentItem.MessageIndex];
                    _currentItem.CharacterIndex = int.MaxValue;
                    _sprArrow.IsEnabled = true;
                }
                else
                {
                    _currentItem.CharacterTimer += Time.ScaledDeltaTime;

                    if (_currentItem.CharacterTimer >= DELAY_BETWEEN_CHARACTERS)
                    {
                        _currentItem.CharacterTimer = 0;
                        _lblMessage!.IsEnabled = true;
                        _lblMessage.Text += _currentItem.Block.Messages[_currentItem.MessageIndex][_currentItem.CharacterIndex];

                        ++_currentItem.CharacterIndex;

                        if (_currentItem.CharacterIndex % LETTERS_PER_SOUND == 0)
                        {
                            _letterSound!.Play();
                        }

                        if (_currentItem.CharacterIndex >= _currentItem.Block.Messages[_currentItem.MessageIndex].Length)
                        {
                            // end of message
                            _sprArrow.IsEnabled = true;
                        }
                    }
                }
            }
            // wait for user to progress messages
            else if (userPressedSkip)
            {
                ++_currentItem.MessageIndex;
                _sprArrow.IsEnabled = false;

                if (_currentItem.MessageIndex < _currentItem.Block.Messages.Length)
                {
                    _currentItem.CharacterIndex = 0;
                    _currentItem.CharacterTimer = 0;
                    _lblMessage!.IsEnabled = false;
                    _lblMessage.Text = string.Empty;

                    return;
                }

                if (_queue == null)
                {
                    EndOfQueue();
                }

                _currentItem.State = DialogueStates.Finished;
                _currentItem = null;
            }

            void EndOfQueue()
            {
                _sprBg.IsEnabled = false;
                _sprTitle.IsEnabled = false;
                _sprArrow.IsEnabled = false;
                _lblMessage!.IsEnabled = false;
                _lblMessage.Text = string.Empty;

                if (_lblTitle != null)
                {
                    _lblTitle.IsEnabled = false;
                }

                if (_sprBust != null)
                {
                    _sprBust.IsEnabled = false;
                }
            }
        }

        Color4f TitleColorPresetToColor(DialogueBlock.TitleColorPresets preset)
        {
            return preset switch
            {
                DialogueBlock.TitleColorPresets.Ally => new Color4f(35, 48, 51),
                DialogueBlock.TitleColorPresets.Enemy => new Color4f(51, 38, 35),
                _ => Color4f.White,
            };
        }
    }

    public bool IsReady()
    {
        return _isReady;
    }

    public void Start()
    {
        SetActive(true);
    }

    public void End()
    {
        SetActive(false);
    }

    public IEnumerator Request(DialogueBlock block)
    {
        if (!IsReady())
        {
            Start();
            yield return Wait.Until(IsReady);

            if (Coroutines.IsCurrentCancelled())
            {
                End();
                yield break;
            }
        }

        var item = new QueuedItem(block);
        _queue ??= [];
        _queue.Enqueue(item);

        yield return Wait.Until(() => item.State == DialogueStates.Finished);

        if (Coroutines.IsCurrentCancelled())
        {
            item.Cancel();
        }
    }

    private void SetActive(bool active)
    {
        if (_shouldShow == active)
        {
            return;
        }

        _shouldShow = active;

        if (active)
        {
            _isReady = true;
            _sprBg.Color = new Color4f(0, 0, 0, 200);
            _letterSound = new SoundEffect("Sfx/DialogueLetter.ogg");
            _letterSound.Volume = LETTER_SOUND_VOLUME;

            _lblMessage = _root.CreateChildSceneNode("DialogueMessage").AttachComponent(new TextComponent(
                font: Fonts.Default,
                text: string.Empty,
                fontSize: 30,
                color: Color4f.White,
                alignment: TextAlignment.LeftTop,
                zOrder: ZOrdering.GAME_DIALOGUE + 1,
                usage: GpuUsage.Dynamic,
                renderMask: UICamera.MASK)
            {
                IsEnabled = false,
            });
            _lblMessage.Transform!.SetPosition(TEXT_OFFSET_X, 95);

            PlayerControl.RegisterHandler(this);
        }
        else
        {
            _isReady = false;
            _sprBg.IsEnabled = false;
            _sprTitle.IsEnabled = false;
            _sprArrow.IsEnabled = false;
            _letterSound = null;

            _lblMessage!.Node!.DetachFromParent();
            _lblMessage = null;

            if (_lblTitle != null)
            {
                _lblTitle.Node!.DetachFromParent();
                _lblTitle = null;
            }

            if (_sprBust != null)
            {
                _sprBust.Node!.DetachFromParent();
                _sprBust = null;
            }

            CancelCurrentItem();
            PlayerControl.UnregisterHandler(this);
        }
    }

    private void CancelCurrentItem()
    {
        if (_currentItem == null)
        {
            return;
        }

        _currentItem.State = DialogueStates.Finished;
        _currentItem = null;
        _queue = null;
    }

    public void GainedFocus() { }
    public void LostFocus() { }

    public bool HandlePlayerControl()
    {
        return _shouldShow || _isReady;
    }
}
